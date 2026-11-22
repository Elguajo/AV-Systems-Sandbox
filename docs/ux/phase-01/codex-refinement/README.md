# Codex-reference refinement — task-01-r8

2026-10-16. User supplied a Codex screenshot and requested icons and contextual placement of actions. This is a bounded refinement of the existing Quiet Engineering direction, not a copy of chat/navigation/account features.

## Evidence and plan before implementation

Baseline: preceding task-01-r7 renders at 1440×900 and 1024×640, copied to local `artifacts/ui-checks/baseline-r8/` before edits. User screenshot is visual intent; its hover, focus and behavior were not inferred from a static image.

| Priority / confidence | Observed evidence | Decision |
|---|---|---|
| P1 / High | Render: repeated outlined buttons compete across the header, canvas and inspector. | Quiet borderless Fluent actions; reserve stronger selected and focus edges for state. |
| P1 / High | Render/code: global panel labels compete with camera and time actions in the top rows. | Panel toggles at corresponding workspace edges; camera in canvas header; journal and time in bottom status row; device actions remain in inspector. |
| P2 / High | Render: no unified icon vocabulary; browser tabs wrap into large separate rows. | Lucide outlines at 16 logical units; explicit horizontal compact tabs; consistent icon/text alignment. |

Preserve: palette, Segoe UI, white canvas, pale panels, all demo boundaries, exact IDs/endpoints, wheel/pan camera, independent visibility, Fluent templates and keyboard routes. No new engine, save/load, CAD, AI or 3D features. No new UI package. No speculative menus or actions that do not work.

## Implemented

- Header: left browser toggle, stand identity, right inspector toggle.
- Canvas header: Schema / Plan / 3D, then zoom, fit and reveal. Unavailable views still explain their status.
- Browser/inspector: local close buttons; quiet rows; selected list indicator; compact tabs.
- Bottom: journal disclosure with note count, clearly labeled demo/time controls; actual unavailable engine controls stay disabled.
- Device and port rows retain readable names. Contextual inspector actions combine icon and text; common compact actions use icons with tooltips and explicit automation names.
- Three docked surfaces meet cleanly within the rounded workspace; device-node borders retain their engineering meaning.

## Icons and maintenance

[Lucide](https://lucide.dev/license), ISC plus preserved Feather attribution. Original SVG subset, LICENSE and exact source revision are under `src/AvSandbox/Assets/Icons`. Avalonia geometries live in `Theme/Icons.axaml`; regenerate with `python tools/generate_icons.py`, verify with `python tools/generate_icons.py --check`. No runtime SVG interpreter or network request.

## Render, critique, fix and evidence

- [Wide workspace, device selected](01-workspace.png), headless 1440×900.
- [Narrow workspace, C02 and endpoints](02-narrow.png), headless 1024×640.
- [Narrow journal](03-log.png), headless 1024×640, cropped scene remains navigable with camera/reveal and full-size port lists.

Compared with the baseline: repetitive borders removed; views/camera now form one canvas-level row; browser tabs fit horizontally; state remains distinguishable; labels stay readable in sidebars. The 59% narrow overview intentionally reduces diagram labels; zoom/reveal or hide sidebars for exact work. No full native DPI or screen-reader certification inferred.

Critique found a converter issue with relative SVG move commands in multi-path icons. Fixed resetting each path's origin while retaining relative line commands; bounds verification added for all 20 icons. Native accessibility tree exposed `StackPanel` names for icon-bearing list rows; explicit device/cable names added and covered by checks.

Final validation: 167 automated assertions PASS; Release build 0 warnings/errors; icon-resource synchronization PASS; git diff whitespace check PASS. Tests retain original selection/endpoints/wheel/middle-pan/capture/Escape/panel/focus coverage and add contextual action bounds/tooltips, horizontal tab row, local close synchronization, icon bounds and 18 explicit structure names. Compliance and code quality self-reviewed separately; no external agent review claimed.

Windows process launched and responded. Native accessibility tree observed before final list-name fix. Screenshot showed the locked Windows desktop, so native input testing stopped and the final list-name fix was verified headlessly only. App was closed to rebuild, not left running. Do not treat that screenshot as visual evidence of the new application. Remaining native interaction, middle-drag, resize and Windows 100/125/150/200% checks from task-01-r7 remain mandatory. Windows must be unlocked to continue. No Windows settings changed. Phase 01 remains IN PROGRESS.


## Native continuation — 2026-10-16

User requested continuation; desktop was available again. Current refinement launched successfully at reported 1440×827 logical client size, Windows 130%. Native screenshot and accessibility tree inspected: contextual icons/controls rendered; structure items now expose device/cable names instead of StackPanel.

Detailed display window opened from the inspector. Native screenshot/tree showed occupied HDMI 1/C02, free HDMI 2, occupied RS-232/C04 and the exact IDs/other ends. Tool-injected Escape closed it and focused the main diagram's `Дисплей A` button: PASS.

Window-border drag attempts left the reported size unchanged; native resize is NOT verified. The subsequent structure-arrow test was interrupted by the user's physical Escape key before a successful input result. All Computer Use stopped immediately; prototype may remain open. No product code changed during this continuation. Earlier 167 automated checks/build are historical evidence, not rerun here. Remaining native structure traversal, middle pan, resize/narrow readability and other DPI gates remain open. Current blocker is user-stopped automation, not a locked desktop.


## Remaining native checks — second continuation 2026-10-16

Freshness rechecked against explicit continuation, Phase 01 and preserved dirty worktree; task-01-r8 remains CURRENT / IN PROGRESS. Existing running prototype selected by its returned window. No product code changed; confirmed device window/focus and previous automated/render checks were not repeated.

Observed at client 1440×827, reported Windows 130%:

- Structure keyboard traversal PASS: focus on Display A → Down to HDMI 1 IN; inspector exposes display-a:hdmi-in-1, C02 and da-01:hdmi-out-1. End reaches C04 and inspector exposes controller-01:com-1 → display-a:rs232. Up reaches C03. Home returns to Source and inspector exposes src-01. Tab exits to Schema with a visible focus rectangle. An immediate post-Tab snapshot was stale; a subsequent observation confirmed the focus transition without repeating input.
- Native resize / narrow layout UNVERIFIED: attempted lower-right drag from (1440,825) to (1025,639) left reported client size unchanged. Accessible System menu activation did not expose a size menu; Alt+Space was intercepted by an existing launcher, dismissed with Escape. This does not establish a product resize defect. Previous headless 1024×640 evidence remains historical, not native resize evidence.
- Middle-button Pan UNVERIFIED: supported Computer Use DragInput has no mouse-button argument; ClickInput supports middle click but cannot supply a held middle drag. No left-drag substitution or custom input helper used. Existing automated pan checks are not native evidence.
- Other Windows scales UNVERIFIED: Settings absent from app inventory. Existing C:/Windows/ImmersiveControlPanel/SystemSettings.exe launch returned “launched app did not expose a targetable window”; refreshed window inventory contained no Settings window. Available scale choices could not be inspected; 100/125/150/200% were not tested. No Windows scale settings changed.

Manual recovery checks: in the running prototype, hold the middle button on blank canvas and drag; resize from wide to 1024×640 and inspect structure, inspector and journal readability/access; in Windows Display settings inspect and exercise available 100/125/150/200% scales, recording actual scale/client size and restoring the original setting. Do not infer passes for unavailable scales. These checks require physical input or an approved automation surface capable of those actions. Phase/task remain open. No build/test rerun was needed because only verification records changed.
