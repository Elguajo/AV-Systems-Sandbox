# AI / MCP foundation — development specification

Дата: 2026-10-16. Статус: PLANNED, код и PoC не разрешены текущим ограничением. Это единый файл разработки расширения; порядок фаз принадлежит [ROADMAP](../.progressive/project/ROADMAP.md). Исследование и источники: [audit](19-ai-mcp-audit.md).

## Цель и первый срез

Уточнение пользователя 2026-10-16: реализация позже; главный приоритет — удобное и полноценное управление программой из Codex или Claude через MCP. Встроенный помощник/Ollama — независимое дополнительное направление, не условие готовности MCP. Read-only первый срез является этапом проверки, а не конечным объёмом интеграции.

Целевая полнота MCP: исследование и сборка проекта, добавление/настройка/удаление устройств, коммутация, логическая раскладка и физическое размещение, выбор объектов и навигация общих видов, управление симуляцией, чтение событий и диагностики, Undo/Redo, операции открытия/сохранения/импорта/экспорта. Включать операции по мере готовности соответствующих функций продукта через общий application API. Для удаления, Reset, файловых операций и передачи данных предусмотреть отдельные права и понятное подтверждение; полный доступ не означает обход ограничений или произвольное исполнение кода.

Критерий удобства конечной интеграции: пользователь формулирует задачу естественным языком в Codex/Claude; ассистент сам обнаруживает доступные возможности, получает необходимые IDs и состояния, составляет валидный пакет действий, показывает результат/ошибки и запрашивает только необходимые подтверждения. Ручное редактирование JSON, поиск IDs пользователем и клики по координатам не являются штатным способом управления. Каждый поддержанный сценарий проверяется отдельно в обоих клиентах. Расширенные операции за пределами первого среза требуют своих schemas, permissions и acceptance tests перед объявлением поддержки.

Пользователь разрешает ассистенту исследовать открытый AV-проект, получает объяснение неисправности и предложение исправления, видит diff, подтверждает его и может отменить через общий Undo. Два внешних клиента — Codex Desktop и Claude Desktop; встроенный локальный помощник — Ollama. Другие системы подключаются через проверяемые адаптеры, без изменений domain.

Первый срез: synthetic HDMI/control-стенд, чтение структуры и диагностики; затем одно предложение изменения соединения в режиме редактирования. AI не обязателен для запуска, сохранения или симуляции.

## Предлагаемые границы модулей

| Модуль | Ответственность |
|---|---|
| Application | Queries, commands, revision, валидация, Undo/Redo и общая политика доступа |
| Integration.Contracts | Версионированные DTO и schemas без Avalonia, MCP SDK и типов провайдеров |
| Integration.LocalBridge | Обнаружение разрешённой app session, локальный IPC, reconnect/disconnect |
| Integration.Mcp | Протокольное согласование, tools, преобразование ошибок, STDIO |
| Assistant | Выбор контекста, bounded tool loop, предложения, отмена и журнал |
| AI.Providers | Ollama native; позднее OpenAI-compatible и специальные API-адаптеры |
| Desktop | Разрешения, выбор проекта/провайдера, preview, подтверждение, revoke |

Имена — проектный эскиз, не созданные assemblies. Не строить plugin marketplace, multi-agent framework, RAG/vector database или автономный планировщик для первого среза.

## Контракт операций v1

Все запросы требуют разрешённую `sessionId` и `projectId`; ответы включают `schemaVersion`, `projectRevision`, ограниченный payload и correlation id. Пагинация имеет стабильный порядок и revision: при изменении snapshot клиент перечитывает данные. Состояние симуляции дополнительно несёт `simulationRunId` и `stateSequence`.

| Proposed tool | Вход сверх общего контекста | Результат / права |
|---|---|---|
| `get_project_summary` | — | Counts, capabilities, mode; read |
| `list_devices` | cursor, limit | Стабильные deviceId; read |
| `get_device_ports` | deviceId | portId, connector/signal/direction; read |
| `trace_signal` | portId | Фактическая цепочка и ограничения профилей; read |
| `get_diagnostics` | cursor, limit | Ограниченный snapshot событий, без raw files; read |
| `propose_changes` | expectedRevision, typed operations | proposalId, diff, warnings; propose |
| `apply_proposal` | proposalId, expectedRevision, requestId | Проверка локального подтверждения, атомарный commit; edit |

`apply_proposal` не принимает флаг `approved=true` от модели. Подтверждение создаётся в UI, привязано к session/project/revision/hash и однократно потребляется приложением. Повтор requestId возвращает сохранённый результат в пределах сессии; тот же requestId с другим payload отклоняется. После потери сессии не повторять запись автоматически: перечитать revision и показать неопределённый результат пользователю.

Сначала только `ConnectPorts` и `DisconnectCable` как типизированные операции. Весь пакет валидируется до commit; частичного изменения нет. Между preview и commit заново проверять режим симуляции, revision, права и существование IDs. Команда из AI проходит тот же путь, что UI. Одновременные изменения сериализуются; при конфликте — новый preview. Run/Pause запрещают изменение topology до явного Reset; AI сам Reset не выполняет.

Ошибки: `permission_denied`, `revision_conflict`, `invalid_id`, `invalid_connection`, `simulation_locked`, `application_not_running`, `session_expired`, `cancelled`, `timeout`, `provider_unavailable`, `unsupported_capability`. Структурированные domain errors возвращаются как tool errors; детали исключений, пути и секреты скрыты.

## Контракт провайдера и контекста

Провайдер сообщает проверенные capabilities: streaming, tool calls, structured output, cancellation и usage (может быть unknown). Конфигурация содержит provider type, endpoint, выбранную пользователем model и ссылку на секрет; ключи и история чата не входят в переносимый AV-проект.

Ollama — первый нативный адаптер. Модель выбирается из доступных; отсутствие tool support означает read-only текстовый режим без попытки исполнить произвольный JSON из текста. Loop исполняется приложением, имеет предлагаемые начальные лимиты 8 итераций, 60 секунд на запрос, 256 KiB на tool response и страницы до 100 записей; это отменяемые продуктовые бюджеты, требующие измерений, не факты API. Повтор записей по timeout запрещён. Разрыв stream не применяет незавершённое предложение.

OpenAI-compatible adapter — отдельная capability matrix, не обещание всех API. LM Studio — кандидат для второй проверки. OpenAI/Anthropic/Gemini native adapters — последующие отдельные задачи с актуальной документацией и тестами; Desktop-подписка не используется как неявный API credential.

По умолчанию разрешены только явно выбранные local endpoints. Удалённый endpoint требует явного включения и согласия на передачу данных; не следовать перенаправлению на другой origin с секретами. Не устанавливать runtime, не загружать веса и не читать конфиги других приложений автоматически. Windows secret store; диагностический журнал без prompts/attachments/keys по умолчанию, с ограничением размера и очисткой. Экспорт журнала — явное действие пользователя.

## План по зависимостям

- [ ] **AI-01 / Phase 01:** статические состояния «выключено», разрешение внешней сессии, состав контекста, local/cloud, preview, конфликт, revoke, недоступная модель. Не менять текущий UX-target этой задачей автоматически.
- [ ] **AI-02 / Phase 02, после разрешения кода:** проверить C# SDK и .NET target, STDIO handshake/tools/cancellation; Named Pipes ACL и привязку сессии; один bridge на клиента, две сессии к одному приложению; фиксировать точные версии и licenses. Только synthetic fixtures.
- [ ] **AI-03 / Phase 03:** command/query contracts, revision, atomic changes, Undo, schemas, права и сериализация. Secret/provider preferences отдельно от project persistence.
- [ ] **AI-04 / после Phase 04–05:** read-only MCP для реальных queries/diagnostics. Проверить Codex Desktop и Claude Desktop, пути с пробелами, restart и закрытие app. До этого tools диагностики не объявлять работающими.
- [ ] **AI-05 / после AI-04:** proposals и подтверждение в UI, атомарное применение, race/idempotency/Undo tests. Не расширять на Save/Import/Reset.
- [ ] **AI-06 / после AI-05:** Ollama assistant, выбранная tool-capable модель, context preview, bounded loop, cancellation и отказоустойчивость; приложение работает при выключенном Ollama.
- [ ] **AI-07 / Phase 11:** независимые smoke tests клиентов; второй provider LM Studio либо явно UNVERIFIED; privacy/security/reliability проверка; отключение сети и неисправный провайдер.
- [ ] **AI-08 / Phase 12:** инструкции подключения/отключения, конфигурационные примеры, version matrix и privacy notice. Проверить clean-machine Windows package; `.mcpb` только после отдельной упаковочной проверки. Не изменять глобальные настройки клиента автоматически.

## Приёмка и evidence

| Проверка | Наблюдаемое условие PASS |
|---|---|
| Client compatibility | Каждый Desktop отдельно: exact build/OS/transport, initialize, list/call tools, reconnect, error evidence |
| Shared state | Изменение из UI вызывает revision conflict старого proposal; оба клиента видят новый snapshot |
| Domain invariants | Неверные порты и режим Run/Pause не меняют ни topology, ни Undo stack |
| Confirmation | Подмена payload/revision/session и повтор подтверждения отклоняются |
| Atomicity / Undo | Ошибка второй операции оставляет весь пакет неприменённым; успешный пакет отменяется одним Undo |
| Duplicate / concurrency | Один requestId не выполняется дважды; конкурентные команды не теряют изменения |
| Session lifecycle | Revoke/закрытие проекта/смена пользователя немедленно запрещают доступ; второй instance не выбирается молча |
| Data boundary | Без согласия нет отправки проекта наружу; PDF/DWG/paths/secrets отсутствуют в output и логах |
| Hostile context | Инструкции в device label/tool output не обходят разрешения и preview |
| Provider failure | Timeout, malformed tool args, oversized output, lost stream и cancel не меняют проект |
| Offline operation | Редактор, save/load и симуляция работают без AI runtime и ключей |

Для каждого запуска сохранить fixture, точные версии, команду/шаги проверки, ожидаемый/полученный результат и PASS/FAIL/UNVERIFIED. Тесты протокола не заменяют проверку конкретного Desktop. Сейчас все runtime-критерии **UNVERIFIED**; выполнены только исследование и документирование.

## Решения перед реализацией

Направление рекомендовано: общий application API, STDIO bridge, локальный IPC, permissions в приложении, Ollama первым провайдером. Окончательный выбор SDK version/IPC framing/schema generation — по AI-02. Облачные API, remote MCP и внешние MCP-серверы внутри лаборатории требуют отдельных задач; они не являются необходимым условием первой основы.
