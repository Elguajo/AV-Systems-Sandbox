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

## Camera, focus and go-to — task-01-r22

- **Deviation reproduced in code (2026-11-24).** Closing the device panel ran `RevealSelection`, which re-centred the camera and could switch a cable filter on. «Показать соединение» in the panel only selected the cable and left the schema hidden or off-screen. The camera buttons and the View-menu camera items stayed active in «План» and «3D», where «Весь стенд» and «К выбранному» changed the hidden schema camera and filters.
- **Four separate consequences.** Closing the device panel or a connection dialog changes only focus. It goes back to the opener, or to the current selection without a camera move when the opener was rebuilt or the dialog changed the project. Selection changes only the selection and inspector. An explicit go-to («Показать соединение», «Выбрать … в схеме», «Показать на схеме», the result of a new connection) opens the schema, selects the exact `portId`/`cableId`, centres it at the current zoom and focuses it. Go-to never changes filters: a filtered cable stays hidden, the notice explains it and focus lands on «Показать выбранное», the only command that switches the cable family on.
- **Camera commands.** «К выбранному» is camera-only and no longer touches filters or focus. Zoom, presets, «Весь стенд» and «К выбранному» are disabled in «План» and «3D» and guarded in code. Those views state that the schema camera, selection and filters are kept. Centring now uses the area above the floating toolbar.
- **Validation.** Debug build: 0 warnings, 0 errors. The headless suite passed 440 checks; 21 are new navigation checks, run next to the parallel UI-scale checks. They cover opening by Enter and closing by Escape or «Закрыть» with the same camera, zoom, selection, filters and history, focus back on the opener, go-to an off-screen C02 at the same zoom, port go-to from «План», closing after go-to, go-to a filtered cable then «Показать выбранное» by keyboard, disabled and inert camera commands in «План»/«3D», keyboard return to the schema and unchanged undo history. `git diff --check` passed.
- **Open.** Native Windows mouse, keyboard and touchpad checks of these transitions, other DPI scales and owner acceptance were not run. «Показать начало/конец» and return to the previous frame belong to the later navigation slice.

## Linking without aiming — task-01-r23

- **Problem.** A cable needed two exact hits: press on a port and release over another 8 px socket or its row. While dragging there was no target hint, and a miss cancelled the gesture. Reference: Blender node-editor linking, [study](../../../research/interface-study/node-editor-ux-study.md#связи-в-blender-node-editor-как-убрать-прицеливание--24112026).
- **Magnet.** During a drag, compatible free ports get the focus rim and every other port fades (sockets 30 %, port rows 45 %). Near a compatible visible socket (up to 32 screen px) the preview snaps to it, and the status names both ports before release. This also works over cable lines and labels. An exact port hit still wins. A near tie (closer than 6 px) is ambiguous and connects nothing. A clipped socket rim neither accepts a cable nor starts a snap. A press still selects only inside the 24-unit hit area.
- **Card drop.** Release on a device card or its image: if the device has exactly one compatible free port, the cable connects there. If it has several, a menu at the pointer lists exactly those ports. If it has none, nothing changes and the status says why. The editor never picks the «first HDMI» for the user.
- **Device to device.** A right-button drag from one device to another shows a dashed preview and highlights the target card. On release the editor uses the free compatible output → input pairs (`DemoStand.FindAutomaticConnections`): one pair connects at once, several open a choice, none explains why. A right click without a drag or Escape changes nothing. **F** connects the selected device (or the device of the selected port) to the device under the pointer by the same rule. There is no multi-selection yet, so F uses «selected + hovered» instead of Blender's «two selected».
- **Unchanged.** Releasing an occupied end on bare background away from compatible sockets still disconnects. Every connection is one Undo step, and a menu changes nothing until an item is picked.
- **Validation.** Debug build: 0 warnings, 0 errors. The headless suite passed 464 checks; 24 are new. They cover the magnet with cable ID preservation and one-step Undo, focus-rim/fade emphasis and its reset, snapped preview and status, card drop with one, none and two ports, picking from the choice, right click, Escape, a no-pair refusal, a two-pair choice, a one-pair direct connection and F. A mutation with a 0 px magnet radius fails the magnet check. Frame: `wiring-magnet-1440x900.png` in the check output. The first full status hint wrapped to two lines, shrank the viewport and broke «Shift 1 fits the complete stand». It was shortened, and the F hint moved to the Select tool tooltip. `git diff --check` passed.
- **Open.** Not checked in the native app: the context menu over the canvas, mouse, touchpad, other Windows DPI scales and owner acceptance. Comparing misses and time per method follows the study's check plan. Drop on empty canvas → port list, cable cutting and inserting a device into a cable are not done.

## Predictable gestures — task-01-r24

- **Space.** Holding Space and dragging pans as before, and the hand cursor shows while Space is held. A Space tap with no pan now activates a focused canvas button, such as a port row or device header, the same as Space on any button. Space in a text field types a space. When Space is released, the active tool and its cursor come back, and a pending click-click cable survives the temporary hand.
- **Tool focus.** Picking a tool with the pointer moves keyboard focus back to the canvas. This applies to Select, Hand, Cable and a device profile. Without it, holding Space would press the tool button again instead of panning. A keyboard pick keeps focus on the button.
- **Dense targets.** If a cable end is released over overlapping sockets at a low zoom, or between two compatible sockets in a magnet tie, a menu opens at the pointer. It lists the compatible free ports within 32 px with their exact names and `portId`s, and arrows plus Enter pick one. Before this, the release only cancelled. The hover status names the number of choices, and Escape or closing the menu changes nothing.
- **Toolbar drop fix.** The floating toolbar covers the canvas. Releasing an occupied cable end over it used to count as bare background and disconnect the cable. Now it cancels and keeps the `cableId`, both `portId`s and the history.
- **Touchpad.** Ctrl+wheel zooms around the pointer, which is how Windows can report a precision-touchpad pinch. `PointerTouchPadGestureMagnify` also zooms around the pointer when the platform raises it. A plain wheel still zooms, so on a touchpad a two-finger vertical scroll also zooms rather than pans. This needs a native decision.
- **Already in place and now covered by checks.** Middle button and Hand pan. During a header drag, the card, its sockets and its cables follow live, and the release commits one Undo step. Escape and lost pointer capture restore the start. The parallel task-01-r23 already provided the cable preview, the predicted-port highlight and refusal reasons before release.
- **Validation.** Debug build: 0 warnings, 0 errors. It was built into a scratch output, because the running app locks `src/AvSandbox/bin`. The headless suite passed 493 checks. New are 32 gesture checks and 2 dense-target checks, run together with the parallel top-chrome and UI-scale changes. The gesture checks cover Space tap vs hold, the tool-pick focus, the temporary hand over a pending cable with one-step Undo, drops over the toolbar and outside the canvas, live device follow and its single Undo step, capture loss and Ctrl+wheel. Cable rewire, Escape and header drag were repeated at 1440×900 and 1024×640, each at 100% and 35%. `git diff --check` passed.
- **Open.** No native run. Input devices actually verified: none. Mouse, keyboard and touchpad (two-finger pan, pinch) on Windows and Windows DPI scales other than the headless default are unverified. The wheel-vs-touchpad pan policy needs an owner decision after a native touchpad check.

## Single main menu — task-01-r25

- **Problem.** At FullHD and Windows 135% about 160 px of the window went to the menu bar, the project row (export, images) and three canvas-header rows (views and camera, cable filters, wiring actions and status). They shared the canvas background, so the viewport clip edge looked like content cut off in mid-air.
- **Change.** The menu bar, the project row and the canvas header are gone. The canvas fills the workspace from its top edge. One floating button over the top-left corner of the canvas, «HDMI / Control · учебный стенд ▾» (also opened with F10), holds a single dropdown:
  - Файл: PDF export, exit.
  - Правка: undo, redo, автоподключение.
  - Вид: Схема / План / 3D (radio), Каталог, Инспектор and Журнал (check items), device images, cable direction animation, UI scale.
  - Масштаб схемы · N%: zoom out and in, presets from 35 to 250%, «Весь стенд», «К выбранному». The whole submenu is disabled outside the schema.
  - Кабели · visible/total: the HDMI and RS-232 filters stay open on click; «Показать все кабели».
  - Справка.
- **Where things went.** The filter notice with «Показать выбранное» is now a floating card under the menu button, shown only when needed. Wiring and edit status moved to the footer: one line, ellipsis, full text in the tooltip. Panel close buttons return focus to the menu button. Fit and centering keep a 64 px `TopInset` clear for the menu. Adding a device places it at the centre of the uncovered area.
- **Design note.** This was the owner's decision (2026-11-24), and floating controls over the canvas are explicitly allowed. DESIGN.md was updated: Main menu row; canvas-header placement superseded; functional floating controls allowed.
- **Validation.** Debug build: 0 warnings, 0 errors, built into a scratch output because the running app locks `src/AvSandbox/bin`. The full headless suite passed 493 checks after the parallel task-01-r24 moved its navigation and gesture checks to the menu helpers. The main-block checks cover these: no menu bar and six sections in the dropdown; every former top-bar command reachable; the canvas starting at the workspace top with the menu inside it; filters, images and panels through check items; the zoom header following the preset; menu UI scale. Frames: `schema-1024x640.png` and `ui-scale-80-1402x790.png`. In headless mode, a Space release on the focused menu button opens the flyout during input, and this crashes `PopupOverlayLayer` measure, so that check now moves focus to a browser tab instead.
- **Open.** Not checked in the native app: opening the menu with the mouse, F10 and keyboard access keys, check-item behaviour, Windows 135%, and owner acceptance of a menu-only top. Frequent view switching now takes two clicks; a direct shortcut is not decided.

## NAV WindoWall example — task-01-r27

- **Request.** The owner asked to build the Extron NAV WindoWall reference system on the canvas and approved extending the prototype for it (2026-11-27). AVoIP behaviour itself stays planned for Phase 09.
- **Model.** `PortDirection.Bidirectional` for Ethernet and fiber. A bidirectional port joins only a bidirectional port of the same family; the cable keeps the order the user gave and has no direction arrow. Cable families: `Ethernet` and `Fiber 10G`, next to `HDMI` and `Control RS-232`. The original stand, its IDs and the HDMI / RS-232 rules are unchanged.
- **Catalog.** PC, Энкодер NAV E 121 (HDMI IN, HDMI LOOP OUT, NAV LAN), Декодер NAV SD 101 (HDMI OUT, RS-232, NAV LAN), Тайл видеостены (HDMI IN, RS-232), Коммутатор (12 × RJ45 + 2 × SFP+ 10G), IPCP Pro 255Q xi (LAN, COM 1–2), NAVigator (LAN, NAV AV LAN), TLP Pro 725T (LAN). Each kind has its own generic vector illustration; model names live in the profile line.
- **Example.** Файл → Открыть пример → «Extron NAV WindoWall · AVoIP-видеостена» replaces the stand in one Undo step and fits it: 4 PCs → 4 encoders → rack switch → 10G fiber → wall switch → 8 decoders → 8 tiles (HDMI + RS-232), with IPCP Pro and NAVigator (LAN + AV LAN) on the rack switch and TLP Pro on the wall switch. 29 devices, 37 cables: 12 HDMI, 8 RS-232, 16 Ethernet, 1 fiber. «Учебный HDMI-стенд» brings back the original stand. The layout is a logical left-to-right signal flow, not the physical rack and wall.
- **Presentation.** A bidirectional socket sits on the edge facing its cable's other device (free: right edge) and follows live during a drag. Network cables fan out from the switch: one vertical lane per port, ordered so upward and downward runs do not cross; the second wall row is offset so its runs pass between the first row's cards. Ethernet: green `#2E7D32` long dash 10/4; fiber: amber `#B45309` dash-dot 10/3/2/3. Cable filters, the legend and PDF include both families (PDF lists them only when used).
- **Validation.** Debug build: 0 warnings, 0 errors. 532 headless checks pass, 35 new: an illustration for every kind, the example counts and families, every cable passing the editor's own rules, no arrows on network cables, dash patterns, socket sides, no cable crossing a card or illustration, one lane per decoder run, exact socket endpoints, the Ethernet filter, Ethernet/fiber/HDMI refusals, a new Ethernet cable's ID and side, PDF export, Undo/Redo across the load and the basic example. Frame: `nav-windowall-1600x1000.png` (the whole stand fits at 35% with both panels open).
- **Open.** No native run. Not modelled: AVoIP streams, encoder → decoder subscriptions, video wall layout, IP addressing, PoE, network reachability. Readability at 35% and owner acceptance of the network notation are open. The loaded stand is not saved; project save is Phase 03.
