# AV Simulation & Learning Labs — предложение расширения

Статус: proposed, 24.11.2026. Это change request к существующему Progressive Context Kit, не новый параллельный Roadmap и не evidence реализации. Активная Phase 01 и её native/DPI gates сохраняются. Первый HDMI/control-стенд остаётся обязательным. Продукт остаётся desktop Avalonia/C#, Windows x64 first, с общей моделью 2D/плана/3D, CAD/DWG и локальными проектами. AI/MCP — отдельное расширение. Внешние устройства, SDK и фирменные прошивки не подключаются.

## Цель и границы

Развить AV Systems Sandbox как учебную лабораторию уровня концепции Cisco Packet Tracer: пользователь собирает произвольную AV-топологию, настраивает виртуальные устройства, запускает детерминированный опыт, наблюдает причину отсутствия сигнала, исправляет конфигурацию и проверяет результат. Первое расширение после базового HDMI/control-стенда — Dante-подобный Audio over IP lab. Это поведенческая модель, не лицензированная реализация Dante, не захват/передача реальных пакетов и не копия оригинальных UI/прошивок.

## Сопоставление с действующими фазами

Канонический порядок: [Roadmap](../.progressive/project/ROADMAP.md). Ни одна фаза этим предложением не закрывается и не переименовывается.

| Идея | Существующая фаза | Предлагаемое дополнение |
|---|---|---|
| Dante Simulator | 01, 03, 05, 09 | UX сценарий, независимые сущности сетевых каналов, общий engine и полноценный учебный стенд |
| Topology Builder | 03–04 | Типизированные порты и кабели, drag/drop, явный выбор endpoints, Undo/Redo |
| Network Engine | 03, 05, 09 | Ethernet/IP baseline, затем VLAN, DHCP, multicast, PTP, QoS и diagnostics |
| DSP Simulator | 09 | Input/Output Patch, gain, mute, matrix, учебные уровни, ограниченные EQ/AEC |
| Video over IP | 05, 09 | HDMI baseline, encoder/decoder, stream subscription, EDID/HDCP и layout |
| AV Control | 05, 09 | RS232/TCP/UDP, модель команд/ответов/SIS, позднее SSH/Telnet session behavior |
| Learning Academy | 09–11 | Fixtures, fault injection, цели, подсказки, grading и regression tests |

Phase 01: предложить отдельный статический сценарий Dante Routing + Input Patch + неисправность VLAN/patch; сохранить UX contract и DESIGN.md (правила темы, selection, native QA). Не расширять функциональный код текущего прототипа.
Phase 02: не вытеснять существующие feasibility 3D/DWG; после разрешения проверить малый детерминированный .NET graph fixture, без новых обязательных зависимостей.
Phase 03: уточнить контракт модели, стабильные IDs, versioned profiles и формат; не хранить runtime state.
Phase 04: редактор кабелей и портов на общей модели, инспектор интерфейсов; логические subscriptions не рисовать как физические кабели.
Phase 05: сохранить HDMI/control acceptance; вынести повторно используемые события power/link/path/command, reason codes и virtual clock. Ethernet baseline достаточен для первоначального IP-control стенда.
Phase 06–08: без изменения целей, 3D и floorplan используют те же IDs, CAD — текущие ограничения.
Phase 09: выполнять work packages AV-09-A…G ниже последовательно, с тестами. Phase 10: импорт BOQ и реальная учебная топология с документированными допущениями; Phase 11: regression, platform, deterministic load tests; Phase 12: документация, disclaimer, offline examples, license review.

## Предлагаемые границы домена / engine

- DeviceProfile(version, capabilities, port definitions, source provenance, fidelity); DeviceInstance(profileVersion, id, configuration); PhysicalPort(id, connector, medium, direction, signalFamily, panelAnchor); Cable(id, A, B, type, physicalRoute). Один физический port не принимает два кабеля без подходящей модели.
- NetworkInterface(portId, MAC, IP/prefix, mode, VLAN config); Ethernet switch ports/access/trunk; отслеживать L2 domain и путь. Не считать одинаковую подсеть достаточной при разных VLAN. IP routing отдельно от Ethernet. Контрольные интерфейсы отделены от media, если профиль это требует.
- MediaChannel(id, deviceId, direction TX/RX, protocol, format); ProcessingChannel(id, source selection, gain, mute); InputPatch(source → processing), OutputPatch(bus → TX/analog output); Subscription(TX → RX); Flow(grouped channels, source/dest, transport, limits). PhysicalPort != MediaChannel != ProcessingChannel != Flow. RX имеет не больше одной активной подписки; TX может fan out с учётом лимитов; Input Patch не должен резервировать физический connector по номеру Dante RX.
- DeviceConfig и InitialConditions сохраняются; RuntimeSnapshot, virtual time, queue, signal levels/paths, active leader и diagnostics вычисляются заново. Commands следуют действующим правилам Run/Pause/Reset; изменение topology только до Start/после явного Reset, отказ во время запуска — отдельное виртуальное fault event.
- Headless C# library без Avalonia; единый event queue с устойчивым порядком (time, sequence), seeded fault injection; UI получает snapshots/diffs. Никакого второго engine для схемы/3D/academy. Ошибка должна объясняться структурированным reason code и цепочкой causal event IDs.
- Уровни достоверности: connector-only / rule-based / validated scenario. Unsupported/unknown не превращать в OK. Не делать модель реального устройства по одному фото.

## Work packages и проверяемые результаты (Phase 09 proposal)

### AV-09-A: Network foundation
RJ45 Ethernet, fiber uplinks (совместимый transceiver/medium), IP/MAC/subnet, DHCP lease/static/link-local по поддерживаемому профилю, VLAN access/trunk, link speed и path reachability. Switch не раздаёт IP автоматически; DHCP отдельно. ARP/ICMP — упрощённые диагностические события. Не обещать полный TCP/IP stack.
Acceptance: два endpoint связаны через два switch; неверный VLAN/нет DHCP/обрыв дают разные причины; отключённая ветвь не нарушает независимую; одинаковый IP collision диагностируется. Reset/replay повторяемы.

### AV-09-B: Dante-like routing
Discovery view, TX/RX matrix, subscription, sample-rate compatibility, network status, source/receiver availability, one-to-many flows с profile-specific пределами. Отдельная успешная подписка и наличие ненулевого аудиосигнала. Flow packing и bandwidth считаются только по явно заявленной учебной модели; не задавать одинаковые vendor limits для всех.
Acceptance: Stage Box → switch → mixer, TX07/TX08 mixer → 2ch output adapter → speakers; один LAN несёт оба направления. Отключение GUI controller не прерывает настроенный поток (если PC не источник и сеть не изменена). Rate mismatch, flow limit и mute различаются. Routes сохраняются как исходная конфигурация, а не runtime health.

### AV-09-C: Audio processing
Analog in/out, mic/line compatibility, Dante RX/TX, USB audio, patch matrix, gain/mute, stereo/mix buses, abstract level/status. Gain — в dB, mute распространяется по фактическому signal path; EQ/AEC первоначально только функционально описанные параметры с пометкой unsupported audio fidelity, без обещания точной DSP или акустики. Реальный audio rendering — отдельное решение.
Acceptance: 16 mono strips независимо назначаются аналоговым/Dante/USB источникам; переключение patch заменяет источник strip, но не кабель. 16 analog + 16 Dante физически доступны; не отображать 32 mono processing strips. Отдельно stereo/FX return capabilities; не представлять их как дополнительные универсальные mono strips.

### AV-09-D: Network diagnostics & reliability
PTP clock domains, abstract leader election/sync, latency budget and late packets, IGMP snooping/querier membership, unicast vs multicast replication, QoS/queue policy, link utilization, EEE-related fault scenario только как документированная модель. PTP leader, DHCP server и IGMP querier — независимые роли. Multicast membership per VLAN; не моделировать IGMP как обязательный для всех unicast соединений. AES67 — отдельный interoperability fixture после проверки profile format/clock support, не полная совместимость. Primary/Secondary redundant networks vs switched/daisy-chain port mode; независимые network paths, duplicate media concept, failover events, no link bridging. Single-port device не становится redundant.
Acceptance: rate/clock/latency/path/flow failures имеют отдельные коды; один multicast flow к нескольким receiver моделирует per-link replication; primary failure в реально раздельной topology не прерывает поддерживаемую redundant ветвь; общая точка отказа выявляется. Модель не заявляет аппаратные гарантии latency/failover.

### AV-09-E: Video
HDMI resolution/EDID/HDCP capability/negotiation/status (без криптографии), encoder/decoder stream, multicast bandwidth, video wall layout и input/output mapping, display state. AV-over-IP video не объявлять Dante-compatible автоматически. NAV и Woxcon только отдельные документированные профили.
Acceptance: два source/две зоны, смена route, mismatch разрешения/HDCP capability, отказ uplink; объяснение на affected branch; layout не изменяет физические endpoints.

### AV-09-F: Control
RS-232 framing/baud mismatch, virtual TCP/UDP endpoints, command/reply/timeout, supported SIS subset по документации конкретной модели; SSH/Telnet — учебные session states и разрешённые виртуальные команды, без real sockets, credentials, external access. Controller belief не равно actual device state.
Acceptance: корректная команда меняет input/mute; неправильный port/baud/command/timeout дают разные причины; feedback не выдумывается; pause/step/reset соответствуют общему engine.

### AV-09-G: Learning Academy
Versioned lab fixture: initial topology/config, allowed commands, deterministic fault events, objective predicates, hints, rubric. Free sandbox, guided lab, troubleshooting mode; score на основе computed outcomes, а не заранее заданных кликов. Экзамены — сценарии, не официальная сертификация.
Acceptance: один lab загружается без ручного JSON, ошибки воспроизводимы, цель проверяется независимо от последовательности корректных действий; сброс восстанавливает исходное состояние; hints объясняют слой проблемы.

## Virtual device library (приоритеты, не утверждённый комплект)

| Priority | Profile | Что моделировать |
|---|---|---|
| P0 | Generic managed switch, laptop/controller, generic stage box, microphone, speaker, 2ch analog output adapter | Ethernet, media endpoints, port occupancy, basic discovery and path |
| P0 | Yamaha DM3 with Dante (not Standard) | 16 analog inputs, 8 outputs, Dante 16 RX/16 TX, USB 18/18; 16 mono + stereo + FX processing, patch, supported rate options |
| P1 | Extron DMP 128 Plus AT | 48 network RX/24 TX, 12 analog inputs/8 outputs; separate AT/EXP and DSP routing capabilities by variant; do not treat four AT switch ports as independent redundant networks |
| P1 | Generic Dante amplifier, VIDA exact variant TBD, Bosch DICENTIS | Model-by-model capability research; basic audio route then control |
| P2 | Extron NAV encoder/decoder/NAVigator, Woxcon video wall processor | Documented streams, ports and routing; no real firmware |
| P2 | Extron IPCP/TLP, Logitech Rally Bar/Tap IP | Virtual control/config/status; vendor-specific capabilities only after evidence |

Each branded profile needs manufacturer URL, exact model/variant, document revision, verified physical connectors and logical capacities, known unsupported behavior, license/provenance for artwork, sample fixture and tests. Missing specs remain unknown. Prefer generic profiles until exact hardware data is available. Existing vector artwork/3D anchors convention stays.

## Initial lab: 8 Analog + 8 Dante

Topology: 8 local mics → mixer Analog 1–8; 8 sources → generic stage box → managed switch → mixer Dante Primary; mixer Dante TX07/08 → switch → 2ch receiver → powered speakers. Controller PC configures subscriptions and is not on the audio path. Generic stage box supports selected common sample rate.

1. Create RX1–8 subscriptions to stage box TX1–8.
2. Patch CH01–08 to Analog1–8, CH09–16 to Dante RX1–8.
3. Assign stereo bus to TX07/08, receiver 1/2 to TX07/08.
4. Verify 16 main processing strips and both active output paths.
5. Challenge: connect another analog source to free Analog9 while Dante RX9 is subscribed (optionally add stage box channel); no physical port conflict; choose a strip for that source and observe displaced source, not deleted subscription/cable.
6. Fault labs: wrong internal patch, mute, wrong sample rate, disconnected link, wrong VLAN, exhausted flow capacity, late packets and independent failed audio branch.
7. Advanced lab: independent primary/secondary paths for compatible devices only; compare single switch failure and common-mode failure.

## UI proposal

Reuse existing shell, catalog/structure, inspector, diagram camera, event log, design tokens and device panels. Add contextual device windows: Interfaces (physical), Network, Audio Patch, Routing, DSP, Diagnostics. Add virtual Dante-like Routing view with TX columns and RX rows, separate labels for configured/active/no audio/error; network and patch changes go through the shared command layer. Display physical cable occupancy and logical channel use independently. Add trace selection from source through processing/flows/receiver to analog output; log exact causes and virtual time. 2D/3D selection remains shared. Academy panel shows task/checkpoint/hints without changing the simulation model. Before UI changes review DESIGN.md and existing Phase 01 UX acceptance.

## Test plan and gates

- Domain: stable IDs, incompatible cable rejection, port occupancy, multi-channel interface, independent patch and subscription, schema round-trip, undo.
- Engine: deterministic event order, repeat/reset, link/VLAN/IP reachability, rate mismatch, bounded flows, gain/mute, fan-out, redundant path, control timeout, no fabricated feedback.
- Integration: 8+8, stereo output, 16+16 main processing limit, Controller PC disconnection, cable fault event while running (no topology mutation), one fix doesn't mask unrelated fault.
- UI/native: routing keyboard/mouse focus, accessible status besides color, device physical vs logical tabs, log-to-selected-item navigation, DPI/scale, 2D/3D same IDs, save/load; run existing checks without regression.
- Performance: measure deterministic synthetic cases at increasing device/flow counts; record baseline and results rather than promising capacity. No new production dependency without established need and license review.
- Existing Phase 01 gates remain open; no tests for these proposed features have been executed. Do not label work packages complete until implemented and verified.

## Public primary references (research starting points)

- Yamaha DM3 product/specifications: https://usa.yamaha.com/products/proaudio/mixers/dm3/index.html and https://usa.yamaha.com/business/audio/products/mixers/dm3/specs.html
- Audinate Dante Controller capabilities: https://dev.audinate.com/GA/dante-controller/userguide/webhelp/content/about_dante_controller.htm
- Audinate latency model: https://dev.audinate.com/GA/dante-controller/userguide/webhelp/content/latency.htm
- Extron DMP 128 Plus product: https://www.extron.com/product/dmp128plus?subtype=350
- Extron DMP 128 Plus user guide: https://media.extron.com/public/download/files/userman/dmp_128_plus_68-2826-01_M.pdf (verify exact current variant/revision before implementing).
- AES67, PTP, IGMP, QoS, vendor SIS/NAV and device image permissions require dedicated source verification in the corresponding work package.

## Adoption checklist

After owner accepts the proposed scope, add a compact scope reference in PROJECT_BRIEF, architecture boundary reference in ARCHITECTURE, one planned extension pointer in ROADMAP, and relevant tasks/acceptance in Phase 03/04/05/09/10/11 without duplicating this document. Maintain canonical phase status and NEXT_SESSION freshness; do not close Phase 01 or bypass its current native review. No changes to AGENTS, DESIGN, dependencies, existing application source or published releases are proposed in this change request.
