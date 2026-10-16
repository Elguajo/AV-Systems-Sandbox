# Phase 00 task prompts

## Task prompts

### task-00-r1
Task: Обзор и согласование подробного плана Avalonia до разработки.
Status: IN PROGRESS
Freshness: CURRENT
Source: User request, summarized below.
Supersedes: NONE

#### Request
```text
Summary: Before implementation, write a detailed phased development plan using Progressive Context Kit. Download necessary development tools. The user selected Avalonia and asked to follow the repository's Start in 2 minutes guidance.
```

#### Prompt
```text
Review the canonical Phase 00 development plan with the user. Read PROJECT_BRIEF, ARCHITECTURE, ROADMAP and 00-planning. Check freshness against current files. Resolve user corrections and material assumptions about the first target platform, DWG depth, 3D inspection and license direction. Keep existing research. Do not create application source or execute future development phases until the user authorizes implementation. The acceptance boundary is a reviewed plan and recorded decisions, not a working app. Validate Progressive runtime and local links after changes.
```

#### Freshness check
2026-10-16: CURRENT. Пользователь продолжает обзор task-00-r1 и явно поручил исследовать практики DESIGN.md и Codex UI/UX перед переработкой документа. Это уточнение документации текущего планирования, а не разрешение кода. Roadmap сохраняет активную Phase 00; NEXT_SESSION указывает сюда. Противоречий с Brief/Architecture не обнаружено. Продолжать только незавершённую часть обзора; создание приложения и технические proof-of-concept не разрешены.

#### Current checkpoint
Согласованные продуктовые границы и дополнения сохранены. После изучения открытого формата Google Labs, официальных материалов и трёх скриншотов Codex переработан DESIGN.md: токены, контракт агента, состояния и R1–R8. Численные значения — проектный baseline, не извлечённые константы Codex; проверка макетов остаётся Phase 01. Остался gate начала разработки; Phase 00/task-00-r1 открыты, код приложения не создавался.

#### Outcome / evidence
2026-10-16: Пользователь поручил сохранить проект в https://github.com/Elguajo/AV-Systems-Sandbox. Проверены приватность, пустое состояние и доступ на запись; подготовлен первоначальный Git-снимок планирования под названием AV Systems Sandbox. Из коммита исключены .tools/, Python caches, compiled-context.md и пользовательское коммерческое предложение research/trilliant/. Проверка подготовленных 122 файлов не выявила проверяемых шаблонов секретов; Runtime audit PASS (0 errors, 1 warning: project-local code-review имеет приоритет), context_compile exit code 0. Разрешение ограничено сохранением проекта; Phase 00 и запрет начала разработки сохраняются.

2026-10-16: После переработки DESIGN.md локальная проверка ограниченного YAML mapping, ссылок токенов, порядка разделов, 27 контрастных пар, 4 локальных ссылок и R1–R8 — PASS. Google alpha CLI не установлен и не запускался. Runtime audit PASS (0 errors, 1 warning): обнаружены две версии code-review, project-local wins. context_compile успешен. Mockup/live UI/accessibility interaction tests не выполнялись.

2026-10-16: По уточнённому запросу сначала изучены открытый формат/спецификация DESIGN.md Google Labs, extraction guidance Stitch, официальные материалы OpenAI о настройках/навигации, W3C contrast и Avalonia styles; затем визуально просмотрены все три локальных скриншота. Evidence и ограничения сохранены в research/interface-study/design-md-codex-study.md. DESIGN.md переработан в структурированный baseline с YAML-токенами, правилами применения, состояниями компонентов, AV-взаимодействиями и R1–R8. Architecture/Phase 01 маршрутизируют UI-работу к нему. Макеты/приложение не создавались, visual approval не заявлен.

2026-10-16: По запросу пользователя создан корневой DESIGN.md как UI/UX-референс на основе предоставленных скриншотов Codex и обсуждения. Phase 01 ссылается на него; предпочтение визуального направления отделено от ещё не проверенных решений компоновки. Временные вложения не копировались. task-00-r1 остаётся CURRENT; это документация текущего планирования, не начало разработки.

2026-10-16: Пользователь согласовал четыре предложенных решения и поручил внести их. Добавлен VALIDATION_PLAN.md; Phase 02/11 и обзорный план ссылаются на него вместо исторического документа 12. В Architecture и Phase 03/05/09 закреплены сохранение начальных условий, recovery/unsaved changes, Reset перед изменением топологии и явное обновление версий профилей. Test machine и результаты экспериментов не выдуманы: выбор машины и измерения остаются задачами Phase 02. task-00-r1 CURRENT: дополнения относятся к обзору; код не разрешён и не создавался.

2026-10-16: Пользователь делегировал выбор необходимых библиотек и лицензионного направления агенту. Это не отменяет проверку условий и ограничения Brief на бесплатную самостоятельную сборку и открытые исходники; конкретная лицензия пока не выбрана. Обновлены Brief, обзор плана, Phase 12 и навигация. task-00-r1 CURRENT: осталось явное разрешение на начало разработки, исходный запрет кода не снят.

2026-10-16: Пользователь согласовал предложенный объём 3D: осмотр оборудования со всех сторон, выбор портов/кабелей, поиск второго конца, отображение состояний общей симуляции; корректные габариты и панели без фотореализма и редактирования соединений прямо в 3D. Обновлены Brief и Phase 06. task-00-r1 остаётся CURRENT; решение подтверждает границы плана, а не начало разработки.

2026-10-16: Пользователь согласовал DWG как импорт подложки/геометрии с единицами, слоями, блоками и отчётом потерь; редактирование исходного CAD и экспорт DWG исключены из первого выпуска. Brief и Phase 08 согласованы. Это решение о плане, а не свидетельство проверенного импортёра. task-00-r1 остаётся CURRENT: подтверждение соответствует текущему обзору и не разрешает код.

2026-10-16: Подтверждена первая платформа Windows x64; граница сохранена в Brief, обзорный план ссылается на него. macOS/Linux остаются целью без обязательства поддержки в первом выпуске. Решение не меняет применимость task-00-r1: CURRENT, продолжать только оставшийся обзор.

2026-10-16: При возобновлении Runtime audit PASS (0 errors, 0 warnings); context_compile завершён с exit code 0. Обзор последовательности не выявил причины переставлять фазы: feasibility 3D/DWG предшествует большому редактору; общая модель предшествует связанным видам. Решения пользователя по открытым границам ещё не получены; разрешения на код нет.

Установлены локальный SDK и шаблоны; Runtime подключён adoption-путём с dry-run. Runtime audit PASS (0 errors, 0 warnings), context_compile успешен. Оба результата зафиксированы в NEXT_SESSION.


