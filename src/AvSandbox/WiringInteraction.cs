using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives.PopupPositioning;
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
    // Screen pixels: a release this close to a compatible socket connects to it; a near tie is ambiguous, not a guess.
    private const double MagnetRadius = 32, MagnetTieMargin = 6;

    private enum CableDropArea { Blocked, Background, Ambiguous, Device }
    /// <summary>Where a cable end would land: an exact or snapped port, a device card with its compatible ports, or an area.</summary>
    private readonly record struct WiringDrop(string? PortId, CableDropArea Area, string? DeviceId = null, string[]? Choices = null);

    private readonly TextBlock wiringStatus = new() { TextWrapping = TextWrapping.Wrap };
    private readonly MenuItem animateCables = new() { Header = "Анимация направления", ToggleType = MenuItemToggleType.CheckBox, IsChecked = true };
    private readonly Dictionary<string, Polygon> directionMarkers = new();
    private readonly Stopwatch animationClock = new();
    private readonly DispatcherTimer animationTimer = new() { Interval = TimeSpan.FromMilliseconds(40) };
    private MenuItem undoMenu = null!, redoMenu = null!;
    private string? gesturePort;
    private DemoCable? gestureCable;
    private Point gestureStart;
    private bool gestureMoved;
    private IPointer? wiringPointer;
    private Polyline? wirePreview;
    private HashSet<string>? gestureTargets;
    // Device-to-device connection (right button): ports are chosen from the free compatible pairs.
    private string? lazySource;
    private IPointer? lazyPointer;
    private Point lazyStart;
    private bool lazyMoved;
    private Line? lazyPreview;
    private Border? lazyHighlight;
    private Point? lastViewportPointer;
    private ContextMenu? connectionChoice;

    /// <summary>The open port or port-pair choice after a drop with several candidates; null when closed.</summary>
    public ContextMenu? ConnectionChoice => connectionChoice;

    private void InitializeWiring()
    {
        // Actions live in the main menu (Правка / Вид); the status line lives in the footer.
        AutomationProperties.SetName(animateCables, "Анимация направления кабелей");
        ToolTip.SetTip(animateCables, "Выход → вход. Направление соединения, не наличие сигнала. Отключите для неподвижных стрелок.");
        OnChecked(animateCables, () => { UpdateAnimationTimer(); UpdateDirectionMarkers(0); });
        wiringStatus.Classes.Add("secondary");
        wiringStatus.Text = "Тяните порт → порт или на карточку · ПКМ: устройство → устройство.";
        Stand.Changed += () => standVersion++;
        Stand.Changed += RefreshWiring;
        Viewport.AddHandler(PointerPressedEvent, BeginWiring, RoutingStrategies.Tunnel);
        Viewport.AddHandler(PointerMovedEvent, MoveWiring, RoutingStrategies.Tunnel);
        Viewport.AddHandler(PointerReleasedEvent, FinishWiring, RoutingStrategies.Tunnel);
        Viewport.AddHandler(PointerPressedEvent, BeginLazyConnect, RoutingStrategies.Tunnel);
        Viewport.AddHandler(PointerMovedEvent, MoveLazyConnect, RoutingStrategies.Tunnel);
        Viewport.AddHandler(PointerReleasedEvent, FinishLazyConnect, RoutingStrategies.Tunnel);
        Viewport.AddHandler(PointerMovedEvent, (_, e) => lastViewportPointer = e.GetPosition(Viewport), RoutingStrategies.Tunnel, handledEventsToo: true);
        Viewport.PointerExited += (_, _) => lastViewportPointer = null;
        Viewport.PointerCaptureLost += (_, _) => { CancelWiring(); CancelLazyConnect(); };
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Escape && gesturePort != null) { CancelWiring(); SetWiringStatus("Подключение отменено; исходное соединение сохранено."); e.Handled = true; }
            if (e.Key == Key.Escape && lazySource != null) { CancelLazyConnect(); SetWiringStatus("Автоподбор отменён; кабели не изменены."); e.Handled = true; }
            if (e.Source is TextBox || (e.Source as Visual)?.GetVisualAncestors().OfType<TextBox>().Any() == true) return;
            if (e.KeyModifiers == KeyModifiers.Control && e.Key is Key.Z or Key.Y)
            {
                if (e.Key == Key.Z) UndoWiring(); else RedoWiring();
                e.Handled = true;
            }
            if (!e.Handled && e.KeyModifiers == KeyModifiers.None && e.Key == Key.F && Viewport.IsVisible) { ConnectSelectionToHovered(); e.Handled = true; }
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
            ToolTip.SetTip(socket, Stand.PortLabel(port.Id) + (port.Direction switch { PortDirection.Output => " · выход", PortDirection.Bidirectional => " · двунаправленный", _ => " · вход" }) + " · тяните к порту или на карточку устройства; Escape — отмена");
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
        CancelWiring(); CancelLazyConnect(); connectionChoice?.Close();
        gesturePort = portId; gestureCable = Stand.CableFor(portId); gestureStart = position;
        wiringPointer = e.Pointer; e.Pointer.Capture(Viewport);
        SetWiringStatus("Тяните к подсвеченному порту или на карточку устройства. Занятый конец на пустой фон — отключить; Escape — отменить.");
        e.Handled = true;
    }

    /// <summary>
    /// Release resolution for an active cable gesture. An exact port hit always wins. A card picks its only compatible free port.
    /// On bare canvas the end snaps to the nearest compatible visible socket within <see cref="MagnetRadius"/>.
    /// </summary>
    private WiringDrop ResolveWiringDrop(Point position)
    {
        if (OverToolbar(position)) return new(null, CableDropArea.Blocked);
        var (portId, area) = FindWiringTarget(position);
        if (area == CableDropArea.Ambiguous && gestureTargets != null) return new(null, area, null, NearbyChoices(position));
        if (portId != null || area == CableDropArea.Ambiguous || gestureTargets == null) return new(portId, area);
        var bounds = new Rect(Viewport.Bounds.Size);
        if (!bounds.Contains(position) || Viewport.TranslatePoint(position, canvas) is not { } scene) return new(null, area);
        if (area == CableDropArea.Blocked)
        {
            if (DeviceAt(scene) is { } deviceId)
            {
                var choices = Stand.DeviceFor(deviceId).Ports.Select(p => p.Id).Where(gestureTargets.Contains).ToArray();
                return new(choices.Length == 1 ? choices[0] : null, CableDropArea.Device, deviceId, choices);
            }
            // A clipped socket rim is never a target and never a snap origin. Cable lines and labels still allow the magnet.
            var hit = canvas.InputHitTest(scene) as Visual;
            if ((hit as Button ?? hit?.GetVisualAncestors().OfType<Button>().FirstOrDefault())?.Tag is string tag && tag.Contains(':')) return new(null, area);
        }
        var near = gestureTargets.Append(gesturePort!).Distinct()
            .Select(id => (Id: id, Visible: IsVisibleSocket(id, bounds, out var center), Distance: Distance(center, position)))
            .Where(c => c.Visible && c.Distance <= MagnetRadius).OrderBy(c => c.Distance).ToArray();
        if (near.Length == 0) return new(null, area);
        if (near.Length > 1 && near[1].Distance - near[0].Distance < MagnetTieMargin) return new(null, CableDropArea.Ambiguous, null, NearbyChoices(position));
        return new(near[0].Id, area);
    }

    /// <summary>Dense targets: compatible free ports whose visible sockets lie within the magnet radius, nearest first.</summary>
    private string[] NearbyChoices(Point position)
    {
        var bounds = new Rect(Viewport.Bounds.Size);
        return (gestureTargets ?? []).Select(id => (Id: id, Visible: IsVisibleSocket(id, bounds, out var center), Distance: Distance(center, position)))
            .Where(c => c.Visible && c.Distance <= MagnetRadius).OrderBy(c => c.Distance).Select(c => c.Id).ToArray();
    }

    private string DescribeDrop(WiringDrop drop)
    {
        var fixedPort = FixedGesturePort();
        if (drop.PortId == gesturePort) return "Отпустите — соединение не изменится.";
        if (drop.PortId != null)
            return Stand.ConnectionError(fixedPort, drop.PortId, gestureCable?.Id) is { } error ? error : "Отпустите: " + Stand.PortLabel(fixedPort) + " ↔ " + Stand.PortLabel(drop.PortId);
        return drop.Area switch
        {
            CableDropArea.Device when drop.Choices!.Length == 0 => Stand.DeviceFor(drop.DeviceId!).Name + ": нет свободного совместимого порта.",
            CableDropArea.Device => Stand.DeviceFor(drop.DeviceId!).Name + $": совместимых портов — {drop.Choices!.Length}. Отпустите, чтобы выбрать.",
            CableDropArea.Ambiguous when drop.Choices is { Length: > 0 } => $"Рядом несколько портов, совместимых свободных — {drop.Choices.Length}. Отпустите и выберите точный порт.",
            CableDropArea.Ambiguous => "Рядом несколько портов, но ни один не свободен и не совместим.",
            CableDropArea.Background when gestureCable != null => $"Отпустите, чтобы отключить {gestureCable.Id}.",
            CableDropArea.Background => "Отпустите над подсвеченным портом или карточкой устройства.",
            _ => "Здесь подключить нельзя."
        };
    }

    /// <summary>Compatible free ports get the focus rim; every other port fades while the gesture lasts. Null restores the normal look.</summary>
    private void SetPortEmphasis(HashSet<string>? targets, string? snapped = null)
    {
        var fixedPort = gesturePort == null ? null : FixedGesturePort();
        foreach (var child in canvas.Children)
        {
            if (child is not Button { Tag: string id, Content: Ellipse dot }) continue;
            var target = targets?.Contains(id) == true;
            child.Opacity = targets == null || target || id == gesturePort || id == fixedPort ? 1 : .3;
            dot.Stroke = Brush(target || id == snapped ? "Focus" : "ControlBorder");
            dot.Width = dot.Height = id == snapped ? 12 : 8;
        }
        foreach (var (id, button) in objects)
            if (id.Contains(':')) button.Opacity = targets == null || targets.Contains(id) || id == gesturePort ? 1 : .45;
    }

    private (string? PortId, CableDropArea Area) FindWiringTarget(Point position)
    {
        var bounds = new Rect(Viewport.Bounds.Size);
        if (!bounds.Contains(position) || Viewport.TranslatePoint(position, canvas) is not { } scenePoint)
            return (null, CableDropArea.Blocked);
        // The floating toolbar covers the canvas: a release over it is never bare background (no disconnect) and never a port.
        if (OverToolbar(position)) return (null, CableDropArea.Blocked);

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

    private bool OverToolbar(Point position) =>
        toolbarHost.IsVisible && Viewport.TranslatePoint(position, toolbarHost) is { } point && new Rect(toolbarHost.Bounds.Size).Contains(point);

    private bool IsVisibleSocket(string portId, Rect bounds, out Point center)
    {
        var position = canvas.TranslatePoint(Anchor(portId), Viewport);
        center = position.GetValueOrDefault();
        return position.HasValue && bounds.Contains(center);
    }

    private void MoveWiring(object? sender, PointerEventArgs e)
    {
        if (gesturePort == null || e.Pointer != wiringPointer) return;
        var position = e.GetPosition(Viewport);
        gestureMoved |= Distance(position, gestureStart) >= 4;
        if (!gestureMoved) return;
        var fixedPort = FixedGesturePort();
        gestureTargets ??= Stand.Devices.SelectMany(d => d.Ports)
            .Where(p => p.Id != gesturePort && Stand.ConnectionError(fixedPort, p.Id, gestureCable?.Id) == null).Select(p => p.Id).ToHashSet();
        var drop = ResolveWiringDrop(position);
        var valid = drop.PortId != null && (drop.PortId == gesturePort || gestureTargets.Contains(drop.PortId));
        SetPortEmphasis(gestureTargets, valid ? drop.PortId : null);
        wirePreview ??= new Polyline { Stroke = Brush("Focus"), StrokeThickness = 2, StrokeDashArray = new Avalonia.Collections.AvaloniaList<double> { 4, 3 }, IsHitTestVisible = false };
        if (!canvas.Children.Contains(wirePreview)) canvas.Children.Add(wirePreview);
        var a = Anchor(fixedPort); var b = valid ? Anchor(drop.PortId!) : e.GetPosition(canvas);
        wirePreview.Points = new Points { a, new((a.X + b.X) / 2, a.Y), new((a.X + b.X) / 2, b.Y), b };
        SetWiringStatus(DescribeDrop(drop));
        e.Handled = true;
    }

    private string FixedGesturePort() => gestureCable == null ? gesturePort! : gestureCable.From == gesturePort ? gestureCable.To : gestureCable.From;

    private void FinishWiring(object? sender, PointerReleasedEventArgs e)
    {
        if (gesturePort == null || e.Pointer != wiringPointer || e.InitialPressMouseButton != MouseButton.Left) return;
        var start = gesturePort; var old = gestureCable; var fixedPort = FixedGesturePort(); var moved = gestureMoved;
        var position = e.GetPosition(Viewport);
        var drop = moved ? ResolveWiringDrop(position) : default;
        CancelWiring(); e.Handled = true;
        if (!moved) { if (activeTool == CanvasTool.Cable) CablePortClicked(start); else Select(start); return; }
        if (drop.PortId == start) { SetWiringStatus("Соединение не изменено."); return; }
        if (drop.PortId != null) ConnectPorts(fixedPort, drop.PortId, old?.Id);
        else if (drop.Area == CableDropArea.Device)
        {
            var device = Stand.DeviceFor(drop.DeviceId!);
            if (drop.Choices!.Length > 0)
                ShowConnectionChoice(position, "Подключить к " + device.Name, drop.Choices.Select(id => (Stand.PortLabel(id), (Action)(() => ConnectPorts(fixedPort, id, old?.Id)))).ToArray());
            else SetWiringStatus(device.Ports.Any(p => p.Id == start) ? "Соединение не изменено." : device.Name + ": нет свободного совместимого порта. Кабели не изменены.");
        }
        else if (old != null && drop.Area == CableDropArea.Background) DisconnectCable(old.Id);
        else if (drop.Area == CableDropArea.Ambiguous && drop.Choices is { Length: > 0 } nearby)
            // Exact names and IDs; arrows + Enter pick from the keyboard, Escape keeps everything as before.
            ShowConnectionChoice(position, "Точный порт", nearby.Select(id => (Stand.PortLabel(id) + " · " + id, (Action)(() => ConnectPorts(fixedPort, id, old?.Id)))).ToArray());
        else if (drop.Area == CableDropArea.Ambiguous) SetWiringStatus("Подключение отменено: рядом несколько портов, свободных совместимых нет. Кабели не изменены.");
        else SetWiringStatus("Подключение отменено. Отпустите над подсвеченным портом или карточкой устройства.");
    }

    /// <summary>Several equally valid targets: the user picks one at the pointer instead of the editor guessing.</summary>
    private void ShowConnectionChoice(Point position, string heading, IReadOnlyList<(string Label, Action Apply)> options)
    {
        connectionChoice?.Close();
        var menu = new ContextMenu { Placement = PlacementMode.AnchorAndGravity, PlacementAnchor = PopupAnchor.TopLeft, PlacementGravity = PopupGravity.BottomRight,
            PlacementRect = new Rect(position, new Size(1, 1)) };
        AutomationProperties.SetName(menu, heading);
        menu.Items.Add(new MenuItem { Header = heading, IsEnabled = false });
        foreach (var (label, apply) in options)
        {
            var item = new MenuItem { Header = label }; AutomationProperties.SetName(item, label);
            item.Click += (_, _) => { menu.Close(); apply(); };
            menu.Items.Add(item);
        }
        menu.Closed += (_, _) => { if (connectionChoice == menu) connectionChoice = null; };
        connectionChoice = menu; menu.Open(Viewport);
        SetWiringStatus(heading + $": вариантов — {options.Count}. Выберите в меню; Escape — отмена.");
    }

    private void CancelWiring()
    {
        if (gestureTargets != null) SetPortEmphasis(null);
        gestureTargets = null;
        gesturePort = null; gestureCable = null; gestureMoved = false;
        if (wirePreview != null) canvas.Children.Remove(wirePreview); wirePreview = null;
        var pointer = wiringPointer; wiringPointer = null; pointer?.Capture(null);
    }

    /// <summary>Device under a viewport point: card, equipment image or one of its sockets.</summary>
    private string? DeviceUnder(Point position)
    {
        if (!new Rect(Viewport.Bounds.Size).Contains(position) || Viewport.TranslatePoint(position, canvas) is not { } scene) return null;
        if (DeviceAt(scene) is { } id) return id;
        var hit = canvas.InputHitTest(scene) as Visual;
        var button = hit as Button ?? hit?.GetVisualAncestors().OfType<Button>().FirstOrDefault();
        return button?.Tag is string portId && Stand.Devices.FirstOrDefault(d => d.Ports.Any(p => p.Id == portId)) is { } owner ? owner.Id : null;
    }

    private void BeginLazyConnect(object? sender, PointerPressedEventArgs e)
    {
        var properties = e.GetCurrentPoint(Viewport).Properties;
        if (e.Handled || Viewport.IsPanning || properties.PointerUpdateKind != PointerUpdateKind.RightButtonPressed || activeTool is CanvasTool.Device or CanvasTool.Hand) return;
        var position = e.GetPosition(Viewport);
        if (DeviceUnder(position) is not { } id) return;
        CancelWiring(); CancelToolGesture(); CancelLazyConnect(); connectionChoice?.Close();
        lazySource = id; lazyPointer = e.Pointer; lazyStart = position;
        e.Pointer.Capture(Viewport); e.Handled = true;
    }

    private void MoveLazyConnect(object? sender, PointerEventArgs e)
    {
        if (lazySource == null || e.Pointer != lazyPointer) return;
        var position = e.GetPosition(Viewport);
        lazyMoved |= Distance(position, lazyStart) >= 4;
        if (!lazyMoved) return;
        var card = DeviceBounds(Stand.DeviceFor(lazySource));
        lazyPreview ??= new Line { Stroke = Brush("Focus"), StrokeThickness = 2, StrokeDashArray = new Avalonia.Collections.AvaloniaList<double> { 6, 4 }, IsHitTestVisible = false, Tag = "lazy-preview" };
        if (!canvas.Children.Contains(lazyPreview)) canvas.Children.Add(lazyPreview);
        lazyPreview.StartPoint = card.Center; lazyPreview.EndPoint = e.GetPosition(canvas);
        var target = DeviceUnder(position);
        HighlightLazyTarget(target != lazySource ? target : null);
        var source = Stand.DeviceFor(lazySource);
        var count = target == null || target == lazySource ? 0 : Stand.FindAutomaticConnections(lazySource, target).Length;
        SetWiringStatus(target == null ? source.Name + " → отпустите на втором устройстве: порты подберутся автоматически."
            : target == lazySource ? "Это то же устройство. Порты одного устройства не соединяются."
            : count == 0 ? source.Name + " и " + Stand.DeviceFor(target).Name + ": нет свободной совместимой пары."
            : source.Name + " → " + Stand.DeviceFor(target).Name + (count == 1 ? ": отпустите, чтобы соединить." : $": пар — {count}, отпустите, чтобы выбрать."));
        e.Handled = true;
    }

    private void FinishLazyConnect(object? sender, PointerReleasedEventArgs e)
    {
        if (lazySource == null || e.Pointer != lazyPointer || e.InitialPressMouseButton != MouseButton.Right) return;
        var source = lazySource; var moved = lazyMoved; var position = e.GetPosition(Viewport);
        var target = moved ? DeviceUnder(position) : null;
        CancelLazyConnect(); e.Handled = true;
        if (!moved) return;
        if (target == null) { SetWiringStatus("Автоподбор отменён: отпустите на карточке второго устройства."); return; }
        ConnectDevices(source, target, position);
    }

    private void HighlightLazyTarget(string? deviceId)
    {
        var frame = deviceId == null ? null : canvas.Children.OfType<Border>().FirstOrDefault(b => b.Tag as string == "device-frame:" + deviceId);
        if (frame == lazyHighlight) return;
        if (lazyHighlight != null) { lazyHighlight.BorderBrush = Brush("ControlBorder"); lazyHighlight.BorderThickness = new Thickness(1); }
        lazyHighlight = frame;
        if (frame != null) { frame.BorderBrush = Brush("Focus"); frame.BorderThickness = new Thickness(2); }
    }

    private void CancelLazyConnect()
    {
        HighlightLazyTarget(null);
        if (lazyPreview != null) canvas.Children.Remove(lazyPreview);
        lazyPreview = null; lazySource = null; lazyMoved = false;
        var pointer = lazyPointer; lazyPointer = null; pointer?.Capture(null);
    }

    /// <summary>Connects two devices through their free compatible pair; several pairs open a choice, none explains why.</summary>
    private void ConnectDevices(string first, string second, Point position)
    {
        if (first == second) { SetWiringStatus("Выберите другое устройство: порты одного устройства не соединяются."); return; }
        var a = Stand.DeviceFor(first); var b = Stand.DeviceFor(second);
        var pairs = Stand.FindAutomaticConnections(first, second);
        if (pairs.Length == 0) SetWiringStatus(a.Name + " и " + b.Name + ": нет свободной совместимой пары выхода и входа. Кабели не изменены.");
        else if (pairs.Length == 1) ConnectPorts(pairs[0].From, pairs[0].To);
        else ShowConnectionChoice(position, a.Name + " ↔ " + b.Name, pairs.Select(p => (Stand.PortLabel(p.From) + " → " + Stand.PortLabel(p.To), (Action)(() => ConnectPorts(p.From, p.To)))).ToArray());
    }

    /// <summary>F: the selected device (or the device of the selected port) to the device under the pointer.</summary>
    private void ConnectSelectionToHovered()
    {
        var source = Selection?.Id is { } id && Stand.Devices.FirstOrDefault(d => d.Id == id || d.Ports.Any(p => p.Id == id)) is { } device ? device.Id : null;
        if (source == null) { SetWiringStatus("F: сначала выберите устройство, затем наведите указатель на второе."); return; }
        if (lastViewportPointer is not { } pointer || DeviceUnder(pointer) is not { } target) { SetWiringStatus("F: наведите указатель на второе устройство и нажмите F ещё раз."); return; }
        ConnectDevices(source, target, pointer);
    }

    private void ConnectPorts(string first, string second, string? replacing = null)
    {
        if (!Stand.TryConnect(first, second, replacing, out var cable, out var error)) { SetWiringStatus(error!); return; }
        NavigateTo(cable!.Id);
        SetWiringStatus(cable.Id + ": " + Stand.PortLabel(cable.From) + " → " + Stand.PortLabel(cable.To) + (revealFiltered.IsEffectivelyVisible ? " · скрыт фильтром, «Показать выбранное» покажет его" : ""));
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
        undoMenu.IsEnabled = Stand.CanUndo;
        redoMenu.IsEnabled = Stand.CanRedo;
    }
    private void StartAutomaticConnection()
    {
        if (Stand.Devices.Length < 2) { SetWiringStatus("Для автоподключения нужны два устройства."); return; }
        OpenAutomaticConnection(Selection == null || Stand.Cables.Any(c => c.Id == Selection.Id) ? Stand.Devices[0].Id : Stand.DeviceFor(Selection.Id).Id);
    }
    private void SetWiringStatus(string text) => wiringStatus.Text = text;

    private void RefreshWiring()
    {
        CancelWiring(); CancelLazyConnect(); connectionChoice?.Close();
        var selected = Selection?.Id;
        // Device panels (Tag = device id) show a topology snapshot; close them all, including the panel of a removed device.
        foreach (var dialog in OwnedWindows.Where(w => w.Tag is string).ToArray()) dialog.Close();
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
        var opener = FocusManager?.GetFocusedElement() as Control; var versionAtOpen = standVersion;
        dialog.Closed += (_, _) => RestoreFocusAfterDialog(opener, versionAtOpen);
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
