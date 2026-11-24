# AV Simulation Labs — расширение AV Systems Sandbox

Дата: 24.11.2026. Статус: проектирование; реализация и тесты приложения не выполнялись в рамках этого изменения. Канонический порядок и статус — [Roadmap](../.progressive/project/ROADMAP.md). Существующий C#/.NET/Avalonia desktop, DESIGN.md, общий 2D/3D проект, CAD и MCP-направление сохраняются. Phase 01 остаётся текущей. Это спецификация расширения, а не новая параллельная фаза и не разрешение обходить её native/UX gates.

## 1. Цель и границы

Цель — практиковать сборку, настройку и поиск неисправностей разных AV-систем на ноутбуке, когда нет доступа к реальному оборудованию. В основном режиме пользователь начинает с пустого проекта, сам выбирает приборы и решает, как соединить и настроить их. Готовый учебный стенд можно открыть, отладить и переделать под свою задачу в том же редакторе. [Project Brief](../.progressive/project/PROJECT_BRIEF.md).

Cisco Packet Tracer задаёт подход к эксперименту: собрать стенд, запустить виртуальное время, внести неисправность и пройти по цепочке событий. FigJam и другие whiteboard-приложения задают ориентир для холста: свободное размещение, плавные панорамирование и масштабирование, множественное выделение, группы и подписи. Dante Controller и Extron DSP Configurator — ориентиры для специализированных представлений: матрицы подписок, назначения входов и выходов, микшера и диагностики. Рабочие операции используют единый проект и событийную модель. [Архитектура](../.progressive/project/ARCHITECTURE.md) · [Дизайн интерфейса](../DESIGN.md).

Симуляция воспроизводит документированные правила на выбранном уровне точности; не исполняет прошивки, не реализует закрытый Dante wire protocol, не подключается к настоящему оборудованию, не обещает измеренную точность акустики, HDCP-криптографии или сетевого jitter. Модели производителей — учебные профили с явным перечнем поддержанных функций. Реальные логотипы, изображения, мануалы и чужие проекты не копировать в публичную сборку без проверки разрешений. Не добавлять React-приложение и не переносить HTML-демо в production: использовать текущие Avalonia controls, application commands, domain и simulation worker.

## 2. План реализации по фазам

| Фаза репозитория | Результат | Как проверить |
|---|---|---|
| 01 UX | Завершить текущую нативную приёмку и визуальную сверку. На макетах согласовать путь от панели устройства и подключения двух концов до диагностики. | Проследить сценарий на HDMI/control-примере. Отдельно записать результаты проверок ввода, фокуса, Windows DPI и нативного PDF-экспорта. |
| 02 Feasibility | Проверить отзывчивость холста, выбор близких портов, отображение кабелей, anchors и picking в 3D, импорт DWG. При необходимости измерить отображение крупной матрицы и трассировки сигнала. | Замерить сценарии по Validation Plan на Windows x64 и зафиксировать доказательства выбора технического пути. |
| 03 Domain | Ввести общую модель проекта, панели и расположение портов, кабели, команды с Undo/Redo и версионированное сохранение. Заложить самостоятельные идентификаторы сетевых интерфейсов, логических каналов и назначений. | Сохранить и снова открыть стенд. Сверить устройства, версии профилей, типы кабелей, оба конца и начальные настройки. |
| 04 Editor | Сборка с пустого проекта на бесконечном холсте. Быстрый эскиз из блоков и подписанных линий с последующим уточнением моделей и портов. Точная коммутация на схеме и на панелях устройств. | Собрать черновик переговорной, сохранить и уточнить его без повторной отрисовки. На HDMI/control-стенде проверить совместимость, переход ко второму концу, переподключение, Undo/Redo и сохранность привязок при перемещении. |
| 05 Simulation | Запустить на собранном стенде HDMI и управление. Показать ход событий, путь сигнала, состояния устройств и причины отказа. | На двух выходах HDMI внести обрыв одной ветви. Инспектор и журнал показывают точку отказа, вторая ветвь сохраняет сигнал. Pause, Step и Reset позволяют повторить опыт. |
| 06–08 | Показать тот же стенд в 3D, на плане помещения и на подложке DWG. В 3D предусмотреть осмотр панелей и выбор порта, на плане — физические трассы. | Найти те же устройства и оба конца кабеля во всех видах. Сверить размещение, выделение и состояние. Проверить импорт и отчёт потерь DWG. |
| 09 AV Models | Сначала AV-01 с смешанными Analog/Dante-входами и стереовыходом. Затем расширять сетевые модели, DSP, AV over IP и управление по AV-02–AV-04, добавляя проверенные профили. | Проверять каждый срез отдельными сценариями из матрицы LAB‑01–LAB‑17 по мере появления соответствующих возможностей. |
| 10 Project Workflow | Добавить практические задания после появления проверенных моделей: начальный проект, внесение неисправностей, подсказки, критерии достижения цели и прогресс. | Принять разные рабочие решения и объяснить, почему схема с отсутствующим сигналом не прошла. Воспроизвести упражнение через Reset. |
| 11–12 Validation / Release | Проверить функциональность, отрицательные случаи, производительность и заявленные конфигурации Windows. Подготовить релиз с описанием возможностей профилей и известных ограничений. | Связать каждое заявление о поддержке с тестом, измерением или наблюдением. Проверить лицензии и воспроизводимую сборку. |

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

### Быстрый эскиз подключения

Рабочий сценарий из обсуждения 24.11.2026 — перенести на холст действия, которые AV-инженер быстро делает на бумаге. Из примеров берём три типовых задачи: звуковой тракт от микрофонов через DSP и усиление, переговорную с видеобаром и передачей HDMI по сети, видеостену с AV-over-IP декодерами и процессором LED. Названия, направления и совместимость конкретных моделей уточняются при детализации.

1. С пустого холста добавить блоки с подписями «Ноутбук», «Дисплей», «Видеобар», «Коммутатор» или выбрать известное устройство из каталога. Разместить блоки по помещениям или по ходу сигнала.
2. Соединить блоки и подписать линии, например `HDMI`, `USB-C`, `Cat6A`, `XLR` или `Fiber`. Номер порта и точная модель могут оставаться неизвестными. Пометку вроде `Dante` можно добавить к линии отдельно от маркировки кабеля.
3. Сохранить эскиз и продолжить на том же холсте. Заменить условный блок выбранным профилем, открыть панель и назначить точные концы. Сохраняются раскладка, подписи и уже принятые решения. Уточнение модели требует явного выбора или проверки портов.

Проверка Phase 04 — набросать переговорную с ноутбуком, дисплеем, видеобаром, коммутатором и парой AV-over-IP устройств, оставив часть портов открытой. Сохранить и снова открыть, добавить точные порты одной ветви и проверить, что остальные линии по-прежнему отмечены как черновые. Симуляция использует только валидные соединения, а инспектор показывает недостающие назначения. Оценить удобство по наблюдаемому времени до первого читаемого эскиза и количеству обязательных действий до первой линии.

### Практика физической коммутации

1. Перетащить оборудование из каталога на холст, расположить по помещениям или группам и открыть переднюю или заднюю панель нужного устройства. Видны подписи разъёмов и их состояние, включая свободные и занятые порты.
2. Выбрать тип кабеля и подключить первый конец к разъёму. Выбрать второй разъём на том же холсте через панель другого устройства или подписанный порт на схеме. Пока выбран один конец, пользователь может перейти к другому прибору или отменить действие. Для плотных панелей те же порты доступны в списке и с клавиатуры.
3. При наведении или выборе показать точный порт и совместимость. При отказе указать причину, например несовместимый разъём, неподходящее семейство сигнала или занятый порт. Переподключение выполняется явным действием. Кабель на схеме и на панелях ссылается на одни и те же два порта.
4. По кабелю перейти ко второму концу, отсоединить его или перенести в другой порт в режиме редактирования. Для опыта с работающим стендом внести отказ связи как событие сценария. Инспектор и журнал показывают последствия этого события. Reset возвращает исходные условия.
5. Настроить устройство в контекстном окне, запустить проект и проследить сигнал по цепочке. На Dante-стенде XLR соединяет микрофон со стейджбоксом, Ethernet соединяет сетевые устройства через коммутатор, а подписки и назначения каналов задаются в соответствующих представлениях. В диагностике отдельно видны физическая связь, сетевой путь, подписка, назначение канала и выходной сигнал.

### Управление холстом и перетаскивание

Уточнение от 24.11.2026. Пользователь отметил проблемы с управлением и перетаскиванием на текущем холсте. Ориентиры по ощущению от работы — Blender Node Editor для навигации и действий с узлами, LZ Cable Planner для подписанных портов, ведения кабеля и просмотра его концов. [Blender Manual](https://docs.blender.org/manual/en/5.2/interface/controls/nodes/node_editors.html) · [Наблюдения по LZ](08-interface-study.md#2-lz-наблюдения-в-работающей-локальной-сборке) · [Исследование редакторов](../research/interface-study/node-editor-ux-study.md).

| Действие | Ожидаемое поведение |
|---|---|
| Панорамирование и масштабирование | Средняя кнопка и Space с перетаскиванием перемещают камеру. Колесо масштабирует вокруг указателя. Есть команды «Весь стенд» и «К выбранному». Навигация сохраняет схему, фильтры и выделение. Space активирует сфокусированную кнопку вне области жеста. |
| Выбор и перемещение устройств | Щелчок выбирает карточку. Захват заголовка перемещает устройство, а его порты и концы кабелей движутся вместе с ним. Рамка выделения позволяет перемещать несколько устройств. Подтверждённое перемещение — одно действие Undo/Redo. |
| Перетаскивание кабеля | Жест начинается на порту. До отпускания видны предварительная линия, предполагаемый разъём и причина отказа. Порт сохраняет область попадания 24×24 экранных логических единицы при масштабировании. При тесных целях доступен выбор в списке портов. |
| Подтверждение и отмена | Совместимая видимая цель принимает кабель. Escape, потеря захвата, отпускание за границей холста или над карточкой без порта сохраняют исходное соединение. При переносе на пустой фон интерфейс заранее показывает, что отпускание отключит кабель. Отключение можно отменить. |
| Чтение и прокладка | Подписи и оба конца выбранного кабеля видны. Линия обходит посторонние карточки, а ручные изгибы меняют её вид на схеме. Переход ко второму концу раскрывает точный порт. |

В аудите прототипа Avalonia Headless уже воспроизведены переподключение к порту за краем холста, удаление C02 при отпускании над иллюстрацией ноутбука и сжатие области порта с 24×24 до 8,4×8,4 при масштабе 35%. Проверки исправлений должны сверять исходные `cableId`, оба `portId` и состояние Undo после отмены. Отдельно проверяются камера и фокус после закрытия панели устройства и смены вида. Свободное перемещение оборудования и групп относится к продуктовому редактору Phase 04. [Обработка перетаскивания](../src/AvSandbox/WiringInteraction.cs) · [Правила холста](../DESIGN.md#canvas-ports-and-cables).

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

## 10. Ближайший шаг

В текущем Avalonia-прототипе есть демонстрационный HDMI/control-стенд, ручная коммутация портов на схеме, камера холста и PDF-экспорт. Следующее действие на активной Phase 01 — продолжить нативную приёмку `task-01-r19`. В открытом объёме остаются нативный диалог и экспорт PDF в обоих режимах изображений, клавиатурное управление, проверка масштабов Windows и визуальная приёмка. [Точка продолжения](../.progressive/project/NEXT_SESSION.md) · [Наблюдения на Windows](ux/phase-01/runtime-prototype.md#native-checkpoint--2026-11-24).

Продуктовая коммутация на панелях начинается в Phase 04 после общей модели и сохранения. Первый работающий цикл сборки, запуска и диагностики проверяется на HDMI/control в Phase 05. AV-01 выполняется в Phase 09 после предусмотренных дорожной картой зависимостей. [Roadmap](../.progressive/project/ROADMAP.md).
