# Validation Plan — Avalonia / Windows x64

Status: approved planning direction, not execution results. Date: 2026-10-16.

## Scope and gates
Phase 02 proves the technical path; Phase 11 verifies the integrated product. First target: Windows x64. No macOS/Linux support claim without separate evidence. Avalonia/C# is the selected direction; record actual compatible runtime, UI, 2D, 3D and CAD dependency versions during Phase 02. The historical 12-stack-validation.md is not the current stack selection or acceptance authority.

Use a small integrated experiment: device → port → cable → event → matching state in 2D and 3D. Exercise selection, labels, pan/zoom, resize, DPI, cancellation and resource disposal. CAD proof uses an authorized real DWG and records unsupported content. A failed material risk must be resolved before dependent implementation; missing evidence stays UNVERIFIED.

## Test environment
Before baseline, select and record the available Windows x64 test machine: OS/build, CPU, GPU/driver, RAM, storage, runtime/dependency versions, power mode, viewport resolution and DPI. Hardware has not yet been selected or measured. Use Release builds, the same fixtures and settings, at least five measured repetitions, separate cold and warm runs. Record measurement method and raw evidence location.

## Fixtures
| Set | Devices | Ports per device | Cables | Plan primitives |
|---|---:|---:|---:|---:|
| Small | 50 | 8 | 100 | 10,000 |
| Working | 300 | 16 | 600 | 100,000 |
| Stress | 1,000 | 32 | 2,000 | 1,000,000 |

These are provisional synthetic test sets, not supported-capacity claims. Include device images, text, branching cables and bends. Test both culled and all-visible scenes; count source DWG entities separately from rendered primitives. For 3D record triangles, draw calls, texture sizes, visible labels and viewport, not just device count. Use simplified bodies first; detailed assets are a separate load case. Fixtures must have redistribution rights or remain private local evidence.

## Measurements and initial criteria
- Working set: selection input-to-highlight p95 ≤ 100 ms; interaction frame time p95 ≤ 20 ms, aiming for 60 fps. Record p50/p95/p99, not only average FPS.
- Measure cold/warm startup, open/save/import duration, view-switch time, full-process-tree RAM, idle CPU and UI event backlog. Define numeric memory/start/import budgets after baseline, record and review them before accepting the technical path; do not declare these gates passed without budgets.
- Measure simulation throughput independently from rendering; 1,000 and 10,000 events/s are stress cases, not claimed room behavior. Check queue recovery and UI responsiveness.
- Repeat 3D open/close 20 times; record memory/resource trend and investigate monotonic retained-resource growth. Verify port/cable picking, overlays, anchors and state identity across views.
- For each risk record PASS/FAIL/UNVERIFIED, fixture, environment, measured values and evidence. Profile failures before changing framework. Adjusting a threshold requires explicit rationale; do not hide failure by changing fixture or averaging.

## Functional and import verification
- Same deviceId/portId/cableId, selection and simulation state across 2D/3D/plan; logical movement never changes physical cable length. Missing physical dimensions remain unknown.
- Simulation: deterministic event order, branch isolation, input mismatch, timeout, Pause/Step/Reset; topology/profile edits require explicit Reset, including from Pause.
- Persistence: round-trip project and initial conditions, local assets and pinned profiles; reopen with a fresh simulation. Verify atomic save interruption, last good backup, separate recovery copy, recovery choice, unsaved-change prompt, damaged/future formats and missing assets. Never claim simulation checkpoint persistence.
- Profile upgrade: stable port IDs, explicit preview and mapping, unresolved connections surfaced, no automatic catalog mutation of existing projects, Undo restores prior profile and wiring.
- DWG: units, layers, blocks/nested transforms, text/fonts, model/layout selection and missing xrefs; compare known dimensions and overlays after zoom/reload. Report losses and handle damaged/large files and cancellation. Raster preview alone is not geometry import. CAD editing/export are outside the first release.
- Image/PDF: explicit page choice, scale calibration and orientation. External assets/imports must respect limits and remain data, with no hidden cloud uploads.

## Phase 11 release evidence
Repeat relevant checks on the integrated application and recorded Windows environment, including UI smoke, domain/scenario tests, recovery and clean-machine packaging. Keep limitations explicit; no benchmark or cross-platform claims based solely on a successful build. Dependency and asset license inventory remains required before release.
