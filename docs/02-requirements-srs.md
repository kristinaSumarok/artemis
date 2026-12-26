# 02 — Software Requirements Specification (SRS)

!!! info "Document Purpose"
    This Software Requirements Specification (SRS) translates the operational baseline from [01-conops.md](01-conops.md) into testable, unambiguous software requirements for `LunarBase.Core` and `LunarBase.Web`. Requirements follow **ECSS-E-ST-40C** formatting and incorporate human-system baselines from **NASA-STD-3001**.

---

## 1. Conventions & Verification Methods

* **Mandatory Language:** Requirements using **"shall"** are mandatory and verifiable.
* **Phase Tags:** `P1`–`P4` indicate the mission phase in which the capability becomes active (`All` applies from simulation start).
* **Verification Methods (ECSS):**
  * **T (Test):** Automated unit/integration tests in `LunarBase.Core.Tests`.
  * **D (Demonstration):** Interactive verification in the live Blazor WebAssembly UI.
  * **A (Analysis):** Mathematical verification of resource balance and physics models.
  * **I (Inspection):** Code review or static configuration check.

---

## 2. Simulation Engine & Time Control (`REQ-SIM`)

| ID | Requirement Statement | Phase | Verif. |
| :--- | :--- | :---: | :---: |
| `REQ-SIM-001` | The system **shall** advance all environmental, subsystem, and task states using a single unified `SimulationClock`. | All | T |
| `REQ-SIM-002` | The system **shall** allow the operator to switch simulation speed between `Pause (0x)`, `1x`, `5x`, and `20x` without desynchronizing subsystem calculations. | All | D, T |
| `REQ-SIM-003` | The system **shall** execute subsystem updates in a deterministic tick order: *Environment → Power (EPS) → Life Support (ECLSS) → ISRU → Tasks → FDIR & Mode Evaluation*. | All | T |
| `REQ-SIM-004` | The system **shall** support seeded pseudo-random hazard generation so that any simulation scenario can be replayed deterministically for testing. | All | T |

---

## 3. Mission Progression & Task Queue (`REQ-MIS`)

| ID | Requirement Statement | Phase | Verif. |
| :--- | :--- | :---: | :---: |
| `REQ-MIS-001` | The system **shall** enforce phase-gated progression (`Phase 1` through `Phase 4`), locking higher-tier construction blueprints until all Gate KPIs of the active phase are met. | All | T, D |
| `REQ-MIS-002` | The system **shall** allow the operator to initiate time-based surface/EVA tasks (e.g., *Deploy VSAT*, *Scout PSR*, *Construct Module*) via point-and-click selection on the base map. | All | D |
| `REQ-MIS-003` | Every active task **shall** continuously deduct its defined electrical power and consumable/material requirements across its simulated duration. | All | T |
| `REQ-MIS-004` | The system **shall** allow the operator to abort an in-progress EVA task at any tick, immediately recalling assigned crew to the primary habitat or storm shelter. | All | T, D |
| `REQ-MIS-005` | The system **shall** support transitioning between `CREWED_NOMINAL` and `DORMANCY` via explicit *Deactivation* and *Activation* sequences once Phase 4 is unlocked. | P4 | T, D |
| `REQ-MIS-006` | The system **shall** enforce finite crew shift durations (phase-gate handovers in Phases 1–3; scheduled 30–60 day rotations in Phase 4) and allow early crew evacuation if cumulative radiation exposure approaches the `250 mSv` LOC limit. | All | T, D |
| `REQ-MIS-007` | Before permitting crew departure into `DORMANCY`, the system **shall** require completion of a *Deactivation Checklist* verifying zero active EVAs, sufficient power/thermal margins for autonomous survival, and armed auto-FDIR. | P4 | T, D |
| `REQ-MIS-008` | Upon new crew arrival (*Activation*), the system **shall** restore cabin Exploration Atmosphere and nominal temperature (`18–27 °C`), replenish scheduled Earth consumables, and reset the active crew's cumulative radiation counter to `0 mSv`. | P2–P4 | T, D |

---

## 4. Electrical Power System — EPS (`REQ-PWR`)

| ID | Requirement Statement | Phase | Verif. |
| :--- | :--- | :---: | :---: |
| `REQ-PWR-001` | The system **shall** calculate Vertical Solar Array (VSAT) power output (kW) as a function of solar elevation angle, local eclipse state, and cumulative lunar dust degradation factor. | P1 | A, T |
| `REQ-PWR-002` | The system **shall** store surplus electrical energy in batteries (Phase 1) and Regenerative Fuel Cells (Phase 2+) up to their rated kWh capacity, and discharge stored energy automatically when load exceeds generation. | P1–P2 | T |
| `REQ-PWR-003` | The system **shall** compute net power margin every tick as `P_net = P_generated - P_consumed`. | All | T |
| `REQ-PWR-004` | When energy storage drops below `35%`, the system **shall** raise a **Class 3 Caution** alert. | All | T |
| `REQ-PWR-005` | When energy storage drops below `15%` with `P_net < 0`, the system **shall** automatically transition the base to `SAFE_MODE` and shed non-essential loads (ISRU, Lab, Rover Charging) while preserving ECLSS, thermal control, and comms. | All | T |
| `REQ-PWR-006` | Once deployed, the Fission Surface Power (FSP) unit **shall** supply a continuous, eclipse-independent baseline of `40 kWe`. | P4 | T |

---

## 5. Environmental Control & Life Support — ECLSS (`REQ-ECLSS`)

!!! note "NASA-STD-3001 Physiological & Atmospheric Baselines"
    Metabolic rates and cabin targets below are derived from **NASA-STD-3001 Vol. 2** and the NASA **Exploration Atmosphere** specification (`56.5 kPa`, `34% O₂`).

| ID | Requirement Statement | Phase | Verif. |
| :--- | :--- | :---: | :---: |
| `REQ-ECLSS-001` | The system **shall** model per-astronaut metabolic consumption at `0.84 kg O₂/day`, `2.50 L potable H₂O/day`, and metabolic output at `1.00 kg CO₂/day` during crewed operations. | All | A, T |
| `REQ-ECLSS-002` | The system **shall** maintain pressurized habitat modules at the Exploration Atmosphere target of `56.5 kPa (±2%)` and `34% O₂` (`pO₂ ≈ 19.2 kPa`) while ECLSS is powered and unbreached. | P1–P2 | T |
| `REQ-ECLSS-003` | The system **shall** scrub cabin CO₂ proportionally to active scrubber power; if `pCO₂` exceeds `0.40 kPa`, the system **shall** raise a **Class 3 Caution**, and if `pCO₂` exceeds `0.70 kPa`, a **Class 2 Warning**. | All | T |
| `REQ-ECLSS-004` | The system **shall** regulate cabin temperature within `18 °C` to `27 °C` during crewed operations, increasing heater power draw dynamically when external lunar surface temperature drops during eclipses. | All | A, T |
| `REQ-ECLSS-005` | The system **shall** trigger a **Loss of Crew (LOC)** mission failure if inhabited cabin `pO₂ < 14.0 kPa`, `pCO₂ > 2.0 kPa`, cabin pressure `< 35.0 kPa`, or cabin temperature `< 5 °C` persists for more than 2 simulated hours. | All | T |
| `REQ-ECLSS-006` | During `DORMANCY` (uncrewed), the system **shall** suspend metabolic consumption and maintain avionics/fluid-line preservation temperature (`>= 5 °C`); dropping below `0 °C` shall trigger a **Loss of Mission (LOM)** failure. | P4 | T |

---

## 6. In-Situ Resource Utilization — ISRU (`REQ-ISRU`)

| ID | Requirement Statement | Phase | Verif. |
| :--- | :--- | :---: | :---: |
| `REQ-ISRU-001` | The system **shall** require at least one confirmed PSR water-ice deposit (mapped via LTV rover scouting) before ice-extraction units can be constructed. | P2–P3 | T, D |
| `REQ-ISRU-002` | The ISRU electrolysis plant **shall** convert mined lunar H₂O and electrical power into storable O₂ (for ECLSS reserves) and propellant stockpiles. | P3 | A, T |
| `REQ-ISRU-003` | The regolith sintering unit **shall** consume power and lunar regolith to produce sintered construction material required for landing pads, blast berms, and radiation shielding. | P3 | T |
| `REQ-ISRU-004` | The Hydroponics Bay **shall** consume mined lunar H₂O and electrical power to offset crew Earth-food consumption by at least `20%`. | P4 | T |

---

## 7. Logistics & Resource Inventory (`REQ-LOG`)

| ID | Requirement Statement | Phase | Verif. |
| :--- | :--- | :---: | :---: |
| `REQ-LOG-001` | The system **shall** track base inventory across four categories: **Food** (Earth Rations in crew-days, Hydroponics fresh yield), **Life Support** (potable H₂O, raw ice, compressed O₂), **Construction** (raw regolith, sintered regolith blocks, Earth-delivered hardware spares), and **Propellant** (LH₂/LOX). | All | T |
| `REQ-LOG-002` | The system **shall** block initiation of any construction or maintenance task if required inventory materials are insufficient, displaying the exact shortfall and projected power impact (kW) to the operator. | All | T, D |
| `REQ-LOG-003` | The console top status bar **shall** display remaining critical consumables (O₂, potable H₂O, Food) both in physical units and in estimated **days of autonomy** at the current consumption rate. | All | D, T |
| `REQ-LOG-004` | Resupply cargo landers (Argonaut-class) **shall** replenish Earth-only consumables (Earth Rations and hardware spares) at scheduled mission intervals or phase transitions. | P2–P4 | T |

---

## 8. Environment, Hazards & FDIR (`REQ-FDIR`)

| ID | Requirement Statement | Phase | Verif. |
| :--- | :--- | :---: | :---: |
| `REQ-FDIR-001` | The system **shall** decouple `BaseOperationalMode` (`CREWED_NOMINAL`, `CONTINGENCY`, `SAFE_MODE`, `DORMANCY`) from NASA-STD-3001 `AlertSeverity` (`Class 1 Emergency`, `Class 2 Warning`, `Class 3 Caution`, `Class 4 Advisory`). | All | I, T |
| `REQ-FDIR-002` | The system **shall** log every C&W alert with a simulation timestamp, source subsystem, severity class, and fault code in the Operator Event Log. | All | D, T |
| `REQ-FDIR-003` | Upon a micrometeoroid breach (pressure drop `> 1.0 kPa/min`), the system **shall** raise a **Class 1 Emergency**, transition to `CONTINGENCY`, and isolate the breached compartment's bulkhead (automatically if auto-FDIR is armed, or via operator command). | All | T, D |
| `REQ-FDIR-004` | Upon detecting a Solar Particle Event (external flux `> 5 mSv/hr`), the system **shall** raise a **Class 2 Warning** and transition to `CONTINGENCY`; crew remaining on EVA or outside a shielded shelter shall accumulate radiation dose scaled by shielding attenuation (`>= 70%` reduction once Phase 3 regolith berms are built). | All | A, T |
| `REQ-FDIR-005` | If cumulative crew radiation exposure exceeds `250 mSv` (30-day NASA-STD-3001 limit) during a mission, the system **shall** trigger a **Loss of Crew (LOC)** failure. | All | T |
| `REQ-FDIR-006` | Shallow/thermal moonquakes **shall** have a defined probability of misaligning VSAT arrays (reducing power output) or loosening subsystem couplings, requiring an operator maintenance task to restore nominal efficiency. | All | T |
| `REQ-FDIR-007` | Lunar dust **shall** continuously degrade VSAT efficiency and Suitport/airlock seal integrity over time; operator maintenance tasks shall reset dust degradation on the serviced asset. | All | T |
| `REQ-FDIR-008` | Cargo lander arrivals without a sintered landing pad and blast berm **shall** apply plume-ejecta damage to exposed surface assets. | P3 | T |

---

## 9. Operator Console UI (`REQ-UI`)

| ID | Requirement Statement | Phase | Verif. |
| :--- | :--- | :---: | :---: |
| `REQ-UI-001` | The console **shall** render an interactive 2D SVG surface map and internal compartment schematic with live color-coded health states (`Nominal` / `Caution` / `Warning` / `Emergency`). | All | D |
| `REQ-UI-002` | Clicking any compartment or surface asset on the SVG map **shall** open its detail/action panel (telemetry, bulkhead isolation toggle, maintenance, or construction tasks). | All | D |
| `REQ-UI-003` | The console **shall** display a persistent top telemetry bar showing Simulation Clock, speed controls, active Operational Mode, current Mission Phase, and active C&W alarm count. | All | D |
| `REQ-UI-004` | The console **shall** display real-time numerical readouts and trend indicators for Power (kW / storage %), Cabin Pressure (kPa), O₂ (%), CO₂ (kPa), Temperature (°C), Water (L), and External Radiation (mSv/hr). | All | D |

---

## 10. Non-Functional Requirements (`REQ-NFR`)

| ID | Requirement Statement | Phase | Verif. |
| :--- | :--- | :---: | :---: |
| `REQ-NFR-001` | **Client-Side Execution:** The application **shall** run entirely in modern desktop web browsers (Chrome, Firefox, Edge, Safari) via C# Blazor WebAssembly with zero backend server dependency. | All | D |
| `REQ-NFR-002` | **Offline Capability:** Once loaded, the simulator **shall** operate 100% offline with no external API calls required during simulation execution. | All | D |
| `REQ-NFR-003` | **Architecture Separation:** All physics, resource math, and FDIR logic **shall** reside in `LunarBase.Core` with zero dependency on Blazor or browser UI APIs. | All | I |
| `REQ-NFR-004` | **Persistence & Portability (MVP):** The system **shall** auto-save simulation state to browser `LocalStorage` (with a rolling cap on stored C&W log entries) and support manual `.json` file export/import for cross-browser transfer. | All | T, D |
| `REQ-NFR-005` | **Responsiveness:** A single simulation tick in `LunarBase.Core` **shall** execute in `< 16 ms` to maintain smooth UI rendering at `20x` speed. | All | T |
| `REQ-NFR-006` | **Optional Cloud Sync (Post-MVP / v2):** The system **shall** allow optional sign-in (Firebase Auth + Firestore) to synchronize saved states across devices, while preserving **Guest Mode** as the default entry point with zero mandatory login wall. | v2 | D |

---

## 11. Traceability Summary

| Requirement Group | ConOps Source (`01-conops.md`) | Target C# Module |
| :--- | :--- | :--- |
| `REQ-SIM-*` | Section 2.1 (Unified Clock) | `LunarBase.Core.Engine.SimulationEngine` |
| `REQ-MIS-*` | Sections 2.2 & 3 (Tasks & Phase Gates) | `LunarBase.Core.Mission.MissionManager` |
| `REQ-PWR-*` | Sections 1 & 5B (EPS & Eclipse) | `LunarBase.Core.Subsystems.PowerSubsystem` |
| `REQ-ECLSS-*` | Sections 1, 5A & 6 (Exploration Atmos. & LOC) | `LunarBase.Core.Subsystems.EclssSubsystem` |
| `REQ-ISRU-*` | Section 3 (Phases 3–4 ISRU) | `LunarBase.Core.Subsystems.IsruSubsystem` |
| `REQ-FDIR-*` | Sections 4 & 5C (Modes, C&W & Hazards) | `LunarBase.Core.Fdir.FdirController` |
| `REQ-UI-*` | Sections 1 & 2.2 (Console & Point-and-Click) | `LunarBase.Web.Components.*` |
| `REQ-NFR-*` | System Boundary & Deployment | Solution-wide (`LunarBase.sln`) |
