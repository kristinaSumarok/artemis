# Artemis Lunar Base Control Simulator

!!! info "Project Purpose"
    An interactive, browser-based Lunar South Pole base control and survival simulator built with **C# (Blazor WebAssembly)**. Designed using **Systems Engineering** and **ECSS** documentation practices to model realistic power, life support (ECLSS), resource extraction (ISRU), and fault handling (FDIR).

## 1. System Scope

The simulator models the progressive deployment of a human lunar outpost at the Lunar South Pole across four operational phases:

1. **Phase 1 — Touchdown & Setup:** Lander life support, vertical solar array (VSAT) deployment, and LunaNet communications link.
2. **Phase 2 — Recon & Initial Habitat:** Rover scouting of Permanently Shadowed Regions (PSRs), habitat docking, regenerative fuel cells, and lunar dust mitigation.
3. **Phase 3 — Resource Extraction (ISRU):** Water-ice mining, electrolysis ($O_2$ / propellant), and regolith radiation shielding.
4. **Phase 4 — Expansion & Autonomy:** Fission Surface Power, habitat expansion, and uncrewed autonomous operations.

## 2. High-Level Architecture Map

```mermaid
graph LR
    UI[LunarBase.Web<br/>Blazor WASM + SVG Console] <--> Engine[SimulationEngine<br/>Tick Loop]
    Engine --> PWR[PowerSubsystem]
    Engine --> ECLSS[EclssSubsystem]
    Engine --> ISRU[IsruSubsystem]
    Engine --> FDIR[FdirController]
