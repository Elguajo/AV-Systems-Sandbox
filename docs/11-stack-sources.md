# Источники исследования стека и Context7

Дата доступа: 16.10.2026. Ниже — проверенные ссылки и краткие выводы. Полные сайты и документация локально не архивировались. Версионные справки и результаты Context7 не считаются автоматически последней версией продукта.

## Context7: реально выполненные запросы
Сначала resolve-library-id, затем query-docs. Номера benchmark score из каталога Context7 не использовались как показатели скорости библиотек.

C01. Tauri
- resolve: Tauri, desktop process architecture/IPC.
- выбран id: /tauri-apps/tauri-docs.
- запрос: How should a simulation backend stream frequent state updates to a web frontend using IPC channels versus events, and move blocking work off the UI thread in Tauri 2?
- результат: примеры channels и предупреждение об ограничениях event system; асинхронные задачи не должны блокироваться синхронным ожиданием.
- первоисточники: https://github.com/tauri-apps/tauri-docs/blob/v2/src/content/docs/develop/calling-rust.mdx и https://github.com/tauri-apps/tauri-docs/blob/v2/src/content/docs/develop/calling-frontend.mdx
- не получено: измеренная пропускная способность нашего IPC.

C02. Qt
- выбран id: /websites/doc_qt_io_qt-6_8 (версионная документация 6.8).
- запрос: How should a desktop editor render large amounts of custom 2D geometry using Qt Quick scene graph QQuickItem QSGGeometryNode rather than QQuickPaintedItem, respecting render thread constraints?
- результат: updatePaintNode, сохранение scene graph nodes и работа на render thread.
- первоисточники: https://doc.qt.io/qt-6.8/qquickitem.html и https://doc.qt.io/qt-6.8/qtquick-scenegraph-customgeometry-example.html
- не получено: готовый CAD-editor или сравнительные FPS.

C03. React Flow
- выбран id: /websites/reactflow_dev.
- запрос: What are performance recommendations for large diagrams with many nodes edges and handles, including memoization subscriptions and onlyRenderVisibleElements limitations?
- результат: мемоизация компонентов/коллбеков, контроль обновлений и скрытие ненужных ветвей. onlyRenderVisibleElements дополнительно проверен непосредственно в API.
- источник: https://reactflow.dev/learn/advanced-use/performance
- не получено: универсальный предел количества узлов.

C04. Three.js, добавлено после уточнения о 3D
- выбран id: /websites/threejs.
- запрос: How do InstancedMesh and Raycaster preserve instance picking for repeated equipment models, and what metadata is needed for imported GLTF equipment port connection anchors?
- результат: InstancedMesh, Raycaster, GLTFLoader. Ответ не описывает готовую семантику AV-портов; соответствующий вывод об anchors — наша архитектурная рекомендация.
- первоисточники: https://threejs.org/docs/pages/InstancedMesh.html, https://threejs.org/docs/pages/Raycaster.html, https://threejs.org/docs/pages/GLTFLoader.html
- пример duck.gltf не является оборудованием и не использовался как модель проекта.

## Веб: реестр первичных источников
| ID | Источник | Что подтверждает |
|---|---|---|
| S01 | https://v2.tauri.app/concept/process-model/ | Разные системные WebView и процессная модель |
| S02 | https://v2.tauri.app/develop/calling-frontend/ | Events и channels |
| S03 | https://v2.tauri.app/develop/sidecar/ | Отдельные бинарные sidecar под target triple |
| S04 | https://v2.tauri.app/distribute/ | Платформенная упаковка и распространение |
| S05 | https://v2.tauri.app/develop/tests/ | Mock-тесты не запускают WebView; варианты E2E |
| S06 | https://doc.qt.io/qt-6/qtquick-visualcanvas-scenegraph.html | Ускоренная scene graph и собственная геометрия |
| S07 | https://doc.qt.io/qt-6/supported-platforms.html | Поддержка зависит от версии и конфигурации |
| S08 | https://doc.qt.io/qt-6/qtquick3d-index.html | Qt Quick 3D и условия GPLv3/commercial |
| S09 | https://reactflow.dev/learn/advanced-use/performance | Управление лишними React-render |
| S10 | https://reactflow.dev/api-reference/react-flow | onlyRenderVisibleElements не бесплатная оптимизация |
| S11 | https://pixijs.com/8.x/guides/components/renderers | WebGL рекомендован; WebGPU ещё требует осторожности |
| S12 | https://pixijs.com/8.x/guides/concepts/performance-tips | Batching, culling и стоимость объектов |
| S13 | https://threejs.org/docs/pages/GLTFLoader.html | Загрузка glTF 2.0 |
| S14 | https://threejs.org/docs/pages/WebGLRenderer.html | Современный WebGLRenderer требует WebGL 2 |
| S15 | https://threejs.org/docs/pages/InstancedMesh.html | Повторные экземпляры с общими geometry/material |
| S16 | https://threejs.org/manual/pages/picking.html | Выбор объектов; сложность геометрии влияет на стоимость |
| S17 | https://r3f.docs.pmnd.rs/advanced/scaling-performance | On-demand rendering и оптимизация повторов |
| S18 | https://www.opendesign.com/products/drawings | Нативные Drawings и inWeb — отдельные варианты |
| S19 | https://www.opendesign.com/pricing | Подписка и право распространения; цены не фиксировали |
| S20 | https://aps.autodesk.com/developer/overview/model-derivative-api | Перевод форматов для Viewer, не автоматическое редактирование DWG |
| S21 | https://www.electronjs.org/docs/latest/ | Electron поставляет Chromium и Node.js, desktop платформы |
| S22 | https://www.sqlite.org/appfileformat.html | SQLite как возможный формат данных приложения |
| S23 | https://www.electronjs.org/docs/latest/tutorial/process-model | Main/renderer/utility processes |
| S24 | https://github.com/electron/electron/blob/main/docs/tutorial/performance.md | Изоляция тяжёлой работы и неблокирующие операции |
| S25 | https://docs.flutter.dev/platform-integration/desktop | Официальная desktop-поддержка Flutter |
| S26 | https://docs.flutter.dev/perf/isolates | Изоляция задач и стоимость обмена |
| S27 | https://doc.qt.io/qt-6/licensing.html | Условия нужно проверять для каждого модуля |

На дату проверки Tauri Tests описывает WebdriverIO для трёх desktop ОС и отдельно ограничение прямого desktop WebDriver на macOS. Не следует повторять устаревшее обобщение «Tauri нельзя E2E-тестировать на macOS». Конкретную конфигурацию нужно проверить.

LibreDWG: поиск вернул официальный сайт и версионное руководство, но последующее открытие дало ошибку сервиса. Достаточно для регистрации кандидата, недостаточно для обещания корректного импорта наших DWG. Ссылка: https://www.gnu.org/software/libredwg/ . В этот аудит реализация не включена.

Страница Supported Platforms ODA перенаправила на Visualize, а не Drawings. Поэтому конкретные OS/CPU для выбранного Drawings-пакета не считаются подтверждёнными этой страницей. Нужна отдельная проверка SDK-матрицы.

## Локальные доказательства
- LZ package.json: зависимости React Flow, Three.js, React Three Fiber и drei.
- LZ src/renderer/components/Canvas/EquipmentNode.tsx: изображение логики портов через frontend-компонент.
- LZ src/renderer/components/Rack/Rack3DView.tsx: модель стойки, placement id, размеры, стороны, порты, STL fallback.
- Copper app/package.json: X6, React и Three.js.
- ng-diagram docs/architecture.md: команды, модель данных и отделённая геометрия редактирования проводов.
- Ранее выполненное живое исследование: 08-interface-study.md.

Все локальные пути относятся к D:/DEV/av_diagramer. Лицензия LZ была прочитана ранее; код не переносился. Локальные признаки не являются публичным benchmark и не подтверждают пригодность всего проекта как основы.

