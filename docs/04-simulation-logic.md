# 04 — Simulation Logic & Mathematical Models

!!! info "Document Purpose"
    This specification defines the discrete-time physics, resource mass-balance equations, environmental curves, and stochastic hazard probabilities implemented in `LunarBase.Core`. It satisfies `REQ-SIM-*`, `REQ-PWR-*`, `REQ-ECLSS-*`, `REQ-ISRU-*`, `REQ-LOG-*`, and `REQ-FDIR-*` from [02-requirements-srs.md](02-requirements-srs.md).

---

## 1. Unified Clock & Deterministic Tick Pipeline

### 1.1 Time Scale (`REQ-SIM-001`, `REQ-SIM-002`)
* **Base Tick Step (`Δt`):** `1 tick = 1 simulated minute` (`1/60 hr`, `1/1440 day`).
  * At `1x` speed: `1 tick / real second` (1 simulated day = 24 real minutes).
  * At `5x` speed: `5 ticks / real second` (1 simulated day = 4.8 real minutes).
  * At `20x` speed: `20 ticks / real second` (1 simulated day = 72 real seconds).
* **Why 1-minute ticks?** Cabin breach detection (`> 1.0 kPa/min` per `REQ-FDIR-003`) maps 1:1 to a single tick, and executing 20 ticks/sec keeps CPU time well under the `< 16 ms` budget (`REQ-NFR-005`).

### 1.2 Tick Execution Order (`REQ-SIM-003`)
Every tick executes the seven modules in strict sequence so no subsystem reads stale values:

```mermaid
flowchart TD
    CLK[0. Advance SimulationClock<br/>t = t + Δt] --> ENV[1. EnvironmentModel<br/>Sun, Temp, Dust, Stochastic Hazards]
    ENV --> PWR[2. PowerSubsystem<br/>VSAT + FSP Generation, Storage, Net Margin]
    PWR --> ECLSS[3. EclssSubsystem<br/>O2/CO2 Mass Balance, Pressure, Cabin Temp]
    ECLSS --> ISRU[4. IsruSubsystem<br/>Ice Mining, Electrolysis, Sintering, Hydroponics]
    ISRU --> INV[5. InventoryManager<br/>Apply Deltas, Compute Days of Autonomy]
    INV --> MIS[6. MissionManager<br/>Advance Tasks, Check Phase Gates & Crew Shift]
    MIS --> FDIR[7. FdirController<br/>Evaluate Thresholds, C&W Alarms, Modes, LOC/LOM]
    FDIR --> SNAP[Publish Immutable BaseStateSnapshot to UI]
```

---

## 2. Lunar South Pole Environment (`EnvironmentModel`)

### 2.1 Illumination & Eclipse Cycle
Lunar South Pole ridges (e.g., Shackleton / Malapert rim) experience long sunlit periods interrupted by terrain-shadow eclipses lasting **48 to 140 hours**.

* **Illumination Factor (`I_sun`):** Range `[0.0, 1.0]`.
  * `1.0` during full sunlight (low horizon grazing angle tracked by vertical arrays).
  * Transitions linearly over 60 ticks (1 simulated hour) at eclipse entry/exit to model crater-rim penumbra.
  * `0.0` during full terrain shadow (eclipse).

### 2.2 External Surface Temperature (`T_ext`)
Calibrated to **LRO Diviner** South Pole measurements:

```text
T_target_ext = -220.0 + (270.0 × I_sun)     // Sunlit peak ≈ +50 °C; Deep eclipse ≈ -220 °C
T_ext(t)     = T_ext(t-1) + α_surf × (T_target_ext − T_ext(t-1))
```
* Thermal lag coefficient `α_surf = 0.015 / tick` produces a realistic steep drop upon entering shadow without an instantaneous jump.

### 2.3 Regolith Dust Accumulation (`REQ-FDIR-007`)
Each exposed surface asset (VSAT mast, Suitport seal) tracks a dust degradation factor `D_dust` in `[0.0, 0.60]`:

```text
ΔD_dust = (k_ambient × Δt) + (k_eva × N_active_evas × Δt) + D_landing_spike
D_dust  = clamp(D_dust + ΔD_dust, 0.0, 0.60)
```
* `k_ambient = 0.0005 / day` (electrostatic levitation at terminator crossings).
* `k_eva = 0.004 / EVA-hour` (crew/rover kicked-up regolith).
* `D_landing_spike = 0.15` if a cargo/crew lander arrives without a sintered landing pad (`REQ-FDIR-008`), else `0.01`.
* Completing a **Clean / Service Maintenance Task** resets `D_dust = 0.0` for that asset.

---

## 3. Electrical Power System — EPS (`PowerSubsystem`)

### 3.1 Power Generation (`REQ-PWR-001`, `REQ-PWR-006`)
Total power generated per tick (in `kW`):

```text
P_vsat = Σ (P_rated_i × I_sun × (1.0 − D_dust_i) × η_align_i)
P_fsp  = 40.0 kWe   (if Phase 4 Fission Surface Power is online, else 0.0)
P_gen  = P_vsat + P_fsp
```
* **VSAT Rated Output (`P_rated_i`):** `10.0 kW` per deployed vertical array.
* **Alignment Factor (`η_align_i`):** `1.0` nominal; drops to `0.55–0.80` if misaligned by a moonquake (`REQ-FDIR-006`) until re-aligned.

### 3.2 Load & Net Power Margin (`REQ-PWR-003`, `REQ-PWR-005`)

```text
P_load = P_eclss + P_thermal + P_comms + P_isru + P_tasks + P_hydroponics
P_net  = P_gen − P_load
```
* When `BaseOperationalMode == SAFE_MODE`, `P_isru`, `P_hydroponics`, and non-critical `P_tasks` are forced to `0.0 kW` (automatic load shedding).

### 3.3 Energy Storage — Batteries & RFCs (`REQ-PWR-002`)
Storage state `E_stored` (in `kWh`, capped at `E_max`):

```text
If P_net >= 0:   // Charging
    ΔE = P_net × (Δt / 60) × η_charge
Else:            // Discharging
    ΔE = P_net × (Δt / 60) / η_discharge

E_stored = clamp(E_stored + ΔE, 0.0, E_max)
SoC      = (E_stored / E_max) × 100%
```

| Asset | Capacity (`E_max`) | Charge Eff. (`η_charge`) | Discharge Eff. (`η_discharge`) |
| :--- | :---: | :---: | :---: |
| Phase 1 Battery Bank | `120 kWh` | `0.92` | `0.95` |
| Phase 2+ Regenerative Fuel Cell (RFC) | `600 kWh` | `0.70` | `0.75` |

---

## 4. Life Support — ECLSS (`EclssSubsystem`)

### 4.1 Metabolic Rates (`REQ-ECLSS-001`)
Per active crew member (`N_crew = 0` during `DORMANCY`):

```text
ΔO2_consumed  = N_crew × (0.84 / 1440) kg/tick
ΔCO2_produced = N_crew × (1.00 / 1440) kg/tick
ΔH2O_consumed = N_crew × (2.50 / 1440) L/tick   × (1.0 − η_water_recovery)
```
* **Water Recovery (`η_water_recovery`):** `0.75` in Phase 1 (HLS lander) → `0.90` in Phase 2+ (Surface Habitat closed-loop processor).

### 4.2 Cabin Atmosphere & Scrubbing (`REQ-ECLSS-002`, `REQ-ECLSS-003`)
Target **Exploration Atmosphere**: `P_target = 56.5 kPa`, `34% O₂` (`pO₂ ≈ 19.2 kPa`).

* **CO₂ Scrubbing:**
  ```text
  ΔCO2_scrubbed = R_scrub_max × (P_scrubber_actual / P_scrubber_rated) × Δt
  m_CO2(t)      = max(0.0, m_CO2(t-1) + ΔCO2_produced − ΔCO2_scrubbed)
  pCO2          = (m_CO2 / M_CO2) × (R_gas × T_cabin_K / V_hab)
  ```
* **Micrometeoroid Breach Depressurization (`REQ-FDIR-003`):**
  For any breached, unisolated compartment with leak rate `k_leak` (typically `1.2–3.5 kPa/min`):
  ```text
  ΔP_leak = k_leak × (P_comp / 56.5) × Δt
  P_comp  = max(0.0, P_comp − ΔP_leak)
  ```
  Isolating the compartment's bulkhead stops pressure loss from propagating to adjacent habitats.

### 4.3 Cabin Thermal Balance (`REQ-ECLSS-004`, `REQ-ECLSS-006`)
Heater power scales dynamically with the temperature delta across the hull:

```text
Q_loss   = U_hull × (T_cabin − T_ext)                 // Heat lost to lunar environment (kW)
P_heat   = clamp(Q_loss − Q_metabolic − Q_avionics, 0.0, P_heater_max)
ΔT_cabin = ((P_heat_supplied + Q_metabolic + Q_avionics − Q_loss) / C_thermal) × (Δt × 60)
```
* Target `T_cabin`: `21.0 °C` (`CREWED_NOMINAL`), `8.0 °C` (`DORMANCY` preservation; LOM if `< 0 °C`).
* Metabolic heat `Q_metabolic ≈ 0.12 kW / astronaut`.

---

## 5. In-Situ Resource Utilization — ISRU (`IsruSubsystem`)

All ISRU plants only run when powered (automatically paused in `SAFE_MODE` or `DORMANCY` unless manually overridden with FSP).

| Process | Power Input | Material Input | Output per Simulated Hour |
| :--- | :---: | :--- | :--- |
| **Ice Extractor** (`REQ-ISRU-001`) | `6.0 kW` | Mapped PSR deposit | `+2.5 kg raw ice` |
| **Water Purifier + Electrolysis** (`REQ-ISRU-002`) | `8.0 kW` | `2.0 kg raw ice` | `+1.0 L potable H₂O` OR `+0.889 kg O₂` + `+0.111 kg H₂` *(stoichiometric split)* |
| **Regolith Sintering Unit** (`REQ-ISRU-003`) | `5.0 kW` | `15.0 kg raw regolith` | `+12.0 kg sintered blocks` |
| **Hydroponics Bay** (`REQ-ISRU-004`) | `6.5 kW` | `1.5 L potable H₂O/day` | `+1.0 crew-day fresh food / day` (offsets `>= 25%` of 4-crew Earth Rations) |

---

## 6. Calibrated Stochastic Hazard Model (`HazardGenerator`)

Hazards are **not scripted on fixed timers**. Each tick evaluates a memoryless **Poisson probability** using a seeded PRNG (`System.Random(seed)` per `REQ-SIM-004`), allowing truly unpredictable runs for players while remaining 100% reproducible for automated tests.

### 6.1 Per-Tick Trigger Probability

```text
P_tick = 1.0 − exp(−λ_base × M_intensity × (Δt / 1440))
```
* `λ_base`: Expected events per simulated day (calibrated to NASA/Apollo datasets).
* `M_intensity`: Configurable scenario multiplier (`1.0x NASA Realistic` default; `3.0x Stress Test` for rapid evaluation).

### 6.2 Hazard Parameters & Physical Effects

| Hazard | Baseline Rate (`λ_base`) | Modifiers | Physical Effect in Engine |
| :--- | :---: | :--- | :--- |
| **Solar Particle Event (SPE)** | `0.025 / day` *(Solar Cycle 25 active phase)* | 30–90 min warning ramp before peak | External flux rises to `8–25 mSv/hr` for `6–24 hrs`. Crew dose per tick: `ΔDose = Flux × (1 − A_shield) × (Δt / 60)`. |
| **Micrometeoroid Breach** | `0.006 / day` | Scaled by exposed module count; `× 0.25` once regolith shielding is built | Punctures 1 random unshielded compartment (`k_leak = 1.5–3.0 kPa/min`), tripping Class 1 Emergency. |
| **Shallow Moonquake** | `0.015 / day` | Random (tectonic) | `40%` chance to misalign a VSAT array (`η_align` drops `0.25`) or loosen a pipe coupling. |
| **Thermal Moonquake** | `0.050 / day` | Active **only** within ±4 hrs of eclipse entry/exit | Mild structural vibration; minor dust spike (`+0.02`) and low chance of sensor fault. |

### 6.3 Radiation Shielding Attenuation (`A_shield`) & GCR Background (`REQ-FDIR-004`, `REQ-FDIR-005`)
Even without an active SPE, Galactic Cosmic Rays (GCR) add a constant background flux of **`0.055 mSv/hr`** (~`1.3 mSv/day` unshielded on the lunar surface):

| Crew Location | Attenuation (`A_shield`) | Effective SPE Dose |
| :--- | :---: | :---: |
| Surface EVA (Spacesuit only) | `0.05` (5%) | `95%` of external flux |
| HLS Lander / Unshielded Habitat | `0.40` (40%) | `60%` of external flux |
| Water-Wall Storm Shelter (Phases 1–2) | `0.65` (65%) | `35%` of external flux |
| Regolith-Shielded Habitat (Phase 3+) | `0.80` (80%) | `20%` of external flux *(exceeds `>= 70%` KPI)* |

---

## 7. Logistics & Days of Autonomy (`InventoryManager`)

To drive the top telemetry bar (`REQ-LOG-003`), remaining autonomy for each consumable `X` (`O₂`, `Potable H₂O`, `Food`) is recalculated every tick:

```text
NetDailyBurn(X) = DailyConsumption(X) − DailyProduction(X)

If NetDailyBurn(X) <= 0:
    DaysOfAutonomy(X) = ∞   // Displayed as "NET+" (self-sustaining)
Else:
    DaysOfAutonomy(X) = CurrentStock(X) / NetDailyBurn(X)
```

---

## 8. Traceability to SRS (`02-requirements-srs.md`)

| Model Section | Satisfied Requirements | C# Implementation Target |
| :--- | :--- | :--- |
| 1. Clock & Tick Pipeline | `REQ-SIM-001` – `REQ-SIM-004`, `REQ-NFR-005` | `SimulationEngine.StepTick()` |
| 2. Environment & Dust | `REQ-PWR-001`, `REQ-FDIR-007`, `REQ-FDIR-008` | `EnvironmentModel.Update()` |
| 3. EPS Generation & Storage | `REQ-PWR-001` – `REQ-PWR-006` | `PowerSubsystem.Update()` |
| 4. ECLSS & Thermal | `REQ-ECLSS-001` – `REQ-ECLSS-006` | `EclssSubsystem.Update()` |
| 5. ISRU Stoichiometry | `REQ-ISRU-001` – `REQ-ISRU-004` | `IsruSubsystem.Update()` |
| 6. Stochastic Hazards & Radiation | `REQ-FDIR-003` – `REQ-FDIR-006` | `HazardGenerator.EvaluateTick()` |
| 7. Autonomy & Inventory | `REQ-LOG-001` – `REQ-LOG-004` | `InventoryManager.Update()` |
