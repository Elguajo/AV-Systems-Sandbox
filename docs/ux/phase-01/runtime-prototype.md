# Windows UI prototype — 2026-10-16

Status: RUNNABLE / native verification incomplete. Current task: task-01-r8 (supersedes task-01-r7; native validation remains open).

## Run
From the repository root in PowerShell:
```powershell
.tools/dotnet/dotnet.exe run --project src/AvSandbox -c Release
```
Or open `src/AvSandbox/bin/Release/net10.0/win-x64/AvSandbox.exe` after building. Requires .NET 10 x64 runtime; this is a framework-dependent build, not a standalone installer.

Automated checks:
```powershell
.tools/dotnet/dotnet.exe run --project tests/AvSandbox.Checks -c Release
```
Generated headless images: `artifacts/ui-checks/`. These are synthetic layout evidence, not native Windows DPI screenshots. The fit views at both target sizes have been visually inspected; this is headless evidence, not native DPI certification.

## Delivered
Built-in FluentTheme with shared DESIGN.md semantic brush, typography, spacing and radius resources; no additional UI library. Catalog/structure, central diagram, contextual inspector, modeless detailed device-port window and collapsible educational log. Time controls explicitly disabled because no engine exists. Plan/3D show unavailability and preserve selection.

Synthetic fixture is isolated in `src/AvSandbox/Demo/DemoStand.cs`: five devices, nine ports, C01–C04 from the existing HDMI/control walkthrough. Device, individual port and cable selection, full endpoint names/IDs, occupied/free labels and navigation. Catalog/structure, inspector and log use independent On/Off toggles; hidden panels release space, and selection does not reopen them. A custom clipped Canvas viewport supports pointer-anchored wheel zoom and middle-button pan. Keyboard-focused canvas supports arrows, +/− and Home; toolbar provides zoom, fit and selected-object reveal. Ports remain standard Fluent buttons for keyboard access; lines are AV-specific presentation geometry.

No simulation, project editing, connect/undo, save/load, CAD, 3D engine or AI/MCP. Catalog entries locate existing demo instances rather than placing new devices. Conditions from the storyboard are explicitly hypothetical; actual signals/feedback remain unknown. No real hardware compatibility claim. View selection uses Fluent ToggleButtons with checked state and a heading. Sidebar resizing is not implemented. Fixed card/route geometry is prototype-only; detailed panel is a port list, not a realistic device chassis. DESIGN resources are available globally; some layout metrics still use the corresponding numerical defaults in C#.

## Environment and sources
Observed local SDK 10.0.402, local runtime 10.0.13, Windows 10.0.26300 x64. System dotnet has runtime 10.0.9 and no SDK; use the local command above. Avalonia.Desktop, Themes.Fluent and development-only Headless pinned to 12.1.4; SDK pinned by global.json. Template availability was not required; the current default template registry did not expose Avalonia templates.

Official compatibility: [Avalonia 12 changes](https://docs.avaloniaui.net/docs/avalonia12-breaking-changes), [supported platforms](https://docs.avaloniaui.net/docs/supported-platforms), [themes](https://docs.avaloniaui.net/docs/styling/themes), [NuGet package](https://www.nuget.org/packages/Avalonia/12.1.4), [headless testing](https://docs.avaloniaui.net/docs/testing/setting-up-the-headless-platform). Avalonia 12 supports .NET 8+, with .NET 10 recommended. Current implementation compiled and launched on this Windows machine.

## Observed validation
- Release app build: PASS, 0 warnings / 0 errors after geometry changes.
- Automated executable: PASS, 29 assertions. Nine unique ports, valid endpoints, free HDMI 2, exact 1440×900 and 1024×640 client sizes, cable selection, both endpoints, port navigation and focus, device occupancy, free port selection, unavailable views retaining selection, log expansion, panel reopen, disabled engine controls.
- Test build: two warnings for obsolete bitmap Save overloads; checks passed. No claim of warning-free test build.
- Native launch: PASS. Native screenshot and accessibility tree inspected at reported client 1440×899, Windows RenderScaling 130%. Physical desktop capture clipped the large logical window; this does not prove full wide-layout readability.
- Native mouse: clicked C02, inspector showed both port IDs; clicked locate display input, selected `display-a:hdmi-in-1` and focus moved to its diagram button.
- Native keyboard: Tab moved from HDMI 1 to free HDMI 2, visible focus outline observed. Enter verification was interrupted by the user's physical Escape key; no successful Enter result claimed.
- Computer Use stopped by user Escape; no further desktop actions performed. Two prototype instances were launched during discovery; they were not closed after interruption.

## Required remaining validation
Native window resizing, 1024×640 manual readability and panel navigation; Enter activation, arrow navigation, full focus traversal/no traps, modeless device window and Escape/focus restoration; both endpoint directions, log navigation, full visual R1/R7 pass. Windows current 130% partially observed only. Native 100%, 125%, 150%, 200%, per-monitor changes, high contrast and reduced motion UNVERIFIED. No Windows scale changes were made and available scale choices were not enumerated before interruption.

Run the app above and exercise these checks on Windows. Headless checks cannot prove native keyboard routing or DPI behavior. Phase 01 and task-01-r7 remain IN PROGRESS; Phase 02 renderer/CAD feasibility remains planned. This report is not a phase completion record.


## Continuation — Canvas and panel toggles (task-01-r7)

User explicitly requested wheel zoom, middle-button Pan and independently hideable panels. No simulation scope added. DESIGN.md records these approved interaction rules.

Delivered:
- `Controls/DiagramViewport.cs` transforms the complete scene, keeping cable endpoints attached. Zoom 35–250%, pointer anchor retained; middle drag uses pointer capture, release/capture loss clears the drag, Escape cancels it. No zoom-triggered simulation or topology changes.
- Catalog/structure, inspector and log toggle independently; all can be hidden. Their Fluent checked states remain visible, hidden panels release columns/rows, and selection does not reopen them. With both sidebars visible at 1024×640, canvas remains at least 480 logical units wide. Small-scale overview is intentionally less readable; use zoom or hide panels and inspect full port labels in the lists.
- Fixed narrow structure selection hiding its own keyboard region. Inspector rebuild restores a usable focus target. Device details have specific port action names, reuse the existing window and return focus to the selected diagram object on close.
- Initial native window height is constrained to the work area; no automatic subsequent camera reset or panel hiding during resize. Shared token-based ToggleButton states replace default strong blue/gray fills. Test screenshot save API updated to Avalonia 12 encoder overload; obsolete API warnings removed.

Observed verification:
- Regression before the selection fix FAILED at 1024×640 because structure selection hid its region; after the fix it passes.
- Final test executable PASS: 67 assertions at both 1440×900 and 1024×640. Includes wheel input through Avalonia headless pipeline, point-under-cursor invariant, exact middle-drag delta, middle pan over a port without selection, release and Escape cancellation, keyboard zoom limits, panel independence/space release/selection preservation, view-camera preservation, Tab+Enter, device-window reuse and Escape/focus restoration.
- Final Release build PASS: 0 warnings, 0 errors. Earlier builds encountered the running prototype locking its output DLL; closing the disposable demo process resolved this environment issue.
- Headless `fit-1440x900.png` / `fit-1024x640.png` visually inspected. Wide view fits the whole fixture; narrow view preserves all sidebars with a 59% overview; port lists retain full-size labels. Final theme updated to shared quiet selection resources and included in final tests. No full accessibility certification claimed.
- Native final executable launched and screenshot/accessibility inspected at client 1440×827, Windows 130%. Wheel changed canvas 100% → 112%; inspector and catalog were independently hidden and canvas expanded; log toggled separately. Mouse-selected HDMI 1, Tab focused HDMI 2, Enter activated it; reopening inspector exposed exact ID `display-a:hdmi-in-2`. Selected state and hidden-panel state survived.
- Input initially rejected due concurrent user input; resetting the Windows automation session allowed the successful checks above. A later native resize drag was again rejected as concurrent input: native resize remains UNVERIFIED.
- Registry read only: custom Windows scaling enabled, LogPixels=125 (approximately 130.2%, matching rounded app display). No system settings changed. Available scale dropdown options were not enumerated; native 100/125/150/200%, per-monitor movement, high contrast and reduced motion remain UNVERIFIED.
- Native middle-button hold/drag remains UNVERIFIED because the documented Windows tool drag API exposes no button selector. The real Avalonia input pipeline has automated middle-button coverage; manually drag using the middle button in the running app to confirm Windows delivery.

Remaining verification: native middle drag/release, live resize and narrow readability, full keyboard traversal/arrow list navigation, native device-window close/focus, other Windows scales and final UX acceptance. Launch with the command above, exercise these specific cases, and record results under task-01-r7 after freshness check. Phase 01 stays active; headless results do not waive native checks. The current native demo instance was left open for inspection.


## Codex-reference refinement — task-01-r8

[Design changes, comparable renders and evidence](codex-refinement/README.md). Contextual icon actions and quieter Fluent surfaces implemented with original Lucide SVGs/attribution retained; no extra UI library. Final validation: 167 checks PASS, Release build 0 warnings/errors, icon-resource synchronization PASS. Native desktop was locked: no new native visual/input pass claimed. Earlier input/DPI gaps remain required. App closed for final rebuild; launch using the command above after unlocking Windows.

## Native continuation — task-01-r9, 2026-10-16

Observed: existing Release executable starts; Russian View menu opens, Inspector hides from the menu and returns through its panel toggle. Native status reports 1440×827 / Windows 130%. System caption controls are exposed in accessibility. A caption click was interrupted by detected user input; no automated caption result claimed.

User-reported manual checklist PASS: minimize/maximize, title-bar drag, narrow window resize and middle-button diagram pan. The reply explicitly confirmed all listed actions; exact narrow dimensions were not supplied. Other Windows scales remain UNVERIFIED. No product code changed, so historical build/check evidence was not rerun or represented as new. Phase 01 remains active; remaining native DPI target is task-01-r10.

## Cable filters — task-01-r11
2026-10-16: separate HDMI/Control visibility checkboxes and count/reset; hidden selection retains Inspector endpoints and exposes an explicit reveal; all-hidden state preserves ports and topology. Filters survive unavailable views. 201 checks PASS; Release build 0 warnings/errors. Wide/narrow rendered states inspected under artifacts/ui-checks/filters-r11. No native DPI result inferred from headless rendering. Windows Settings launch exposed no targetable window, so task-01-r10 multi-scale evidence remains blocked.


## Bitrix24 canvas refinement — task-01-r16

2026-10-19. User requested canvas interaction quality based on the live [Bitrix24 board](https://b24-nui7mk.bitrix24.ru/board/1YtFlPKIU4pN5ECVTjbM). Existing Edge tab inspected read-only; no board content edited. Observed: quiet dotted field, compact tools/zoom control; Navigation help lists Space+drag, middle drag, wheel zoom, Shift+wheel, Shift+0 and Shift+1. This is evidence of visible affordances, not measured reference frame rate or hands-on verification of all gestures. No reference code/assets copied.

Implemented in the existing Avalonia prototype:
- Space + left drag (including over a focused port), original middle drag, pointer-anchored wheel zoom, horizontal wheel/Shift+wheel.
- Temporary hand cursor; mouse capture; Escape rollback; releasing Space mid-drag still permits mouse release; focus exit/window deactivation clears temporary navigation.
- Clickable zoom percentage with exact 35/50/75/100/150/200/250% presets; Shift+0 resets, Shift+1/Home fits.
- Quiet camera-aligned dots rendered only for the visible viewport, coarser when zoomed out; shared DividerBrush, no hit targets or snapping. Existing scene transform still moves all devices/ports/cables together.

Observed verification:
- `.tools/dotnet/dotnet.exe run --project tests/AvSandbox.Checks -c Release --no-restore -- artifacts/ui-checks/canvas-r16`: **233 checks passed**, including existing regressions at 1440×900 and 1024×640, exact pan/zoom, port/selection/topology preservation, cancellation, focus loss, zoom menu/preset and text-editor shortcut isolation. Log: `artifacts/ui-checks/canvas-r16/checks.log` (ignored local evidence).
- `.tools/dotnet/dotnet.exe build src/AvSandbox -c Release --no-restore`: PASS, 0 warnings/errors.
- `python tools/generate_icons.py --check`: PASS, resources match existing vendored SVGs; no new dependency or icon asset.
- Rendered wide workspace and narrow fit images inspected: controls fit, grid stays below cable/node emphasis. Local images: `artifacts/ui-checks/canvas-r16/workspace-1440x900.png` and `fit-1024x640.png`. Headless images report 100% and do not prove native Windows scaling.

Requirement review: camera-only scope implemented; existing wiring WIP retained; no domain/persistence/cloud/shared-board work. Code-quality review: grid work bounded by viewport area, no node-per-dot controls; transform/selection source unchanged; hand mode does not steal text-entry keys; no dependency/lockfile changes.

Remaining acceptance: native desktop automation is disabled in this session. Headless real Avalonia input and renders were verified instead. Launch `.tools/dotnet/dotnet.exe run --project src/AvSandbox -c Release --no-restore` and exercise Space+drag over empty canvas and ports, wheel at pointer, Shift+wheel, Escape during drag, focus change and window deactivation, zoom presets and narrow resize. Check available Windows 125%/150%/200% scales. Native capture/focus, DPI and subjective interaction parity remain UNVERIFIED; no latency/FPS or dense-graph benchmark was run. Phase 01 remains active. Existing deferred r12 wiring acceptance and r10 DPI gates stay open.


## Equipment, cable notation and PDF — task-01-r18

2026-10-19. Accumulated user request: identify equipment visually, distinguish cable types by color and line pattern, and export readable connection documentation for exchange with Extron. The selected seven-point UX list remains accepted direction; this target delivers equipment imagery, cable notation and export, not every item in that list.

Delivered:
- Concrete synthetic types: Ноутбук, HDMI-распределитель, AV-контроллер, Дисплей A/B. Shared names propagate to structure, inspector, device window and endpoint labels. Stable IDs/topology unchanged.
- Four original local DrawingImage resources in `Theme/Equipment.axaml` reused across five cards and PDF. Illustrations appear above names; image click selects the device. Existing tokens used, no third-party images/models or network downloads. Generic illustrations do not establish manufacturer/model capability.
- Shared `CableHdmiBrush` (#087E8B, solid) and `CableControlBrush` (#8752B5, dash 4/3), samples next to filters and in PDF. Selection retains family style and adds a separate focus outline; direction markers retain family color. Control/HDMI lanes no longer share a long vertical section; white clearance at their crossing avoids a false junction. Styles and label slots follow connection family/source port, not changing cable IDs.
- Local `Экспорт PDF…` button and File-menu command. Save picker offers PDF/overwrite confirmation; cancellation is silent and failures show a local error. PDF is fully rendered in memory before destination writing; existing seekable output is truncated to avoid stale trailing bytes.
- Separate A3 landscape print layout with every current connection regardless of view filters/camera/selection, equipment images/names/IDs/ports, cable ID/type labels and legend. Endpoint/type schedule starts on page 2 and supports repeated headings/page breaks. The sample is two pages. Empty graph explicitly prints that no connections exist. Print content is vector/text through the existing Avalonia.Skia 12.1.4 / SkiaSharp 3.119.4 PDF backend; no package/lockfile changes.

Observed verification:
- `.tools/dotnet/dotnet.exe run --project tests/AvSandbox.Checks -c Release --no-restore -- artifacts/ui-checks/equipment-cables-pdf-r18`: **315 checks passed**. Evidence: `artifacts/r18-checks.log`. Covers existing navigation/layout at 1440×900 and 1024×640; equipment resources/order/selection; cable/socket/actual-port-row alignment; family colors/dashes and independent selection; export with hidden selected cables without state changes; empty-graph export; topology refresh; recreated connections with new IDs retaining family patterns and distinct label positions.
- Release build PASS: `.tools/dotnet/dotnet.exe build src/AvSandbox -c Release --no-restore`, 0 warnings/errors. `git diff --check` PASS. Existing icon generator check PASS.
- Bundled pypdf verified two pages, Cyrillic, all four cable IDs/types and exact connected endpoint IDs, including hidden HDMI C02. Empty-graph PDF has the expected message and no stale C01. Poppler `pdftoppm -r 110 -png` rendered both pages; both inspected. No clipped/overlapping text or broken glyphs observed. Wide/narrow UI renders inspected; narrow fit is an overview and still needs zoom/inspector for exact port reading.
- Final local sample: `output/pdf/AV-wiring-diagram.pdf`. Verified PDF page renders (`pdf-page-1.png`, `pdf-page-2.png`) and headless outputs are under `artifacts/ui-checks/equipment-cables-pdf-r18`; temporary extraction/render files were removed.

Requirement review: all three accumulated requests implemented for the current synthetic fixture; PDF includes complete connections and matching notation rather than view-only visibility. No real switches/manufacturer profiles, project persistence, simulation or Extron integration added. Existing unrelated changes preserved.

Code-quality review: shared device-card construction, geometry/style and equipment resources used in UI/print; detached print visuals keep camera/filter/selection out of the snapshot. PDF resources disposed; save action guards duplicate exports; errors/cancellation handled. Regression review found and fixed ID-dependent dash/label assignment before final 315-check run. Initial DLL lock came from our own prior prototype process; that exact process was stopped and final build passed. A console Unicode-encoding failure in the first extraction probe was fixed using Python UTF-8 mode; no PDF glyph failure occurred.

Remaining acceptance: native automation is disabled here. Native Save dialog selection/cancel/overwrite/error flow and Windows DPI remain UNVERIFIED. Run `.tools/dotnet/dotnet.exe run --project src/AvSandbox -c Release --no-restore`, click images, check colors/dashes/selection, hide HDMI and export, then inspect/open the local PDF; cancel and overwrite once in the native picker. Native Phase 01 gates and r16 quality parity stay open. Dense arbitrary wiring layouts/routing, A4/other page formats, real network switch/cable construction/length/model metadata and real Extron submission acceptance are outside this bounded fixture and not verified.


## External equipment images and toggle — task-01-r19

2026-10-19 user correction: images must be outside the frame, with on/off control.

Implemented: images are independent Canvas children above device frames, with a 4-unit gap. The bordered card starts below the image space, keeping existing title/port positions and cable geometry. «Изображения» in the top toolbar starts checked and can be toggled by mouse or Space. It changes image visibility only, never reflows cards or changes selection/camera/topology. View switching and topology refresh retain the preference in the current session; no preferences persistence introduced. Image clicks still select the corresponding equipment. PDF honors this setting; all connections remain in print independently of cable filters, and the print subtitle names the image mode.

Observed validation:
- `.tools/dotnet/dotnet.exe run --project tests/AvSandbox.Checks -c Release --no-restore -- artifacts/ui-checks/external-images-r19`: **341 checks passed** (`artifacts/r19-checks.log`). New checks cover images as direct scene children wholly above/outside their device frames; toolbar-toggle bounds/tooltips at 1440×900 and 1024×640; keyboard off/on, unchanged frame size/position, cable geometry, camera and selection; view/refresh preference retention; PDF image mode and all existing regressions.
- `.tools/dotnet/dotnet.exe build src/AvSandbox -c Release --no-restore`: PASS, 0 warnings/errors. `git diff --check`: PASS.
- On/off UI renders inspected (wide workspace and narrow images-off state). Poppler rendered PDF image-on and image-off modes; both diagram states and schedule page visually inspected. No frame/image intersection or clipped text observed. Bundled pypdf verified two pages in each mode, explicit on/off subtitle, Cyrillic names, all cable IDs and exact connected port IDs in both modes.
- Local PDFs/renders: `artifacts/ui-checks/external-images-r19/AV-wiring-diagram.pdf`, `no-images.pdf`, `pdf-on-1.png`, `pdf-off-1.png`, `pdf-on-2.png`. Updated user-facing image-on sample: `output/pdf/AV-wiring-diagram.pdf`.

Requirement review: outside-frame placement and a global reversible visibility toggle delivered; UI and PDF use the same image placement/visibility rule. Scope remains presentation; wiring/domain and manufacturer assets unchanged. Code review: image creation separated from card construction, current image registry cleared on topology refresh, visibility toggled without a rebuild, print uses detached visuals and reads the same option. No dependency changes.

Remaining native acceptance: automation for native apps is unavailable here. Run `.tools/dotnet/dotnet.exe run --project src/AvSandbox -c Release --no-restore`, toggle «Изображения» with mouse and Space, switch views/change a connection and export with images both on/off; confirm the native Save dialog and available Windows scales. Existing native picker/DPI and owner visual acceptance remain unverified, not inferred from headless renders. Phase 01 stays active.

### Native checkpoint — 2026-11-24

- Source baseline `957c4be` includes PR #1. The merge adds nine planning files and changes no application or test source. Existing Release `src/AvSandbox/bin/Release/net10.0/win-x64/AvSandbox.exe` opened on Windows x64. The app reported `1402 × 796` and `Windows 135%`.
- In the running app, clicking the illustration above the HDMI splitter card selected the splitter in the diagram, Structure and Inspector. Clicking «Изображения» hid the illustrations. The visible frames, cable layout and splitter selection stayed in place. Windows accessibility reported focus on the checkbox after the click. The toolbar caption for PDF export was truncated at this size; its accessible name was «Экспорт PDF».
- The user stopped Windows automation with physical Escape when export was being invoked. The save dialog and export result were not observed. Space, restore, visibility across topology/view changes, picker cancellation/overwrite, other DPI configurations and owner visual acceptance remain open. No Windows scale was changed.
- A fresh Release build was not established. The `.tools` junction points to an unavailable SDK cache. A temporary SDK assembled from the two local cache remnants reached NuGet restore, where `api.nuget.org` returned HTTP 504 during package lookup. The 341 checks and clean build above are the 2026-10-19 evidence.

### Native PDF verification — 2026-11-24

- **Windows observations.** The existing Release prototype reported `1402 × 790`, Windows `135%`. The toolbar opened the system Save dialog with `AV-wiring-diagram.pdf` and the PDF file type. Cancel closed the dialog and re-enabled export without a new success notification. With HDMI hidden (`1/4` visible), saving with illustrations off created a PDF and reported success. Turning illustrations on restored the visible images. The system asked before replacing a separate temporary copy of the PDF. No left that copy byte-for-byte unchanged (SHA-256), and Yes replaced it with the illustrations-on PDF. The off original was preserved. The HDMI filter and selected splitter (`da-01`) remained in place after both exports.
- **File verification.** Strict pypdf parsing verified two landscape A3 pages in each file, the correct image-mode subtitle, C01–C04 on the diagram, and four schedule rows with the exact source and destination port IDs and cable types. Poppler renders of all four pages were inspected. The on PDF shows the equipment images outside their frames, the off PDF omits them, and both retain the HDMI lines hidden on screen.
- **Open checks.** Keyboard toggle, image preference across view/topology changes, remaining DPI and owner visual acceptance belong to the outstanding r19 continuation. The native write-error path was outside this run. Two earlier audit findings remain separate from the successful fixture exports: after routing C01 directly from the laptop to `display-a:hdmi-in-2`, the correct schedule can accompany a line hidden by the splitter card, and a write failure after truncation can damage an existing PDF. This run used the original topology and an isolated temporary copy for the replacement check.

## Canvas toolbar — task-01-r21

- **Delivered.** A floating toolbar sits bottom-centre on the schema canvas and hides with the other views. Its tools are «Выбор и перемещение» (V), «Рука» (H), «Кабель» (C), «Устройство» (D, with a profile menu) and «Удалить выбранное» (Delete). Escape cancels the current gesture first and then returns to Select. Shortcuts are ignored in text inputs and while panning.
- **Select/move.** A click on a card or illustration still selects the device. Dragging past 4 px moves it, with live socket, cable, label and direction-marker updates. One undo step is committed on release, and Escape restores the device. Dragging from a port keeps the r20 wiring gesture.
- **Hand.** A plain left drag pans the camera with the same capture and Escape rules as Space. It never selects or wires.
- **Cable.** Click an output and then an input to connect them. A pending dashed preview follows the pointer. Starting from an occupied port moves that end, matching the drag semantics. Escape or a click on empty canvas abandons the cable without changing the topology. Drag wiring also works.
- **Device.** Choose one of the four demo profiles (laptop, HDMI splitter, display, AV controller), see the footprint preview and click to place the device. New devices get stable `prefix-NN` ids, `deviceId:key` port ids and unique names. The Catalog tab adds a device at the centre of the canvas. Placement then returns to Select with the new device selected.
- **Delete and history.** Deleting a device also deletes its cables, deleting a cable leaves its devices, and ports cannot be deleted on their own. Undo/Redo snapshots devices and cables together. When every device is removed, the inspector shows an explicit empty selection, and log shortcuts tolerate missing objects.
- **Any layout.** Cable labels are placed deterministically, first at the path middle and then stacked under an endpoint card without overlap. On the default stand the labels still sit under the cards, but C02 and C03 now stack under the splitter rather than under Display A. Scene extent, «Весь стенд» fit (kept above the toolbar) and PDF export cover devices moved above or left of the origin. Preset zoom is now exact.
- **Validation.** The Debug build with SDK 10.0.402 from `D:\DEV\dotnet` had zero warnings and errors. All 408 headless checks passed, 47 of them new. They cover toolbar layout and tooltips, hand pan over ports, text-input shortcut safety, click-vs-drag moves with attached cables, Undo/Redo, Escape during a move, profile placement with preview and ids, click-click cabling with preview and cancellation, Delete for devices and cables, an empty stand, Catalog add, negative-coordinate fit and PDF export. The renders `tools-1440x900.png` and `tools-edited-1440x900.png` were inspected.
- **Open.** Native mouse/keyboard behaviour, Windows DPI and owner visual acceptance are not verified. The layout is not saved, routing does not avoid other cards, and later devices draw above earlier ones. No Release build was made, because the running Release executable locks its output.
