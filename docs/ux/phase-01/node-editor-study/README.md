# Node editor — visual / UX proposal

16.10.2026 · Phase 01 / task-01-r13 · proposal, not approved production UI.

Functionality is deferred by the user's latest direction. The existing wiring implementation is WIP; this package adds no product functionality.

Read the [comparative study and proposal](../../../../research/interface-study/node-editor-ux-study.md) for official sources, evidence limits, AV adaptation and validation tasks.

| Artifact | Scope |
|---|---|
| [Concept PNG](concept.png) / [SVG](concept.svg) | 1600×1160 presentation sheet: original workspace fragment, selected cable/endpoints, inspector and port/connection/reroute states. |
| [Narrow PNG](narrow.png) / [SVG](narrow.svg) | 1024×640 static viewport: browser explicitly hidden, selected cable endpoints and inspector remain visible. |

Both PNGs were rendered and visually inspected. Cyrillic labels, socket/label alignment, cable endpoints, inspector spacing and outer bounds were checked; an overlong search label and ambiguous whole-device selection treatment were corrected during review. These are author-drawn static states, not application screenshots or completed usability/DPI tests. The diagram is an illustrative fragment with manually chosen occupancy; it does not reproduce the entire current demo topology.

The existing light palette and type roles are reused. A quiet group frame and softer cable curves are proposals; `DESIGN.md` is not rewritten to pretend they were approved. Direction markers explain topology only; no signal simulation result is shown.

Design questions still to validate: soft curves versus orthogonal routing on the same dense graph; discoverability of port versus device actions; cancellation/reconnection feedback; semantic zoom; directional animation versus static indication. User-facing checks are specified in the study. Native multi-scale gate task-01-r10 remains open.
