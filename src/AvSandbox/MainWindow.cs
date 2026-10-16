using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using AvSandbox.Demo;

namespace AvSandbox;

// Presentation and layout only. The synthetic fixture owns topology; no simulated state is inferred.
public sealed class MainWindow : Window
{
    public DemoStand Stand { get; } = new();
    public Selection? Selection { get; private set; }
    private readonly Grid workspace = new();
    private readonly StackPanel inspector = new() { Spacing = 12 };
    private readonly Canvas canvas = new() { Width = 812, Height = 574 };
    private readonly ScrollViewer diagramScroll = new() { HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
    private readonly Border left = new(), right = new();
    private readonly Grid center = new();
    private readonly StackPanel unavailable = new() { Spacing = 16, Margin = new Thickness(32), VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock availability = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock selectionSummary = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock screenInfo = new();
    private readonly Dictionary<string, Button> objects = new();
    private readonly Dictionary<string, Polyline> cables = new();
    private readonly ListBox structure = new();
    private bool syncing, narrow, narrowInspector;
    private readonly TextBlock viewHeading = Text("Схема", "heading");

    public MainWindow()
    {
        Title = "AV Systems Sandbox — демонстрационный прототип";
        Width = 1440; Height = 900; MinWidth = 1024; MinHeight = 640;
        Background = Brush("Shell");
        var shell = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto,Auto"), Margin = new Thickness(8) };
        var toolbar = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(8) };
        toolbar.Children.Add(Text("AV Systems Sandbox  /  HDMI + Control", "heading"));
        var views = Row();
        foreach (var name in new[] { "Схема", "План", "3D" }) views.Children.Add(Action(name, () => SetView(name)));
        Grid.SetColumn(views, 1); toolbar.Children.Add(views); shell.Children.Add(toolbar);
        var controls = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(8, 0, 8, 8) };
        var modes = Row(); modes.Children.Add(Text("Демо · движок не реализован")); modes.Children.Add(Text("t = —", "technical"));
        foreach (var name in new[] { "Запуск", "Пауза", "Шаг", "Сброс" }) { var b = Action(name, () => { }); b.IsEnabled = false; ToolTip.SetTip(b, "Движок симуляции ещё не реализован. Демо не вычисляет состояния."); modes.Children.Add(b); }
        controls.Children.Add(modes);
        var panels = Row(); panels.Children.Add(Action("Каталог / структура", () => ShowPanel(false))); panels.Children.Add(Action("Свойства", () => ShowPanel(true)));
        Grid.SetColumn(panels, 1); controls.Children.Add(panels); Grid.SetRow(controls, 1); shell.Children.Add(controls);
        BuildCatalog();
        left.Background = Brush("Panel"); left.Padding = new Thickness(12);
        right.Background = Brush("Panel"); right.Padding = new Thickness(16); right.Child = new ScrollViewer { Content = inspector };
        center.RowDefinitions = new RowDefinitions("Auto,*"); center.Background = Brush("Canvas");
        var heading = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(16, 12) };
        heading.Children.Add(viewHeading); var fit = Action("К выбранному", RevealSelection); Grid.SetColumn(fit, 1); heading.Children.Add(fit); center.Children.Add(heading);
        BuildDiagram(); diagramScroll.Content = canvas; Grid.SetRow(diagramScroll, 1); center.Children.Add(diagramScroll);
        unavailable.Children.Add(Text("Этот вид пока недоступен", "heading")); unavailable.Children.Add(availability); unavailable.Children.Add(selectionSummary); unavailable.Children.Add(Action("Вернуться к схеме", () => SetView("Схема")));
        Grid.SetRow(unavailable, 1); center.Children.Add(unavailable); unavailable.IsVisible = false;
        workspace.Children.Add(left); workspace.Children.Add(center); workspace.Children.Add(right); Grid.SetRow(workspace, 2); shell.Children.Add(workspace);
        var logRows = new StackPanel { Spacing = 8 };
        logRows.Children.Add(Text("Учебные заметки · это не журнал событий движка", "secondary"));
        logRows.Children.Add(Action("Дисплей A: в макете выбран HDMI 2, C02 приходит в HDMI 1", () => Select("display-a")));
        logRows.Children.Add(Action("C04: обратная связь профиля не определена — состояние неизвестно", () => Select("C04")));
        var log = new Expander { Header = "Журнал · 2 учебные заметки · событий движка нет", IsExpanded = false, Content = new ScrollViewer { Content = logRows, MaxHeight = 160 }, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(8) };
        Grid.SetRow(log, 3); shell.Children.Add(log);
        var footer = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(8, 4) };
        footer.Children.Add(Text("Только осмотр · Tab: фокус · Enter: выбор · данные не сохраняются", "secondary")); Grid.SetColumn(screenInfo, 1); footer.Children.Add(screenInfo); Grid.SetRow(footer, 4); shell.Children.Add(footer);
        Content = shell;
        SizeChanged += (_, _) => UpdateLayoutMode();
        Opened += (_, _) => { UpdateLayoutMode(); UpdateScreenInfo(); };
        PropertyChanged += (_, e) => { if (e.Property.Name == nameof(RenderScaling)) UpdateScreenInfo(); };
        Select("display-a");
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
        var tabs = new TabControl();
        var project = new StackPanel { Spacing = 8 }; project.Children.Add(Text("Учебный стенд · 5 устройств", "heading"));
        var entries = Stand.Devices.SelectMany(d => new[] { (d.Id, d.Name) }.Concat(d.Ports.Select(p => (p.Id, "    " + p.Name)))).Concat(Stand.Cables.Select(c => (c.Id, c.Id + " · " + c.Family))).ToArray();
        foreach (var (id, name) in entries) structure.Items.Add(new ListBoxItem { Content = Text(name), Tag = id });
        structure.SelectionChanged += (_, _) => { if (!syncing && structure.SelectedItem is ListBoxItem { Tag: string id }) Select(id); };
        project.Children.Add(structure);
        tabs.Items.Add(new TabItem { Header = "Структура", Content = new ScrollViewer { Content = project } });
        var catalog = new StackPanel { Spacing = 12 }; catalog.Children.Add(Text("Учебные профили", "heading")); catalog.Children.Add(Text("Размещение и изменение соединений появятся в редакторе. Сейчас доступен осмотр готового стенда.", "secondary"));
        foreach (var d in Stand.Devices) catalog.Children.Add(Action(d.Profile + " → " + d.Name, () => Select(d.Id)));
        tabs.Items.Add(new TabItem { Header = "Каталог", Content = new ScrollViewer { Content = catalog } }); left.Child = tabs;
    }
    private Point Anchor(string portId)
    {
        var d = Stand.DeviceFor(portId); var index = Array.FindIndex(d.Ports, p => p.Id == portId); return new Point(d.X + (portId.Contains("out") || portId.Contains("com-") || portId.EndsWith("rs232") ? 220 : 0), d.Y + 106 + index * 36);
    }
    private void BuildDiagram()
    {
        // AV-specific routing is presentation geometry, never installation length or signal state.
        foreach (var c in Stand.Cables)
        {
            var a = Anchor(c.From); var b = Anchor(c.To); var lane = c.Id switch { "C01" => 246, "C02" => 282, "C03" => 318, _ => 540 };
            var elbow = c.Id switch { "C01" => 266, "C02" => 530, "C03" => 546, _ => 798 };
            var line = new Polyline { Points = new Points { a, new(elbow, a.Y), new(elbow, b.Y), b }, Stroke = Brush("Secondary"), StrokeThickness = 2 };
            if (c.Id == "C04") line.StrokeDashArray = new Avalonia.Collections.AvaloniaList<double> { 4, 3 };
            line.PointerPressed += (_, _) => Select(c.Id);
            cables[c.Id] = line; canvas.Children.Add(line);
            var button = Action(c.Id + " · " + c.Family, () => Select(c.Id)); button.MinHeight = 32;
            Canvas.SetLeft(button, c.Id switch { "C01" => 24, "C02" => 562, "C03" => 562, _ => 290 }); Canvas.SetTop(button, lane - 16); canvas.Children.Add(button); objects[c.Id] = button;
        }
        foreach (var d in Stand.Devices)
        {
            var body = new StackPanel { Spacing = 4 };
            var device = Action(d.Name, () => Select(d.Id)); device.Classes.Add("device"); device.HorizontalAlignment = HorizontalAlignment.Stretch; body.Children.Add(device); objects[d.Id] = device;
            var idLabel = Text(d.Id, "technical"); idLabel.Height = 18; body.Children.Add(idLabel); var profile = Text(d.Profile, "secondary"); profile.Height = 20; body.Children.Add(profile);
            foreach (var p in d.Ports)
            {
                var occupied = Stand.CableFor(p.Id); var port = Action((occupied == null ? "○ " : "● ") + p.Name + (occupied == null ? " · свободен" : " · " + occupied.Id), () => Select(p.Id));
                port.HorizontalAlignment = HorizontalAlignment.Stretch; ToolTip.SetTip(port, p.Id); body.Children.Add(port); objects[p.Id] = port;
            }
            var border = new Border { Child = body, Width = 220, Padding = new Thickness(8), Background = Brush("Surface"), BorderBrush = Brush("ControlBorder"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4) };
            Canvas.SetLeft(border, d.X); Canvas.SetTop(border, d.Y); canvas.Children.Add(border);
        }
    }
    public void Select(string id)
    {
        if (!Stand.Contains(id)) throw new ArgumentException("Unknown demo object", nameof(id));
        Selection = new Selection(id);
        foreach (var (key, b) in objects) b.Classes.Set("selected", key == id || (Stand.Cables.SingleOrDefault(c => c.Id == id) is { } chosen && (key == chosen.From || key == chosen.To)));
        var cable = Stand.Cables.SingleOrDefault(c => c.Id == id);
        foreach (var (key, line) in cables) { line.Stroke = Brush(key == id ? "Focus" : "Secondary"); line.StrokeThickness = key == id ? 3 : 2; }
        syncing = true; structure.SelectedItem = structure.Items.Cast<ListBoxItem>().First(i => (string)i.Tag! == id); syncing = false;
        inspector.Children.Clear(); inspector.Children.Add(Text("Инспектор", "heading")); inspector.Children.Add(Text(id, "technical"));
        if (cable != null)
        {
            inspector.Children.Add(Text(cable.Id + " · " + cable.Family, "heading"));
            inspector.Children.Add(Text("Оба конца соединения", "secondary"));
            Endpoint("От", cable.From); Endpoint("К", cable.To);
            inspector.Children.Add(Text("Состояние сигнала: неизвестно. Движок не реализован. Монтажная длина не задана.", "secondary"));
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
                if (connected == null) inspector.Children.Add(Text("○ Свободен · подключение не реализовано"));
                else { inspector.Children.Add(Action("К кабелю " + connected.Id, () => Select(connected.Id))); Endpoint("Второй конец", connected.From == id ? connected.To : connected.From); }
            }
            else
            {
                inspector.Children.Add(Text("Порты · " + d.Ports.Count(p => Stand.CableFor(p.Id) != null) + " занято / " + d.Ports.Count(p => Stand.CableFor(p.Id) == null) + " свободно"));
                foreach (var port in d.Ports) { var c = Stand.CableFor(port.Id); inspector.Children.Add(Action(port.Name + " · " + (c?.Id ?? "свободен"), () => Select(port.Id))); }
                inspector.Children.Add(Action("Подробная панель устройства", () => OpenDevice(d)));
            }
            if (d.Id == "display-a") inspector.Children.Add(Text("Условие макета: выбран HDMI 2, кабель C02 — в HDMI 1. Фактическое состояние и обратная связь не вычисляются.", "secondary"));
        }
        selectionSummary.Text = "Выбран объект: " + id + ". Выбор сохранён; доступен в схеме и инспекторе.";
        if (narrow) { narrowInspector = true; UpdateLayoutMode(); }
    }
    private void Endpoint(string prefix, string portId)
    {
        inspector.Children.Add(Text(prefix + ": " + Stand.PortLabel(portId)));
        inspector.Children.Add(Text(portId, "technical"));
        inspector.Children.Add(Action("Найти " + Stand.PortLabel(portId), () => { Select(portId); SetView("Схема"); RevealSelection(); }));
    }
    private void OpenDevice(DemoDevice d)
    {
        var content = new StackPanel { Spacing = 12, Margin = new Thickness(16) };
        content.Children.Add(Text(d.Name + " · " + d.Id, "heading")); content.Children.Add(Text("Задняя панель · учебная схема портов. Геометрия реального корпуса не задана.", "secondary"));
        foreach (var p in d.Ports)
        {
            var c = Stand.CableFor(p.Id); content.Children.Add(Text(p.Name + " · " + p.Family + " · " + (c == null ? "○ Свободен" : "● Занят · " + c.Id), "heading")); content.Children.Add(Text(p.Id, "technical"));
            if (c != null) content.Children.Add(Text("Другой конец: " + Stand.PortLabel(c.From == p.Id ? c.To : c.From)));
            content.Children.Add(Action("Выбрать порт в основном окне", () => { Select(p.Id); SetView("Схема"); RevealSelection(); }));
            if (c != null) content.Children.Add(Action("Показать соединение " + c.Id, () => Select(c.Id)));
        }
        var dialog = new Window { Title = d.Name + " — все порты", Width = 560, Height = 600, MinWidth = 420, MinHeight = 360, Content = new ScrollViewer { Content = content }, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        content.Children.Add(Action("Закрыть", dialog.Close));
        dialog.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Escape) dialog.Close(); };
        dialog.Show(this);
    }
    public void SetView(string name)
    {
        viewHeading.Text = name; diagramScroll.IsVisible = name == "Схема"; unavailable.IsVisible = name != "Схема";
        availability.Text = name == "План" ? "План помещения и импорт чертежей ещё не реализованы. Схема учебного стенда доступна." : "3D-движок ещё не выбран и не подключён. Пространственная сцена отсутствует.";
    }
    private void RevealSelection()
    {
        if (Selection != null && objects.TryGetValue(Selection.Id, out var button)) { button.BringIntoView(); button.Focus(); }
    }
    private void ShowPanel(bool showInspector)
    {
        narrowInspector = showInspector; UpdateLayoutMode();
        if (showInspector) inspector.Children.OfType<Button>().FirstOrDefault()?.Focus(); else structure.Focus();
    }
    private void UpdateLayoutMode()
    {
        narrow = ClientSize.Width < 1250;
        workspace.ColumnDefinitions = new ColumnDefinitions(narrow ? "260,8,*,0,0" : "256,8,*,8,304");
        Grid.SetColumn(left, 0); Grid.SetColumn(center, 2); Grid.SetColumn(right, narrow ? 0 : 4);
        left.IsVisible = !narrow || !narrowInspector; right.IsVisible = !narrow || narrowInspector;
        UpdateScreenInfo();
    }
    private void UpdateScreenInfo() => screenInfo.Text = $"{ClientSize.Width:0} × {ClientSize.Height:0} · Windows {RenderScaling * 100:0}%";
}
