# 01 — Concept of Operations (ConOps)

!!! info "Document Purpose"
    This Concept of Operations (ConOps) defines **how** the Artemis Lunar South Pole Base is operated from the console operator's perspective across nominal, contingency, safe, and dormant operations. Aligned with NASA's **Moon to Mars Architecture** and **NASA-STD-3001**, it establishes the operational baseline for all downstream software requirements (`02-requirements-srs.md`) and fault-handling logic (`05-fdir-safety.md`).

---

## 1. Operational Concept & Operator Role

The user acts as the **Surface Operations Controller** at an integrated Mission Control / Habitat Operations Console. The operator does not pilot spacecraft or manually control individual astronauts; instead, the operator supervises base-level subsystems, manages power and consumables, dispatches time-based surface tasks, and executes Fault Detection, Isolation, and Recovery (FDIR).

### Core Operator Responsibilities
* **Electrical Power System (EPS):** Balance power generation (VSAT solar arrays, Fission Surface Power) against subsystem loads (ECLSS, thermal control, ISRU, comms) and energy storage (batteries / regenerative fuel cells) across sunlit and shadowed periods.
* **Environmental Control & Life Support (ECLSS):** Maintain cabin **Exploration Atmosphere** (56.5 kPa, 34% O₂—selected by NASA to minimize EVA pre-breathe time), scrub CO₂, control cabin temperature, and manage potable water reserves.
* **Surface Operations & Build-Up:** Issue point-and-click EVA and robotic tasks to deploy power/comms assets, scout Permanently Shadowed Regions (PSRs), construct plume-mitigation pads and shielding, and integrate new habitat modules.
* **Caution & Warning (C&W) and FDIR Response:** Respond to tiered system alerts, isolate breached or failed compartments, recall EVA crew to radiation storm shelters, and schedule lunar dust maintenance.

---

## 2. Time Model & Interactive Operations

### 2.1 Unified Simulation Clock & Environmental Model
* **Unified Simulation Clock:** Operators control simulation speed (`Pause`, `1x`, `5x`, `20x`). All environmental variables—solar elevation angle, surface temperature, regolith dust accumulation, shallow/thermal moonquakes, micrometeoroid flux, and Solar Particle Events (SPEs)—advance strictly on the unified simulation clock to maintain physical consistency.
* **Calibrated Hazard Model:** Space weather and surface hazards are driven by a local probabilistic model calibrated to NASA Solar Cycle 25 and Apollo/LRO lunar environmental statistics, ensuring deterministic, testable, and offline-capable execution. *(Note: Live real-time API streaming was intentionally excluded due to wall-clock vs. accelerated simulation-clock desynchronization; documented in `ADR-001`.)*

### 2.2 Point-and-Click Task & Construction Queue
* Operators select interactive map zones or base compartments to initiate time-based surface/EVA tasks (e.g., *Deploy VSAT*, *Dispatch LTV Rover*, *Service Suitport Seals*, *Construct Hydroponics Bay*).
* Every task consumes **simulated time**, **crew/robotic availability**, **electrical power**, and **stored resources** (Earth-delivered consumables in Phases 1–2; mined lunar H₂O and sintered regolith in Phases 3–4).
* Active EVA tasks can be **aborted mid-execution** if a hazard (SPE, moonquake, or cabin breach) occurs, requiring immediate crew recall to shelter before work can resume.

---

## 3. Phase-Gated Missions, Unlocks & KPIs

Base expansion follows NASA-style **Gate Reviews**. Advanced infrastructure remains locked until the current phase's mission checklist and Key Performance Indicators (KPIs) are satisfied.

| Phase | Core Mission Checklist | Gate KPIs (Required to Advance) | Unlocked Assets / Capabilities |
| :--- | :--- | :--- | :--- |
| **Phase 1: Touchdown & Setup** | 1. Stabilize HLS lander ECLSS<br>2. Deploy VSAT solar mast<br>3. Lock LunaNet / Moonlight comms | • Net power margin >= 0 kW in sunlight<br>• Comms link uptime >= 95%<br>• Survive 1st eclipse cycle with cabin temp >= 18 °C and nominal O₂ partial pressure | HLS Lander Systems, VSAT Mast, Comms Dish, Basic Battery Bank |
| **Phase 2: Recon & Initial Habitat** | 1. Dispatch LTV rover to scout PSR craters<br>2. Confirm water-ice deposit<br>3. Pressurize & dock Surface Habitat (MPH-class)<br>4. Commission Suitport / dust-lock airlock | • >= 1 viable PSR water-ice deposit mapped<br>• Habitat stable at Exploration Atmosphere (56.5 kPa ±2%, 34% O₂)<br>• Regenerative Fuel Cell (RFC) reserve >= 48 hrs of eclipse load | Lunar Terrain Vehicle (LTV), Surface Habitat (MPH), Regenerative Fuel Cells (RFC), Suitport Dust-Lock |
| **Phase 3: Resource Extraction (ISRU)** | 1. Deploy ice-mining & purification unit<br>2. Commission O₂ / propellant electrolysis<br>3. Sinter landing pad & blast berms<br>4. Emplace regolith radiation shielding | • Net-positive H₂O & O₂ production (output > crew burn)<br>• Regolith shielding reduces SPE shelter dose by >= 70%<br>• Zero plume-ejecta damage during cargo lander arrival | Ice Extractor, Electrolysis Plant, Regolith Sintering Unit, Radiation Berms, **Hydroponics Bay (unlocked at gate)** |
| **Phase 4: Expansion & Autonomy** | 1. Deploy 40 kWe Fission Surface Power (FSP)<br>2. Build Hydroponics Bay & Science Lab<br>3. Execute 1 full **Dormancy** cycle between crews | • Continuous power through 100% eclipse (0 Safe Mode drops)<br>• Supplemental fresh food >= 20% using mined lunar water<br>• Autonomous FDIR maintains nominal margins during Dormancy | Fission Surface Power (FSP), Hydroponics Bay, Science Lab, Pressurized Rover Garage |

---

## 4. Base Operational Modes & Annunciation System

Following NASA human spaceflight standards, **Operational Modes** (hardware/mission configuration) and **Caution & Warning (C&W) Classes** (alarm severity) are decoupled. A minor `Class 3 Caution` can occur during `CREWED_NOMINAL` or `DORMANCY` without forcing a mode change.

### 4.1 Operational Modes

```mermaid
stateDiagram-v2
    [*] --> CREWED_NOMINAL
    CREWED_NOMINAL --> CONTINGENCY : Class 1/2 Hazard (Breach, SPE, Quake)
    CREWED_NOMINAL --> SAFE_MODE : Severe power / thermal deficit
    CONTINGENCY --> SAFE_MODE : Threat isolated, base degraded
    CONTINGENCY --> CREWED_NOMINAL : Hazard cleared & systems verified
    SAFE_MODE --> CREWED_NOMINAL : Margins restored & loads re-enabled
    CREWED_NOMINAL --> DORMANCY : Deactivation (Crew departure - Phase 4)
    DORMANCY --> CREWED_NOMINAL : Activation (Crew arrival & repress)
    DORMANCY --> SAFE_MODE : Autonomous fault during Dormancy
    SAFE_MODE --> DORMANCY : Autonomous recovery (Uncrewed)
```

| Operational Mode | Trigger Condition | System Behavior |
| :--- | :--- | :--- |
| **`CREWED_NOMINAL`** | Crew on site; core subsystems within operational limits. | Full subsystem availability; EVAs, rover sorties, ISRU, and construction enabled. |
| **`CONTINGENCY`** | Active Class 1 or Class 2 hazard (depressurization, SPE radiation storm, major moonquake). | Active EVAs aborted; crew ordered to storm shelter; affected bulkheads isolated; operator executes recovery procedures. |
| **`SAFE_MODE`** | Severe power/thermal deficit or multi-system fault threatening survival. | Non-essential loads (ISRU, lab, rover charging) automatically shed; power prioritized strictly to ECLSS, thermal heaters, and comms. |
| **`DORMANCY`** | Uncrewed quiescent period between Artemis crew rotations (Phase 4). | Cabin placed in low-power preservation state; automated FDIR protects avionics, thermal limits, and stored O₂/H₂O until next crew **Activation**. |

### 4.2 Caution & Warning (C&W) Hierarchy (NASA-STD-3001)

| C&W Class | Color | Criteria | Console Examples |
| :--- | :--- | :--- | :--- |
| **Class 1 — Emergency** | Red (Flashing) | Immediate life-threatening hazard requiring instant action. | Rapid depressurization (micrometeoroid breach), fire, toxic atmosphere. |
| **Class 2 — Warning** | Red | Imminent threat to crew safety or mission-critical hardware. | SPE radiation threshold exceeded, critical CO₂ rise, primary power bus failure. |
| **Class 3 — Caution** | Amber | Off-nominal degradation requiring timely operator action. | High dust on VSAT panels, RFC/battery reserve < 35%, airlock seal wear. |
| **Class 4 — Advisory** | Blue / White | Informational operational status; no fault present. | Eclipse entry/exit, LTV arrived at PSR, construction task completed. |

---

## 5. Key Operational Scenarios

### Scenario A: Nominal Sunlit Shift (`CREWED_NOMINAL`)
* **Context:** Sun is low on the South Pole horizon; VSAT arrays are tracking sunlight.
* **Flow:** Solar arrays power ECLSS, thermal control, and comms while surplus energy charges batteries/RFCs. The operator monitors cabin atmosphere (56.5 kPa / 34% O₂), schedules Suitport dust maintenance, and dispatches the LTV rover to survey a nearby PSR crater.

### Scenario B: Multi-Day South Pole Eclipse (`CREWED_NOMINAL` → `SAFE_MODE`)
* **Context:** Local crater topography blocks sunlight for 120+ hours; surface temperature plunges below −200 °C.
* **Flow:** Solar output drops to 0 kW and thermal heater demand spikes. When storage crosses 35%, a **Class 3 Caution** triggers. If reserves continue falling, the operator manually sheds ISRU and rover charging—or the base automatically enters **`SAFE_MODE`**—to preserve ECLSS and heating until sunlight returns.

### Scenario C: Mid-EVA Hazard (`CREWED_NOMINAL` → `CONTINGENCY`)
* **Context:** Crew is outside deploying a VSAT mast when dosimeters detect an incoming Solar Particle Event (or a micrometeoroid breaches the Airlock).
* **Flow:**
  1. **Detection:** Sensors raise a **Class 1 Emergency** (breach) or **Class 2 Warning** (SPE) within 1 tick and transition the base to **`CONTINGENCY`**.
  2. **Isolation / Recall:** The operator aborts the active EVA to recall crew to the shielded storm shelter (or isolates the breached Airlock bulkhead to protect the primary Habitat).
  3. **Recovery:** Once radiation subsides (or structural patching completes), the operator verifies nominal telemetry, clears the C&W alarm, and returns to **`CREWED_NOMINAL`**.

### Scenario D: Uncrewed Quiescent Operations (`DORMANCY`)
* **Context:** The crew completes their surface mission and departs; the outpost must survive autonomously until the next Artemis crew arrives.
* **Flow:** The operator executes **Deactivation**, transitioning the base to **`DORMANCY`**. Crew consumables drop to zero while Fission Surface Power and autonomous FDIR keep avionics warm, manage dust/thermal cycles, and safeguard stored O₂ and H₂O for the next crew's **Activation**.

---

## 6. Failure Conditions (LOC & LOM)

Following NASA risk classification, a simulation run ends in mission failure if any **Loss of Crew (LOC)** or **Loss of Mission (LOM)** threshold is breached:

* **Loss of Crew (LOC — Crewed Operations):**
  * Habitable compartment O₂ partial pressure drops below survivable limits or CO₂ exceeds lethal thresholds for sustained ticks.
  * Unisolated depressurization drains the primary inhabited module.
  * Total power exhaustion causes cabin temperature to drop below human survival thresholds.
  * Cumulative crew radiation dose exceeds mission abort/lethal limits during an unshielded SPE.
* **Loss of Mission (LOM — Dormancy / Uncrewed):**
  * Complete power and thermal collapse during `DORMANCY`, permanently freezing avionics, fluid lines, and stored propellant/water reserves before the next crew arrives.
