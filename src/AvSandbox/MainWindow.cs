using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using Avalonia.Layout;
using Avalonia.Media;
using AvSandbox.Demo;
using AvSandbox.Controls;

namespace AvSandbox;

// Presentation and layout only. The synthetic fixture owns topology; no simulated state is inferred.
public sealed partial class MainWindow : Window
{
    public DemoStand Stand { get; } = new();
    public Selection? Selection { get; private set; }
    private readonly Grid workspace = new();
    private readonly StackPanel inspector = new() { Spacing = 12 };
    private const double EquipmentImageHeight = 64;
    private const double EquipmentHeaderExtra = EquipmentImageHeight + 4;
    // Canvas strip covered by the floating main menu; fit and centering keep content below it.
    private const double MenuInset = 64;
    private readonly Canvas canvas = new() { Width = 812, Height = 710 };
    public DiagramViewport Viewport { get; }
    private readonly Border left = new(), right = new();
    private readonly Grid center = new();
    private readonly StackPanel unavailable = new() { Spacing = 16, Margin = new Thickness(32), VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock availability = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock selectionSummary = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock screenInfo = new();
    private readonly Dictionary<string, Button> objects = new();
    private readonly Dictionary<string, Polyline> cables = new();
    private readonly Dictionary<string, Polyline> cableClearances = new();
    private readonly Dictionary<string, Image> equipmentImages = new();
    private readonly MenuItem equipmentImagesToggle = new() { Header = "Изображения устройств", ToggleType = MenuItemToggleType.CheckBox, IsChecked = true };
    private readonly Polyline cableSelectionOutline = new() { StrokeThickness = 8, IsHitTestVisible = false, Tag = "selection-outline" };
    private readonly Polyline cableSelectionGap = new() { StrokeThickness = 5, IsHitTestVisible = false, Tag = "selection-gap" };
    private readonly Dictionary<string, MenuItem> viewButtons = new();
    private readonly ListBox structure = new();
    private readonly TextBlock standSummary = new() { TextWrapping = TextWrapping.Wrap, Classes = { "heading" } };
    private bool syncing;
    private readonly MenuItem catalogToggle = new() { Header = "Каталог / структура", ToggleType = MenuItemToggleType.CheckBox, IsChecked = true };
    private readonly MenuItem inspectorToggle = new() { Header = "Инспектор", ToggleType = MenuItemToggleType.CheckBox, IsChecked = true };
    private readonly ToggleButton logToggle = new() { Content = "Журнал", IsChecked = false };
    private readonly MenuItem logMenu = new() { Header = "Журнал", ToggleType = MenuItemToggleType.CheckBox, IsChecked = false };
    private readonly Border log = new();
    private readonly MenuItem hdmiFilter = new() { Header = "HDMI", ToggleType = MenuItemToggleType.CheckBox, IsChecked = true, StaysOpenOnClick = true };
    private readonly MenuItem controlFilter = new() { Header = "Control · RS-232", ToggleType = MenuItemToggleType.CheckBox, IsChecked = true, StaysOpenOnClick = true };
    private readonly MenuItem ethernetFilter = new() { Header = "Ethernet · AVoIP", ToggleType = MenuItemToggleType.CheckBox, IsChecked = true, StaysOpenOnClick = true };
    private readonly MenuItem fiberFilter = new() { Header = "Оптика 10G", ToggleType = MenuItemToggleType.CheckBox, IsChecked = true, StaysOpenOnClick = true };
    /// <summary>Cable notation per family: brush token, dash pattern (null = solid), print legend and filter tooltip.</summary>
    private static readonly Dictionary<string, (string Brush, double[]? Dash, string Legend, string Tip)> CableStyles = new()
    {
        ["HDMI"] = ("CableHdmi", null, "HDMI · сплошная", "HDMI: бирюзовая сплошная линия"),
        ["Control RS-232"] = ("CableControl", [4, 3], "RS-232 · штриховая", "RS-232: фиолетовая штриховая линия"),
        ["Ethernet"] = ("CableEthernet", [10, 4], "Ethernet · длинный штрих", "Ethernet: зелёная длинная штриховая линия, без направления"),
        ["Fiber 10G"] = ("CableFiber", [10, 3, 2, 3], "Оптика 10G · штрихпунктир", "Оптика 10G: оранжевая штрихпунктирная линия, без направления"),
    };
    private static (string Brush, double[]? Dash, string Legend, string Tip) CableStyle(string family) =>
        CableStyles.TryGetValue(family, out var style) ? style : CableStyles["Control RS-232"];
    private static Avalonia.Collections.AvaloniaList<double>? CableDash(string family) =>
        CableStyle(family).Dash is { } dash ? new Avalonia.Collections.AvaloniaList<double>(dash) : null;
    private MenuItem CableFilter(string family) => family switch
    {
        "HDMI" => hdmiFilter, "Ethernet" => ethernetFilter, "Fiber 10G" => fiberFilter, _ => controlFilter
    };
    private MenuItem[] CableFilters => [hdmiFilter, controlFilter, ethernetFilter, fiberFilter];
    // Submenu header doubles as the visible-cable counter ("Кабели · 4/4").
    private readonly MenuItem cableMenu = new();
    private readonly MenuItem cameraMenu = new();
    // The one entry point for project, view, camera and cable commands; floats over the canvas corner.
    private readonly Button mainMenuButton = new();
    private readonly Border filterNotice = new() { MaxWidth = 420, IsVisible = false };
    private readonly Grid filterNoticeBody = new() { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 8 };
    private readonly TextBlock filterNoticeText = new() { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button revealFiltered;
    // Schema camera commands; disabled in other views so they cannot move the hidden schema.
    private readonly List<Control> cameraCommands = new();
    private string currentView = "Схема";
    // Incremented on every project edit; dialogs compare it to decide where focus returns on close.
    private int standVersion;
    // Whole-shell UI scale on top of the Windows DPI scale; applied as a layout transform so panels re-flow.
    private readonly LayoutTransformControl scaleHost = new();
    private readonly List<(MenuItem Item, double Scale)> scaleMenu = new();
    private double uiScale = 1;
    public event Action? UiScaleChanged;
    public double UiScale
    {
        get => uiScale;
        set
        {
            var snapped = UiSettings.Snap(value);
            if (snapped == uiScale && scaleHost.LayoutTransform != null) return;
            uiScale = snapped;
            scaleHost.LayoutTransform = new ScaleTransform(uiScale, uiScale);
            foreach (var (item, scale) in scaleMenu) item.IsChecked = scale == uiScale;
            UpdateLayoutMode();
            UiScaleChanged?.Invoke();
        }
    }
    private double LayoutWidth => ClientSize.Width / uiScale;
    private void StepUiScale(int direction)
    {
        var index = Array.IndexOf(UiSettings.Scales, uiScale) + direction;
        if (index >= 0 && index < UiSettings.Scales.Length) UiScale = UiSettings.Scales[index];
    }

    public MainWindow()
    {
        Title = "AV Systems Sandbox — демонстрационный прототип";
        Icon = new WindowIcon(Avalonia.Platform.AssetLoader.Open(new Uri("avares://AvSandbox/Assets/AppIcon/app.ico")));
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Width = 1440; Height = 900; MinWidth = 1024; MinHeight = 640;
        Background = Brush("Shell");
        Viewport = new DiagramViewport(canvas);
        Deactivated += (_, _) => Viewport.CancelNavigation();
        var shell = new Grid { RowDefinitions = new RowDefinitions("*,Auto,Auto"), Margin = new Thickness(8) };
        AutomationProperties.SetName(equipmentImagesToggle, "Изображения устройств");
        ToolTip.SetTip(equipmentImagesToggle, "Показывать изображения над рамками устройств. Эта настройка учитывается при экспорте в PDF.");
        OnChecked(equipmentImagesToggle, () =>
        {
            foreach (var image in equipmentImages.Values) image.IsVisible = equipmentImagesToggle.IsChecked;
        });
        OnChecked(catalogToggle, UpdateLayoutMode); OnChecked(inspectorToggle, UpdateLayoutMode);
        BuildCatalog();
        left.Background = Brush("Panel"); left.Padding = new Thickness(12);
        right.Background = Brush("Panel"); right.Padding = new Thickness(16); right.Child = new ScrollViewer { Content = inspector };
        center.Background = Brush("Canvas");
        revealFiltered = Action("Показать выбранное", ShowFilteredSelection);
        ToolTip.SetTip(revealFiltered, "Включить фильтр типа выбранного кабеля и показать его на схеме");
        filterNoticeBody.Children.Add(filterNoticeText); Grid.SetColumn(revealFiltered, 1); filterNoticeBody.Children.Add(revealFiltered);
        filterNotice.Child = filterNoticeBody; filterNotice.Padding = new Thickness(12, 8); StyleFloating(filterNotice);
        BuildDiagram(); UpdateCableVisibility(); center.Children.Add(Viewport);
        ToolTip.SetTip(Viewport, "Колесо: масштаб у указателя · Space + перетаскивание или средняя кнопка: перемещение · Shift + колесо: по горизонтали · Shift+0: 100% · Shift+1 / Home: весь стенд · Escape: отмена");
        unavailable.Children.Add(Text("Этот вид пока недоступен", "heading")); unavailable.Children.Add(availability); unavailable.Children.Add(selectionSummary); unavailable.Children.Add(Action("Вернуться к схеме", () => SetView("Схема")));
        center.Children.Add(unavailable); unavailable.IsVisible = false;
        // The only top chrome: a floating menu card (plus the conditional filter notice) over the canvas corner.
        var menuCard = new Border { Child = mainMenuButton, Padding = new Thickness(4) }; StyleFloating(menuCard);
        var overlay = new StackPanel { Spacing = 8, Margin = new Thickness(12), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        overlay.Children.Add(menuCard); overlay.Children.Add(filterNotice); center.Children.Add(overlay);
        Viewport.TopInset = MenuInset;
        workspace.Children.Add(left); workspace.Children.Add(center); workspace.Children.Add(right);
        var workspaceFrame = new Border { Child = workspace, CornerRadius = (CornerRadius)Application.Current!.FindResource("ContainerRadius")!, ClipToBounds = true, Background = Brush("Surface") };
        shell.Children.Add(workspaceFrame);
        var logRows = new StackPanel { Spacing = 8 };
        logRows.Children.Add(Text("Учебные заметки · это не журнал событий движка", "secondary"));
        logRows.Children.Add(Action("Дисплей A: в макете выбран HDMI 2, C02 приходит в HDMI 1", () => SelectIfPresent("display-a")));
        logRows.Children.Add(Action("C04: обратная связь профиля не определена — состояние неизвестно", () => SelectIfPresent("C04")));
        var logHeader = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        logHeader.Children.Add(Text("Журнал · 2 учебные заметки · событий движка нет", "heading"));
        var closeLog = IconAction("Скрыть журнал", "x", () => { logToggle.IsChecked = false; logToggle.Focus(); }); Grid.SetColumn(closeLog, 1); logHeader.Children.Add(closeLog);
        var logBody = new StackPanel { Spacing = 8 }; logBody.Children.Add(logHeader); logBody.Children.Add(logRows);
        log.Child = new ScrollViewer { Content = logBody, MaxHeight = 180 }; log.Padding = new Thickness(12); log.Background = Brush("Panel"); log.Margin = new Thickness(0, 8, 0, 0);
        Grid.SetRow(log, 1); shell.Children.Add(log);
        var footer = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"), ColumnSpacing = 12, Margin = new Thickness(4, 8, 4, 0) };
        ConfigureToggle(logToggle, "Журнал", "scroll-text", "Журнал · 2 заметки"); footer.Children.Add(logToggle);
        // Menu and footer toggle are two routes to one state.
        logToggle.IsCheckedChanged += (_, _) => logMenu.IsChecked = logToggle.IsChecked == true;
        OnChecked(logMenu, () => logToggle.IsChecked = logMenu.IsChecked);
        // Edit feedback lives in the status row now that the canvas header is gone.
        wiringStatus.TextWrapping = TextWrapping.NoWrap; wiringStatus.TextTrimming = TextTrimming.CharacterEllipsis; wiringStatus.VerticalAlignment = VerticalAlignment.Center;
        wiringStatus.PropertyChanged += (_, e) => { if (e.Property == TextBlock.TextProperty) ToolTip.SetTip(wiringStatus, wiringStatus.Text); };
        Grid.SetColumn(wiringStatus, 1); footer.Children.Add(wiringStatus);
        var modes = Row(); modes.Spacing = 4;
        modes.Children.Add(Text("Демо · без симуляции", "secondary")); modes.Children.Add(Text("t = —", "technical"));
        foreach (var (name, icon) in new[] { ("Запуск", "play"), ("Пауза", "pause"), ("Шаг", "step-forward"), ("Сброс", "rotate-ccw") })
        {
            var button = IconAction(name, icon, () => { }); button.IsEnabled = false;
            ToolTip.SetTip(button, name + ": движок симуляции ещё не реализован"); modes.Children.Add(button);
        }
        Grid.SetColumn(modes, 2); footer.Children.Add(modes);
        screenInfo.Classes.Add("technical"); screenInfo.Classes.Add("secondary"); screenInfo.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(screenInfo, 3); footer.Children.Add(screenInfo);
        Grid.SetRow(footer, 2); shell.Children.Add(footer);
        WindowDecorations = WindowDecorations.Full;
        BuildMainMenu();
        // Identity transform directly: the setter's layout refresh must wait until Opened, as before.
        scaleHost.Child = shell; scaleHost.LayoutTransform = new ScaleTransform(1, 1); Content = scaleHost;
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.KeyModifiers != Avalonia.Input.KeyModifiers.Control) return;
            switch (e.Key)
            {
                case Avalonia.Input.Key.OemPlus: case Avalonia.Input.Key.Add: StepUiScale(1); break;
                case Avalonia.Input.Key.OemMinus: case Avalonia.Input.Key.Subtract: StepUiScale(-1); break;
                case Avalonia.Input.Key.D0: case Avalonia.Input.Key.NumPad0: UiScale = 1; break;
                default: return;
            }
            e.Handled = true;
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        InitializeWiring();
        InitializeTools();
        SizeChanged += (_, _) => UpdateLayoutMode();
        Opened += (_, _) =>
        {
            // Size once to the native work area; subsequent user resizing remains untouched.
            if (Screens.ScreenFromWindow(this) is { } screen)
            {
                Width = Math.Clamp(Width, MinWidth, Math.Max(MinWidth, screen.WorkingArea.Width / screen.Scaling - 16));
                Height = Math.Clamp(Height, MinHeight, Math.Max(MinHeight, screen.WorkingArea.Height / screen.Scaling - 48));
                // CenterScreen ran with the 1440x900 default; on a smaller work area that pushes the native
                // title bar above the screen, so re-center the resized frame inside the work area.
                var area = screen.WorkingArea;
                var frameWidth = (int)Math.Round((Width + 16) * screen.Scaling);
                var frameHeight = (int)Math.Round((Height + 40) * screen.Scaling);
                Position = new PixelPoint(area.X + Math.Max(0, (area.Width - frameWidth) / 2), area.Y + Math.Max(0, (area.Height - frameHeight) / 2));
            }
            if (LayoutWidth < 1250) inspectorToggle.IsChecked = false;
            UpdateLayoutMode(); UpdateScreenInfo();
        };
        PropertyChanged += (_, e) => { if (e.Property.Name == nameof(RenderScaling)) UpdateScreenInfo(); };
        Select("display-a");
    }

    /// <summary>One dropdown holds every former top-bar command: file, edit, view, schema camera, cable filters, help.</summary>
    private void BuildMainMenu()
    {
        MenuItem Item(string label, System.Action action)
        {
            var item = new MenuItem { Header = label };
            item.Click += (_, _) => action(); return item;
        }
        MenuItem Camera(MenuItem item) { cameraCommands.Add(item); return item; }
        exportPdfItem = Item("Экспорт схемы в PDF…", () => _ = PickPdfFileAsync());
        AutomationProperties.SetName(exportPdfItem, "Экспорт PDF");
        ToolTip.SetTip(exportPdfItem, "PDF: вся схема, изображения устройств, типы кабелей и таблица точных портов. Фильтры холста не исключают соединения.");
        var examples = new MenuItem { Header = "Открыть пример", ItemsSource = new object[] {
            Item("Учебный HDMI-стенд", () => LoadExample("Учебный HDMI-стенд", DemoStand.BasicScene())),
            Item("Extron NAV WindoWall · AVoIP-видеостена", () => LoadExample("Extron NAV WindoWall", ExampleScenes.NavWindoWall())) } };
        ToolTip.SetTip(examples, "Заменяет текущий стенд готовой схемой. Ctrl+Z возвращает предыдущий стенд.");
        var file = new MenuItem { Header = "_Файл", ItemsSource = new object[] {
            examples, new Separator(),
            exportPdfItem,
            new MenuItem { Header = "Открытие и сохранение — в следующем этапе", IsEnabled = false },
            new Separator(), Item("Выход", Close) } };
        undoMenu = Item("Отменить · Ctrl+Z", UndoWiring);
        redoMenu = Item("Повторить · Ctrl+Y", RedoWiring);
        var autoConnect = Item("Автоподключение…", StartAutomaticConnection);
        ToolTip.SetTip(autoConnect, "Соединить два устройства: свободные совместимые пары портов предлагаются списком.");
        var edit = new MenuItem { Header = "_Правка", ItemsSource = new object[] { undoMenu, redoMenu, new Separator(), autoConnect } };
        var views = new List<object>();
        foreach (var name in new[] { "Схема", "План", "3D" })
        {
            var item = new MenuItem { Header = name, ToggleType = MenuItemToggleType.Radio, GroupName = "view", IsChecked = name == "Схема" };
            AutomationProperties.SetName(item, name); ToolTip.SetTip(item, name == "Схема" ? "Логическая схема" : name + " — пока недоступен");
            item.Click += (_, _) => SetView(name); viewButtons[name] = item; views.Add(item);
        }
        var view = new MenuItem { Header = "_Вид", ItemsSource = views.Concat(new object[] {
            new Separator(), catalogToggle, inspectorToggle, logMenu,
            new Separator(), equipmentImagesToggle, animateCables,
            new Separator(), BuildScaleMenu() }).ToArray() };
        var zoomItems = new List<object>
        {
            Camera(Item("Уменьшить масштаб", () => SchemaCamera(() => Viewport.ZoomAtCenter(1 / 1.12)))),
            Camera(Item("Увеличить масштаб", () => SchemaCamera(() => Viewport.ZoomAtCenter(1.12)))),
            new Separator(),
        };
        foreach (var percent in new[] { 35, 50, 75, 100, 150, 200, 250 })
            zoomItems.Add(Camera(Item($"{percent}%", () => SchemaCamera(() => Viewport.SetZoom(percent / 100.0)))));
        zoomItems.Add(new Separator());
        zoomItems.Add(Camera(Item("Весь стенд · Shift+1", () => SchemaCamera(Viewport.FitScene))));
        zoomItems.Add(Camera(Item("К выбранному", FrameSelection)));
        cameraMenu.ItemsSource = zoomItems; Camera(cameraMenu);
        AutomationProperties.SetName(cameraMenu, "Масштаб схемы");
        ToolTip.SetTip(cameraMenu, "Масштаб схемы · колесо мыши · Shift+0: 100% · Shift+1: весь стенд");
        UpdateCameraMenu(); Viewport.CameraChanged += UpdateCameraMenu;
        foreach (var family in CableStyles.Keys)
        {
            var filter = CableFilter(family);
            var label = filter.Header!.ToString()!;
            AutomationProperties.SetName(filter, "Кабели: " + label);
            var legend = Row(); legend.Spacing = 6;
            legend.Children.Add(CableSample(family)); legend.Children.Add(Text(label)); filter.Header = legend;
            ToolTip.SetTip(filter, CableStyle(family).Tip + ". Видимость на схеме; PDF включает все соединения.");
            OnChecked(filter, UpdateCableVisibility);
        }
        cableMenu.ItemsSource = CableFilters.Cast<object>().Concat(new object[] { new Separator(),
            Item("Показать все кабели", () => { foreach (var filter in CableFilters) filter.IsChecked = true; }) }).ToArray();
        UpdateCableVisibility();
        var help = new MenuItem { Header = "_Справка", ItemsSource = new object[] {
            Item("О прототипе", () => {
                var dialog = new Window { Title = "О прототипе", Width = 440, Height = 220, CanResize = false,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner };
                var body = new StackPanel { Margin = new Thickness(24), Spacing = 16 };
                body.Children.Add(Text("AV Systems Sandbox", "heading"));
                body.Children.Add(new TextBlock { Text = "Демонстрационный UI-прототип. Симуляция, сохранение, CAD и 3D ещё не реализованы.", TextWrapping = TextWrapping.Wrap });
                body.Children.Add(Action("Закрыть", dialog.Close)); dialog.Content = body;
                dialog.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Escape) dialog.Close(); };
                dialog.ShowDialog(this);
            }) } };
        var flyout = new MenuFlyout { Placement = PlacementMode.BottomEdgeAlignedLeft };
        foreach (var section in new[] { file, edit, view, cameraMenu, cableMenu, help }) flyout.Items.Add(section);
        var menuLabel = Row(); menuLabel.Children.Add(Glyph("box")); menuLabel.Children.Add(new TextBlock { Text = "HDMI / Control · учебный стенд", FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        menuLabel.Children.Add(Text("▾", "secondary"));
        mainMenuButton.Content = menuLabel; mainMenuButton.Flyout = flyout;
        AutomationProperties.SetName(mainMenuButton, "Главное меню");
        ToolTip.SetTip(mainMenuButton, "Меню · F10: файл, правка, вид, масштаб схемы, кабели");
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key != Avalonia.Input.Key.F10 || e.KeyModifiers != Avalonia.Input.KeyModifiers.None) return;
            flyout.ShowAt(mainMenuButton); e.Handled = true;
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
    }
    /// <summary>The main menu exposes the menu items themselves, for keyboard-free automation and checks.</summary>
    public MenuFlyout MainMenu => (MenuFlyout)mainMenuButton.Flyout!;
    private void UpdateCameraMenu() => cameraMenu.Header = $"Масштаб схемы · {Viewport.Zoom * 100:0}%";
    /// <summary>Applies a checkable menu item's state whether a click, a key or code changed it.</summary>
    private static void OnChecked(MenuItem item, Action changed) =>
        item.PropertyChanged += (_, e) => { if (e.Property == MenuItem.IsCheckedProperty) changed(); };
    /// <summary>Shared look of controls that float over the canvas.</summary>
    private static void StyleFloating(Border border)
    {
        border.Background = Brush("Surface"); border.BorderBrush = Brush("Divider"); border.BorderThickness = new Thickness(1);
        border.CornerRadius = (CornerRadius)Application.Current!.FindResource("ContainerRadius")!;
        border.BoxShadow = BoxShadows.Parse("0 4 16 0 #29000000");
    }

    private MenuItem BuildScaleMenu()
    {
        var items = new List<object>();
        MenuItem Command(string label, Avalonia.Input.Key key, System.Action action)
        {
            var item = new MenuItem { Header = label, InputGesture = new Avalonia.Input.KeyGesture(key, Avalonia.Input.KeyModifiers.Control) };
            item.Click += (_, _) => action(); return item;
        }
        items.Add(Command("Крупнее", Avalonia.Input.Key.OemPlus, () => StepUiScale(1)));
        items.Add(Command("Мельче", Avalonia.Input.Key.OemMinus, () => StepUiScale(-1)));
        items.Add(Command("Сбросить · 100%", Avalonia.Input.Key.D0, () => UiScale = 1));
        items.Add(new Separator());
        foreach (var scale in UiSettings.Scales)
        {
            var item = new MenuItem { Header = $"{scale * 100:0}%", ToggleType = MenuItemToggleType.Radio, GroupName = "ui-scale", IsChecked = scale == uiScale };
            item.Click += (_, _) => UiScale = scale;
            scaleMenu.Add((item, scale)); items.Add(item);
        }
        return new MenuItem { Header = "Масштаб интерфейса", ItemsSource = items };
    }

    private static Control Glyph(string name)
    {
        var path = new Avalonia.Controls.Shapes.Path { Data = (Geometry)Application.Current!.FindResource("Icon-" + name)!, Stroke = Brush("Text"), StrokeThickness = 2, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round };
        var box = new Canvas { Width = 24, Height = 24 }; box.Children.Add(path);
        return new Viewbox { Width = 16, Height = 16, Child = box, Stretch = Stretch.Uniform, IsHitTestVisible = false };
    }
    private static StackPanel IconLabel(string icon, string label)
    {
        var row = Row(); row.Children.Add(Glyph(icon)); row.Children.Add(Text(label)); return row;
    }
    private static Button IconAction(string name, string icon, Action action, string? label = null)
    {
        var button = new Button { Content = label == null ? Glyph(icon) : IconLabel(icon, label), HorizontalContentAlignment = HorizontalAlignment.Left };
        if (label == null) button.Classes.Add("icon");
        AutomationProperties.SetName(button, name); ToolTip.SetTip(button, name); button.Click += (_, _) => action(); return button;
    }
    private void ConfigureToggle(ToggleButton toggle, string name, string icon, string? label = null)
    {
        toggle.Content = label == null ? Glyph(icon) : IconLabel(icon, label);
        if (label == null) toggle.Classes.Add("icon");
        AutomationProperties.SetName(toggle, name); ToolTip.SetTip(toggle, name + " · показать / скрыть"); toggle.IsCheckedChanged += (_, _) => UpdateLayoutMode();
    }
    private static Grid PanelHeading(string title, string closeName, Action close)
    {
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 8) };
        header.Children.Add(Text(title, "heading")); var button = IconAction(closeName, "x", close); Grid.SetColumn(button, 1); header.Children.Add(button); return header;
    }
    private static IBrush Brush(string name) => (IBrush)Application.Current!.FindResource(name + "Brush")!;
    private static TextBlock Text(string value, string? style = null)
    {
        var t = new TextBlock { Text = value, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        if (style != null) t.Classes.Add(style);
        return t;
    }
    private static StackPanel Row() => new() { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
    private static Button Action(string title, Action action)
    {
        var b = new Button { Content = Text(title), HorizontalContentAlignment = HorizontalAlignment.Left };
        AutomationProperties.SetName(b, title); b.Click += (_, _) => action(); return b;
    }
    private void BuildCatalog()
    {
        var tabs = new TabControl { ItemsPanel = new Avalonia.Controls.Templates.FuncTemplate<Panel?>(() => new StackPanel { Orientation = Orientation.Horizontal }) };
        var project = new StackPanel { Spacing = 8 }; project.Children.Add(standSummary);
        RefreshStructure();
        structure.SelectionChanged += (_, _) => { if (!syncing && structure.SelectedItem is ListBoxItem { Tag: string id }) Select(id); };
        project.Children.Add(structure);
        tabs.Items.Add(new TabItem { Header = "Структура", Content = new ScrollViewer { Content = project } });
        var catalog = new StackPanel { Spacing = 12 }; catalog.Children.Add(Text("Учебные профили", "heading")); catalog.Children.Add(Text("Добавить в центр холста или выбрать профиль и щёлкнуть на схеме (D). Расположение — логическая раскладка, не физический план.", "secondary"));
        foreach (var template in DemoStand.Catalog)
        {
            var add = Action("Добавить: " + template.Name, () => AddDeviceAtCenter(template));
            ToolTip.SetTip(add, template.Profile + " · порты: " + string.Join(", ", template.Ports.Select(p => p.Name)));
            catalog.Children.Add(add);
        }
        tabs.Items.Add(new TabItem { Header = "Каталог", Content = new ScrollViewer { Content = catalog } }); var browser = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        browser.Children.Add(PanelHeading("Обозреватель", "Скрыть каталог", () => { catalogToggle.IsChecked = false; mainMenuButton.Focus(); }));
        Grid.SetRow(tabs, 1); browser.Children.Add(tabs); left.Child = browser;
    }
    private void RefreshStructure()
    {
        syncing = true;
        var count = Stand.Devices.Length;
        standSummary.Text = $"Учебный стенд · {count} " + (count % 10 == 1 && count % 100 != 11 ? "устройство" : count % 10 is >= 2 and <= 4 && count % 100 is < 12 or > 14 ? "устройства" : "устройств");
        structure.Items.Clear();
        var entries = Stand.Devices.SelectMany(d => new[] { (d.Id, d.Name) }.Concat(d.Ports.Select(p => (p.Id, "    " + p.Name)))).Concat(Stand.Cables.Select(c => (c.Id, c.Id + " · " + c.Family))).ToArray();
        foreach (var (id, name) in entries)
        {
            var item = new ListBoxItem { Content = id.Contains(':') ? Text(name) : IconLabel(id.StartsWith('C') ? "cable" : "monitor", name), Tag = id };
            AutomationProperties.SetName(item, name.Trim()); structure.Items.Add(item);
        }
        syncing = false;
    }
    private Point Anchor(string portId)
    {
        var d = Stand.DeviceFor(portId); var origin = DevicePosition(d); var index = Array.FindIndex(d.Ports, p => p.Id == portId);
        return new Point(origin.X + (AnchorOnRight(Stand.Port(portId)) ? 220 : 0), origin.Y + EquipmentHeaderExtra + 106 + index * 36);
    }
    /// <summary>Outputs sit on the right edge, inputs on the left. A bidirectional port faces the device at its cable's other end.</summary>
    private bool AnchorOnRight(DemoPort port)
    {
        if (port.Direction != PortDirection.Bidirectional) return port.Direction == PortDirection.Output;
        if (Stand.CableFor(port.Id) is not { } cable) return true;
        var own = DevicePosition(Stand.DeviceFor(port.Id)); var peer = DevicePosition(Stand.DeviceFor(cable.From == port.Id ? cable.To : cable.From));
        return peer.X >= own.X;
    }
    private static IBrush CableBrush(string family) => Brush(CableStyle(family).Brush);
    private static Polyline CableSample(string family) => new()
    {
        Points = new Points { new(0, 8), new(24, 8) }, Width = 24, Height = 16,
        Stroke = CableBrush(family), StrokeThickness = 2, IsHitTestVisible = false,
        StrokeDashArray = CableDash(family), Tag = "cable-legend"
    };
    /// <summary>
    /// Network cables fan out from the endpoint with more ports (the switch): each port gets its own vertical lane next to it,
    /// ordered so runs to devices above and below do not cross one another. Same-side ends run around the outside.
    /// </summary>
    private Points NetworkCablePoints(DemoCable cable, Point a, Point b)
    {
        bool rightA = AnchorOnRight(Stand.Port(cable.From)), rightB = AnchorOnRight(Stand.Port(cable.To));
        var fromDevice = Stand.DeviceFor(cable.From); var toDevice = Stand.DeviceFor(cable.To);
        var hubIsFrom = fromDevice.Ports.Length >= toDevice.Ports.Length;
        var hubDevice = hubIsFrom ? fromDevice : toDevice; var hub = hubIsFrom ? a : b; var other = hubIsFrom ? b : a;
        var index = Array.FindIndex(hubDevice.Ports, p => p.Id == (hubIsFrom ? cable.From : cable.To)); var count = hubDevice.Ports.Length;
        var rank = other.Y < hub.Y ? index : count - 1 - index;
        var facing = rightA ? !rightB && a.X + 24 < b.X : rightB && b.X + 24 < a.X;
        double lane;
        if (facing)
        {
            var step = Math.Min(8, (Math.Abs(b.X - a.X) - 24) / Math.Max(1, count));
            lane = hub.X + Math.Sign(other.X - hub.X) * (12 + rank * step);
        }
        else lane = rightA ? Math.Max(a.X, b.X) + 16 + rank * 6 : Math.Min(a.X, b.X) - 16 - rank * 6;
        return new Points { a, new(lane, a.Y), new(lane, b.Y), b };
    }
    private Points CablePoints(DemoCable cable)
    {
        var a = Anchor(cable.From); var b = Anchor(cable.To); var elbow = (a.X + b.X) / 2;
        if (Stand.Port(cable.From).Direction == PortDirection.Bidirectional) return NetworkCablePoints(cable, a, b);
        if (cable.Family != "HDMI" && a.Y > b.Y)
            return new Points { a, new(a.X + 8, a.Y), new(a.X + 8, b.Y + 16), new(b.X - 12, b.Y + 16), new(b.X - 12, b.Y), b };
        return new Points { a, new(elbow, a.Y), new(elbow, b.Y), b };
    }
    private Point CableLabelPosition(DemoCable cable) => CableLabelPositions()[cable.Id];
    private static Size CableLabelSize(DemoCable cable) => new(18 + 7.5 * (cable.Id.Length + 3 + cable.Family.Length), 32);
    /// <summary>Deterministic label placement for any layout: path middle first, then stacked under an endpoint card.</summary>
    private Dictionary<string, Point> CableLabelPositions()
    {
        var blocked = Stand.Devices.Select(d => DeviceBounds(d).Inflate(6)).ToList();
        var result = new Dictionary<string, Point>();
        foreach (var cable in Stand.Cables)
        {
            var size = CableLabelSize(cable); var points = CablePoints(cable);
            var middle = PointAlong(points, .5) - new Vector(size.Width / 2, size.Height / 2);
            var candidates = new List<Point> { middle };
            foreach (var device in new[] { Stand.DeviceFor(cable.From), Stand.DeviceFor(cable.To) })
            {
                var card = DeviceBounds(device);
                for (var row = 0; row < 8; row++) candidates.Add(new Point(card.X, card.Bottom + 8 + row * 36));
            }
            var chosen = candidates.FirstOrDefault(p => !blocked.Any(b => b.Intersects(new Rect(p, size))), middle);
            result[cable.Id] = chosen; blocked.Add(new Rect(chosen, size).Inflate(2));
        }
        return result;
    }
    private static Point PointAlong(Points points, double fraction)
    {
        var total = Enumerable.Range(1, points.Count - 1).Sum(i => Distance(points[i], points[i - 1]));
        var distance = total * fraction;
        for (var i = 1; i < points.Count; i++)
        {
            var length = Distance(points[i], points[i - 1]);
            if (distance <= length && length > 0) return points[i - 1] + (points[i] - points[i - 1]) * (distance / length);
            distance -= length;
        }
        return points[^1];
    }
    private void BuildDiagram()
    {
        // The scene grows with the layout; fit and PDF export use the same extents.
        var extent = Stand.Devices.Select(DeviceBounds).Aggregate(new Rect(0, 0, 812, 710), (all, card) => all.Union(card.Inflate(new Thickness(0, 0, 30, 88))));
        canvas.Width = extent.Right; canvas.Height = extent.Bottom;
        cableSelectionOutline.Stroke = Brush("Focus"); cableSelectionGap.Stroke = Brush("Canvas");
        canvas.Children.Add(cableSelectionOutline); canvas.Children.Add(cableSelectionGap);
        // AV-specific routing is presentation geometry, never installation length or signal state.
        foreach (var c in Stand.Cables)
        {
            var line = new Polyline { Points = CablePoints(c), Stroke = CableBrush(c.Family), StrokeThickness = 2, Tag = "cable:" + c.Id };
            if (CableDash(c.Family) is { } dash)
            {
                var clearance = new Polyline { Points = line.Points, Stroke = Brush("Canvas"), StrokeThickness = 6, IsHitTestVisible = false, Tag = "crossing-clearance:" + c.Id };
                cableClearances[c.Id] = clearance; canvas.Children.Add(clearance);
                line.StrokeDashArray = dash;
            }
            line.PointerPressed += (_, _) => Select(c.Id);
            cables[c.Id] = line; canvas.Children.Add(line);
            // Ethernet and fiber carry traffic both ways; an arrow would claim a direction the model does not have.
            if (Stand.Port(c.From).Direction != PortDirection.Bidirectional) AddDirectionMarker(c.Id);
            var button = Action(c.Id + " · " + c.Family, () => Select(c.Id)); button.MinHeight = 32;
            var position = CableLabelPosition(c); Canvas.SetLeft(button, position.X); Canvas.SetTop(button, position.Y); canvas.Children.Add(button); objects[c.Id] = button;
        }
        foreach (var d in Stand.Devices)
        {
            canvas.Children.Add(BuildDeviceCard(d));
            var image = BuildEquipmentImage(d); equipmentImages[d.Id] = image; canvas.Children.Add(image);
        }
        BuildSockets();
        UpdateDirectionMarkers(0);
    }
    private Image BuildEquipmentImage(DemoDevice d, bool printing = false)
    {
        var image = new Image { Source = (IImage)Application.Current!.FindResource("Equipment-" + d.Equipment)!, Width = 220, Height = EquipmentImageHeight, Stretch = Stretch.Uniform, Tag = d.Id, IsVisible = equipmentImagesToggle.IsChecked == true };
        AutomationProperties.SetName(image, d.Name + " · учебная иллюстрация");
        ToolTip.SetTip(image, d.Name + " · учебная иллюстрация, модель производителя не задана");
        if (!printing) image.PointerPressed += (_, e) => { if (e.GetCurrentPoint(image).Properties.IsLeftButtonPressed) { Select(d.Id); e.Handled = true; } };
        Canvas.SetLeft(image, d.X); Canvas.SetTop(image, d.Y); return image;
    }
    private Border BuildDeviceCard(DemoDevice d, bool printing = false)
    {
        var body = new StackPanel { Spacing = 4 };
        if (printing) body.Children.Add(PrintLabel(d.Name, 32));
        else { var device = Action(d.Name, () => Select(d.Id)); device.Classes.Add("device"); device.HorizontalAlignment = HorizontalAlignment.Stretch; body.Children.Add(device); objects[d.Id] = device; }
        var idLabel = printing ? PrintText(d.Id, 12) : Text(d.Id, "technical"); idLabel.Height = 18; body.Children.Add(idLabel); var profile = printing ? PrintText(d.Profile) : Text(d.Profile, "secondary"); profile.Height = 20; body.Children.Add(profile);
        foreach (var p in d.Ports)
        {
            var occupied = Stand.CableFor(p.Id);
            var portLabel = (occupied == null ? "○ " : "● ") + p.Name + (occupied == null ? " · свободен" : " · " + occupied.Id);
            if (printing) { body.Children.Add(PrintLabel(portLabel, 32)); continue; }
            var port = Action(portLabel, () => Select(p.Id));
            port.Tag = p.Id; port.Classes.Add("port"); port.HorizontalAlignment = HorizontalAlignment.Stretch; ToolTip.SetTip(port, p.Id); body.Children.Add(port); objects[p.Id] = port;
        }
        var border = new Border { Child = body, Width = 220, Padding = new Thickness(8), Background = Brush("Surface"), BorderBrush = Brush("ControlBorder"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Tag = "device-frame:" + d.Id };
        Canvas.SetLeft(border, d.X); Canvas.SetTop(border, d.Y + EquipmentHeaderExtra); return border;
    }
    public void Select(string id)
    {
        if (!Stand.Contains(id)) throw new ArgumentException("Unknown demo object", nameof(id));
        var restoreInspectorFocus = inspector.IsVisualAncestorOf(FocusManager?.GetFocusedElement() as Visual);
        Selection = new Selection(id);
        foreach (var (key, b) in objects) b.Classes.Set("selected", key == id || (Stand.Cables.SingleOrDefault(c => c.Id == id) is { } chosen && (key == chosen.From || key == chosen.To)));
        var cable = Stand.Cables.SingleOrDefault(c => c.Id == id);
        foreach (var (key, line) in cables) line.StrokeThickness = key == id ? 3 : 2;
        if (cables.TryGetValue(id, out var selectedLine)) { cableSelectionOutline.Points = selectedLine.Points; cableSelectionGap.Points = selectedLine.Points; }
        syncing = true; structure.SelectedItem = structure.Items.Cast<ListBoxItem>().First(i => (string)i.Tag! == id); syncing = false;
        inspector.Children.Clear(); inspector.Children.Add(PanelHeading("Инспектор", "Скрыть инспектор", () => { inspectorToggle.IsChecked = false; mainMenuButton.Focus(); })); inspector.Children.Add(Text(id, "technical"));
        if (cable != null)
        {
            inspector.Children.Add(Text(cable.Id + " · " + cable.Family, "heading"));
            inspector.Children.Add(Text("Оба конца соединения", "secondary"));
            Endpoint("От", cable.From); Endpoint("К", cable.To);
            inspector.Children.Add(Text("Состояние сигнала: неизвестно. Движок не реализован. Монтажная длина не задана.", "secondary"));
            inspector.Children.Add(IconAction("Удалить кабель " + cable.Id, "trash", DeleteSelection, "Удалить кабель · Delete"));
        }
        else
        {
            var d = Stand.DeviceFor(id); var p = d.Ports.SingleOrDefault(p => p.Id == id);
            inspector.Children.Add(Text(d.Name, "heading")); inspector.Children.Add(Text(d.Profile, "secondary"));
            if (p != null)
            {
                inspector.Children.Add(Text(p.Name + " · " + p.Family));
                inspector.Children.Add(Action("Все порты устройства", () => Select(d.Id)));
                var connected = Stand.CableFor(p.Id);
                inspector.Children.Add(Action("Подключить порт…", () => OpenPortConnection(p.Id)));
                if (connected == null) inspector.Children.Add(Text(p.Direction == PortDirection.Bidirectional ? "○ Свободен · " + p.Family + " ↔ " + p.Family : "○ Свободен · выход → вход того же типа"));
                else { inspector.Children.Add(Action("К кабелю " + connected.Id, () => Select(connected.Id))); Endpoint("Второй конец", connected.From == id ? connected.To : connected.From); }
                if (connected != null) inspector.Children.Add(Action("Отключить " + connected.Id, () => DisconnectCable(connected.Id)));
            }
            else
            {
                inspector.Children.Add(Text("Порты · " + d.Ports.Count(p => Stand.CableFor(p.Id) != null) + " занято / " + d.Ports.Count(p => Stand.CableFor(p.Id) == null) + " свободно"));
                foreach (var port in d.Ports) { var c = Stand.CableFor(port.Id); inspector.Children.Add(Action(port.Name + " · " + (c?.Id ?? "свободен"), () => Select(port.Id))); }
                Button? panelOpener = null;
                panelOpener = IconAction("Подробная панель устройства", "external-link", () => OpenDevice(d, panelOpener), "Все порты устройства");
                inspector.Children.Add(panelOpener);
                inspector.Children.Add(Action("Соединить автоматически…", () => OpenAutomaticConnection(d.Id)));
                inspector.Children.Add(IconAction("Удалить устройство " + d.Name, "trash", DeleteSelection, "Удалить устройство · Delete"));
            }
            if (d.Id == "display-a") inspector.Children.Add(Text("Демо: фактическое состояние и обратная связь не вычисляются. Соединения можно менять; симуляция ещё не реализована.", "secondary"));
        }
        selectionSummary.Text = "Выбран объект: " + id + ". Выбор сохранён; доступен в схеме и инспекторе.";
        UpdateCableVisibility();
        UpdateDirectionMarkers(animationClock.Elapsed.TotalSeconds);
        UpdateDeleteAvailability();

        if (restoreInspectorFocus) inspector.Children.OfType<Button>().FirstOrDefault()?.Focus();
    }
    private void Endpoint(string prefix, string portId)
    {
        inspector.Children.Add(Text(prefix + ": " + Stand.PortLabel(portId)));
        inspector.Children.Add(Text(portId, "technical"));
        inspector.Children.Add(IconAction("Найти " + Stand.PortLabel(portId), "locate-fixed", () => NavigateTo(portId), "Показать на схеме"));
    }
    private readonly Dictionary<string, Control?> deviceDialogOpeners = new();
    private void OpenDevice(DemoDevice d, Control? opener)
    {
        if (OwnedWindows.FirstOrDefault(w => w.Tag as string == d.Id) is { } existing) { deviceDialogOpeners[d.Id] = opener; existing.Activate(); return; }
        deviceDialogOpeners[d.Id] = opener; var versionAtOpen = standVersion;
        var content = new StackPanel { Spacing = 12, Margin = new Thickness(16) };
        content.Children.Add(Text(d.Name + " · " + d.Id, "heading")); content.Children.Add(Text("Задняя панель · учебная схема портов. Геометрия реального корпуса не задана.", "secondary"));
        foreach (var p in d.Ports)
        {
            var c = Stand.CableFor(p.Id); content.Children.Add(Text(p.Name + " · " + p.Family + " · " + (c == null ? "○ Свободен" : "● Занят · " + c.Id), "heading")); content.Children.Add(Text(p.Id, "technical"));
            if (c != null) content.Children.Add(Text("Другой конец: " + Stand.PortLabel(c.From == p.Id ? c.To : c.From)));
            // Explicit go-to: the panel stays open, the main window shows and focuses the exact target.
            content.Children.Add(Action("Выбрать " + p.Name + " в схеме", () => { Activate(); NavigateTo(p.Id); }));
            if (c != null) content.Children.Add(Action("Показать соединение " + c.Id, () => { Activate(); NavigateTo(c.Id); }));
        }
        var dialog = new Window { Title = d.Name + " — все порты", Width = 560, Height = 600, MinWidth = 420, MinHeight = 360, Content = new ScrollViewer { Content = content }, WindowStartupLocation = WindowStartupLocation.CenterOwner, Tag = d.Id };
        content.Children.Add(Action("Закрыть", dialog.Close));
        dialog.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Escape) { dialog.Close(); e.Handled = true; } };
        // Closing is not navigation: camera, selection and filters stay; only focus goes back.
        dialog.Closed += (_, _) => { deviceDialogOpeners.Remove(d.Id, out var openedBy); RestoreFocusAfterDialog(openedBy, versionAtOpen); };
        dialog.Show(this);
    }
    /// <summary>Returns focus to the dialog opener when nothing changed; otherwise to the current selection, without moving the camera.</summary>
    private void RestoreFocusAfterDialog(Control? opener, int versionAtOpen)
    {
        Activate();
        // Posted so a topology refresh that closed the dialog finishes rebuilding the canvas first.
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (standVersion == versionAtOpen && opener != null && IsUsable(opener)) opener.Focus();
            else FocusSelectionTarget();
        });
    }
    private bool IsUsable(Control control) => TopLevel.GetTopLevel(control) == this && control.IsEffectivelyVisible && control.IsEffectivelyEnabled;
    private void FocusSelectionTarget()
    {
        if (Selection != null && objects.TryGetValue(Selection.Id, out var target) && IsUsable(target)) Viewport.FocusQuietly(target);
        else if (IsUsable(revealFiltered)) revealFiltered.Focus();
    }
    /// <summary>Explicit go-to: schema view, exact selection, camera on the target and focus on it. Filters and history are untouched.</summary>
    private void NavigateTo(string id)
    {
        if (!Stand.Contains(id)) { SetWiringStatus(id + " отсутствует на текущем стенде."); return; }
        Select(id);
        if (currentView != "Схема") SetView("Схема");
        UpdateLayout();
        if (SceneRect(id) is { } rect) Viewport.CenterOn(rect);
        FocusSelectionTarget();
        if (revealFiltered.IsEffectivelyVisible) SetWiringStatus(id + " скрыт фильтром. «Показать выбранное» включит его тип; выделение и камера сохранены.");
    }
    /// <summary>Camera-only "К выбранному": never changes filters, selection or focus.</summary>
    private void FrameSelection()
    {
        if (currentView != "Схема" || Selection == null || SceneRect(Selection.Id) is not { } rect) return;
        Viewport.CenterOn(rect);
    }
    /// <summary>"Показать выбранное": turns on only the selected cable's family, then shows and focuses it.</summary>
    private void ShowFilteredSelection()
    {
        if (Selection == null || Stand.Cables.SingleOrDefault(c => c.Id == Selection.Id) is not { } cable) return;
        CableFilter(cable.Family).IsChecked = true;
        UpdateLayout();
        if (SceneRect(cable.Id) is { } rect) Viewport.CenterOn(rect);
        FocusSelectionTarget();
    }
    /// <summary>Scene rectangle of a selectable object; cables use their label, which also exists while filtered out.</summary>
    private Rect? SceneRect(string id)
    {
        if (objects.TryGetValue(id, out var control) && control.IsVisible && control.TranslatePoint(default, canvas) is { } point) return new Rect(point, control.Bounds.Size);
        if (Stand.Cables.SingleOrDefault(c => c.Id == id) is { } cable) return new Rect(CableLabelPosition(cable), CableLabelSize(cable));
        return null;
    }
    private void SchemaCamera(Action command) { if (currentView == "Схема") command(); }
    /// <summary>Replaces the stand with a ready-made scene (one undo step), shows the schema and fits the whole stand.</summary>
    public void LoadExample(string title, (DemoDevice[] Devices, DemoCable[] Cables) scene)
    {
        CancelWiring(); CancelToolGesture(); CancelLazyConnect(); connectionChoice?.Close();
        Stand.Load(scene.Devices, scene.Cables);
        if (currentView != "Схема") SetView("Схема");
        UpdateLayout(); Viewport.FitScene();
        SetWiringStatus($"{title}: устройств — {Stand.Devices.Length}, кабелей — {Stand.Cables.Length}. Ctrl+Z — вернуть предыдущий стенд.");
    }
    public void SetView(string name)
    {
        if (!viewButtons.ContainsKey(name)) throw new ArgumentException("Unknown view", nameof(name));
        currentView = name;
        foreach (var control in cameraCommands) control.IsEnabled = name == "Схема";
        foreach (var (view, button) in viewButtons) button.IsChecked = view == name;
        Viewport.IsVisible = name == "Схема"; unavailable.IsVisible = name != "Схема";
        // View items remain available; cable filters and wiring apply only to the implemented diagram.
        cableMenu.IsEnabled = name == "Схема";
        CancelWiring(); CancelToolGesture();
        UpdateAnimationTimer();
        UpdateCableVisibility();
        availability.Text = (name == "План" ? "План помещения и импорт чертежей ещё не реализованы." : "3D-движок ещё не выбран и не подключён. Пространственная сцена отсутствует.")
            + " Камера, выделение и фильтры схемы сохранены до возвращения к ней.";
    }
    private void UpdateCableVisibility()
    {
        var visibleCount = 0;
        var selectedHidden = false;
        foreach (var cable in Stand.Cables)
        {
            var visible = CableFilter(cable.Family).IsChecked == true;
            if (visible) visibleCount++;
            if (cables.TryGetValue(cable.Id, out var line)) line.IsVisible = visible;
            if (cableClearances.TryGetValue(cable.Id, out var clearance)) clearance.IsVisible = visible;
            if (objects.TryGetValue(cable.Id, out var label)) label.IsVisible = visible;
            if (directionMarkers.TryGetValue(cable.Id, out var marker)) marker.IsVisible = visible;
            if (!visible && Selection?.Id == cable.Id) selectedHidden = true;
        }
        cableMenu.Header = $"Кабели · {visibleCount}/{Stand.Cables.Length}";
        cableSelectionOutline.IsVisible = cableSelectionGap.IsVisible = Selection != null && cables.TryGetValue(Selection.Id, out var selected) && selected.IsVisible;
        AutomationProperties.SetName(cableMenu, $"Кабели: видимые {visibleCount} из {Stand.Cables.Length}");
        filterNotice.IsVisible = Viewport.IsVisible && (selectedHidden || visibleCount == 0);
        filterNoticeText.Text = selectedHidden
            ? $"{Selection!.Id} скрыт фильтром. Выделение сохранено."
            : "Все кабели скрыты фильтрами. Порты и соединения сохранены.";
        revealFiltered.IsVisible = selectedHidden;
    }
    private void UpdateLayoutMode()
    {
        var showLeft = catalogToggle.IsChecked == true;
        var showRight = inspectorToggle.IsChecked == true;
        var compact = LayoutWidth < 1250;
        // Explicit visibility is independent; compact panels use narrower columns rather than hiding each other.
        workspace.ColumnDefinitions = new ColumnDefinitions($"{(showLeft ? compact ? 220 : 256 : 0)},{(showLeft ? 8 : 0)},*,{(showRight ? 8 : 0)},{(showRight ? compact ? 260 : 304 : 0)}");
        Grid.SetColumn(left, 0); Grid.SetColumn(center, 2); Grid.SetColumn(right, 4);
        left.IsVisible = showLeft; right.IsVisible = showRight; log.IsVisible = logToggle.IsChecked == true;
        UpdateScreenInfo();
    }
    private void UpdateScreenInfo() => screenInfo.Text = $"{ClientSize.Width:0} × {ClientSize.Height:0} · Windows {RenderScaling * 100:0}% · UI {uiScale * 100:0}%";
}
