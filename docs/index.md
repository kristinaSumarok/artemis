# Artemis Lunar Base Control Simulator

!!! info "Project Purpose"
    An interactive, browser-based Lunar South Pole base control and survival simulator built with **C# (Blazor WebAssembly)**. Designed using **Systems Engineering**, **NASA-STD-3001**, and **ECSS** documentation practices to model realistic power (EPS), life support (ECLSS), resource extraction (ISRU), logistics, stochastic environmental hazards, and fault handling (FDIR).

## 1. System Scope

The simulator models the progressive deployment and operation of a human outpost at the Lunar South Pole across four phase-gated mission stages:

1. **Phase 1 — Touchdown & Setup:** HLS lander life support (56.5 kPa / 34% O₂ Exploration Atmosphere), vertical solar array (VSAT) deployment, and LunaNet / Moonlight communications link.
2. **Phase 2 — Recon & Initial Habitat:** LTV rover scouting of Permanently Shadowed Regions (PSRs), stationary habitat (MPH) docking, regenerative fuel cells (RFCs), and Suitport dust mitigation.
3. **Phase 3 — Resource Extraction (ISRU):** Water-ice mining, electrolysis (O₂ / propellant), sintered landing pads, and regolith radiation shielding.
4. **Phase 4 — Expansion & Autonomy:** 40 kWe Fission Surface Power (FSP), hydroponics food production, crew rotations, and uncrewed **`DORMANCY`** operations.

### Environmental Hazard Modeling
The base must survive active Lunar South Pole surface threats—**micrometeoroid impacts**, **shallow & thermal moonquakes**, **Solar Particle Events (radiation)**, **abrasive regolith dust**, **extreme thermal cycles**, and **lander plume ejecta**—driven by a calibrated, seeded Poisson stochastic model and mitigated through progressive upgrades and FDIR procedures.

!!! note "System Boundary (Out of Scope)"
    Earth launch, trans-lunar transit, orbital mechanics, and crew return flights are **out of scope**. The simulation begins at Lunar South Pole touchdown and focuses strictly on surface base construction, survival, crew rotations, and autonomous `DORMANCY` operations.

## 2. High-Level Architecture Map

```mermaid
graph TD
    ENV[Environment & Hazards<br/>Sun, Temp, Dust, Quakes, SPEs, Impacts] --> Engine
    UI[LunarBase.Web<br/>Blazor WASM + 2D SVG Console] <--> Engine[SimulationEngine<br/>Unified 1-Min Tick Loop]
    Engine --> PWR[PowerSubsystem]
    Engine --> ECLSS[EclssSubsystem]
    Engine --> ISRU[IsruSubsystem]
    Engine --> INV[InventoryManager]
    Engine --> MIS[MissionManager]
    Engine --> FDIR[FdirController]
```

## 3. Documentation Map & Traceability

| Domain | Documentation Page | Identifier / Standard | Core C# Module |
| :--- | :--- | :--- | :--- |
| **Mission Concept (ConOps)** | [01-conops.md](01-conops.md) | `REQ-MIS-*` | `MissionManager` |
| **System Requirements (SRS)** | [02-requirements-srs.md](02-requirements-srs.md) | `REQ-*` | All `LunarBase.Core` |
| **System Architecture** | [03-architecture.md](03-architecture.md) | `ADR-001`–`004` | `LunarBase.Web` / `.Core` |
| **Simulation Logic** | [04-simulation-logic.md](04-simulation-logic.md) | `REQ-SIM-*` / Math | `SimulationEngine` |
| **Safety & Faults (FDIR)** | [05-fdir-safety.md](05-fdir-safety.md) | `FDIR-*` / LOC & LOM | `FdirController` |
| **Standards & Sources** | [06-references.md](06-references.md) | NASA-STD-3001 / ECSS | Calibration & Glossary |

## 4. Current Status

- **Documentation Portal:** Live (MkDocs Material on GitHub Pages)
- **Completed:** Full Systems Engineering Baseline (`index.md`, `01-conops.md` through `06-references.md`)
- **Next Milestone:** Scaffold C# solution (`LunarBase.Core`, `LunarBase.Web`, `LunarBase.Core.Tests`) and implement the deterministic tick engine
- **Implementation:** Ready to begin MVP Phase 1 development
