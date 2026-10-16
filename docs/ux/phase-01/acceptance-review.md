# Phase 01 — acceptance review and coding gate

2026-10-16 · evidence review after task-01-r4. Phase 01 remains IN PROGRESS.

## Evidence against current criteria

| Criterion | Evidence / assessment |
|---|---|
| Main workflow and endpoints | [Walkthrough](hdmi-control-walkthrough.md), [revision 3](revision-03/README.md), [shared selection](shared-selection/README.md): static path from catalog/port/cable to diagnosis, queue, result and both endpoints. Satisfied only as a static walkthrough. |
| Schema/Plan/Inspector/device/log/3D mockups | All are present across the existing packages and [device window](device-window/README.md). Plan and 3D are illustrative fragments, not executable engines. |
| Same selected object across views | C02 IDs, endpoint identity, Pause/time/model state preserved in three static sheets; camera/reveal contract documented. No executed picking/navigation evidence. |
| Views versus time mode versus layers | View selector and time toolbar are separated. Layers are currently a text summary; opening filters and hidden-selected-object behavior still need specification/visual evidence. Do not mark this criterion complete. |
| Body does not hide connectors | Device rear/front sheets show labeled anchors and independent port list. Static criterion satisfied for this generic profile; runtime occlusion/hit testing remains unverified. |
| User corrections recorded | Owner approved cause/action simplification, explicit queue and collapsed log; changes applied in revision 3. Subsequent continuation does not establish successful usability or final acceptance of every screen. |
| R6 save/recovery | [Five recovery sheets](recovery/README.md) and transition table added. Storage correctness, cancellation and crash recovery require implementation/testing in Phase 03. |
| Design numerical baseline and final choices | Existing tokens used; desktop window and port layouts proposed. Icon family remains a Lucide candidate; text-only actions are used on current sheets. No blanket visual approval or native font/DPI result. |
| Mouse/keyboard, undo, zoom, DPI | Contracts/drawn focus exist; actual interactions cannot be exercised without a runnable UI. These checks have not passed. |

## Coding-gate conflict

Current Phase 01 task asks to test mouse/keyboard/scaling/DPI, while Brief explicitly prohibits app code and technical PoC until separate user authorization. Static SVG/PNG inspection cannot prove those native behaviors. Repeating drawings cannot satisfy this gate. No Roadmap phase marker or Brief permission has been changed by this review.

## Recommended next decision — not applied

Authorize a bounded Phase 02 technical prototype and treat the current static packages as a provisional design baseline. Keep unresolved filter behavior/icon decision and user feedback visible; resolve filter visibility in the prototype instead of presenting text summaries as tested filters. Carry native input/focus/undo/DPI acceptance into the Phase 02 UI proof and Phase 11 release checks with explicit ownership; keep file-integrity/recovery implementation tests in Phase 03. Do not mark any transferred check as passed or delete it.

Before changing the phase gate, explicitly approve this scope/acceptance adjustment and the previous no-code restriction. Then reconcile Brief/Phase/quality owners, retain unresolved checks and perform the phase transition through the repository workflow. This recommendation is not authorization and is not a completed Phase 01 report.

The proposed first coding unit is a small Windows x64 Avalonia workspace: common selection, one synthetic device/cable, port navigation, a real narrow-layout/focus/DPI check and filter-selection behavior. 3D and DWG remain bounded Phase 02 feasibility work; a full application/catalog is not the first unit. This is a reviewable proposal, not a promised implementation already present.
