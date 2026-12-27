# 05 — Safety & Fault Handling (FDIR)

!!! info "Document Purpose"
    This document defines the **Fault Detection, Isolation, and Recovery (FDIR)** philosophy, fault-response matrix, Caution & Warning (C&W) annunciation rules, and **Loss of Crew (LOC) / Loss of Mission (LOM)** safety boundaries for `FdirController` in `LunarBase.Core`. It satisfies `REQ-FDIR-001` through `REQ-FDIR-008`, `REQ-PWR-004`/`005`, `REQ-ECLSS-003`/`005`/`006`, and `REQ-MIS-006`/`007` from [02-requirements-srs.md](02-requirements-srs.md).

---

## 1. FDIR Architecture & Design Philosophy

Following ECSS and NASA human spaceflight practices, fault management is structured into four sequential stages executed at the end of every simulation tick (Step 7 of `SimulationEngine.StepTick()`):

1. **Detection:** Telemetry monitors compare live subsystem snapshots against nominal, caution, warning, and emergency thresholds.
2. **Annunciation:** Off-nominal conditions generate a timestamped **NASA-STD-3001 C&W Alert** (`Class 1`–`Class 4`) in the Operator Event Log without conflating alarm severity with hardware mode (`REQ-FDIR-001`, `REQ-FDIR-002`).
3. **Isolation & Safing:** Time-critical life/hardware threats trigger immediate autonomous containment (bulkhead isolation, load shedding, or mode transition to `CONTINGENCY` / `SAFE_MODE`).
4. **Recovery & Verification:** Non-autonomous repairs (patching hulls, cleaning dust, realigning VSAT masts) require explicit operator tasks. An alert only clears—and the base only returns to `CREWED_NOMINAL`—once telemetry is verified inside nominal margins.

```mermaid
flowchart TD
    TEL[Subsystem Telemetry Snapshot<br/>EPS, ECLSS, ENV, ISRU] --> DET{Threshold<br/>Breached?}
    DET -->|No| OK[Maintain Current Mode<br/>Clear Resolved Alerts]
    DET -->|Yes| LOG[Raise C&W Alert<br/>Class 1 / 2 / 3 / 4 + FaultCode]
    LOG --> CRIT{Immediate Threat<br/>Class 1 or 2?}
    CRIT -->|Class 3/4 Only| MON[Keep Current Mode<br/>Prompt Operator Action]
    CRIT -->|Class 1/2| ISO[Autonomous Isolation / Safing<br/>Bulkhead Lock / Load Shed / Mode Shift]
    ISO --> REC[Operator Executes Recovery Task<br/>Recall EVA / Patch / Re-route Power]
    REC --> VER{Telemetry<br/>Nominal?}
    VER -->|No| ISO
    VER -->|Yes| CLR[Clear Alarm & Restore Mode]
```

---

## 2. NASA-STD-3001 C&W Annunciation & Latching Rules

| C&W Class | Console Color | Auto-Clear? | Operational Rule |
| :--- | :--- | :---: | :--- |
| **Class 1 — Emergency** | Red (Flashing) | **No (Latched)** | Forces `CONTINGENCY`; triggers immediate isolation if Auto-FDIR is armed. Requires operator acknowledgment and verified recovery to clear. |
| **Class 2 — Warning** | Red (Solid) | **No (Latched)** | Transitions to `CONTINGENCY` or `SAFE_MODE` depending on fault. Persists until hazard subsides and operator clears. |
| **Class 3 — Caution** | Amber | **Yes (with hysteresis)** | Does **not** force a mode change. Auto-clears once telemetry returns above recovery hysteresis (e.g., storage `>= 40%` after triggering at `< 35%`) to prevent alarm chatter. |
| **Class 4 — Advisory** | Blue / White | **Log Only** | Informational status (eclipse entry/exit, task completion, rotation window). |

---

## 3. Master FDIR Fault Matrix (FMEA)

Every fault implemented in `LunarBase.Core` has a unique `FaultCode`, deterministic trigger, automated response, and operator recovery procedure:

| Fault Code | Hazard / Failure Mode | Detection Trigger | C&W Class | Mode Transition | Automated FDIR Action | Operator Recovery Procedure |
| :--- | :--- | :--- | :---: | :--- | :--- | :--- |
| `FDIR-ECLSS-01` | **Micrometeoroid Breach** (`REQ-FDIR-003`) | Compartment `ΔP < -1.0 kPa/min` | **Class 1 Emergency** | `→ CONTINGENCY` | If Auto-FDIR armed: immediately close affected compartment bulkhead to protect adjacent habitats. | 1. Verify bulkhead isolated.<br>2. Dispatch EVA / repair task to patch hull (consumes `1 Hardware Spare`).<br>3. Repressurize compartment from O₂ reserves & reopen bulkhead. |
| `FDIR-RAD-01` | **Solar Particle Event (SPE)** (`REQ-FDIR-004`) | External radiation flux `> 5.0 mSv/hr` | **Class 2 Warning** | `→ CONTINGENCY` | Log SPE onset; flag all active surface EVAs as *Exposed*. | 1. Abort active EVAs (`AbortEvaCommand`).<br>2. Order crew into Water-Wall Storm Shelter or Regolith-Shielded Habitat.<br>3. Wait until flux `< 1.0 mSv/hr`, verify crew dose `< 250 mSv`, resume ops. |
| `FDIR-PWR-01` | **Low Energy Storage** (`REQ-PWR-004`) | Battery / RFC `SoC < 35%` | **Class 3 Caution** | *None* | Log amber caution; highlight power margin on top bar. | Manually pause non-essential loads (ISRU, Sintering, Rover Charging) or wait for eclipse exit. |
| `FDIR-PWR-02` | **Critical Power Deficit** (`REQ-PWR-005`) | `SoC < 15%` **AND** `P_net < 0 kW` | **Class 2 Warning** | `→ SAFE_MODE` | **Auto Load-Shed:** Force `P_isru = 0`, `P_hydroponics = 0`, pause non-critical tasks. Route remaining power strictly to ECLSS, Thermal, and Comms. | Survive until sunlight returns (or FSP online). Once `SoC >= 30%` and `P_net >= 0`, manually re-enable loads and return to `CREWED_NOMINAL`. |
| `FDIR-ECLSS-02` | **Elevated Cabin CO₂** (`REQ-ECLSS-003`) | `pCO₂ > 0.40 kPa` (Caution)<br>`pCO₂ > 0.70 kPa` (Warning) | **Class 3** → **Class 2** | *None* (Class 3)<br>`→ CONTINGENCY` (Class 2) | Alert operator to scrubber power shortfall or filter saturation. | Restore full electrical power to ECLSS scrubbers or run *Replace CO₂ Filter* maintenance task (`1 Hardware Spare`). |
| `FDIR-ENV-01` | **Shallow Moonquake Misalignment** (`REQ-FDIR-006`) | Quake event reduces VSAT `η_align < 0.85` or loosens coupling | **Class 3 Caution** | *None* | Log affected asset and reduced kW efficiency. | Dispatch surface maintenance task (*Realign VSAT* / *Inspect Couplings*) to restore `η_align = 1.0`. |
| `FDIR-ENV-02` | **High Regolith Dust Buildup** (`REQ-FDIR-007`) | VSAT or Suitport `D_dust > 0.25` | **Class 3 Caution** | *None* | Log efficiency loss / elevated Suitport seal leak risk. | Schedule *Clean VSAT / Service Suitport* task to reset `D_dust = 0.0`. |
| `FDIR-ENV-03` | **Lander Plume-Ejecta Damage** (`REQ-FDIR-008`) | Cargo/crew landing with no sintered landing pad | **Class 2 Warning** | *None* (or `SAFE_MODE` if power lost) | Apply `+0.15` dust spike and `15–30%` efficiency penalty to exposed surface assets. | Perform surface repair/cleaning tasks; build sintered landing pad and blast berms before next landing. |
| `FDIR-THM-01` | **Cabin / Dormancy Hypothermia** (`REQ-ECLSS-004`/`006`) | Crewed `T_cabin < 16 °C`<br>Dormancy `T_cabin < 5 °C` | **Class 2 Warning** | `→ SAFE_MODE` | Prioritize thermal heaters over all non-ECLSS loads. | Restore power generation/storage immediately before crossing LOC (`< 5 °C` crewed) or LOM (`< 0 °C` dormant) limits. |

---

## 4. Autonomous Safety During `DORMANCY` (Phase 4)

Because no astronauts are on site between Phase 4 rotations, the base cannot execute manual EVA repairs during `DORMANCY`. `FdirController` enforces two strict safety gates (`REQ-MIS-007`):

### 4.1 Pre-Departure Deactivation Checklist
The operator cannot transition from `CREWED_NOMINAL` to `DORMANCY` until all four checks pass:
* **Zero Active EVAs:** All crew accounted for inside the HLS departure vehicle.
* **Auto-FDIR Armed:** Autonomous bulkhead isolation and load-shedding enabled.
* **Thermal & Power Margin:** FSP online (or RFC `SoC >= 80%`) with projected `T_cabin >= 5 °C` across upcoming eclipses.
* **No Unresolved Class 1/2 Faults:** All critical alarms cleared prior to handover.

### 4.2 Autonomous Fault Handling While Uncrewed
* **Power / Thermal Deficit:** `FdirController` automatically transitions `DORMANCY → SAFE_MODE`, keeping only thermal preservation heaters, avionics, and LunaNet telemetry alive, and automatically returns to `DORMANCY` once margins recover.
* **Micrometeoroid Breach:** Auto-FDIR isolates the punctured compartment immediately. Because no crew is present to patch it, the compartment remains sealed and unpressurized until the next crew arrives (`Activation`) and executes a repair task.

---

## 5. Failure Termination Matrix (LOC & LOM)

Following NASA risk classification, `FdirController` monitors strict **Loss of Crew (LOC)** and **Loss of Mission (LOM)** timers every tick (`REQ-ECLSS-005`, `REQ-ECLSS-006`, `REQ-FDIR-005`).

| Classification | Condition | Threshold | Grace Timer | Outcome |
| :--- | :--- | :--- | :---: | :--- |
| **LOC (Hypoxia)** | Inhabited compartment `pO₂` | `< 14.0 kPa` | `120 ticks` (2 hrs) | Mission Failed — Loss of Crew |
| **LOC (Hypercapnia)** | Inhabited compartment `pCO₂` | `> 2.0 kPa` | `120 ticks` (2 hrs) | Mission Failed — Loss of Crew |
| **LOC (Depressurization)** | Inhabited compartment `P_cabin` | `< 35.0 kPa` | `120 ticks` (2 hrs) | Mission Failed — Loss of Crew |
| **LOC (Hypothermia)** | Inhabited compartment `T_cabin` | `< 5.0 °C` | `120 ticks` (2 hrs) | Mission Failed — Loss of Crew |
| **LOC (Acute Radiation)** | Any crew member cumulative dose | `> 250 mSv` | `0 ticks` (Instant) | Mission Failed — Loss of Crew *(Operator can trigger early crew evacuation before hitting 250 mSv per `REQ-MIS-006`)* |
| **LOM (Dormancy Freeze)** | `DORMANCY` cabin/avionics `T_cabin` | `< 0.0 °C` | `60 ticks` (1 hr) | Mission Failed — Loss of Mission (frozen fluid lines & avionics) |

*Note: If a threshold recovers back into a survivable band before its grace timer expires, the timer resets linearly (cooling down at `2 ticks / tick`) rather than instantaneously, preventing exploitation of rapid oscillation near lethal limits.*

---

## 6. Verification & Unit Test Scenarios (`LunarBase.Core.Tests`)

Each FDIR rule maps to a deterministic, seeded `xUnit` verification test:

| Test ID | Scenario Verified | Linked Requirements |
| :--- | :--- | :--- |
| `TEST-FDIR-01` | Inject `-2.0 kPa/min` breach in Airlock with Auto-FDIR armed → verify Class 1 Emergency, `CONTINGENCY` mode, bulkhead closed within 1 tick, Habitat pressure preserved at `56.5 kPa`. | `REQ-FDIR-001`, `REQ-FDIR-003` |
| `TEST-FDIR-02` | Drain RFC `SoC` below `35%` then `15%` during eclipse → verify Class 3 Caution at `35%`, automatic `SAFE_MODE` + ISRU load shed at `15%`, and hysteresis clear at `>= 40%`. | `REQ-PWR-004`, `REQ-PWR-005` |
| `TEST-FDIR-03` | Trigger `20 mSv/hr` SPE with crew on EVA vs. Regolith-Shielded Habitat → verify Class 2 Warning, `>= 70%` dose reduction in shielded shelter, and LOC trigger at `> 250 mSv`. | `REQ-FDIR-004`, `REQ-FDIR-005` |
| `TEST-FDIR-04` | Attempt `DORMANCY` transition with active EVA or disarmed Auto-FDIR → verify transition blocked by Deactivation Checklist; verify `T_cabin < 0 °C` in `DORMANCY` triggers LOM. | `REQ-MIS-007`, `REQ-ECLSS-006` |
