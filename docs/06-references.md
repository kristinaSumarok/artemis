# 06 — Standards, References & Glossary

!!! info "Document Purpose"
    This document lists the **NASA** and **ECSS** engineering standards, lunar environment datasets, and mission-architecture baselines used to calibrate the Artemis Lunar Base Control Simulator, followed by a consolidated glossary of acronyms used across `01-conops.md` through `05-fdir-safety.md`.

---

## 1. Applicable Engineering Standards

| Document ID | Title / Issuing Body | Where Applied in Simulator |
| :--- | :--- | :--- |
| **NASA-STD-3001 (Vol. 1 & 2)** | *NASA Space Flight Human-System Standard: Crew Health & Human Factors, Habitability, and Environmental Health* | Exploration Atmosphere (`56.5 kPa`, `34% O₂`), crew metabolic rates (`0.84 kg O₂/day`, `1.0 kg CO₂/day`, `2.5 L H₂O/day`), CO₂ caution/warning limits, 4-tier Caution & Warning (C&W) classes, and radiation dose limits (`250 mSv` mission / `600 mSv` career). |
| **ECSS-E-ST-10C** | *Space Engineering — System Engineering General Requirements* (ESA / ECSS) | ConOps structure (`01-conops.md`), phase-gate mission progression, KPI verification, and bidirectional requirements traceability. |
| **ECSS-E-ST-40C** | *Space Engineering — Software* (ESA / ECSS) | Formal SRS requirement phrasing (`shall`), requirement identifiers (`REQ-*`), and verification methods (`T`, `A`, `I`, `D`) in `02-requirements-srs.md`. |
| **ECSS-E-ST-70-11C** | *Space Segment Operability* (ESA / ECSS) | Decoupled operational modes (`CREWED_NOMINAL`, `CONTINGENCY`, `SAFE_MODE`, `DORMANCY`), autonomous safing, and FDIR fault-response hierarchy (`05-fdir-safety.md`). |

---

## 2. Artemis Architecture & Hardware Baselines

| Reference | Source / Program | Modeled Parameters |
| :--- | :--- | :--- |
| **Moon to Mars Architecture Definition Document (ADD)** | NASA Exploration Systems Development Mission Directorate (ESDMD) | Phase-gated surface build-up, HLS early stays, Surface Habitat (MPH-class), crew rotation windows, and uncrewed `DORMANCY` / `Activation` / `Deactivation` cycles. |
| **Vertical Solar Array Technology (VSAT)** | NASA Space Technology Mission Directorate (STMD) | `10 kW` vertical sun-tracking solar masts designed for low-elevation (`~1.5°` axial tilt) South Pole illumination. |
| **Fission Surface Power (FSP)** | NASA / U.S. Department of Energy | `40 kWe` continuous, eclipse-independent nuclear power system unlocked in Phase 4. |
| **Argonaut (EL3) & Moonlight / LunaNet** | ESA / NASA Interoperable Lunar Architecture | Scheduled Earth-to-Moon cargo resupply landers (rations & hardware spares) and South Pole communications relay uptime (`>= 95%`). |
| **Lunar Terrain Vehicle (LTV) & Suitport Concepts** | NASA Artemis Surface Mobility | Unpressurized scouting rover for Permanently Shadowed Region (PSR) water-ice reconnaissance and dust-mitigating airlock operations. |

---

## 3. Lunar Environment & Hazard Calibration Datasets

| Dataset / Model | Source | Calibration Usage in `LunarBase.Core` |
| :--- | :--- | :--- |
| **LRO Diviner Lunar Radiometer & LOLA Topography** | NASA Lunar Reconnaissance Orbiter | South Pole illumination cycles, `48–140 hr` terrain-shadow eclipses, and external surface temperature swings (`+50 °C` sunlit to `−220 °C` deep shadow). |
| **NASA Meteoroid Engineering Model (MEM 3)** | NASA Marshall Space Flight Center | Baseline Poisson flux rates for micrometeoroid hull breaches and regolith-shielding penetration reduction (`× 0.25`). |
| **Apollo Lunar Surface Experiments Package (ALSEP)** | NASA Apollo 12, 14, 15, 16 Passive Seismic Network | Distinction between rare, stronger **shallow tectonic moonquakes** and terminator-clustered **thermal moonquakes**. |
| **Solar Cycle 25 & Lunar Radiation Dosimetry (LRO CRaTER / Chang'e 4 LND)** | NASA / NOAA Space Weather | Solar Particle Event (SPE) frequency, `30–90 min` onset warning windows, `8–25 mSv/hr` storm flux, and `~0.055 mSv/hr` (`~1.3 mSv/day`) Galactic Cosmic Ray (GCR) background. |
| **Plume-Surface Interaction (PSI) Research** | NASA Langley / MSFC | Ejecta dust/debris damage when landers touch down without a sintered regolith landing pad and blast berms (`REQ-FDIR-008`). |

---

## 4. Software & Documentation Tooling

* **.NET / C# & Blazor WebAssembly:** Client-side execution of the decoupled `LunarBase.Core` simulation engine and `LunarBase.Web` SVG console on static GitHub Pages (`ADR-002`, `ADR-003`).
* **xUnit:** Automated deterministic verification test suite mapped directly to `REQ-*` and `FDIR-*` identifiers using seeded PRNG runs (`REQ-SIM-004`).
* **MkDocs Material + Mermaid.js + `mkdocs-panzoom-plugin`:** Docs-as-Code engineering portal deployed automatically via GitHub Actions.
* **Browser `LocalStorage` & Firebase Spark Plan (v2):** Staged persistence behind `ISaveGameService` (`ADR-004`).

---

## 5. Glossary & Acronyms

| Acronym | Full Term | Brief Definition |
| :--- | :--- | :--- |
| **ADR** | Architecture Decision Record | Short engineering log capturing a key design choice, alternatives considered, and rationale. |
| **C&W** | Caution & Warning | NASA-STD-3001 4-tier alarm hierarchy (`Class 1 Emergency` through `Class 4 Advisory`). |
| **ConOps** | Concept of Operations | High-level operational description of how the operator runs the base across normal and emergency scenarios. |
| **ECLSS** | Environmental Control & Life Support System | Subsystems managing cabin pressure, O₂, CO₂ scrubbing, temperature, and potable water recovery. |
| **ECSS** | European Cooperation for Space Standardization | European aerospace engineering standards body (ESA and partner agencies). |
| **EPS** | Electrical Power System | Power generation (VSAT, FSP), energy storage (batteries, RFCs), and load distribution. |
| **EVA** | Extravehicular Activity | Crew operations conducted outside pressurized habitats in spacesuits. |
| **FDIR** | Fault Detection, Isolation, and Recovery | Automated and manual processes that detect anomalies, contain damage, and restore nominal operations. |
| **FMEA** | Failure Modes and Effects Analysis | Structured matrix mapping each fault mode to its trigger, impact, and mitigation. |
| **FSP** | Fission Surface Power | `40 kWe` compact nuclear reactor providing continuous power through lunar eclipses. |
| **GCR** | Galactic Cosmic Rays | Constant high-energy background radiation from deep space (~`1.3 mSv/day` unshielded on the Moon). |
| **HLS** | Human Landing System | Crewed lunar lander serving as the initial Phase 1 habitat and crew rotation transport. |
| **ISRU** | In-Situ Resource Utilization | Producing water, oxygen, propellant, and sintered building blocks from local lunar ice and regolith. |
| **KPI** | Key Performance Indicator | Measurable threshold required to pass a mission Phase Gate review. |
| **LOC / LOM** | Loss of Crew / Loss of Mission | NASA failure classifications distinguishing fatal crew hazards from unrecoverable uncrewed base loss. |
| **LTV** | Lunar Terrain Vehicle | Surface scouting rover used to map water-ice deposits inside PSR craters. |
| **MPH** | Multi-Purpose Habitat | Pressurized lunar surface habitat module deployed in Phase 2. |
| **PSR** | Permanently Shadowed Region | Deep South Pole crater interiors that never receive direct sunlight and trap water ice. |
| **RFC** | Regenerative Fuel Cell | Closed-loop H₂/O₂ energy storage system providing multi-day eclipse backup (`600 kWh`). |
| **SoC** | State of Charge | Remaining stored electrical energy expressed as a percentage (`0–100%`) of maximum capacity. |
| **SPE** | Solar Particle Event | Sudden surge of high-energy solar protons ("solar storm") requiring immediate shelter. |
| **SRS** | Software Requirements Specification | Formal list of verifiable system requirements (`REQ-*`). |
| **VSAT** | Vertical Solar Array Technology | Tall, rotating solar mast optimized for low-angle Lunar South Pole sunlight. |
