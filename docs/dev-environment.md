# Development on another Windows device

Project sources, design assets, project Skills and the Progressive Runtime live in Git. SDKs,
package caches, virtual environments, account sessions and credentials stay on each device.
The supported bootstrap target is Windows x64; other platforms have not been verified.

## Start on a new device

Install [Git for Windows](https://git-scm.com/downloads/win) and
[Python 3.10+](https://www.python.org/downloads/windows/) with their command-line tools on PATH.
Sign in to GitHub separately if the repository requires it. Then open PowerShell:

```powershell
git clone https://github.com/Elguajo/AV-Systems-Sandbox.git
Set-Location AV-Systems-Sandbox
powershell -NoProfile -ExecutionPolicy Bypass -File ./scripts/Setup-Dev.ps1
. ./scripts/Enter-DevShell.ps1
dotnet --info
python .progressive/tools/context_compile.py
```

`-ExecutionPolicy Bypass` applies only to this process, not system/user policy. Inspect the
tracked scripts before running them. Downloads require internet; no administrator privileges
or permanent PATH changes are requested. Setup does not create an application or launch it.
The UI project, if present, is built separately:

```powershell
dotnet restore ./src/AvSandbox/AvSandbox.csproj
dotnet build ./src/AvSandbox/AvSandbox.csproj --no-restore
dotnet run --project ./src/AvSandbox/AvSandbox.csproj
```

These commands are onboarding instructions, not a claim that the current UI passed runtime tests.
Check the current Phase and `NEXT_SESSION.md` for actual implementation/verification status.
Before switching computers, commit/push the work you need; on the other device fetch/pull it
without discarding local changes.

## Where the large files go

Actual tool files live at `%LOCALAPPDATA%\AVSystemsSandbox\dev-tools` (normally on C:).
The ignored repository `.tools` directory is a Windows junction to that folder. This retains
existing commands while keeping downloads off the project drive. The location depends on the
device's Windows profile; if that profile is on another drive, LOCALAPPDATA follows it.
One shared cache supports clones of this project on the same device. Do not delete it while
another clone is using it. Project-owned sources must never be stored in this cache.

For an existing checkout with a real `.tools` folder:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File ./scripts/Move-ToolsToLocalCache.ps1
```

Migration copies all files, compares file counts and SHA256 contents, replaces `.tools` with
a junction, and removes the verified redundant copy on the project drive. It refuses to
overwrite an existing unrelated destination/link or leftover migration backup. Stop builds
and tool installations before migration; a copy/lock error leaves the original untouched or
retains the verified backup for recovery. The folder is already ignored by Git; no large-file
upload or Git LFS is needed for SDKs/caches.

## What setup reproduces

- SDK 10.0.402 and Avalonia templates 12.1.4, pinned in `eng/dev-tools.json`; SDK selection also
  uses `global.json`. Setup checks these pins agree. Application package versions belong in
  their project/lock files, not the template pin.
- A pinned official Microsoft installer, checked with SHA256 before execution. It downloads
  the selected SDK from Microsoft. The installer checksum is not a claim that a separate SDK
  archive checksum was implemented here.
- Repository-local .NET home and NuGet cache under the external tool folder, telemetry opt-out
  and suppression of the unnecessary ASP.NET development certificate on first use.
- A project Runtime audit. Repeat without installation using `Setup-Dev.ps1 -CheckOnly`.
- Optional isolated mockup rendering dependencies with `Setup-Dev.ps1 -WithMockups`.

The install-script approach is chosen for this removable, non-admin tool cache. Microsoft
generally recommends regular installers for persistent system-wide development installations.
See [Microsoft installer-script reference](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-install-script),
[SDK selection](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json),
[Avalonia installation](https://docs.avaloniaui.net/docs/get-started/install-avalonia) and
[versioned template installation](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-new-install).

## Mockup source files

SVG sheets under `docs/ux/phase-01` are editable sources and PNGs are committed previews.
No original machine's temporary drawing scripts or bundled Codex runtime is needed to render them:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File ./scripts/Setup-Dev.ps1 -WithMockups
& ./.tools/mockups-venv/Scripts/python.exe ./scripts/render-mockups.py ./docs/ux/phase-01 --output-dir ./.tools/render-check
```

The renderer supports only the primitives used in these sheets and fails on unsupported ones.
It uses Windows Segoe UI/Consolas; PNG text metrics may vary with the Windows font version.
This is not a Windows DPI or accessibility test. Files in the original output folders are not
overwritten by the example command.

## Agent tools and machine-specific connections

The `.agents/skills` and `.claude/skills` project Skills and `.progressive` Runtime are committed.
The optional source-framework revision is recorded in `eng/dev-tools.json`; a source checkout
is unnecessary for everyday development because the installed Runtime is already present.

The authoritative optional adapter list, official sources and fallbacks remain in
`.progressive/integrations/TOOL_REGISTRY.json` and `PROFILES.md`: Semble, Serena, RTK,
Superpowers, gstack, Context7 and conditional Spec Kit. They are not application dependencies;
bootstrap does not silently install them or edit global agent configuration. Probe availability
on each device before use. The existing `TOOLING_STATUS.json` is a dated observation from the
original machine, not proof that another machine has the same connectors.

Personal global Skills/plugins, Codex/Claude app installations, GitHub authentication, Context7
and other connector sessions are not automatically copied by Git. Configure/sign in on the new
device as needed; use the repository's documented fallback when an optional tool is absent.
Do not commit account tokens, complete user configuration directories or private customer PDFs/DWGs.
Chats are not repository state: resume from `AGENTS.md`, the compiled project context and the
active Phase-owned task record instead.


## Verification on the original device — 2026-10-16

- Source/cache migration copy: 6,630 files compared with SHA256 and stable file inventories.
  A concurrent cache update was detected operationally and copying was repeated before switching.
- A compiler helper held the old directory. It was stopped; no prototype windows were closed.
  The initial Move-Item attempt partially relocated files inside the ignored tool area. A complete
  verified copy was already on C:, and the final junction was created from that complete copy.
  The script now uses atomic Rename-Item to avoid repeating that partial-move failure mode.
- This packaged Codex installation virtualizes LOCALAPPDATA. The final junction uses its resolved
  physical C: path under the Codex package's LocalCache/Local/AVSystemsSandbox/dev-tools so it can
  also be used outside the original process. New devices resolve their own local path.
- Setup with mockup dependencies and CheckOnly both passed; isolated Pillow 12.3.0 installed.
- Portable renderer processed 28 SVG sheets; viewport text bounds checked. No pixel-identity,
  native DPI or application-usability claim.
- SDK through the C: cache: Release build of src/AvSandbox passed, zero warnings/errors.
- PowerShell parse, Python compile and diff-whitespace checks passed. Copy-verifier fixtures
  accepted matching content and rejected changed content/extra files.
- Runtime audit passed with two known warnings: duplicate code-review Skill routing and a soft
  default-context budget overrun. Neither is a failed app/runtime check.
- Not tested: a completely new physical device, a fresh full SDK download, macOS/Linux or
  authentication migration. GitHub Actions results must be checked separately after publication.

Local migration leftovers: `.tools-migration-backup` and `.tools-migration-remainder` on D:
are redundant retained copies/parts; `.tools` now points to the verified working C: cache.
Automatic approval review rejected deleting those two local backups (reported only as blocked
by policy). They are ignored by Git and were retained rather than bypassing that decision.
Inspect them and remove manually when convenient; do not remove the working `.tools` junction
or its C: target. A leftover migration-source marker in the cache parent is harmless metadata.


GitHub transfer check: snapshot `e389fc7` was pushed successfully to `origin/main`, cloned
back into a separate temporary directory, and its setup/check scripts passed using this
machine's C: cache. CheckOnly correctly reported missing local setup before the new clone's
junction was created. This is a real GitHub clone test, not a fresh physical-device or full
SDK-download test. The connector exposed no CI status entries, so no Actions success is claimed.
