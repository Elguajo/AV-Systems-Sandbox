# Инструменты разработки — состояние и установка

Проверено: 16.10.2026. Пользователь разрешил скачать необходимые инструменты. Установлены только подготовительные зависимости; приложение не создано.

Все команды и пути `.tools/` ниже отсчитываются от корня репозитория, не от папки `docs/`.

## Уже доступны и проверены
| Инструмент | Состояние | Назначение |
|---|---|---|
| Git | 2.56.0.windows.2, уже установлен | История и зависимости; origin: https://github.com/Elguajo/AV-Systems-Sandbox.git |
| VS Code | 1.142.0 x64, уже установлен | Редактор; платная IDE не нужна для CLI-сборки |
| Python | py сообщает 3.13.16; bundled Python также доступен | Проверки Progressive |
| Context7 | Доступен через текущие инструменты агента | Документация; использован в исследованиях |
| Progressive Runtime | 4.0.0, standalone | План, архитектура, фазы и handoff |

## Скачано и установлено локально
- .NET SDK 10.0.402: .tools/dotnet. Проверен через локальный dotnet --info.
- Avalonia.Templates 12.1.4: установлен успешно в локальном DOTNET_CLI_HOME .tools/dotnet-home.
- Framework Source: .tools/progressive-context-kit, commit bd1eed3bc7045ca92dffc88d1961a58e66aacf8d. Для существующей папки выполнен --adopt-existing сначала с --dry-run, затем установка Runtime. Исследования не заменялись.

Шаблоны — не приложение. dotnet new avalonia.app/mvvm не выполнялся. Зависимости Nodify, ACadSharp и 3D не устанавливались в product csproj, поскольку такого файла нет.

У первого запуска .NET был автоматический побочный эффект: создан стандартный ASP.NET Core development certificate. Команда доверия сертификату не выполнялась; для Avalonia он не требуется. Системный PATH и глобальные инструкции агента не менялись.

## Воспроизводимые команды
PowerShell, из папки проекта:

```powershell
$env:DOTNET_CLI_HOME = Join-Path $PWD '.tools/dotnet-home'
$env:NUGET_PACKAGES = Join-Path $PWD '.tools/nuget-packages'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
& './.tools/dotnet/dotnet.exe' --info
& './.tools/dotnet/dotnet.exe' new list avalonia

$env:PYTHONIOENCODING = 'utf-8'
py .progressive/tools/audit.py --root .
py .progressive/tools/context_compile.py --root . --output .progressive/compiled-context.md
```

Для повторной установки шаблонов из официального NuGet:
```powershell
& './.tools/dotnet/dotnet.exe' new install Avalonia.Templates@12.1.4
```

Официальные источники:
- https://dot.net/v1/dotnet-install.ps1
- https://docs.avaloniaui.net/docs/get-started/install-avalonia
- https://github.com/Elguajo/Progressive-Context-Kit#start-in-2-minutes

## Что понадобится при реализации, но пока не скачиваем
- NuGet-пакеты ядра UI/тестирования — после фиксации совместимых версий в фазе 02.
- Один выбранный открытый 3D renderer — после проверки лицензии и embedding.
- ACadSharp — в эксперименте DWG, не как заранее гарантированная поддержка.
- xUnit или другой .NET test runner и Avalonia headless — при создании тестовых проектов.
- CI runners/подписи/публичный репозиторий — на этапе релиза, без текущей настройки аккаунтов.
- C++ Build Tools/CMake — только если выбранный native renderer/CAD-адаптер действительно требует сборки C++.
- Blender — необязательно; понадобится, если будем создавать/оптимизировать собственные GLB. Не нужен для процедурных корпусов.

Serena/Semble/RTK/Superpowers/gstack — не обязательные зависимости сборки. Пока нет application-кода, их установка не даёт обоснованной пользы. В TOOLING_STATUS сохраняется отсутствие/отложенность и fallback, без заявления, что они уже установлены. Открытые документации покрывает доступный Context7.

## Сборочные границы
Локальный .NET SDK не прописан в системный PATH, поэтому обычный dotnet по-прежнему может сообщить, что SDK отсутствует. Использовать локальный путь выше. .tools с SDK/caches/source kit не входит в исходный код распространяемого приложения.
На Windows проверена только среда инструментов, не приложение; macOS/Linux build ещё не проверены.


## Portable setup — 2026-10-16

Latest onboarding: [dev-environment.md](dev-environment.md). Versions and the verified installer
source are in `eng/dev-tools.json`; setup/check/activation/migration scripts are committed under
`scripts/`. Large SDK/cache files live on the Windows profile drive (normally C:) with an ignored
`.tools` junction. Earlier physical `.tools` installation paths above are historical.
The local template registry is selected with `DOTNET_CLI_HOME`; querying the default registry
without this setting does not prove Avalonia templates are absent.
Project tooling checks are configured in `.github/workflows/project-tools.yml`; a successful local
audit is not a claim that GitHub Actions has already run successfully.
