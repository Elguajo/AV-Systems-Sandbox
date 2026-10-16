# Windows UI prototype — 2026-10-16

Status: RUNNABLE / native verification incomplete. Task: task-01-r6.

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
Generated headless images: `artifacts/ui-checks/`. These are synthetic layout evidence, not native Windows DPI screenshots. They have not received a completed visual QA pass.

## Delivered
Built-in FluentTheme with shared DESIGN.md semantic brush, typography, spacing and radius resources; no additional UI library. Catalog/structure, central diagram, contextual inspector, modeless detailed device-port window and collapsible educational log. Time controls explicitly disabled because no engine exists. Plan/3D show unavailability and preserve selection.

Synthetic fixture is isolated in `src/AvSandbox/Demo/DemoStand.cs`: five devices, nine ports, C01–C04 from the existing HDMI/control walkthrough. Device, individual port and cable selection, full endpoint names/IDs, occupied/free labels and navigation. Narrow layout replaces the catalog with the requested inspector; scrollable diagram preserves access to all objects. Ports remain standard Fluent buttons for keyboard access; lines are AV-specific presentation geometry.

No simulation, project editing, connect/undo, save/load, CAD, 3D engine or AI/MCP. Catalog entries locate existing demo instances rather than placing new devices. Conditions from the storyboard are explicitly hypothetical; actual signals/feedback remain unknown. No real hardware compatibility claim. View selection has a heading; final selected-tab treatment remains a visual refinement. Sidebar resizing, pan/zoom and final gestures are not implemented. Fixed card/route geometry is prototype-only; detailed panel is a port list, not a realistic device chassis. DESIGN resources are available globally; some layout metrics still use the corresponding numerical defaults in C#.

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

Run the app above and exercise these checks on Windows. Headless checks cannot prove native keyboard routing or DPI behavior. Phase 01 and task-01-r6 remain IN PROGRESS; Phase 02 renderer/CAD feasibility remains planned. This report is not a phase completion record.
