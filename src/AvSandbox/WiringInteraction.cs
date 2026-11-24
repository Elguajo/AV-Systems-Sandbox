using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvSandbox.Demo;

namespace AvSandbox;

public sealed partial class MainWindow
{
    private const double PortHitSize = 24;

    private enum CableDropArea { Blocked, Background, Ambiguous }

    private readonly StackPanel wiringPanel = new() { Margin = new Thickness(12, 0, 12, 8), Spacing = 4 };
    private readonly TextBlock wiringStatus = new() { TextWrapping = TextWrapping.Wrap };
    private readonly CheckBox animateCables = new() { Content = "Анимация", IsChecked = true };
    private readonly Dictionary<string, Polygon> directionMarkers = new();
    private readonly Stopwatch animationClock = new();
    private readonly DispatcherTimer animationTimer = new() { Interval = TimeSpan.FromMilliseconds(40) };
    private MenuItem undoMenu = null!, redoMenu = null!;
    private Button undoButton = null!, redoButton = null!;
    private string? gesturePort;
    private DemoCable? gestureCable;
    private Point gestureStart;
    private bool gestureMoved;
    private IPointer? wiringPointer;
    private Polyline? wirePreview;

    private void InitializeWiring()
    {
        var actions = Row();
        actions.Children.Add(Action("Автоподключение…", () =>
        {
            if (Stand.Devices.Length < 2) { SetWiringStatus("Для автоподключения нужны два устройства."); return; }
            OpenAutomaticConnection(Selection == null || Stand.Cables.Any(c => c.Id == Selection.Id) ? Stand.Devices[0].Id : Stand.DeviceFor(Selection.Id).Id);
        }));
        undoButton = IconAction("Отменить · Ctrl+Z", "rotate-ccw", UndoWiring);
        redoButton = Action("Повторить", RedoWiring);
        actions.Children.Add(undoButton); actions.Children.Add(redoButton);
        AutomationProperties.SetName(animateCables, "Анимация направления кабелей");
        ToolTip.SetTip(animateCables, "Выход → вход. Направление соединения, не наличие сигнала. Отключите для неподвижных стрелок.");
        animateCables.IsCheckedChanged += (_, _) => { UpdateAnimationTimer(); UpdateDirectionMarkers(0); };
        actions.Children.Add(animateCables); wiringPanel.Children.Add(actions);
        wiringStatus.Classes.Add("secondary");
        wiringStatus.Text = "Порт → порт · тяните коннектор. Стрелки — направление, не сигнал.";
        wiringPanel.Children.Add(wiringStatus); Grid.SetRow(wiringPanel, 2); center.Children.Add(wiringPanel);
        Stand.Changed += RefreshWiring;
        Viewport.AddHandler(PointerPressedEvent, BeginWiring, RoutingStrategies.Tunnel);
        Viewport.AddHandler(PointerMovedEvent, MoveWiring, RoutingStrategies.Tunnel);
        Viewport.AddHandler(PointerReleasedEvent, FinishWiring, RoutingStrategies.Tunnel);
        Viewport.PointerCaptureLost += (_, _) => CancelWiring();
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Escape && gesturePort != null) { CancelWiring(); SetWiringStatus("Подключение отменено; исходное соединение сохранено."); e.Handled = true; }
            if (e.Source is TextBox || (e.Source as Visual)?.GetVisualAncestors().OfType<TextBox>().Any() == true) return;
            if (e.KeyModifiers == KeyModifiers.Control && e.Key is Key.Z or Key.Y)
            {
                if (e.Key == Key.Z) UndoWiring(); else RedoWiring();
                e.Handled = true;
            }
        }, RoutingStrategies.Tunnel);
        animationTimer.Tick += (_, _) => UpdateDirectionMarkers(animationClock.Elapsed.TotalSeconds);
        Opened += (_, _) => { animationClock.Start(); UpdateAnimationTimer(); };
        Closed += (_, _) => { animationTimer.Stop(); animationClock.Stop(); CancelWiring(); };
        UpdateHistoryActions();
    }

    private void BuildSockets()
    {
        foreach (var port in Stand.Devices.SelectMany(d => d.Ports))
        {
            var circle = new Ellipse { Width = 8, Height = 8, Stroke = Brush("ControlBorder"), StrokeThickness = 2,
                Fill = Stand.CableFor(port.Id) == null ? Brush("Surface") : Brush("Text"), IsHitTestVisible = false };
            var socket = new Button { Content = circle, Tag = port.Id, Width = PortHitSize, Height = PortHitSize, MinHeight = PortHitSize, Padding = new Thickness(0),
                HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(socket, "Коннектор " + Stand.PortLabel(port.Id));
            ToolTip.SetTip(socket, Stand.PortLabel(port.Id) + (port.Direction == PortDirection.Output ? " · выход" : " · вход") + " · тяните к другому порту; Escape — отмена");
            socket.Click += (_, _) => Select(port.Id);
            var anchor = Anchor(port.Id); Canvas.SetLeft(socket, anchor.X - PortHitSize / 2); Canvas.SetTop(socket, anchor.Y - PortHitSize / 2); canvas.Children.Add(socket);
        }
    }

    private void BeginWiring(object? sender, PointerPressedEventArgs e)
    {
        var properties = e.GetCurrentPoint(Viewport).Properties;
        if (e.Handled || Viewport.IsPanning || Viewport.IsPanPress(properties) || properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed || activeTool == CanvasTool.Device) return;
        var position = e.GetPosition(Viewport);
        var (portId, area) = FindWiringTarget(position);
        if (portId == null)
        {
            if (area == CableDropArea.Ambiguous) SetWiringStatus("Увеличьте масштаб или выберите точный порт в инспекторе.");
            return;
        }
        CancelWiring();
        gesturePort = portId; gestureCable = Stand.CableFor(portId); gestureStart = position;
        wiringPointer = e.Pointer; e.Pointer.Capture(Viewport);
        SetWiringStatus("Тяните к совместимому порту. Занятый конец на пустой фон — отключить; Escape — отменить.");
        e.Handled = true;
    }

    private (string? PortId, CableDropArea Area) FindWiringTarget(Point position)
    {
        var bounds = new Rect(Viewport.Bounds.Size);
        if (!bounds.Contains(position) || Viewport.TranslatePoint(position, canvas) is not { } scenePoint)
            return (null, CableDropArea.Blocked);

        var hit = canvas.InputHitTest(scenePoint) as Visual;
        var button = hit as Button ?? hit?.GetVisualAncestors().OfType<Button>().FirstOrDefault();
        if (button?.Tag is string portId)
        {
            // A clipped socket rim is not a visible port. Labeled port rows are also explicit targets.
            return button.Parent != canvas || IsVisibleSocket(portId, bounds, out _)
                ? (portId, CableDropArea.Blocked) : (null, CableDropArea.Blocked);
        }
        if (hit != null && hit != canvas) return (null, CableDropArea.Blocked);
        if (Viewport.Zoom >= 1) return (null, CableDropArea.Background);

        // Supplement the scaled controls on bare canvas. An overlap is neither a target nor a disconnect area.
        string? candidate = null;
        var half = PortHitSize / 2;
        foreach (var port in Stand.Devices.SelectMany(d => d.Ports))
        {
            if (!IsVisibleSocket(port.Id, bounds, out var center) ||
                Math.Abs(position.X - center.X) > half || Math.Abs(position.Y - center.Y) > half) continue;
            if (candidate != null) return (null, CableDropArea.Ambiguous);
            candidate = port.Id;
        }
        return (candidate, CableDropArea.Background);
    }

    private bool IsVisibleSocket(string portId, Rect bounds, out Point center)
    {
        var position = canvas.TranslatePoint(Anchor(portId), Viewport);
        center = position.GetValueOrDefault();
        return position.HasValue && bounds.Contains(center);
    }

    private void MoveWiring(object? sender, PointerEventArgs e)
    {
        if (gesturePort == null || e.Pointer != wiringPointer) return;
        gestureMoved |= Distance(e.GetPosition(Viewport), gestureStart) >= 4;
        if (!gestureMoved) return;
        wirePreview ??= new Polyline { Stroke = Brush("Focus"), StrokeThickness = 2, StrokeDashArray = new Avalonia.Collections.AvaloniaList<double> { 4, 3 }, IsHitTestVisible = false };
        if (!canvas.Children.Contains(wirePreview)) canvas.Children.Add(wirePreview);
        var fixedPort = FixedGesturePort(); var a = Anchor(fixedPort); var b = e.GetPosition(canvas);
        wirePreview.Points = new Points { a, new((a.X + b.X) / 2, a.Y), new((a.X + b.X) / 2, b.Y), b };
        e.Handled = true;
    }

    private string FixedGesturePort() => gestureCable == null ? gesturePort! : gestureCable.From == gesturePort ? gestureCable.To : gestureCable.From;

    private void FinishWiring(object? sender, PointerReleasedEventArgs e)
    {
        if (gesturePort == null || e.Pointer != wiringPointer || e.InitialPressMouseButton != MouseButton.Left) return;
        var start = gesturePort; var old = gestureCable; var fixedPort = FixedGesturePort(); var moved = gestureMoved;
        var (target, area) = FindWiringTarget(e.GetPosition(Viewport));
        CancelWiring(); e.Handled = true;
        if (!moved) { if (activeTool == CanvasTool.Cable) CablePortClicked(start); else Select(start); return; }
        if (target == start) { SetWiringStatus("Соединение не изменено."); return; }
        if (target != null) ConnectPorts(fixedPort, target, old?.Id);
        else if (old != null && area == CableDropArea.Background) DisconnectCable(old.Id);
        else if (area == CableDropArea.Ambiguous) SetWiringStatus("Подключение отменено. Увеличьте масштаб или выберите точный порт в инспекторе.");
        else SetWiringStatus("Подключение отменено. Отпустите над видимым коннектором.");
    }

    private void CancelWiring()
    {
        gesturePort = null; gestureCable = null; gestureMoved = false;
        if (wirePreview != null) canvas.Children.Remove(wirePreview); wirePreview = null;
        var pointer = wiringPointer; wiringPointer = null; pointer?.Capture(null);
    }

    private void ConnectPorts(string first, string second, string? replacing = null)
    {
        if (!Stand.TryConnect(first, second, replacing, out var cable, out var error)) { SetWiringStatus(error!); return; }
        Select(cable!.Id); RevealSelection(); SetWiringStatus(cable.Id + ": " + Stand.PortLabel(cable.From) + " → " + Stand.PortLabel(cable.To));
    }
    private void DisconnectCable(string id)
    {
        CancelWiring();
        if (Stand.Disconnect(id)) SetWiringStatus(id + " отключён. Можно отменить через Ctrl+Z.");
    }
    private void UndoWiring() { CancelWiring(); CancelToolGesture(); if (Stand.Undo()) SetWiringStatus("Изменение стенда отменено."); }
    private void RedoWiring() { CancelWiring(); CancelToolGesture(); if (Stand.Redo()) SetWiringStatus("Изменение стенда повторено."); }
    private void UpdateHistoryActions()
    {
        undoMenu.IsEnabled = undoButton.IsEnabled = Stand.CanUndo;
        redoMenu.IsEnabled = redoButton.IsEnabled = Stand.CanRedo;
    }
    private void SetWiringStatus(string text) => wiringStatus.Text = text;

    private void RefreshWiring()
    {
        CancelWiring();
        var selected = Selection?.Id;
        foreach (var dialog in OwnedWindows.Where(w => w.Tag is string id && Stand.Devices.Any(d => d.Id == id)).ToArray()) dialog.Close();
        canvas.Children.Clear(); objects.Clear(); cables.Clear(); cableClearances.Clear(); directionMarkers.Clear(); equipmentImages.Clear();
        BuildDiagram(); RefreshStructure();
        var fallback = selected != null && Stand.Contains(selected) ? selected : Stand.Devices.FirstOrDefault()?.Id;
        if (fallback != null) Select(fallback); else ClearSelection();
        UpdateHistoryActions(); UpdateCableVisibility();
    }

    private void OpenPortConnection(string portId)
    {
        var old = Stand.CableFor(portId);
        var fixedPort = old == null ? portId : old.From == portId ? old.To : old.From;
        var targets = Stand.Devices.SelectMany(d => d.Ports).Where(p => p.Id != portId && Stand.ConnectionError(fixedPort, p.Id, old?.Id) == null).ToArray();
        var choice = new ComboBox { ItemsSource = targets.Select(p => Stand.PortLabel(p.Id)).ToArray(), SelectedIndex = targets.Length > 0 ? 0 : -1,
            HorizontalAlignment = HorizontalAlignment.Stretch, MinHeight = 32 };
        AutomationProperties.SetName(choice, "Совместимый свободный порт");
        var body = new StackPanel { Margin = new Thickness(16), Spacing = 12 };
        body.Children.Add(Text("Подключить: " + Stand.PortLabel(portId), "heading"));
        body.Children.Add(Text("Совместимый свободный порт", "secondary")); body.Children.Add(choice);
        if (targets.Length == 0) body.Children.Add(Text("Нет свободных совместимых портов. Исходное соединение сохранено."));
        var dialog = ConnectionDialog("Подключение порта", body);
        var connect = Action("Соединить", () => { if (choice.SelectedIndex >= 0) { ConnectPorts(fixedPort, targets[choice.SelectedIndex].Id, old?.Id); dialog.Close(); } });
        connect.IsEnabled = targets.Length > 0; body.Children.Add(connect); body.Children.Add(Action("Отмена", dialog.Close));
        dialog.ShowDialog(this);
    }

    private void OpenAutomaticConnection(string sourceId)
    {
        var body = new StackPanel { Margin = new Thickness(16), Spacing = 12 };
        body.Children.Add(Text("Автоматический подбор портов", "heading"));
        body.Children.Add(Text("Два устройства → одна свободная пара выхода и входа. Другие кабели не заменяются.", "secondary"));
        var devices = Stand.Devices;
        ComboBox DeviceChoice(string name, int index)
        {
            var combo = new ComboBox { ItemsSource = devices.Select(d => d.Name).ToArray(), SelectedIndex = index, HorizontalAlignment = HorizontalAlignment.Stretch, MinHeight = 32 };
            AutomationProperties.SetName(combo, name); return combo;
        }
        var source = DeviceChoice("Первое устройство", Array.FindIndex(devices, d => d.Id == sourceId));
        var target = DeviceChoice("Второе устройство", Array.FindIndex(devices, d => d.Id != sourceId && Stand.FindAutomaticConnection(sourceId, d.Id) != null));
        if (target.SelectedIndex < 0) target.SelectedIndex = Array.FindIndex(devices, d => d.Id != sourceId);
        body.Children.Add(Text("Первое устройство")); body.Children.Add(source); body.Children.Add(Text("Второе устройство")); body.Children.Add(target);
        var preview = Text(""); body.Children.Add(preview);
        var dialog = ConnectionDialog("Автоподключение", body);
        DemoPortPair? pair = null;
        var connect = Action("Соединить выбранную пару", () => { if (pair != null) { ConnectPorts(pair.From, pair.To); dialog.Close(); } });
        void UpdatePair()
        {
            pair = source.SelectedIndex < 0 || target.SelectedIndex < 0 ? null : Stand.FindAutomaticConnection(devices[source.SelectedIndex].Id, devices[target.SelectedIndex].Id);
            preview.Text = pair == null ? "Нет свободной совместимой пары. Освободите порт или выберите другие устройства." : Stand.PortLabel(pair.From) + " → " + Stand.PortLabel(pair.To) + " · " + Stand.Port(pair.From).Family;
            connect.IsEnabled = pair != null;
        }
        source.SelectionChanged += (_, _) => UpdatePair(); target.SelectionChanged += (_, _) => UpdatePair(); UpdatePair();
        body.Children.Add(connect); body.Children.Add(Action("Отмена", dialog.Close)); dialog.ShowDialog(this);
    }
    private Window ConnectionDialog(string title, Control body)
    {
        var dialog = new Window { Title = title, Width = 520, Height = 440, MinWidth = 420, MinHeight = 320,
            Content = new ScrollViewer { Content = body }, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        dialog.KeyDown += (_, e) => { if (e.Key == Key.Escape) { dialog.Close(); e.Handled = true; } };
        dialog.Closed += (_, _) => { Activate(); if (Selection != null && objects.TryGetValue(Selection.Id, out var selected)) selected.Focus(); };
        return dialog;
    }

    private void AddDirectionMarker(string cableId)
    {
        var marker = new Polygon { Points = new Points { new(6, 0), new(-4, -4), new(-4, 4) }, Fill = CableBrush(Stand.Cables.Single(c => c.Id == cableId).Family), IsHitTestVisible = false, Tag = "direction:" + cableId };
        directionMarkers[cableId] = marker; canvas.Children.Add(marker);
    }
    private void UpdateAnimationTimer()
    {
        if (IsVisible && Viewport.IsVisible && animateCables.IsChecked == true) animationTimer.Start(); else animationTimer.Stop();
    }
    private void UpdateDirectionMarkers(double seconds)
    {
        foreach (var (id, marker) in directionMarkers)
        {
            var points = cables[id].Points;
            var total = Enumerable.Range(1, points.Count - 1).Sum(i => Distance(points[i], points[i - 1]));
            if (total <= 0) continue;
            var distance = total * (animateCables.IsChecked == true ? (.15 + seconds * .25) % 1 : .5);
            for (var i = 1; i < points.Count; i++)
            {
                var segment = new Vector(points[i].X - points[i - 1].X, points[i].Y - points[i - 1].Y); var length = segment.Length;
                if (length <= 0) continue;
                if (distance > length && i < points.Count - 1) { distance -= length; continue; }
                var position = points[i - 1] + segment * Math.Clamp(distance / length, 0, 1);
                marker.RenderTransform = new MatrixTransform(Matrix.CreateRotation(Math.Atan2(segment.Y, segment.X)) * Matrix.CreateTranslation(position.X, position.Y));
                marker.RenderTransformOrigin = new RelativePoint(0, 0, RelativeUnit.Absolute);
                marker.Fill = Brush(Selection?.Id == id ? "Focus" : "Secondary"); break;
            }
        }
    }
    private static double Distance(Point a, Point b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));
}
