---
version: alpha
name: AV System Simulation — Quiet Engineering
description: Light desktop baseline for Phase 01 mockups; project choices, not extracted Codex tokens.
colors:
  primary: "#2563EB"
  primary-hover: "#1D4ED8"
  primary-pressed: "#1E40AF"
  on-primary: "#FFFFFF"
  shell: "#EEF3F7"
  panel: "#F7F9FB"
  surface: "#FFFFFF"
  canvas: "#FFFFFF"
  cable-hdmi: "#087E8B"
  cable-control: "#8752B5"
  cable-ethernet: "#2E7D32"
  cable-fiber: "#B45309"
  text: "#20242A"
  text-secondary: "#56616E"
  text-disabled: "#737D89"
  divider: "#DCE2E8"
  control-border: "#7A8796"
  hover: "#EEF1F5"
  pressed: "#E2E8F0"
  selection: "#E8F0FE"
  focus: "#1D4ED8"
  success: "#187347"
  warning: "#8A4B08"
  error: "#B42318"
  unknown: "#56616E"
typography:
  body:
    fontFamily: Segoe UI
    fontSize: 14px
    fontWeight: 400
    lineHeight: 20px
  label:
    fontFamily: Segoe UI
    fontSize: 14px
    fontWeight: 600
    lineHeight: 20px
  caption:
    fontFamily: Segoe UI
    fontSize: 12px
    fontWeight: 400
    lineHeight: 16px
  section:
    fontFamily: Segoe UI
    fontSize: 16px
    fontWeight: 600
    lineHeight: 24px
  page:
    fontFamily: Segoe UI
    fontSize: 28px
    fontWeight: 600
    lineHeight: 36px
  technical:
    fontFamily: Consolas
    fontSize: 12px
    fontWeight: 400
    lineHeight: 18px
rounded:
  small: 4px
  control: 8px
  container: 12px
spacing:
  micro: 4px
  small: 8px
  medium: 12px
  large: 16px
  section: 24px
  page: 32px
components:
  button-primary:
    backgroundColor: "{colors.primary}"
    textColor: "{colors.on-primary}"
    typography: "{typography.label}"
    rounded: "{rounded.control}"
    padding: 12px
    height: 32px
  button-primary-hover:
    backgroundColor: "{colors.primary-hover}"
    textColor: "{colors.on-primary}"
  button-primary-pressed:
    backgroundColor: "{colors.primary-pressed}"
    textColor: "{colors.on-primary}"
  button-secondary:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.text}"
    rounded: "{rounded.control}"
    height: 32px
  navigation-selected:
    backgroundColor: "{colors.selection}"
    textColor: "{colors.text}"
    rounded: "{rounded.control}"
    height: 36px
  field:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.text}"
    typography: "{typography.body}"
    rounded: "{rounded.control}"
    height: 32px
  panel:
    backgroundColor: "{colors.panel}"
    textColor: "{colors.text}"
    padding: "{spacing.large}"
  menu:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.text}"
    rounded: "{rounded.container}"
    padding: "{spacing.small}"
---

# Design System — AV System Simulation

## Overview

**Status:** researched baseline for mockups, revision 2, 2026-10-16. The user selected Codex as the visual reference; exact values here are project design decisions, not measured or official Codex constants. Phase 01 must validate them. No finished UI or application implementation is claimed or authorized by this document.

**Character:** calm, light, precise desktop engineering workspace. Quiet shell, generous canvas, compact supporting controls. Visual polish serves clear connections and explainable system behavior.

### Agent contract

Read this document before creating or changing UI, mockups or visual components. For a local change, retrieve the relevant sections after the first read; do not load the research history unless evidence is needed.

- MUST use the named tokens and component patterns. Do not invent a different palette, font scale, radius or spacing system for each screen.
- MUST preserve project/domain behavior defined by [Brief](.progressive/project/PROJECT_BRIEF.md), [Architecture](.progressive/project/ARCHITECTURE.md) and the owning phase. DESIGN.md owns presentation, not new product features or permissions. Current user instructions take precedence.
- MUST reuse an existing shared component/style when available. When implementation is authorized, map token names into shared Avalonia resources; use token references rather than repeating literals throughout views. Proposed base: built-in FluentTheme with these tokens layered over it ([Architecture](.progressive/project/ARCHITECTURE.md) owns the library choice); the base theme's own look never overrides this document.
- MUST cover normal, hover, pressed, selected, keyboard-focus, disabled, loading, empty and error states where applicable. Unsupported states must be marked in review, not silently fabricated.
- SHOULD use the defaults below without asking about routine details. A value absent here should use the nearest existing pattern; record a justified exception instead of creating another style family.
- MUST update this document when an accepted design change alters a reusable rule. Keep detailed UX decisions/evidence in Phase 01; do not turn this file into an execution log.

The filename does not make this file auto-loaded by every agent. The project context routes UI work here through Architecture and Phase 01. Compliance requires the review checks below, not merely finding the file.

### Evidence and confidence

Three user-supplied screenshots were inspected: conversation workspace, account menu and settings. Observed: pale shell, white main surface, subtle separators, rounded selected rows, restrained icons, grouped settings. Adopt these patterns; do not import chat, account, billing or AI features. Live focus, hover, animation, exact fonts and DPI were not inspected.

Research, primary sources and the critical mapping are in [the study](research/interface-study/design-md-codex-study.md). Use it for provenance, not as a second design authority.

## Colors

Front matter is the authoritative numerical palette for this baseline. A color name describes its role; do not substitute visually similar arbitrary values.

| Tokens | Purpose and restrictions |
|---|---|
| shell / panel / surface / canvas | Pale outer shell, slightly tinted support panels, white content/menus and canvas. Avoid a card around every field. |
| text / text-secondary | Main labels and secondary explanations. Secondary text is still readable; never reduce its opacity to imitate faint reference text. |
| text-disabled | Unavailable controls only, accompanied by an accessible explanation when the reason matters. Never use for normal metadata. |
| divider / control-border | Divider is decorative grouping. Essential input boundaries use the stronger control-border. Do not rely on divider for an interactive hit area. |
| primary / primary-hover / primary-pressed / on-primary | Main contextual action and its states. Avoid many competing filled-blue buttons. |
| hover / pressed / selection / focus | Transient hover/press, persistent selection fill and distinct focus outline. A selected object can also have keyboard focus. |
| success / warning / error / unknown | Runtime/diagnostic meaning, always paired with a label or symbol. Unknown must never appear as success. |

Normal text must reach 4.5:1 against its actual background. Essential control boundaries, focus and object-selection cues target 3:1 against adjacent colors. Light selected-row fills need a strong indicator or outline; fill alone is insufficient. These are accessibility targets, not a certification claim.

User-approved cable notation (2026-10-19): HDMI uses cable-hdmi / CableHdmiBrush with a solid line; RS-232 uses cable-control / CableControlBrush with a 4/3 dash pattern. Legend samples use the same styles. These encode connection family, never runtime success/warning. Selection keeps the family color/pattern and adds a separate focus outline plus endpoint emphasis. Dense-graph performance and routing quality remain unverified beyond the demo stand.

Network cable notation (2026-11-27, task-01-r27, pending owner visual acceptance): Ethernet uses cable-ethernet / CableEthernetBrush with a 10/4 long dash; 10G fiber uses cable-fiber / CableFiberBrush with a 10/3/2/3 dash-dot. Both are bidirectional: no direction arrow, and a socket sits on the device edge facing the other end of its cable (a free one on the right edge). Network runs fan out from the switch in per-port lanes. The pattern, not the color alone, distinguishes every family.

## Typography

Use the front-matter scale: body for ordinary controls, label for emphasis, caption for supplementary information, section for panel groups, page for settings pages, technical for IDs/timestamps. Use Segoe UI on Windows; Consolas only for technical values. Do not use page headings inside the inspector.

Text is sentence case, left aligned, with natural letter spacing. Russian is the interface language; code identifiers remain English. Do not uppercase long Russian labels. Keep units visible beside numeric values. Use 400 and 600 weights; do not create emphasis through arbitrary font sizes.

At default scale, normal labels are 14 logical units; 12 is reserved for supporting metadata. Long labels wrap in settings. Dense tree rows may elide with a way to reveal the full value via keyboard as well as pointer; the inspector must expose full names and IDs.

Token `px` dimensions are portable notation interpreted as Avalonia logical device-independent units, not physical screenshot pixels. Apply OS scaling once; do not multiply dimensions manually or assume CSS rendering. Verify Cyrillic metrics and clipping on Windows before approving mockups.

## Layout

Use 4-unit rhythm and the named spacing scale. Inline gaps: 8; related control groups: 12–16; section separation: 24. All dimensions below are initial logical-unit defaults; adjust coherently after Phase 01 evidence.

| Region | Baseline |
|---|---|
| Workspace | Fill the client area; outer inset 8. Keep native window controls. No chat-style fixed content column for the canvas. |
| Main menu | No top toolbar or menu bar. One floating dropdown button (project name ▾, F10) over the canvas top-left corner holds Файл, Правка (undo/redo, автоподключение), Вид (Схема / План / 3D, panels, journal, device images, cable animation, UI scale), Масштаб схемы · N%, Кабели · visible/total filters and Справка. Simulation controls stay in the bottom status row. |
| Left panel | Start at 256, resizable 220–360; Catalog / Project structure tabs, search and object tree. One panel, no extra permanent global icon rail initially. |
| Center | Flexible canvas, no maximum width; protect at least 480 usable width in the initial narrow-layout test. |
| Right inspector | Start at 304, resizable 260–400; contextual properties, no generic dashboard cards. |
| Bottom log | Collapsed by default, reachable from a diagnostic summary; expanded height starts at 200 and is resizable. |
| Settings | Search/category navigation; main form max width 880, 24-unit inset; stack labels and values when the row cannot fit. |

### Resizing rules

Initial test viewports are 1440×900 and 1024×640 logical units, not promises of a supported minimum screen. Catalog/structure, inspector and log have independent visible On/Off toggles. Hidden panels release layout space; selecting an object never silently reopens them. At narrow initial launch the inspector may start hidden, but subsequent manual visibility is preserved across resizing and view changes. Compact widths may keep both sidebars visible while protecting at least 480 logical units for the canvas at 1024×640. Do not silently collapse panels during an active drag.

Play/Pause, Step, Reset and mode remain reachable outside overflow menus; a second toolbar row is preferable to clipped controls. Project title may elide. No floating diagnostic card over ports. Below the tested size, document limitations instead of claiming usability. Windows 125%/150%/200% scaling also needs tests because physical and logical viewport sizes differ.

### Navigation

Switch views on the same project and keep selected domain IDs. Each view retains its own camera/zoom. Switching views does not start/reset time or change topology. Reveal the selected object on request without losing the ability to return to the prior camera. Keep global undo separate from camera navigation.

## Elevation & Depth

Docked panels use surface tone and 1-unit dividers, with no drop shadow. Menus/popovers use a 1-unit decorative border and a soft shadow: black at 12% opacity, offset (0, 4), blur 16, spread 0. Modal dialogs alone use a dimmed backdrop. This is a chosen baseline, not a sampled Codex effect.

Avoid blur, glass, decorative gradients and continuous glow. Transition hover/selection over 120 ms; panel changes over 160 ms; reduced-motion mode removes nonessential animation. These durations are project defaults. Simulation time never depends on animation duration.

## Shapes

Control radius 8, menu/group-container radius 12, small geometry radius 4. Docked workspace regions meet cleanly; do not round every nested row or copy the oversized chat composer. Port markers are geometric connection targets, not pill buttons. Keep connector position and front/rear representation consistent with domain anchors.

## Components

### Shared state behavior

| State | Required treatment |
|---|---|
| Normal | Role-appropriate surface/text and visible affordance. |
| Hover | Hover fill or stronger border; never indistinguishable from selected. |
| Pressed | Pressed fill; execute once on completed activation, not hover. |
| Selected | Selection fill plus focus-colored edge/outline or selected indicator and accessible selected state. |
| Keyboard focus | 2-unit focus outline, 2-unit separation where space permits; keep visible independently of selection. |
| Disabled | Disabled text, no activation, programmatic disabled state. Provide a discoverable reason when needed; never hide the control solely because unavailable. |
| Loading | Local progress label and indicator; retain current context. Do not render a spinner as success or block unrelated regions. |
| Error | Error label/icon and specific recovery action; retain entered data and existing project. |

### Buttons, fields and menus

- Buttons: 32 minimum height, 12 horizontal padding, content-driven width; icon-only buttons are at least 32×32 with a 16-unit icon and accessible name. Grow for translated text and scaling instead of clipping.
- Secondary buttons use surface, text and control-border; hover/pressed use their corresponding fills. Dangerous actions have explicit labels and error-colored emphasis only when appropriate.
- Inputs: 32 minimum height, 8 horizontal padding, control-border; label above or beside, never placeholder-only. Show units, validation reason and focus. Read-only fields remain selectable/copyable.
- Menus: anchored near invocation, 32 minimum row height, icon/text/shortcut alignment, separators between meaningful groups. Escape dismisses and returns focus. Essential frequent actions also have a discoverable toolbar or inspector entry.
- Icons: use the approved Lucide outline subset (ISC, with preserved Feather attribution), stored locally under `src/AvSandbox/Assets/Icons`; shared Avalonia geometries in `Theme/Icons.axaml`. Source grid 24, stroke 2, displayed at 16 logical units. No emoji or mixed icon families. Icon-only actions have at least 32×32 targets, explicit accessible names and tooltips.

### Contextual action placement

User-refined Codex reference, 2026-10-16: keep the quiet shell, restrained outlines and local actions. Superseded 2026-11-24 by the user: the top bar and canvas header are removed; panel visibility, Schema/Plan/3D, camera and cable filters live in the single floating main menu; local close buttons stay in each panel header. Journal disclosure, edit status and time controls belong in the bottom status row. Device actions stay in the inspector. Do not add an unrelated navigation rail or chat features.

Toolbar, navigation, list-row and contextual text actions use quiet borderless Fluent buttons with hover/pressed fill. Selected rows/views retain a distinct edge/indicator; keyboard focus remains visible independently. Device nodes and essential editable input boundaries retain their stronger borders. Use icon+text for ambiguous contextual actions; icons alone are for familiar compact controls with an accessible name and tooltip. Hover must never be the only route to a function.

### Trees, inspector and settings

Trees use 32 minimum row height, 16 indentation and an explicit expansion affordance. Expansion and selection are different actions. Search has clear scope and a zero-results state with clear-filter action.

Inspector has a 16-unit section heading, compact 14-unit labels and grouped rows. No selection shows a short selection hint; multi-selection shows common editable properties or an explicit mixed/read-only state. Never show stale properties as belonging to a new selection.

Settings use grouped rows and help text, following the reference's hierarchy. Label and value sit side by side when space allows, stacked otherwise. Keep application preferences separate from saved project settings. Do not add theme customization, accounts or a command palette solely because Codex has them. Light theme is the current baseline; dark theme is not yet specified.

### Canvas, ports and cables

- Each demo equipment illustration sits outside and above its device frame, separated by the micro spacing token. A visible «Изображения» checkbox independently hides/restores all illustrations; it starts on and preserves card positions/sizes, cable anchors, camera and selection. The setting survives view changes/topology refresh in the current session and is honored by PDF export. No automatic compaction/reflow on hide. Each frame starts with a concrete equipment type name. Abstract roles such as source stay in the profile description. Names are shared by canvas, structure, inspector and export. Illustrations are generic, not evidence of a manufacturer model or simulated capability; clicking an image selects its device. Image space is reserved above the frame; images are independent scene children and never part of the bordered port stack.
- PDF export is a separate print layout: all current connections independent of screen camera, cable filters or selection, honoring the image visibility preference; readable equipment names/optional illustrations/IDs/ports, family colors and dash patterns, cable IDs/type labels, a legend and an endpoint schedule. A3 landscape is the current bounded prototype format. Local save is explicit and overwrite uses the system confirmation. No scene-grid, toolbars, selection highlights or animated state in print.

- Cable-layer filters are a separate row below view/camera controls, labelled «Кабели», with independent HDMI, Control, Ethernet and fiber checkboxes, a visible count and reset. They affect cable geometry/labels only. Ports, topology, inspector, camera and selected IDs remain unchanged. Structure keeps hidden cables selectable. A notice outside the canvas names a hidden selected cable; «Показать выбранное» explicitly restores only its family and reveals/focuses it. All-hidden state explains that connections remain. Plan/3D unavailability preserves filters without showing them as working filters for those views.

- Use a quiet canvas; an optional grid must remain weaker than cables and anchors. Canvas navigation (2026-10-19 Bitrix24 reference refinement): wheel zooms around the pointer; middle drag or Space + left drag pans; Shift + wheel pans horizontally. Space works from the canvas or a focused port, never from a text editor. Escape restores the starting camera of an active pan; releasing Space during a drag still lets mouse release finish it. Leaving the canvas focus or deactivating the window clears temporary navigation. The zoom percentage opens presets (35–250%); Shift+0 restores 100%, Shift+1/Home fits the stand. A quiet dot grid uses the divider token, follows the camera and coarsens at low zoom; it has no hit targets or snapping behavior. Keyboard-accessible zoom, fit and selected-object reveal remain available. Camera transforms move devices, ports and cables together; Pan/zoom must not detach endpoints. Zoomed-out details may simplify, but selection exposes full information in the inspector.
- Normal cable 2 units; selected cable 3 units with a separate selection halo and endpoint emphasis. Screen-space selection decoration must not imply physical cable thickness.
- A port marker starts at 8 units with a 24×24 screen-space hit target. For dense/overlapping targets, expand the device panel or present an unambiguous port list; never silently choose an adjacent port. Keyboard selection must offer the same endpoints.
- Free port: open marker; occupied: filled marker; incompatible connection attempt: error marker and reason; candidate: focus outline. Selection and status labels accompany color.
- Cable inspector names both devices/ports, cable type, known signal state and a locate-other-end action. Labels may be selectively revealed; never rely on hover for essential diagnosis.

### Simulation and diagnostics

Show a text mode badge: «Готово», «Запущено» or «Пауза», and virtual time. Use the domain's real mode, not a decorative indicator. Keep configured settings, actual simulation state and controller-known feedback separately labeled.

Follow Phase 05 for enabled actions: Pause does not permit topology edits; editing requires explicit Reset. Do not silently reset or imply that a sent command was confirmed. Buttons expose why unavailable. Play/Pause may share one stable location but must change label/accessibility state clearly.

Log rows show virtual time, event/cause and affected object, with navigation to it. A collapsed log has a visible issue count/summary. Use inline diagnostics for local errors, a banner for a workspace-wide issue and a modal only for a decision that blocks safe continuation. Unknown model behavior is labeled unknown, not inferred as working.

### Empty, failure and recovery states

| Situation | Content and action |
|---|---|
| No project | Open / Create project actions, no fake device data. |
| Empty project | Short add-equipment guidance; catalog entry remains visible. |
| No selection | Selection hint, no stale inspector values. |
| Import in progress | File/stage, measured progress if available; otherwise indeterminate label, plus cancel where supported. |
| Import losses / missing assets | Report actual omissions and affected objects; never declare a partially imported drawing complete. |
| Unsaved changes / recovery | Follow Phase 03 save-discard-cancel and recovery choice; simulation activity alone must not imply a changed saved configuration. |
| Renderer unavailable | Explicit unavailable state, preserved project and available other views; never show a fabricated successful 3D scene. |

## Do's and Don'ts

### Non-negotiable presentation checks

- DO keep selection, keyboard focus, signal family and runtime status distinguishable. DON'T encode all four as blue or rely on red/green alone.
- DO protect port targets; functional floating controls (main menu, filter notice, canvas toolbar) may overlay the canvas, and fit/centering keeps content clear of them. DON'T overlay decorative cards or expand whitespace to match a conversation screenshot.
- DO explain failure with an affected object and cause where known. DON'T claim full AV compatibility from connector appearance.
- DO use linked product contracts for behavior. DON'T introduce chat/AI/cloud/account features, CAD editing or 3D wiring through a visual mockup.
- DO preserve full Russian labels and discoverable names for icon actions. DON'T make hover, tiny text or context menus the only route to essential work.

### Keyboard and accessibility

Provide visible focus, logical tab order, accessible control names/roles/states and an object tree/property route to canvas objects. Tab moves between regions/controls; arrows navigate a focused tree/list; Escape cancels the current gesture before dismissing its container. Do not intercept Delete or undo shortcuts as object commands while typing in an input. Keyboard interaction must not trap focus in a viewport.

Use text/non-text contrast targets from Colors. Test long labels, 100%/125%/150%/200% Windows scaling, reduced motion and high-contrast needs. If native high-contrast behavior is not verified, report it as unverified. Token arithmetic does not prove application accessibility.

### Review matrix for the agent

| Check | Required observable result |
|---|---|
| R1 — Consistency | All displayed colors/type/spacing/radii map to these tokens or a documented exception; component states are supplied. |
| R2 — Connect and undo | Add device, choose an exact port and cable type, connect and undo without editing files; ambiguous port hit areas are resolved. |
| R3 — Shared selection | Select cable, locate both ends and switch Schema / Plan / 3D with the same selection and state. |
| R4 — Time mode | Identify mode without a menu; Play/Pause/Step/Reset are reachable; topology edit shows explicit Reset requirement. |
| R5 — Explain failure | Find the failed branch, actual device state, controller feedback and log cause without inventing confirmation. |
| R6 — Recovery | Unsaved-close and recovery views show the Phase 03 choices; cancellation preserves work. |
| R7 — Density | Both test viewport sizes remain usable; panels reopen, labels fit, log does not cover endpoints. |
| R8 — Accessibility | Keyboard route, focus, contrast, long Russian labels and scaling checked; missing evidence explicitly listed. |

Before closing a UI task, compare affected screens to this document and record screenshots, viewport/scaling, cases exercised, mismatches and unresolved limitations in the owning phase. Document-only checks validate structure/tokens/links; they do not count as completed mockup or application tests.

### Remaining Phase 01 decisions

Validate the numerical baseline and panel behavior on the first HDMI/control stand; validate the approved Lucide icon/contextual-action treatment, detailed device-panel layout and canvas gestures on native Windows. Dark theme and final supported minimum window size remain undecided. Record the outcome and update this file; do not replace the entire design direction for a local feature.

### Approved desktop title bar — 2026-10-16
Compact 48-logical-unit upper row: Russian File/Edit/View/Help menus, draggable title space and minimize/maximize/restore/close controls. Existing sidebar controls stay at workspace edges. View menu reuses panel visibility and camera actions; editing/persistence remain explicitly unavailable in this prototype. No navigation-history arrows until history exists. Native appearance observed in user screenshot at Windows 130%; behavior and other DPI remain unverified.

User correction: Windows title bar and minimize/maximize/restore/close must be system-provided (WindowDecorations.Full), not custom-drawn. Client menu row remains below the native title bar; custom caption/drag treatment above is superseded.
