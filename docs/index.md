# Artemis Lunar Base Control Simulator

!!! info "Project Purpose"
    An interactive, browser-based Lunar South Pole base control and survival simulator built with **C# (Blazor WebAssembly)**. Designed using **Systems Engineering** and **ECSS** documentation practices to model realistic power, life support (ECLSS), resource extraction (ISRU), environmental hazards, and fault handling (FDIR).

## 1. System Scope

The simulator models the progressive deployment and operation of a human outpost at the Lunar South Pole across four phase-gated mission stages:

1. **Phase 1 — Touchdown & Setup:** Lander life support, vertical solar array (VSAT) deployment, and LunaNet / Moonlight communications link.
2. **Phase 2 — Recon & Initial Habitat:** Rover scouting of Permanently Shadowed Regions (PSRs), stationary habitat docking, regenerative fuel cells, and lunar dust mitigation.
3. **Phase 3 — Resource Extraction (ISRU):** Water-ice mining, electrolysis (O₂ / propellant), sintered landing pads, and regolith radiation shielding.
4. **Phase 4 — Expansion & Autonomy:** Fission Surface Power, hydroponics food production, habitat expansion, and uncrewed autonomous standby operations.

### Environmental Hazard Modeling
The base must survive active Lunar South Pole surface threats—**micrometeoroid impacts**, **shallow moonquakes**, **Solar Particle Events (radiation)**, **abrasive regolith dust**, **extreme thermal cycles**, and **lander plume ejecta**—driven by a calibrated simulation model and mitigated through progressive upgrades and FDIR procedures.

!!! note "System Boundary (Out of Scope)"
    Earth launch, trans-lunar transit, orbital mechanics, and crew return flights are **out of scope**. The simulation begins at Lunar South Pole touchdown and focuses strictly on surface base construction, survival, and autonomous operations.

## 2. High-Level Architecture Map

```mermaid
graph LR
    ENV[Environment & Hazards<br/>Quakes, Radiation, Dust, Impacts] --> Engine
    UI[LunarBase.Web<br/>Blazor WASM + SVG Console] <--> Engine[SimulationEngine<br/>Unified Tick Loop]
    Engine --> PWR[PowerSubsystem]
    Engine --> ECLSS[EclssSubsystem]
    Engine --> ISRU[IsruSubsystem]
    Engine --> FDIR[FdirController]
```

## 3. Documentation Map & Traceability

| Domain | Documentation Page | Requirement Prefix | Core C# Module |
| :--- | :--- | :--- | :--- |
| **Mission Concept (ConOps)** | [01-conops.md](01-conops.md) | `MIS-*` | `MissionState` |
| **System Requirements (SRS)** | `02-requirements-srs.md` *(planned)* | `REQ-*` | All `LunarBase.Core` |
| **System Architecture** | `03-architecture.md` *(planned)* | `ARC-*` | `LunarBase.Web` / `.Core` |
| **Simulation Logic** | `04-simulation-logic.md` *(planned)* | `SIM-*` | `SimulationEngine` |
| **Safety & Faults (FDIR)** | `05-fdir-safety.md` *(planned)* | `FDIR-*` | `FdirController` |
| **Standards & Sources** | `06-references.md` *(planned)* | — | NASA-STD-3001 / ECSS |

## 4. Current Status

* **Documentation Portal:** Live (MkDocs Material on GitHub Pages)
* **Completed:** Master Overview (`index.md`), Concept of Operations (`01-conops.md`)
* **Next Milestone:** Formal ECSS System Requirements (`02-requirements-srs.md`)
* **Implementation:** Pending baseline requirements sign-off
