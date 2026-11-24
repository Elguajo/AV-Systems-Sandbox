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
    private readonly CheckBox equipmentImagesToggle = new() { Content = "Изображения", IsChecked = true };
    private readonly Polyline cableSelectionOutline = new() { StrokeThickness = 8, IsHitTestVisible = false, Tag = "selection-outline" };
    private readonly Polyline cableSelectionGap = new() { StrokeThickness = 5, IsHitTestVisible = false, Tag = "selection-gap" };
    private readonly Dictionary<string, ToggleButton> viewButtons = new();
    private readonly ListBox structure = new();
    private readonly TextBlock standSummary = new() { TextWrapping = TextWrapping.Wrap, Classes = { "heading" } };
    private bool syncing;
    private readonly ToggleButton catalogToggle = new() { Content = "Каталог / структура", IsChecked = true };
    private readonly ToggleButton inspectorToggle = new() { Content = "Инспектор", IsChecked = true };
    private readonly ToggleButton logToggle = new() { Content = "Журнал", IsChecked = false };
    private readonly Border log = new();
    private readonly CheckBox hdmiFilter = new() { Content = "HDMI", IsChecked = true };
    private readonly CheckBox controlFilter = new() { Content = "Control · RS-232", IsChecked = true };
    private readonly TextBlock cableCount = new();
    private readonly StackPanel cableFilters = new() { Spacing = 8 };
    private readonly Grid filterNotice = new() { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(12, 0, 12, 8), IsVisible = false };
    private readonly TextBlock filterNoticeText = new() { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button revealFiltered;

    public MainWindow()
    {
        Title = "AV Systems Sandbox — демонстрационный прототип";
        Icon = new WindowIcon(Avalonia.Platform.AssetLoader.Open(new Uri("avares://AvSandbox/Assets/AppIcon/app.ico")));
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Width = 1440; Height = 900; MinWidth = 1024; MinHeight = 640;
        Background = Brush("Shell");
        Viewport = new DiagramViewport(canvas);
        Deactivated += (_, _) => Viewport.CancelNavigation();
        var shell = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto,Auto"), Margin = new Thickness(8) };
        var toolbar = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(8, 4, 8, 12) };
        ConfigureToggle(catalogToggle, "Каталог / структура", "panel-left"); toolbar.Children.Add(catalogToggle);
        var identity = Row(); identity.Margin = new Thickness(12, 0); identity.Children.Add(Glyph("box"));
        identity.Children.Add(Text("HDMI / Control · учебный стенд", "heading"));
        Grid.SetColumn(identity, 1); toolbar.Children.Add(identity);
        ConfigureToggle(inspectorToggle, "Инспектор", "panel-right"); Grid.SetColumn(inspectorToggle, 2); toolbar.Children.Add(inspectorToggle);
        shell.Children.Add(toolbar);
        AutomationProperties.SetName(exportPdfButton, "Экспорт PDF");
        ToolTip.SetTip(exportPdfButton, "PDF: вся схема, изображения устройств, типы кабелей и таблица точных портов. Фильтры холста не исключают соединения.");
        exportPdfButton.Click += async (_, _) => await PickPdfFileAsync();
        identity.Children.Add(exportPdfButton);
        AutomationProperties.SetName(equipmentImagesToggle, "Изображения устройств");
        ToolTip.SetTip(equipmentImagesToggle, "Показывать изображения над рамками устройств. Эта настройка учитывается при экспорте в PDF.");
        equipmentImagesToggle.IsCheckedChanged += (_, _) =>
        {
            foreach (var image in equipmentImages.Values) image.IsVisible = equipmentImagesToggle.IsChecked == true;
        };
        identity.Children.Add(equipmentImagesToggle);
        BuildCatalog();
        left.Background = Brush("Panel"); left.Padding = new Thickness(12);
        right.Background = Brush("Panel"); right.Padding = new Thickness(16); right.Child = new ScrollViewer { Content = inspector };
        center.RowDefinitions = new RowDefinitions("Auto,Auto,Auto,*"); center.Background = Brush("Canvas");
        var heading = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(12, 8) };
        var views = Row(); views.Spacing = 4;
        foreach (var (name, icon) in new[] { ("Схема", "layout-grid"), ("План", "map"), ("3D", "cuboid") })
        {
            var button = new ToggleButton { Content = IconLabel(icon, name), IsChecked = name == "Схема" };
            AutomationProperties.SetName(button, name); ToolTip.SetTip(button, name == "Схема" ? "Логическая схема" : name + " — пока недоступен");
            button.Click += (_, _) => SetView(name); viewButtons[name] = button; views.Children.Add(button);
        }
        heading.Children.Add(views);
        var camera = Row(); camera.Spacing = 4; var zoom = Text("100%", "technical");
        var zoomMenu = new ContextMenu();
        foreach (var percent in new[] { 35, 50, 75, 100, 150, 200, 250 })
        {
            var preset = new MenuItem { Header = $"{percent}%" };
            preset.Click += (_, _) => Viewport.SetZoom(percent / 100.0);
            zoomMenu.Items.Add(preset);
        }
        zoomMenu.Items.Add(new Separator());
        var fit = new MenuItem { Header = "Весь стенд · Shift+1" };
        fit.Click += (_, _) => Viewport.FitScene(); zoomMenu.Items.Add(fit);
        var zoomButton = new Button { Content = zoom, ContextMenu = zoomMenu };
        AutomationProperties.SetName(zoomButton, "Масштаб схемы");
        ToolTip.SetTip(zoomButton, "Выбрать масштаб · Shift+0: 100% · Shift+1: весь стенд");
        zoomButton.Click += (_, _) => zoomMenu.Open(zoomButton);
        Viewport.CameraChanged += () => zoom.Text = $"{Viewport.Zoom * 100:0}%";
        camera.Children.Add(IconAction("Уменьшить масштаб", "minus", () => Viewport.ZoomAtCenter(1 / 1.12)));
        camera.Children.Add(zoomButton); camera.Children.Add(IconAction("Увеличить масштаб", "plus", () => Viewport.ZoomAtCenter(1.12)));
        camera.Children.Add(IconAction("Весь стенд", "maximize", Viewport.FitScene)); camera.Children.Add(IconAction("К выбранному", "locate-fixed", RevealSelection));
        Grid.SetColumn(camera, 1); heading.Children.Add(camera);
        cableFilters.Children.Add(heading);
        var filters = Row(); filters.Margin = new Thickness(12, 0, 12, 8);
        filters.Children.Add(Text("Кабели", "secondary"));
        foreach (var filter in new[] { hdmiFilter, controlFilter })
        {
            AutomationProperties.SetName(filter, "Кабели: " + filter.Content);
            var family = filter == hdmiFilter ? "HDMI" : "Control RS-232";
            var legend = Row(); legend.Spacing = 4;
            legend.Children.Add(CableSample(family)); legend.Children.Add(Text(filter.Content!.ToString()!)); filter.Content = legend;
            ToolTip.SetTip(filter, (filter == hdmiFilter ? "HDMI: бирюзовая сплошная линия" : "RS-232: фиолетовая штриховая линия") + ". Видимость на схеме; PDF включает все соединения.");
            filter.IsCheckedChanged += (_, _) => UpdateCableVisibility();
            filters.Children.Add(filter);
        }
        cableCount.Classes.Add("technical"); filters.Children.Add(cableCount);
        filters.Children.Add(IconAction("Показать все кабели", "rotate-ccw", () => { hdmiFilter.IsChecked = true; controlFilter.IsChecked = true; }));
        cableFilters.Children.Add(filters); center.Children.Add(cableFilters);
        revealFiltered = Action("Показать выбранное", RevealSelection);
        filterNotice.Children.Add(filterNoticeText); Grid.SetColumn(revealFiltered, 1); filterNotice.Children.Add(revealFiltered);
        Grid.SetRow(filterNotice, 1); center.Children.Add(filterNotice);
        BuildDiagram(); UpdateCableVisibility(); Grid.SetRow(Viewport, 3); center.Children.Add(Viewport);
        ToolTip.SetTip(Viewport, "Колесо: масштаб у указателя · Space + перетаскивание или средняя кнопка: перемещение · Shift + колесо: по горизонтали · Shift+0: 100% · Shift+1 / Home: весь стенд · Escape: отмена");
        unavailable.Children.Add(Text("Этот вид пока недоступен", "heading")); unavailable.Children.Add(availability); unavailable.Children.Add(selectionSummary); unavailable.Children.Add(Action("Вернуться к схеме", () => SetView("Схема")));
        Grid.SetRow(unavailable, 3); center.Children.Add(unavailable); unavailable.IsVisible = false;
        workspace.Children.Add(left); workspace.Children.Add(center); workspace.Children.Add(right);
        var workspaceFrame = new Border { Child = workspace, CornerRadius = (CornerRadius)Application.Current!.FindResource("ContainerRadius")!, ClipToBounds = true, Background = Brush("Surface") };
        Grid.SetRow(workspaceFrame, 1); shell.Children.Add(workspaceFrame);
        var logRows = new StackPanel { Spacing = 8 };
        logRows.Children.Add(Text("Учебные заметки · это не журнал событий движка", "secondary"));
        logRows.Children.Add(Action("Дисплей A: в макете выбран HDMI 2, C02 приходит в HDMI 1", () => SelectIfPresent("display-a")));
        logRows.Children.Add(Action("C04: обратная связь профиля не определена — состояние неизвестно", () => SelectIfPresent("C04")));
        var logHeader = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        logHeader.Children.Add(Text("Журнал · 2 учебные заметки · событий движка нет", "heading"));
        var closeLog = IconAction("Скрыть журнал", "x", () => { logToggle.IsChecked = false; logToggle.Focus(); }); Grid.SetColumn(closeLog, 1); logHeader.Children.Add(closeLog);
        var logBody = new StackPanel { Spacing = 8 }; logBody.Children.Add(logHeader); logBody.Children.Add(logRows);
        log.Child = new ScrollViewer { Content = logBody, MaxHeight = 180 }; log.Padding = new Thickness(12); log.Background = Brush("Panel"); log.Margin = new Thickness(0, 8, 0, 0);
        Grid.SetRow(log, 2); shell.Children.Add(log);
        var footer = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(4, 8, 4, 0) };
        ConfigureToggle(logToggle, "Журнал", "scroll-text", "Журнал · 2 заметки"); footer.Children.Add(logToggle);
        var modes = Row(); modes.Spacing = 4; modes.HorizontalAlignment = HorizontalAlignment.Center;
        modes.Children.Add(Text("Демо · без симуляции", "secondary")); modes.Children.Add(Text("t = —", "technical"));
        foreach (var (name, icon) in new[] { ("Запуск", "play"), ("Пауза", "pause"), ("Шаг", "step-forward"), ("Сброс", "rotate-ccw") })
        {
            var button = IconAction(name, icon, () => { }); button.IsEnabled = false;
            ToolTip.SetTip(button, name + ": движок симуляции ещё не реализован"); modes.Children.Add(button);
        }
        Grid.SetColumn(modes, 1); footer.Children.Add(modes);
        screenInfo.Classes.Add("technical"); screenInfo.Classes.Add("secondary"); Grid.SetColumn(screenInfo, 2); footer.Children.Add(screenInfo);
        Grid.SetRow(footer, 3); shell.Children.Add(footer);
        WindowDecorations = WindowDecorations.Full;
        var root = new Grid { RowDefinitions = new RowDefinitions("48,*") };
        root.Children.Add(BuildTitleBar());
        Grid.SetRow(shell, 1); root.Children.Add(shell);
        Content = root;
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
            if (ClientSize.Width < 1250) inspectorToggle.IsChecked = false;
            UpdateLayoutMode(); UpdateScreenInfo();
        };
        PropertyChanged += (_, e) => { if (e.Property.Name == nameof(RenderScaling)) UpdateScreenInfo(); };
        Select("display-a");
    }

    private Control BuildTitleBar()
    {
        var bar = new Grid { ColumnDefinitions = new ColumnDefinitions("*"), Background = Brush("Shell") };
        var menu = new Menu { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0) };
        MenuItem Item(string label, System.Action action)
        {
            var item = new MenuItem { Header = label };
            item.Click += (_, _) => action(); return item;
        }
        var file = new MenuItem { Header = "_Файл", ItemsSource = new object[] {
            Item("Экспорт схемы в PDF…", () => _ = PickPdfFileAsync()),
            new MenuItem { Header = "Открытие и сохранение — в следующем этапе", IsEnabled = false },
            new Separator(), Item("Выход", Close) } };
        undoMenu = Item("Отменить · Ctrl+Z", UndoWiring);
        redoMenu = Item("Повторить · Ctrl+Y", RedoWiring);
        var edit = new MenuItem { Header = "_Правка", ItemsSource = new object[] { undoMenu, redoMenu } };
        var view = new MenuItem { Header = "_Вид", ItemsSource = new object[] {
            Item("Каталог / структура", () => catalogToggle.IsChecked = catalogToggle.IsChecked != true),
            Item("Инспектор", () => inspectorToggle.IsChecked = inspectorToggle.IsChecked != true),
            Item("Журнал", () => logToggle.IsChecked = logToggle.IsChecked != true),
            new Separator(), Item("Весь стенд", Viewport.FitScene),
            Item("К выбранному", RevealSelection) } };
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
        menu.ItemsSource = new[] { file, edit, view, help }; bar.Children.Add(menu);
        return bar;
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
        browser.Children.Add(PanelHeading("Обозреватель", "Скрыть каталог", () => { catalogToggle.IsChecked = false; catalogToggle.Focus(); }));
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
        return new Point(origin.X + (Stand.Port(portId).Direction == PortDirection.Output ? 220 : 0), origin.Y + EquipmentHeaderExtra + 106 + index * 36);
    }
    private static IBrush CableBrush(string family) => Brush(family == "HDMI" ? "CableHdmi" : "CableControl");
    private static Polyline CableSample(string family) => new()
    {
        Points = new Points { new(0, 8), new(24, 8) }, Width = 24, Height = 16,
        Stroke = CableBrush(family), StrokeThickness = 2, IsHitTestVisible = false,
        StrokeDashArray = family == "HDMI" ? null : new Avalonia.Collections.AvaloniaList<double> { 4, 3 }, Tag = "cable-legend"
    };
    private Points CablePoints(DemoCable cable)
    {
        var a = Anchor(cable.From); var b = Anchor(cable.To); var elbow = (a.X + b.X) / 2;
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
            if (c.Family != "HDMI")
            {
                var clearance = new Polyline { Points = line.Points, Stroke = Brush("Canvas"), StrokeThickness = 6, IsHitTestVisible = false, Tag = "crossing-clearance:" + c.Id };
                cableClearances[c.Id] = clearance; canvas.Children.Add(clearance);
            }
            if (c.Family != "HDMI") line.StrokeDashArray = new Avalonia.Collections.AvaloniaList<double> { 4, 3 };
            line.PointerPressed += (_, _) => Select(c.Id);
            cables[c.Id] = line; canvas.Children.Add(line);
            AddDirectionMarker(c.Id);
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
        inspector.Children.Clear(); inspector.Children.Add(PanelHeading("Инспектор", "Скрыть инспектор", () => { inspectorToggle.IsChecked = false; inspectorToggle.Focus(); })); inspector.Children.Add(Text(id, "technical"));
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
                if (connected == null) inspector.Children.Add(Text("○ Свободен · выход → вход того же типа"));
                else { inspector.Children.Add(Action("К кабелю " + connected.Id, () => Select(connected.Id))); Endpoint("Второй конец", connected.From == id ? connected.To : connected.From); }
                if (connected != null) inspector.Children.Add(Action("Отключить " + connected.Id, () => DisconnectCable(connected.Id)));
            }
            else
            {
                inspector.Children.Add(Text("Порты · " + d.Ports.Count(p => Stand.CableFor(p.Id) != null) + " занято / " + d.Ports.Count(p => Stand.CableFor(p.Id) == null) + " свободно"));
                foreach (var port in d.Ports) { var c = Stand.CableFor(port.Id); inspector.Children.Add(Action(port.Name + " · " + (c?.Id ?? "свободен"), () => Select(port.Id))); }
                inspector.Children.Add(IconAction("Подробная панель устройства", "external-link", () => OpenDevice(d), "Все порты устройства"));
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
        inspector.Children.Add(IconAction("Найти " + Stand.PortLabel(portId), "locate-fixed", () => { Select(portId); SetView("Схема"); RevealSelection(); }, "Показать на схеме"));
    }
    private void OpenDevice(DemoDevice d)
    {
        if (OwnedWindows.FirstOrDefault(w => w.Tag as string == d.Id) is { } existing) { existing.Activate(); return; }
        var content = new StackPanel { Spacing = 12, Margin = new Thickness(16) };
        content.Children.Add(Text(d.Name + " · " + d.Id, "heading")); content.Children.Add(Text("Задняя панель · учебная схема портов. Геометрия реального корпуса не задана.", "secondary"));
        foreach (var p in d.Ports)
        {
            var c = Stand.CableFor(p.Id); content.Children.Add(Text(p.Name + " · " + p.Family + " · " + (c == null ? "○ Свободен" : "● Занят · " + c.Id), "heading")); content.Children.Add(Text(p.Id, "technical"));
            if (c != null) content.Children.Add(Text("Другой конец: " + Stand.PortLabel(c.From == p.Id ? c.To : c.From)));
            content.Children.Add(Action("Выбрать " + p.Name + " в схеме", () => { Select(p.Id); SetView("Схема"); RevealSelection(); }));
            if (c != null) content.Children.Add(Action("Показать соединение " + c.Id, () => Select(c.Id)));
        }
        var dialog = new Window { Title = d.Name + " — все порты", Width = 560, Height = 600, MinWidth = 420, MinHeight = 360, Content = new ScrollViewer { Content = content }, WindowStartupLocation = WindowStartupLocation.CenterOwner, Tag = d.Id };
        content.Children.Add(Action("Закрыть", dialog.Close));
        dialog.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Escape) dialog.Close(); };
        dialog.Closed += (_, _) => { Activate(); RevealSelection(); };
        dialog.Show(this);
    }
    public void SetView(string name)
    {
        if (!viewButtons.ContainsKey(name)) throw new ArgumentException("Unknown view", nameof(name));
        foreach (var (view, button) in viewButtons) button.IsChecked = view == name;
        Viewport.IsVisible = name == "Схема"; unavailable.IsVisible = name != "Схема";
        // View tabs remain available; cable filters apply only to the implemented diagram.
        cableFilters.Children[1].IsVisible = name == "Схема";
        wiringPanel.IsVisible = name == "Схема";
        CancelWiring(); CancelToolGesture();
        UpdateAnimationTimer();
        UpdateCableVisibility();
        availability.Text = name == "План" ? "План помещения и импорт чертежей ещё не реализованы. Схема учебного стенда доступна." : "3D-движок ещё не выбран и не подключён. Пространственная сцена отсутствует.";
    }
    private void RevealSelection()
    {
        if (Selection != null && Stand.Cables.SingleOrDefault(c => c.Id == Selection.Id) is { } cable)
        {
            if (cable.Family == "HDMI") hdmiFilter.IsChecked = true;
            else controlFilter.IsChecked = true;
        }
        if (Selection != null && objects.TryGetValue(Selection.Id, out var button)) { Viewport.Reveal(button); button.Focus(); }
    }
    private void UpdateCableVisibility()
    {
        var visibleCount = 0;
        var selectedHidden = false;
        foreach (var cable in Stand.Cables)
        {
            var visible = (cable.Family == "HDMI" ? hdmiFilter : controlFilter).IsChecked == true;
            if (visible) visibleCount++;
            if (cables.TryGetValue(cable.Id, out var line)) line.IsVisible = visible;
            if (cableClearances.TryGetValue(cable.Id, out var clearance)) clearance.IsVisible = visible;
            if (objects.TryGetValue(cable.Id, out var label)) label.IsVisible = visible;
            if (directionMarkers.TryGetValue(cable.Id, out var marker)) marker.IsVisible = visible;
            if (!visible && Selection?.Id == cable.Id) selectedHidden = true;
        }
        cableCount.Text = $"{visibleCount}/{Stand.Cables.Length}";
        cableSelectionOutline.IsVisible = cableSelectionGap.IsVisible = Selection != null && cables.TryGetValue(Selection.Id, out var selected) && selected.IsVisible;
        AutomationProperties.SetName(cableCount, $"Видимые кабели: {visibleCount} из {Stand.Cables.Length}");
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
        var compact = ClientSize.Width < 1250;
        // Explicit visibility is independent; compact panels use narrower columns rather than hiding each other.
        workspace.ColumnDefinitions = new ColumnDefinitions($"{(showLeft ? compact ? 220 : 256 : 0)},{(showLeft ? 8 : 0)},*,{(showRight ? 8 : 0)},{(showRight ? compact ? 260 : 304 : 0)}");
        Grid.SetColumn(left, 0); Grid.SetColumn(center, 2); Grid.SetColumn(right, 4);
        left.IsVisible = showLeft; right.IsVisible = showRight; log.IsVisible = logToggle.IsChecked == true;
        UpdateScreenInfo();
    }
    private void UpdateScreenInfo() => screenInfo.Text = $"{ClientSize.Width:0} × {ClientSize.Height:0} · Windows {RenderScaling * 100:0}%";
}
