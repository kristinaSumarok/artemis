# 03 — System Architecture & Design Decisions

!!! info "Document Purpose"
    This document defines the software architecture, deployment topology, subsystem boundaries, and **Architecture Decision Records (ADRs)** for the Artemis Lunar Base Control Simulator. It satisfies the structural and non-functional requirements (`REQ-NFR-001` through `REQ-NFR-006`) defined in [02-requirements-srs.md](02-requirements-srs.md).

---

## 1. Architectural Style: Modular Monolith

The system follows a **Modular Monolith** pattern implemented in **C# (.NET)** and deployed as a **Blazor WebAssembly** application.

* **`LunarBase.Core` (Domain & Simulation Engine):** A pure C# class library with **zero UI, browser, or cloud SDK dependencies**. It owns the `SimulationClock`, physics/resource math, environmental hazard models, inventory, mission/rotation state, and FDIR logic. Keeping it strictly decoupled guarantees deterministic unit testing (`xUnit`) and allows future reuse inside a 3D engine (e.g., Unity) without rewriting core logic.
* **`LunarBase.Web` (Operator Console UI):** A Blazor WebAssembly frontend that renders the interactive 2D SVG surface/habitat map, telemetry readouts, Caution & Warning (C&W) event log, inventory/build panels, and save-state management (`ISaveGameService`). It never mutates simulation math directly—it dispatches typed **Commands** to `LunarBase.Core` and renders read-only **State Snapshots**.
* **`LunarBase.Core.Tests` (Verification & Validation):** Automated unit and scenario test suite verifying ECSS requirements (`REQ-*`) using seeded deterministic simulation runs.

---

## 2. Deployment & Hosting Architecture

The entire system (both the simulator and this documentation portal) runs on **zero-cost static hosting** via GitHub Pages. Once loaded by the browser, the MVP executes 100% client-side and offline (`REQ-NFR-001`, `REQ-NFR-002`). Optional cloud sync (v2) connects directly from the browser to Firebase without requiring a custom backend server.

```mermaid
flowchart LR
    subgraph Dev [Source & CI/CD]
        GH[GitHub Repository<br/>main branch] --> ACT1[GitHub Actions<br/>MkDocs Build]
        GH --> ACT2[GitHub Actions<br/>dotnet publish WASM]
    end

    subgraph Host [Static Hosting — GitHub Pages]
        ACT1 --> DOCS[Documentation Portal<br/>HTML / CSS / Mermaid]
        ACT2 --> WASM[Blazor WASM Bundle<br/>DLLs + Static Assets]
    end

    subgraph Client [User Browser — 100% Offline Capable MVP]
        WASM -->|Initial Download| UI[LunarBase.Web<br/>Blazor + SVG Console]
        UI <--> CORE[LunarBase.Core<br/>Tick Engine in WASM]
        UI <--> SAVE[ISaveGameService]
        SAVE <--> LS[(Browser LocalStorage<br/>Auto-Save JSON)]
        SAVE <--> FILE[Manual .json<br/>Export / Import]
    end

    subgraph Cloud [Optional Cloud Sync — v2 Post-MVP]
        SAVE -.->|Opt-in Auth| FB[(Firebase Auth +<br/>Cloud Firestore Spark)]
    end
```

---

## 3. Component & Subsystem Interaction

Communication follows a strict **unidirectional data flow** per simulation tick (`REQ-SIM-003`):

1. The operator interacts with the SVG map or console panels, sending a typed **Command** (e.g., `DeployVsatCommand`, `IsolateBulkheadCommand`, `AbortEvaCommand`, `InitiateDeactivationCommand`) to `SimulationEngine`.
2. On each tick, `SimulationEngine` steps subsystems in deterministic order: **Environment → Power (EPS) → Life Support (ECLSS) → ISRU → Logistics & Inventory → Mission & Tasks → FDIR & Mode Evaluation**.
3. After the tick completes, `SimulationEngine` publishes an immutable `BaseStateSnapshot` to `LunarBase.Web` to re-render the SVG schematic, telemetry bar, and C&W event log.

```mermaid
graph TD
    subgraph Web [LunarBase.Web — Blazor WASM UI]
        TOP[Top Status Bar<br/>Clock, Mode, Crew, Autonomy]
        SVG[Interactive 2D SVG Map<br/>Surface & Habitat Rooms]
        LOG[C&W Event Log<br/>NASA Classes 1–4]
        ACT[Task, Build & Inventory Panel<br/>Resource Checks & Commands]
        SAV[Save / Persistence UI<br/>LocalStorage, JSON, v2 Cloud]
    end

    subgraph Core [LunarBase.Core — Pure C#]
        ENG[SimulationEngine<br/>Unified Clock & Tick Orchestrator]
        ENV[EnvironmentModel<br/>Sun, Thermal, Dust, Quakes, SPEs]
        PWR[PowerSubsystem<br/>VSAT, RFC, FSP 40 kWe]
        ECLSS[EclssSubsystem<br/>56.5 kPa, O2/CO2, Thermal]
        ISRU[IsruSubsystem<br/>Ice Mining, Electrolysis, Sintering]
        INV[InventoryManager<br/>Food, H2O, Regolith, Spares]
        MIS[MissionManager<br/>Phase Gates, Tasks, Crew Rotation]
        FDIR[FdirController<br/>Operational Modes & C&W Alarms]
    end

    ACT -->|Operator Commands| ENG
    SVG -->|Select / Inspect / Command| ENG
    SAV <-->|Serialize / Restore State| ENG
    ENG -->|1. Update| ENV
    ENG -->|2. Update| PWR
    ENG -->|3. Update| ECLSS
    ENG -->|4. Update| ISRU
    ENG -->|5. Update| INV
    ENG -->|6. Update| MIS
    ENG -->|7. Evaluate| FDIR
    ENG -->|BaseStateSnapshot| TOP
    ENG -->|BaseStateSnapshot| SVG
    ENG -->|Alert Events| LOG
```

---

## 4. Proposed C# Solution Structure

```text
ArtemisSimulator/
├── docs/                           # MkDocs Material documentation (ConOps, SRS, Arch, Sim, FDIR)
├── src/
│   ├── LunarBase.Core/             # Pure C# (.NET 8/9) — zero UI or cloud dependencies
│   │   ├── Engine/                 # SimulationEngine, SimulationClock, BaseStateSnapshot
│   │   ├── Environment/            # EnvironmentModel, HazardGenerator (seeded RNG)
│   │   ├── Subsystems/             # PowerSubsystem, EclssSubsystem, IsruSubsystem
│   │   ├── Logistics/              # InventoryManager, ResourceCost, ResupplySchedule
│   │   ├── Mission/                # MissionManager, PhaseGateEvaluator, TaskQueue, CrewRoster
│   │   ├── Fdir/                   # FdirController, OperationalMode, AlertSeverity (C&W 1-4)
│   │   └── Serialization/          # SaveStateDto, SimulationStateSerializer
│   └── LunarBase.Web/              # Blazor WebAssembly frontend
│       ├── Components/             # TopTelemetryBar, SvgBaseMap, CompartmentInspector, CwEventLog, InventoryPanel
│       ├── Services/               # SimulationLoopService, ISaveGameService, LocalStorageSaveService, JsonFileSaveService
│       │                           # (v2 planned: FirebaseSaveService)
│       └── Pages/                  # MissionConsole.razor
└── tests/
    └── LunarBase.Core.Tests/       # xUnit verification tests mapped to REQ-* IDs
```

---

## 5. Architecture Decision Records (ADRs)

### ADR-001: Reject Live Real-Time Space Weather API Streaming
* **Status:** Accepted
* **Context:** Early concept exploration considered streaming live solar flare and radiation alerts from NASA DONKI / NOAA SWPC APIs into the base radiation monitor.
* **Decision:** Exclude live external API streaming. Drive Solar Particle Events (SPEs) and surface hazards from a local, seeded probabilistic model calibrated to NASA Solar Cycle 25 and Apollo/LRO statistics.
* **Rationale:**
  * **Clock Desynchronization:** The simulator uses accelerated time (`1x`–`20x`). A real-world 2-hour solar flare streamed at wall-clock speed would trap the crew in shelter for simulated weeks, breaking physical consistency.
  * **Determinism & Testability:** Automated ECSS verification (`REQ-SIM-004`) requires reproducible hazard scenarios via seeded RNG.
  * **Offline Reliability:** Eliminates CORS issues, API rate limits, and network failures (`REQ-NFR-002`).

### ADR-002: Modular Monolith Over Microservices
* **Status:** Accepted
* **Context:** Evaluated whether subsystems (Power, ECLSS, ISRU, FDIR) should be deployed as separate backend microservices.
* **Decision:** Implement all subsystems as decoupled C# modules inside a single `LunarBase.Core` assembly running in-process inside Blazor WebAssembly.
* **Rationale:**
  * **Domain Alignment:** Real spacecraft flight software runs modular, strictly partitioned subsystems on a unified onboard computer rather than distributed cloud microservices.
  * **Performance & Cost:** Eliminates network serialization latency (ensuring `< 16 ms` ticks per `REQ-NFR-005`) and enables zero-cost static hosting on GitHub Pages.

### ADR-003: Interactive 2D SVG Console Over 3D Engine for Baseline Release
* **Status:** Accepted
* **Context:** Evaluated building the initial interface in Unity 3D versus a browser-based Blazor WebAssembly + 2D SVG schematic console.
* **Decision:** Build the operator console in Blazor WASM using code-driven 2D SVG schematics, while keeping `LunarBase.Core` strictly decoupled for potential future Unity integration.
* **Rationale:**
  * **Operational Authenticity:** Real NASA/ESA Mission Control displays rely on high-contrast 2D telemetry schematics, status matrices, and color-coded C&W annunciators rather than 3D camera views.
  * **Accessibility:** Runs instantaneously in any recruiter's or engineer's browser via a single URL with no installation required.

### ADR-004: Staged Persistence Strategy (LocalStorage MVP, Optional Firebase Sync in v2)
* **Status:** Accepted
* **Context:** Users may want to continue a mission across different browsers or devices, while portfolio reviewers and engineers must be able to launch the simulator instantly without hitting a login wall.
* **Decision:** Abstract all save/load operations behind an `ISaveGameService` interface in `LunarBase.Web`.
  * **Release 1 (MVP):** Implement `LocalStorageSaveService` (automatic local saves with a rolling cap on C&W log entries) plus manual `.json` file Export/Import for cross-browser portability.
  * **Release 2 (Post-MVP):** Add an optional `FirebaseSaveService` (Firebase Auth + Cloud Firestore Spark Plan) enabling opt-in cross-device cloud sync while keeping **Guest Mode** as the default entry point.
* **Rationale:**
  * **Zero Friction:** Evaluators can test the simulator immediately via a single URL with no sign-up required (`REQ-NFR-006`).
  * **Delivery Focus:** Prevents authentication and security-rule setup from delaying core simulation and FDIR milestones.
  * **Zero Cost & Clean Separation:** Remains $0 on static GitHub Pages + Firebase Spark tier, with zero impact on `LunarBase.Core`.

---

## 6. Architecture Requirements Traceability

| Architecture Element | Satisfied Requirements |
| :--- | :--- |
| Static GitHub Pages + Blazor WASM Deployment | `REQ-NFR-001`, `REQ-NFR-002` |
| `LunarBase.Core` / `LunarBase.Web` Separation | `REQ-NFR-003`, `REQ-NFR-005` |
| `ISaveGameService` (`LocalStorage` + JSON Export/Import; v2 Firebase) | `REQ-NFR-004`, `REQ-NFR-006` |
| Deterministic Tick Pipeline (`SimulationEngine`) | `REQ-SIM-001` – `REQ-SIM-004` |
| `InventoryManager` & `MissionManager` | `REQ-LOG-001` – `REQ-LOG-004`, `REQ-MIS-001` – `REQ-MIS-008` |
| `FdirController` (Decoupled Operational Modes + C&W Classes) | `REQ-FDIR-001` – `REQ-FDIR-008` |
