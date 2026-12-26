# 01 — Concept of Operations (ConOps)

!!! info "Document Purpose"
    This Concept of Operations (ConOps) defines **how** the Artemis Lunar South Pole Base is operated from the console operator's perspective across normal, degraded, emergency, and uncrewed operations. It establishes the operational baseline for all downstream software requirements (`02-requirements-srs.md`) and fault-handling logic (`05-fdir-safety.md`).

---

## 1. Operational Concept & Operator Role

The user acts as the **Base Operations Controller** at a unified Mission Control / Habitat Control Console. The operator does not directly pilot spacecraft or control individual astronauts; instead, the operator manages base-level systems, resource allocation, mission expansion, and fault recovery.

### Core Operator Responsibilities
* **Power Management:** Balance generation (VSAT solar arrays, Fission Surface Power) against consumption (ECLSS, thermal heaters, ISRU, comms) and battery/fuel-cell reserves across sunlit and shadowed periods.
* **Life Support (ECLSS) Oversight:** Monitor cabin O₂, CO₂, pressure, humidity, temperature, and water reserves across pressurized compartments.
* **Surface Operations & Expansion:** Deploy infrastructure, dispatch scouting rovers into Permanently Shadowed Regions (PSRs), construct shielding/pads, and dock new modules.
* **Hazard & Fault Response (FDIR):** React to automated alerts (`CAUTION` / `WARNING`), isolate breached or failing compartments, order crew into radiation shelters, and schedule dust/hardware maintenance.

---

## 2. Mission Lifecycle & Phase Progression

The outpost evolves across four sequential phases. Advancing to the next phase requires meeting concrete operational milestones (`MIS-*`).

| Phase | Name | Starting State | Key Activities | Exit Criteria (Advancement) |
| :--- | :--- | :--- | :--- | :--- |
| **Phase 1** | **Touchdown & Setup** | Crew inside lander on finite Earth consumables. | Deploy Vertical Solar Array (VSAT); establish LunaNet / Moonlight comms; stabilize cabin ECLSS. | VSAT online, comms locked, base survives first shadow/eclipse cycle without critical loss. |
| **Phase 2** | **Recon & Initial Habitat** | Basic power and comms operational. | Scout nearby PSRs with rovers for water-ice; dock first stationary habitat (MPH-class); install regenerative fuel cells & dust-mitigation airlocks. | Confirmed ice deposit located; stationary habitat pressurized and powered; dust control active. |
| **Phase 3** | **Resource Extraction (ISRU)** | Ice deposit mapped; stationary habitat active. | Deploy ice-mining & electrolysis units (O₂ / H₂O / propellant); sinter regolith landing pads and radiation/micrometeoroid berms. | Net-positive O₂/water production achieved; radiation shielding and sintered pad completed. |
| **Phase 4** | **Expansion & Autonomy** | Self-sustaining consumables and protected perimeter. | Deploy Fission Surface Power (FSP); add lab/greenhouse/rover garage modules; manage crew handovers and uncrewed standby periods. | Continuous multi-cycle survival including at least one full **Uncrewed Standby** cycle. |

---

## 3. Base Operational Modes

At any simulation tick, the base operates in one of five discrete modes. Mode transitions are driven by telemetry thresholds, environmental hazards, or explicit operator commands.

```mermaid
stateDiagram-v2
    [*] --> NOMINAL
    NOMINAL --> CAUTION : Minor fault / Low reserve / Dust wear
    CAUTION --> NOMINAL : Fault cleared & margins restored
    CAUTION --> SAFE_MODE : Power critical / Eclipse overload
    CAUTION --> EMERGENCY : Pressure breach / SPE Radiation / Major quake
    NOMINAL --> EMERGENCY : Sudden hazard impact
    SAFE_MODE --> NOMINAL : Power & thermal margins restored
    EMERGENCY --> SAFE_MODE : Threat isolated, systems degraded
    EMERGENCY --> NOMINAL : Full recovery verified
    NOMINAL --> UNCREWED_STANDBY : Crew departure (Phase 4)
    UNCREWED_STANDBY --> NOMINAL : Crew arrival & repressurization
    UNCREWED_STANDBY --> SAFE_MODE : Autonomous fault during standby
```

| Mode | Trigger Condition | System Behavior |
| :--- | :--- | :--- |
| **`NOMINAL`** | All telemetry within green limits; no active hazards. | Full subsystem availability; normal crew operations, scouting, and construction enabled. |
| **`CAUTION`** | Single non-critical degradation (e.g., high dust on VSAT, battery < 35%, CO₂ trending up). | Amber alert logged; operator prompted to shed load, clean equipment, or adjust routing. |
| **`SAFE_MODE`** | Severe power deficit or multi-system degradation threatening survival. | Non-essential loads (ISRU, lab, rover charging) automatically shed; power prioritized to ECLSS and thermal heaters. |
| **`EMERGENCY`** | Immediate threat to crew life (compartment breach, Solar Particle Event, major moonquake). | Red alarm; automated bulkhead isolation (if enabled); crew ordered to storm shelter; manual recovery required. |
| **`UNCREWED_STANDBY`** | Crew departs between Artemis rotations (Phase 4). | Cabin set to low-power maintenance state; automated FDIR maintains thermal limits and power storage until next crew arrives. |

---

## 4. Key Operational Scenarios

### Scenario A: Nominal Sunlit Shift (Baseline Operations)
* **Context:** Sun is low on the South Pole horizon; VSAT arrays are tracking sunlight.
* **Flow:** Solar arrays supply cabin ECLSS, thermal control, and comms while surplus power charges batteries/fuel cells. The operator monitors O₂ consumption and CO₂ scrubbing efficiency, schedules routine airlock dust-cleaning, and dispatches a rover to scan a nearby shadowed crater.

### Scenario B: Multi-Day South Pole Eclipse (Thermal & Power Stress)
* **Context:** Local topography blocks sunlight for 120+ hours; external temperature plunges below −200 °C.
* **Flow:** Solar generation drops to 0 kW and thermal heater demand spikes. Batteries/fuel cells begin draining. If reserves cross the `CAUTION` threshold, the operator manually powers down ISRU and rover charging—or allows the system to enter `SAFE_MODE`—to preserve O₂ generation and heating until sunlight returns.

### Scenario C: Sudden Environmental Hazard (Micrometeoroid Breach or SPE)
* **Context:** A micrometeoroid punctures the Airlock, or space-weather sensors detect an incoming Solar Particle Event (SPE).
* **Flow:**
  1. **Detection:** Pressure sensors (or radiation dosimeters) trip `EMERGENCY` thresholds within 1 tick.
  2. **Isolation / Protection:** For a breach, bulkheads seal off the Airlock to save the main Habitat; for an SPE, the operator orders the crew into the shielded core.
  3. **Recovery:** Once the event passes (or the patch/repair cycle completes), the operator repressurizes the compartment, verifies nominal telemetry, and clears the alarm.

### Scenario D: Uncrewed Autonomous Standby (Phase 4)
* **Context:** The crew completes their surface stay and departs; the base must survive autonomously until the next mission arrives.
* **Flow:** The operator transitions the base to `UNCREWED_STANDBY`. Life support drops to minimal preservation levels while Fission Surface Power and automated FDIR keep avionics warm, manage dust/thermal loads, and protect stored O₂ and water for the incoming crew.

---

## 5. Failure Conditions (Mission Loss)

A simulation run ends in **Mission Failure** if any of the following occur during crewed operations:
* Habitable compartment O₂ drops below survivable levels or CO₂ exceeds lethal limits for sustained ticks.
* Unisolated depressurization drains the primary inhabited module.
* Total power exhaustion causes cabin temperature to drop below critical survival thresholds.
* Crew cumulative radiation exposure exceeds mission abort/lethal limits during an unshielded SPE.
