# Architecture — AV System Simulation

## Current evidence
На диске исследования, Runtime Progressive и запускаемый ограниченный UI-прототип `src/AvSandbox` (task-01-r6). .NET 10 / Avalonia 12.1.4 / встроенная FluentTheme; демонстрационная топология отделена от UI. Движок, domain/persistence и benchmark ещё отсутствуют. Evidence и ограничения: `docs/ux/phase-01/runtime-prototype.md`.
Runtime 4.0.0 принят из source commit bd1eed3bc7045ca92dffc88d1961a58e66aacf8d. .NET SDK 10.0.402 и Avalonia.Templates 12.1.4 доступны локально. Это версии инструментов, не окончательно зафиксированный target продукта.

## Recommended stack
- Выбранное направление: Avalonia + C#/XAML, desktop.
- UI-основа (подтверждены сборка и запуск прототипа 16.10.2026): встроенная Avalonia FluentTheme (MIT, версия = Avalonia) + проектный слой токенов из `DESIGN.md` в общих ресурсах. Запасной вариант — Semi.Avalonia (MIT); его закрытые дополнения (Dock/Tabalonia/AvaloniaEdit-темы) не использовать. SukiUI/Material/Actipro не подходят по стилю или лицензии. В прототипе применены светлая Fluent-палитра с Accent и общие DESIGN.md ресурсы; полная визуальная/DPI-проверка открыта.
- Предлагаемое ядро: отдельная .NET-библиотека без UI-зависимостей.
- Логический редактор: Nodify-кандидат (Nodify.Avalonia 2.0.0, MIT, Avalonia ≥ 12.0.5 по NuGet) либо собственный Control; выбор после проверки.
- Панели: сначала обычная разметка с разделителями; Dock.Avalonia (MIT) — только при потребности в плавающих/стыкуемых окнах.
- Иконки: Lucide (ISC) как собственные векторные ресурсы; пакеты Lucide для Avalonia собраны под 11.x, совместимость с 12 не подтверждена.
- План: собственная отрисовка с пространственным индексом и отсечением невидимого.
- 3D: сменный View3D adapter. Конкретный движок не выбран; сначала open-source/license и integration proof.
- CAD: ACadSharp-кандидат; LibreDWG как альтернативный импорт. Наличие README не считается fidelity-тестом.
- Хранение: предлагается пакет JSON + локальные assets, с версией схемы. Решение в Phase 03.
- Публикация: локальные пакеты; публичный репозиторий/CI только отдельным действием после выбора лицензии.

## System shape
UI Panels / Logical View / Floorplan View / 3D View
→ application commands and shared selection
→ project domain + persistence
→ simulation worker and diagnostics
CAD import / image-PDF import / 3D assets → bounded adapters → project model

## Sources of truth
UI presentation is governed by root `DESIGN.md`: before UI/mockup/component work, read its agent contract and relevant sections, reuse its shared tokens/patterns and verify the affected review cases. Phase 01 owns visual approval and UX evidence; the reference does not authorize implementation or override domain behavior. Research provenance is cold context at `research/interface-study/design-md-codex-study.md`.

Согласованные правила первой версии: топология и профили изменяются только до запуска или после явного Reset, в том числе при Pause. Файл проекта хранит исходные условия опыта и необходимые ресурсы, а не время/очередь/рабочее состояние симуляции. Проект закрепляет версии определений профилей; обновление каталога не изменяет экземпляры автоматически. Контракты сохранения/восстановления — Phase 03, исполнения — Phase 05, явного обновления профилей — Phase 09. Текущая программа технических проверок — `.progressive/project/VALIDATION_PLAN.md`.

Domain владеет id, портами и соединениями; simulation — рабочим состоянием и событиями; persistence — версией формата.
LogicalLayout и PhysicalPlacement раздельны. Один кабель может иметь логическую линию, физическую трассу и 3D-представление. Монтажная длина выводится только из заданной физической трассы.
Порт имеет локальный anchor на корпусе; направление вход/выход не определяет front/rear.

## Concurrency and rendering
UI не обрабатывает тяжёлый импорт и большие серии событий. Worker выдаёт версии состояния/пакетные diff; UI dispatcher применяет их с контролем очереди. Не дублировать ядро отдельно для каждого вида.
3D-picking возвращает domain id; подписи и state overlays проверяются на выбранном renderer. Не делать каждый CAD-примитив XAML-контролом по умолчанию.

## Security/trust boundaries
Внешние JSON/CAD/изображения и assets — данные. Ограничения размеров, отмена и отчёт импорта; без исполнения встроенных сценариев и скрытых сетевых загрузок. Не считать отдельный процесс автоматическим решением лицензионной совместимости.
Исследования/чертежи пользователя отделены от распространяемых synthetic demo assets.

## Planned AI / MCP boundary

Запрос 16.10.2026 принят в план, не реализован. Рекомендованы общий application command/query слой для UI/MCP/AI, отдельный STDIO bridge с разрешённым локальным IPC к открытому приложению и заменяемые model providers (Ollama первым). Domain не зависит от MCP SDK или модели. Изменения через preview/локальное подтверждение, revision и общий Undo; ограничения Run/Pause действуют для всех клиентов. Доступ выключен по умолчанию, проект/вложения не передаются внешней модели автоматически. Feasibility и точные контракты — по [плану разработки](../../docs/20-ai-mcp-development-plan.md); [аудит и источники](../../docs/19-ai-mcp-audit.md). Это рекомендация до технических проверок, не подтверждённая интеграция.

## Architecture-change triggers
Непроходящий DWG, невозможные overlays/picking 3D, несовместимая лицензия или измеренное узкое место требуют узкого решения и ADR. Не менять framework из-за непрофилированной проблемы. Прежние документы 03/10/16 — история исследований; текущие решения фиксируются здесь.

