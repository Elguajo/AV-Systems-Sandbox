# AV Simulation Labs — расширение AV Systems Sandbox

Дата: 24.11.2026. Статус: проектирование; реализация и тесты приложения не выполнялись в рамках этого изменения. Канонический порядок и статус — [Roadmap](../.progressive/project/ROADMAP.md). Существующий C#/.NET/Avalonia desktop, DESIGN.md, общий 2D/3D проект, CAD и MCP-направление сохраняются. Phase 01 остаётся текущей. Это спецификация расширения, а не новая параллельная фаза и не разрешение обходить её native/UX gates.

## 1. Цель и границы

Учебная лаборатория по принципу Packet Tracer для AV-инженеров. Пользователь размещает виртуальные приборы, подключает конкретные порты, назначает IP/VLAN, маршрутизирует аудио/видео, наблюдает состояние и выясняет причину неисправности. Нужна общая событийная модель, а не набор независимых экранов с декоративными галочками.

Симуляция воспроизводит документированные правила на выбранном уровне точности; не исполняет прошивки, не реализует закрытый Dante wire protocol, не подключается к настоящему оборудованию, не обещает измеренную точность акустики, HDCP-криптографии или сетевого jitter. Модели производителей — учебные профили с явным перечнем поддержанных функций. Реальные логотипы, изображения, мануалы и чужие проекты не копировать в публичную сборку без проверки разрешений. Не добавлять React-приложение и не переносить HTML-демо в production: использовать текущие Avalonia controls, application commands, domain и simulation worker.

## 2. Интеграция с текущими фазами

| Фаза репозитория | Дополнение | Зависимость / критерий |
|---|---|---|
| 01 UX | После текущего native-review — проектировать device window, network properties, routing matrix, patch и signal trace в существующих токенах | Сценарий без подмены существующей приёмки; не начало реализации |
| 02 Feasibility | Проверить риски отображения крупных матриц и трассировки в существующем benchmark-подходе, если требуется | Не заменяет 3D/DWG feasibility |
| 03 Domain | Порты, сетевые интерфейсы, логические каналы, patch, subscription, версионирование | Один проект, стабильные id, round-trip |
| 04 Editor | Произвольные соединения, выбор физических портов/кабелей и инспектор | Undo/Redo, типы и независимая занятость |
| 05 Simulation | Универсальные события, виртуальное время, причины, базовый HDMI/control | Сначала существующий стенд; не переносить весь Dante в Phase 05 |
| 06–08 | Тот же проект в 3D, плане и DWG | Без отдельных копий аудио/сетевых состояний |
| 09 AV Models | AV-01 → AV-02 → AV-03; расширяемые модели сети, DSP, видео и контроля | Каждый срез отдельно проверяется |
| 10 Project Workflow | Learning labs, задания и оценка; существующий workflow спецификации | Переиспользует scenario engine |
| 11 Validation | Функциональные, отрицательные, нагрузочные проверки и границы точности | Измеренная проверка, не маркетинговое обещание |
| 12 Release | Только доказанные возможности, документация, лицензии | Не объявлять незавершённые расширения поддержанными |

Расширенные функции ниже — backlog с отдельной оценкой, не автоматическое увеличение обязательного объёма первого релиза.

## 3. Единая модель и уровни поведения

Концептуальные имена, не утверждённые C# API. DeviceProfile (версия, provenance, capability flags, limits); DeviceInstance (id, profile version, initial settings); PhysicalPort (connector, direction, medium, capacity, anchor); Cable (endpoint ids, type, state); NetworkInterface (port ids, MAC/IP, subnet, VLAN, role); MediaChannel (id, direction, format, owner interface or bus); ProcessingChannel (id, patch source, gain, mute); Subscription (Rx id → Tx id); OutputPatch (bus → Tx/analog out); RuntimeState (derived states); Scenario (initial conditions, faults, goals); Event (virtual time, sequence, cause, affected ids, state change).

Физическое соединение не равно сетевой достижимости, а достижимость не равна subscription или сигналу. Ethernet full duplex может переносить много TX/RX; один Rx в данной модели выбирает один Tx, один Tx может обслуживать несколько Rx в пределах flow/network capacity. Analog jack и Dante Rx не конкурируют за физический порт; они могут конкурировать за один внутренний processing channel. Назначение RX и наличие входного сигнала не гарантируют, что DSP выбрал этот RX.

| Уровень | Первый полезный срез | Расширение / ограничение |
|---|---|---|
| Physical | RJ45, Fiber, XLR, HDMI, RS-232, USB: совместимость, link, occupied, power | Не выводить совместимость из формы разъёма; PoE бюджет только с моделью |
| Networking | Static IP, subnet, VLAN access/trunk, DHCP lease, path, duplicate IP | Упрощённая модель L2/L3; без реального TCP/IP стека, STP/LAG позднее |
| AV Networking | Discovery, Tx/Rx, sample rate, subscription, flow capacity, PTP leader/follower | IGMP membership/querier timers, multicast per link, DSCP queues, AES67 отдельным профилем; не утверждать точный wire timing |
| Audio Processing | Patch, source presence, mix/matrix, gain, mute, abstract levels | EQ/filter and AEC behavioral model; реальные PCM/акустика только отдельным решением |
| Video Processing | Existing HDMI routing + EDID capabilities, resolution, HDCP compatibility state, AVoIP stream | Video Wall layout, scaling, bitrate; не реализовывать криптографию HDCP или декодер |
| AV Control | Abstract TCP/UDP connection, documented command subset, timeout, actual vs reported state | SSH/Telnet виртуальные sessions и SIS subset; без сетевого доступа, реальной auth или firmware |
| Diagnostics | Link down, IP conflict, VLAN mismatch, sample-rate mismatch, no patch, clock loss, flow exhaustion | Packet loss/latency/queue overload как детерминированные fault models |
| Reliability | Primary/Secondary isolated networks, fault and recovery | Only supported redundant endpoints; общий switch/PSU как common failure; не обещать real failover timing |

## 4. Simulation Engine

Использовать одно UI-independent событийное ядро, worker и snapshots/diffs по существующей архитектуре. Виртуальное время + монотонный sequence разрешают равновременные события. Обработчики меняют состояние и добавляют последующие события; ограничить циклы и количество событий, диагностировать loop, а не зависать. UI запрашивает команды через application layer; не вычисляет сигнал отдельно. Журнал различает configured, reachable, subscribed, clock-ready, signal present, muted и output; показывает причину и соответствующие id.

Последовательность диагностики: power/link → network path/discovery → clock/format → subscription/flow → patch → processing → output. Не считать пустой сигнал ошибкой сетевой подписки. Controller — конфигурационный клиент, не промежуточный медиасервер. Отключение Controller не должно удалять существующие маршруты. Топология и исходные настройки изменяются только до Start или после явного Reset, согласно текущему каноническому контракту. Fault injection — событие сценария, не скрытое редактирование проекта в Run/Pause. Разрешённые runtime-команды и patch changes моделировать отдельно от начальных настроек, Pause не двигает время, Step исполняет одно событие, Reset восстанавливает initial conditions.

Network model: путь проверяется по интерфейсам, линкам, VLAN и subnet. DHCP и IGMP querier — отдельные роли, не PTP leader. В простом L2 Dante-стенде без DDM нельзя объявлять cross-subnet routing автоматически доступным. Unicast allocation группирует совместимые каналы к получателю по ограничениям профиля; multicast передаёт один поток от TX, а нагрузка рассчитывается по каждому линку. Flow limits не равны channel limits. Не использовать универсальный лимит для всех устройств; при неизвестных данных указать synthetic training parameter. PTP и IGMP моделируются событиями с явно упрощёнными правилами, без заявления IEEE compliance. QoS, EEE и congestion — причины/параметры опыта, а не обещание точного hardware behavior.

## 5. UX в Avalonia

Использовать текущий Canvas, catalog/structure, device details, inspector и log; соблюдать DESIGN.md. В device window: Front/Rear, подписи разъёмов, отдельно вкладки Network / Input Patch / Output Patch / DSP / Status в зависимости от capability. Routing matrix: сверху Tx, слева Rx, группировка по device, фильтр, single-cell subscription, details/error tooltip, подтверждение замены, клавиатурная навигация; пустые ячейки не создают связи. Physical/Logical/Signal overlays показывают разные факты. 2D/3D/plan имеют общий selection и ids; не превращать виртуальные TX/RX в физические RJ45. Simulation toolbar Play/Pause/Step/Reset, trace выбранного сигнала, причина на узле и журнал. Учитывать большие матрицы, виртуализацию, доступность, DPI и текущие pan/zoom gestures.

## 6. Каталог: порядок и подтверждение

| Приоритет | Профиль | Поддержка первого среза |
|---|---|---|
| P0 | Generic managed switch, PC/controller, stage box, analog microphone, two-channel Dante receiver, speaker | Учебные параметры, явно synthetic |
| P0 | Yamaha DM3 (Dante variant) | 16 Dante RX/TX, 16 analog in, 8 analog out, 16 mono + 1 stereo + 2 FX return; учебный режим 16 mono. Не путать DM3 Standard без Dante. |
| P1 | Extron DMP 128 Plus AT | 48 Rx / 24 Tx; 12 main DSP channels с FlexInput, отдельные routing/mix возможности; уточнить variant-specific capabilities |
| P1 | Generic amplifier и DSP | Матрица, gain/mute, abstract output; не приписывать бренду не проверенные функции |
| P2 | Extron NAV E/D/NAVigator | Encoder, decoder, ties, management/OOB, multicast — после проверки конкретных моделей |
| P2 | Extron IPCP Pro / TLP | Command/feedback, ограниченный documented SIS subset для целевых устройств |
| P2 | Bosch DICENTIS APS2, iDesk, DSL, IN-TXO, Integrus | Отдельный профиль конференции, интерпретации и распределения аудио; уточнить точные SKU, питание и интерфейсы |
| P2 | K&F VIDA, Logitech Rally Bar/Tap IP/Extend, Woxcon, NovaStar | Исследовать точную модель, порты и ограничения до реализации; не присваивать guessed capabilities |

Каждый versioned profile фиксирует manufacturer/model/variant, source URL + section, checked date, capabilities and omitted behavior, physical port anchors, signal formats, limits, tests, image/license provenance. Generic profile допустим без заявления соответствия бренду. Unknown value остаётся unknown. Не использовать catalogue images как доказательство характеристик.

## 7. Вертикальные срезы и критерии

AV-01 — Dante practice: сначала условные profiles, затем подтверждённый DM3. Собрать stage box → switch → mixer → switch → 2-channel AVIO-like receiver → speakers. Local analog sources подключаются к микшеру. Внутри CH1–8 Analog, CH9–16 Dante. Output Patch назначает Stereo L/R на TX07/08; Rx01/02 подписаны. Обе стороны signal path видны. Controller может быть отключён. Раздельно проверять valid subscription, patch и сигнал. Не утверждать, что 16 mono channels — вся mixing capacity DM3.

AV-02 — Network: два switch и uplink, static/DHCP IP, VLAN path, discovery, PTP state, unicast/multicast, configurable flow limits, link traffic, IGMP membership/querier, latency budget. Отдельные primary/secondary networks. Для unsupported endpoints redundancy не считается гарантированной. Отдельные срезы IP/VLAN, flows, PTP, IGMP/QoS и redundancy с тестами. Базовый generic режим без DDM; AES67 только при проверенных совместимых параметрах.

AV-03 — DSP: входные patch, внутренние buses, crosspoint gain/mute, output patch, сигнал по цепи. DMP profile моделируется по отдельной схеме обработки, а не копией DM3. Уровни в абстрактной шкале либо явно определённой dBFS модели с headroom/clipping; не выдавать эти величины за измеренные SPL. EQ/AEC с объяснённым упрощением.

AV-04 — Video/control: развитие уже запланированного HDMI/control engine. Resolution/EDID/HDCP compatibility, encoder/decoder streams, video wall layout; commands, ack, timeout, control state. После проверки concrete profiles, не объявлять совместимость с фирменным ПО.

AV-05 — Learning Academy: сценарий содержит initial project, faults, goals, optional hints и machine-checkable predicates. Beginner: patch 8+8. Intermediate: исправить subscription/format/VLAN. Advanced: flow limits, multicast/querier, PTP, redundancy, multi-room topology. Оценка проверяет runtime state и цель, принимает альтернативные корректные схемы, показывает причинную цепочку; не начисляет баллы за случайные клики. Reset/replay повторяет опыт. Экзамены только после валидированных заданий.

## 8. Acceptance / regression matrix

| ID | Опыт | Ожидаемое |
|---|---|---|
| LAB-01 | Один Ethernet линк DM3, 16 Tx/Rx назначений в пределах model limits | Нет требования 32 физических кабелей |
| LAB-02 | Подписать Dante RX01 и подключить XLR01 | Оба доступны независимо |
| LAB-03 | 8 analog + 8 Dante → mono CH1–16 | 16 корректных patch, при наличии источников сигнал |
| LAB-04 | 16 analog + 16 Dante в 16 mono CH | Нельзя назначить 32 независимых источника на 16 mono; stereo/FX не выдавать за дополнительные mono |
| LAB-05 | Stereo TX07/08 → receiver RX01/02 | Сигнал L/R при корректном patch и активном выходе |
| LAB-06 | Удалить связь Controller, не ломая media path | Existing subscription продолжает работать |
| LAB-07 | Sample rate mismatch без SRC | Неуспешная подписка с объяснением |
| LAB-08 | Сеть и подписка исправны, patch отсутствует / mute | Нет требуемого сигнала; причина не network error |
| LAB-09 | VLAN mismatch, duplicate IP, unplugged link | Причины различимы; соседняя независимая ветвь сохраняется |
| LAB-10 | Flow capacity exhausted | Ошибка allocation даже при свободных channel ids |
| LAB-11 | One-to-many multicast, join/leave | Корректное число TX flows и per-link traffic в рамках модели |
| LAB-12 | Querier/clock fault | Детерминированное поведение согласно параметрам модели, роли не смешиваются |
| LAB-13 | Primary fails при независимой работоспособной Secondary | Сигнал сохраняется для поддержанных endpoints; shared failure не считается защищённым |
| LAB-14 | Pause/Step/Reset, fault injection, save/load | Воспроизводимость, отсутствие скрытого редактирования и runtime state в проекте |
| LAB-15 | EDID/HDCP incompatibility, control timeout | Различимые причины; не выдумывать ack |
| LAB-16 | Два корректных решения задания, одно с mute | Первые приняты; последнее отвергнуто при требовании signal present |
| LAB-17 | Повреждённые id/profile, неизвестный capability | Валидация без выполнения внешнего кода и без ложного успеха |

Тесты — domain/unit, deterministic scenario integration, UI interaction и round-trip; сопоставлять с фактически реализованными механизмами. Performance targets определяет VALIDATION_PLAN.md после baseline. До реализации не заявлять PASS; после реализации сохранять evidence.

## 9. Первичные источники

Проверены публичные HTML-страницы 24.11.2026. Они подтверждают указанные факты, но не являются полной спецификацией всех устройств.

- Yamaha DM3 General Specifications: https://manual.yamaha.com/pa/mixers/dm3/rm/en-US/7424474891.html — physical I/O, mixing capacity и Dante I/O.
- Yamaha Input Patch: https://manual.yamaha.com/pa/mixers/dm3/rm/en-US/6346126475.html — выбор input source.
- Yamaha Default IN/OUT Patches: https://manual.yamaha.com/pa/mixers/dm3/rm/en-US/7398974603.html — заводские назначения; не принуждать пользователя сохранять defaults.
- Extron DMP 128 Plus: https://www.extron.com/article/dmp128plusad — 48 Rx/24 Tx и FlexInput.
- Audinate Dante Controller: https://www.getdante.com/products/software-essentials/dante-controller/ — routing, clock and network diagnostics.
- Audinate Dante Flows training: https://www.getdante.com/resources/catalog/video-tutorials/dante-certification-level-2-chapter-09-dante-flows/
- Audinate Controller training: https://www.getdante.com/resources/catalog/video-tutorials/dante-certification-level-1-chapter-10-introduction-to-dante-controller/
- Audinate IGMP configuration: https://support.getdante.com/hc/en-gb/articles/6164509527327-Recommended-IGMP-snooping-configuration-for-Dante
- Audinate redundancy: https://support.getdante.com/hc/en-gb/articles/6530425472159-Setting-Primary-Secondary-redundant-networks

Остальные модели — кандидаты; точные источники и варианты должны быть проверены перед созданием соответствующего профиля.

## 10. Следующий безопасный шаг

Не начинать AV-01 code до закрытия действующего Phase 01 native/DPI и последующих prerequisites. При выборе соответствующей UX-задачи подготовить статические схемы Network → Routing → Patch → Signal Trace, придерживаясь DESIGN.md, и использовать workflow Progressive для записи acceptance/evidence. Не менять стек, не добавлять новые зависимости и не отмечать фазы завершёнными по этому документу.
