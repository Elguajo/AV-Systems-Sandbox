# Close, save failure and recovery

2026-10-16 · task-01-r4 · Static UX proposals; no real file operations.

Source contracts: [Phase 03](../../../../.progressive/phases/03-domain.md), [Architecture](../../../../.progressive/project/ARCHITECTURE.md) and [DESIGN.md](../../../../DESIGN.md). Phase 03 is not implemented; interface promises below are acceptance targets for future implementation, not observed persistence guarantees.

| Sheet | Static case |
|---|---|
| [Закрытие с изменениями](01-unsaved-close.png) · [SVG](01-unsaved-close.svg) | Сохранить / Не сохранять / Отмена. Начальный фокус на безопасной отмене. |
| [Ошибка сохранения](02-save-failed.png) · [SVG](02-save-failed.svg) | Отказ доступа; проект остаётся открыт, можно выбрать другую папку. |
| [Выбор восстановления](03-recovery-choice.png) · [SVG](03-recovery-choice.svg) | Копия восстановления / сохранённый файл / решить позже. |
| [Открытая копия](04-recovered-copy.png) · [SVG](04-recovered-copy.svg) | Отдельный несохранённый проект, исходный файл не заменён, новый опыт. |
| [Узкий вариант](05-narrow-recovery.png) · [SVG](05-narrow-recovery.svg) | Тот же выбор при 1024×640, без обрезанных действий. |

## Transition contract

| Trigger / action | Intended result |
|---|---|
| Close dirty configuration | Ask Save / Discard / Cancel; no implicit Reset or deletion. Scenario changes were made before simulation launch. |
| Cancel / Escape / dialog close | Cancel close request; retain project configuration, selection and simulation queue/time. Return focus to invoking control. |
| Save → picker cancelled | Retain dirty project and cancel close request. No new file is assumed. |
| Save pending | Show a local saving label, prevent duplicate writes/close; only offer cancellation if implementation can guarantee it safely. This state is specified here, not separately drawn. |
| Save succeeds | Complete the original close request only after confirmed write. Persist configuration/assets/initial conditions, not working simulation state. |
| Save fails | Keep dirty project open and last valid file intact. Abort pending close. Show actual error without inventing success. |
| Save copy as… after failure | Choose a different destination. Picker cancellation/failure keeps project open. Success keeps it open for inspection; closing is a fresh explicit action. |
| Do not save | Explicitly close and discard in-memory configuration edits; do not overwrite the last saved file. Recovery-copy cleanup policy remains a Phase 03 decision, not silently inferred. |
| Crash recovery found | Ask before opening a version. No automatic overwrite or destructive cleanup. |
| Recover copy | Validate candidate first; open as a separate dirty project. Save As asks for destination; existing-file replacement uses explicit confirmation. |
| Open saved | Validate saved file, open it as a new experiment; recovery candidate is retained under this proposal. |
| Decide later / Escape | Dismiss to start screen without opening/deleting either version; provide a discoverable return to recovery choice. That start-screen affordance is not drawn here. |
| Invalid/future/corrupt candidate | Show validation error and retain current project and source files. Recovery failure is specified here, not separately drawn; never silently replace current work. |

Keyboard focus is separate from primary-button emphasis. Enter activates the currently focused button; it must not bypass focus to invoke Discard. Modal dialogs keep input local; closing/Escape follows the cancellation row. Hover/pressed, progress and error/corrupt candidate permutations remain future implementation checks, not demonstrated interactions.

## Saved data versus experiment

An asterisk refers to changed project configuration. Running, pausing or stepping alone must not dirty the saved configuration. Cancelling a close retains the current running/paused experience; reopening any saved or recovery version creates a new experience from initial conditions. The recovered-copy sheet shows Ready, t=0.000 s, empty queue and HDMI 2 initial input. It does not restore an old queue or resume t=1.200 s.

Separate-copy recovery, retention on postponement and keeping the project open after an error-initiated Save As are conservative UX proposals. Phase 03 must define candidate validation, atomic write, retention/cleanup, version association and crash/disk-full tests. Autosave cadence, storage location and format extension are deliberately unspecified. The sheets use a single synthetic candidate, not actual filesystem discovery. No user file was written, replaced, deleted or recovered.

## Visual review

Five PNGs visually reviewed (4×1440×900, 1×1024×640). Labels and buttons fit; distinct recovery actions retain explanations at narrow size. Modal backdrop uses existing text color at 12% opacity, a local numeric choice because DESIGN.md prescribes dimming but has no backdrop-opacity token. It is not promoted into a reusable approved token. All other colors/type/spacing follow the baseline. Rendered 2× with downsampling, not a Windows DPI test. [Manifest](mockup-manifest.json) records text bounds.

R6 gains static save/discard/cancel, failed-save and recovery evidence; R7 narrow dialog and R8 drawn focus are reviewed. Real files, atomicity, cancellation, keyboard, accessibility, high contrast and scaling were not exercised; no runtime guarantees or Phase 01 completion claimed.
