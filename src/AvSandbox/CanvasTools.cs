using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using AvSandbox.Demo;

namespace AvSandbox;

public enum CanvasTool { Select, Hand, Cable, Device }

/// <summary>Floating canvas toolbar: select/move, hand, cable and device placement over the demo stand.</summary>
public sealed partial class MainWindow
{
    private const double DeviceWidth = 220, DragThreshold = 4, ToolbarInset = 80;

    private readonly Dictionary<CanvasTool, ToggleButton> toolButtons = new();
    private readonly Border toolbarHost = new();
    private CanvasTool activeTool = CanvasTool.Select;
    private DeviceTemplate placementTemplate = DemoStand.Catalog.Single(t => t.Equipment == EquipmentKind.Display);
    private Button? deleteButton;
    // Select tool: a press on a device becomes a move only after the drag threshold, so plain clicks still select.
    private string? pressedDevice, draggedDevice;
    private IPointer? movePointer;
    private Point moveStart, moveOrigin, draggedPosition;
    // Cable tool: first click fixes the start port, the second click connects.
    private string? cableStartPort;
    private Polyline? cablePreview;
    private Rectangle? placementGhost;

    public CanvasTool ActiveTool => activeTool;
    public DeviceTemplate PlacementTemplate => placementTemplate;

    private void InitializeTools()
    {
        var row = Row(); row.Spacing = 4;
        row.Children.Add(ToolButton(CanvasTool.Select, "mouse-pointer-2", "Выбор и перемещение · V", "Щелчок — выбрать. Перетащите карточку или изображение — переместить устройство. От коннектора — тянуть кабель к порту или на карточку. ПКМ от устройства к устройству — автоподбор портов. F — выбранное устройство к устройству под указателем."));
        row.Children.Add(ToolButton(CanvasTool.Hand, "hand", "Рука · H", "Левая кнопка перемещает холст. Временно — удерживайте Space."));
        row.Children.Add(ToolButton(CanvasTool.Cable, "cable", "Кабель · C", "Щёлкните выход, затем вход того же типа, или тяните от порта. Escape — отмена."));
        var device = ToolButton(CanvasTool.Device, "box", "Устройство · D", "Выберите профиль и щёлкните на схеме, чтобы разместить устройство.");
        var profiles = new MenuFlyout { Placement = PlacementMode.Top };
        foreach (var template in DemoStand.Catalog)
        {
            var item = new MenuItem { Header = template.Name + " · " + template.Profile,
                Icon = new Image { Source = (IImage)Application.Current!.FindResource("Equipment-" + template.Equipment)!, Width = 24, Height = 16 } };
            AutomationProperties.SetName(item, "Профиль: " + template.Name);
            item.Click += (_, _) => { placementTemplate = template; SetTool(CanvasTool.Device); Viewport.Focus(); };
            profiles.Items.Add(item);
        }
        device.Flyout = profiles; row.Children.Add(device);
        row.Children.Add(new Border { Width = 1, Height = 24, Margin = new Thickness(4, 0), Background = Brush("Divider"), VerticalAlignment = VerticalAlignment.Center });
        deleteButton = IconAction("Удалить выбранное · Delete", "trash", DeleteSelection);
        deleteButton.Width = deleteButton.Height = 40; deleteButton.Padding = new Thickness(10); row.Children.Add(deleteButton);
        toolbarHost.Child = row; toolbarHost.Padding = new Thickness(6);
        toolbarHost.Background = Brush("Surface"); toolbarHost.BorderBrush = Brush("Divider"); toolbarHost.BorderThickness = new Thickness(1);
        toolbarHost.CornerRadius = (CornerRadius)Application.Current!.FindResource("ContainerRadius")!;
        toolbarHost.BoxShadow = BoxShadows.Parse("0 4 16 0 #29000000");
        toolbarHost.HorizontalAlignment = HorizontalAlignment.Center; toolbarHost.VerticalAlignment = VerticalAlignment.Bottom; toolbarHost.Margin = new Thickness(0, 0, 0, 16);
        AutomationProperties.SetName(toolbarHost, "Инструменты холста");
        toolbarHost[!IsVisibleProperty] = Viewport[!IsVisibleProperty];
        center.Children.Add(toolbarHost);

        Viewport.BottomInset = ToolbarInset; Viewport.ContentBounds = SceneBounds;
        Viewport.AddHandler(PointerPressedEvent, ToolPressed, RoutingStrategies.Tunnel);
        Viewport.AddHandler(PointerMovedEvent, ToolMoved, RoutingStrategies.Tunnel);
        Viewport.AddHandler(PointerReleasedEvent, ToolReleased, RoutingStrategies.Tunnel);
        Viewport.PointerExited += (_, _) => RemovePlacementGhost();
        Viewport.PointerCaptureLost += (_, _) => { if (draggedDevice != null) CancelDeviceMove(); };
        AddHandler(KeyDownEvent, ToolKeyDown, RoutingStrategies.Tunnel);
        Stand.Changed += () => { if (cableStartPort != null && !Stand.Contains(cableStartPort)) CancelPendingCable(null); };
        SetTool(CanvasTool.Select, announce: false);
    }

    private ToggleButton ToolButton(CanvasTool tool, string icon, string name, string help)
    {
        var glyph = Glyph(icon); glyph.Width = glyph.Height = 20;
        var button = new ToggleButton { Content = glyph, Width = 40, Height = 40, Padding = new Thickness(10) };
        AutomationProperties.SetName(button, name); ToolTip.SetTip(button, name + " — " + help);
        // A pointer pick hands keyboard focus back to the canvas, so holding Space pans instead of re-pressing the tool button.
        var pointerPick = false;
        button.AddHandler(PointerReleasedEvent, (_, _) => pointerPick = true, RoutingStrategies.Tunnel, handledEventsToo: true);
        button.AddHandler(KeyDownEvent, (_, _) => pointerPick = false, RoutingStrategies.Tunnel, handledEventsToo: true);
        button.Click += (_, _) =>
        {
            SetTool(tool);
            if (pointerPick && tool != CanvasTool.Device) Viewport.Focus();
            pointerPick = false;
        };
        toolButtons[tool] = button; return button;
    }

    public void SetTool(CanvasTool tool) => SetTool(tool, announce: true);
    private void SetTool(CanvasTool tool, bool announce)
    {
        CancelToolGesture(); CancelWiring();
        activeTool = tool;
        Viewport.HandTool = tool == CanvasTool.Hand;
        Viewport.ToolCursor = tool is CanvasTool.Cable or CanvasTool.Device ? new Cursor(StandardCursorType.Cross) : null;
        foreach (var (key, button) in toolButtons) button.IsChecked = key == tool;
        if (!announce) return;
        SetWiringStatus(tool switch
        {
            CanvasTool.Hand => "Рука: перетаскивайте холст левой кнопкой. V — вернуться к выбору.",
            CanvasTool.Cable => "Кабель: щёлкните первый порт, затем второй. Escape — отмена.",
            CanvasTool.Device => $"Устройство: {placementTemplate.Name}. Щёлкните на схеме, чтобы разместить. Escape — отмена.",
            _ => "Выбор: щелчок — выбрать, перетаскивание карточки — переместить устройство."
        });
    }

    private void ToolPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Handled || Viewport.IsPanning) return;
        var properties = e.GetCurrentPoint(Viewport).Properties;
        if (Viewport.IsPanPress(properties) || properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed) return;
        var position = e.GetPosition(Viewport);
        if (!new Rect(Viewport.Bounds.Size).Contains(position) || Viewport.TranslatePoint(position, canvas) is not { } scene) return;
        switch (activeTool)
        {
            case CanvasTool.Device:
                PlaceDevice(scene); e.Handled = true; break;
            case CanvasTool.Cable when cableStartPort != null && FindWiringTarget(position).PortId == null:
                // Port presses complete the pending cable through the wiring gesture; any other press abandons it.
                CancelPendingCable("Подключение отменено. Исходные соединения сохранены."); break;
            case CanvasTool.Select when DeviceAt(scene) is { } id:
                pressedDevice = id; movePointer = e.Pointer; moveStart = position; moveOrigin = DevicePosition(Stand.DeviceFor(id));
                break;
        }
    }

    private void ToolMoved(object? sender, PointerEventArgs e)
    {
        if (pressedDevice != null && e.Pointer == movePointer)
        {
            var position = e.GetPosition(Viewport); var id = pressedDevice;
            if (draggedDevice == null)
            {
                if (Distance(position, moveStart) < DragThreshold) return;
                if (!e.GetCurrentPoint(Viewport).Properties.IsLeftButtonPressed) { pressedDevice = null; movePointer = null; return; }
                draggedDevice = id; draggedPosition = moveOrigin;
                e.Pointer.Capture(Viewport); Select(id);
            }
            draggedPosition = moveOrigin + (position - moveStart) / Viewport.Zoom;
            UpdateDeviceVisuals(id); e.Handled = true; return;
        }
        if (activeTool == CanvasTool.Cable && cableStartPort != null) UpdateCablePreview(e.GetPosition(canvas));
        else if (activeTool == CanvasTool.Device) UpdatePlacementGhost(e.GetPosition(canvas));
    }

    private void ToolReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (pressedDevice == null || e.Pointer != movePointer || e.InitialPressMouseButton != MouseButton.Left) return;
        var id = draggedDevice; var target = draggedPosition;
        pressedDevice = null; movePointer = null;
        if (id == null) return; // A click: the card button or image completes the selection.
        draggedDevice = null; e.Handled = true; e.Pointer.Capture(null);
        if (Stand.MoveDevice(id, target.X, target.Y))
        {
            Select(id); SetWiringStatus(Stand.DeviceFor(id).Name + " перемещено. Ctrl+Z — отменить.");
        }
        else UpdateDeviceVisuals(id);
    }

    private string? DeviceAt(Point scene)
    {
        for (var visual = canvas.InputHitTest(scene) as Visual; visual != null && visual != canvas; visual = visual.GetVisualParent())
        {
            if (visual is Border { Tag: string tag } && tag.StartsWith("device-frame:")) return tag["device-frame:".Length..];
            if (visual is Image { Tag: string id } && Stand.Devices.Any(d => d.Id == id)) return id;
        }
        return null;
    }

    private Point DevicePosition(DemoDevice device) => draggedDevice == device.Id ? draggedPosition : new Point(device.X, device.Y);
    private Rect DeviceBounds(DemoDevice device)
    {
        var origin = DevicePosition(device);
        return new Rect(origin.X, origin.Y, DeviceWidth, EquipmentHeaderExtra + 96 + device.Ports.Length * 36);
    }

    /// <summary>Everything that fit and PDF export must show, including devices moved above or left of the origin.</summary>
    private Rect SceneBounds()
    {
        var bounds = new Rect(0, 0, canvas.Width, canvas.Height);
        foreach (var device in Stand.Devices) bounds = bounds.Union(DeviceBounds(device).Inflate(new Thickness(24, 24, 30, 88)));
        foreach (var cable in Stand.Cables) bounds = bounds.Union(new Rect(CableLabelPosition(cable), CableLabelSize(cable)));
        return bounds;
    }

    /// <summary>Live drag preview: moves only the dragged device's visuals and recomputes cable geometry.</summary>
    private void UpdateDeviceVisuals(string id)
    {
        var device = Stand.DeviceFor(id); var origin = DevicePosition(device);
        foreach (var child in canvas.Children)
        {
            if (child is Border { Tag: string tag } && tag == "device-frame:" + id) { Canvas.SetLeft(child, origin.X); Canvas.SetTop(child, origin.Y + EquipmentHeaderExtra); }
            else if (child is Image { Tag: string imageId } && imageId == id) { Canvas.SetLeft(child, origin.X); Canvas.SetTop(child, origin.Y); }
            // Every socket: a bidirectional port on another device may switch sides as this one passes it.
            else if (child is Button { Tag: string portId, Content: Ellipse })
            {
                var anchor = Anchor(portId); Canvas.SetLeft(child, anchor.X - PortHitSize / 2); Canvas.SetTop(child, anchor.Y - PortHitSize / 2);
            }
        }
        foreach (var cable in Stand.Cables)
        {
            if (!cables.TryGetValue(cable.Id, out var line)) continue;
            line.Points = CablePoints(cable);
            if (cableClearances.TryGetValue(cable.Id, out var clearance)) clearance.Points = line.Points;
        }
        foreach (var (cableId, position) in CableLabelPositions())
            if (objects.TryGetValue(cableId, out var label)) { Canvas.SetLeft(label, position.X); Canvas.SetTop(label, position.Y); }
        if (Selection != null && cables.TryGetValue(Selection.Id, out var selected)) { cableSelectionOutline.Points = selected.Points; cableSelectionGap.Points = selected.Points; }
        UpdateDirectionMarkers(animationClock.Elapsed.TotalSeconds);
    }

    private void CancelDeviceMove()
    {
        var id = draggedDevice; var pointer = movePointer;
        draggedDevice = null; pressedDevice = null; movePointer = null;
        if (id == null) return;
        pointer?.Capture(null);
        if (Stand.Contains(id)) UpdateDeviceVisuals(id);
        SetWiringStatus("Перемещение отменено.");
    }

    private void CablePortClicked(string port)
    {
        if (cableStartPort == null)
        {
            cableStartPort = port; Select(port);
            var occupied = Stand.CableFor(port);
            SetWiringStatus("Начало: " + Stand.PortLabel(port) + (occupied == null ? "" : $" (занят {occupied.Id}: этот конец будет перенесён)") + ". Щёлкните второй порт · Escape — отмена.");
            return;
        }
        var start = cableStartPort; CancelPendingCable(null);
        if (start == port) { SetWiringStatus("Соединение не изменено."); return; }
        var old = Stand.CableFor(start);
        ConnectPorts(old == null ? start : old.From == start ? old.To : old.From, port, old?.Id);
    }

    private void UpdateCablePreview(Point pointer)
    {
        if (cableStartPort == null) return;
        var old = Stand.CableFor(cableStartPort);
        var a = Anchor(old == null ? cableStartPort : old.From == cableStartPort ? old.To : old.From);
        cablePreview ??= new Polyline { Stroke = Brush("Focus"), StrokeThickness = 2, StrokeDashArray = new Avalonia.Collections.AvaloniaList<double> { 4, 3 }, IsHitTestVisible = false, Tag = "cable-preview" };
        if (!canvas.Children.Contains(cablePreview)) canvas.Children.Add(cablePreview);
        cablePreview.Points = new Points { a, new((a.X + pointer.X) / 2, a.Y), new((a.X + pointer.X) / 2, pointer.Y), pointer };
    }

    private void CancelPendingCable(string? status)
    {
        cableStartPort = null;
        if (cablePreview != null) canvas.Children.Remove(cablePreview);
        cablePreview = null;
        if (status != null) SetWiringStatus(status);
    }

    private void PlaceDevice(Point scene)
    {
        RemovePlacementGhost();
        var template = placementTemplate;
        var device = Stand.AddDevice(template, scene.X - DeviceWidth / 2, scene.Y - EquipmentHeaderExtra / 2);
        SetTool(CanvasTool.Select, announce: false);
        Select(device.Id); SetWiringStatus(device.Name + " добавлен · " + template.Profile + ". Ctrl+Z — отменить.");
    }

    private void AddDeviceAtCenter(DeviceTemplate template)
    {
        var visible = new Point(Viewport.Bounds.Width / 2, MenuInset + Math.Max(0, Viewport.Bounds.Height - ToolbarInset - MenuInset) / 2);
        var scene = new Point((visible.X - Viewport.Offset.X) / Viewport.Zoom - DeviceWidth / 2, (visible.Y - Viewport.Offset.Y) / Viewport.Zoom - EquipmentHeaderExtra);
        // Repeated additions cascade instead of stacking exactly on top of each other.
        while (Stand.Devices.Any(d => Math.Abs(d.X - Math.Round(scene.X)) < 1 && Math.Abs(d.Y - Math.Round(scene.Y)) < 1)) scene += new Vector(24, 24);
        var device = Stand.AddDevice(template, scene.X, scene.Y);
        Select(device.Id); SetWiringStatus(device.Name + " добавлен в центр холста. Ctrl+Z — отменить.");
    }

    private void UpdatePlacementGhost(Point pointer)
    {
        placementGhost ??= new Rectangle { Stroke = Brush("Focus"), StrokeThickness = 2, StrokeDashArray = new Avalonia.Collections.AvaloniaList<double> { 4, 3 },
            Fill = Brush("Selection"), Opacity = .6, IsHitTestVisible = false, RadiusX = 4, RadiusY = 4, Tag = "placement-ghost" };
        placementGhost.Width = DeviceWidth; placementGhost.Height = EquipmentHeaderExtra + 96 + placementTemplate.Ports.Length * 36;
        Canvas.SetLeft(placementGhost, pointer.X - DeviceWidth / 2); Canvas.SetTop(placementGhost, pointer.Y - EquipmentHeaderExtra / 2);
        if (!canvas.Children.Contains(placementGhost)) canvas.Children.Add(placementGhost);
    }

    private void RemovePlacementGhost()
    {
        if (placementGhost != null) canvas.Children.Remove(placementGhost);
    }

    private void CancelToolGesture()
    {
        CancelDeviceMove(); CancelPendingCable(null); RemovePlacementGhost();
    }

    private void DeleteSelection()
    {
        if (Selection == null) return;
        var id = Selection.Id;
        if (Stand.Cables.Any(c => c.Id == id)) { DisconnectCable(id); return; }
        if (Stand.Devices.SingleOrDefault(d => d.Id == id) is { } device)
        {
            var attached = Stand.Cables.Count(c => device.Ports.Any(p => p.Id == c.From || p.Id == c.To));
            CancelToolGesture(); CancelWiring();
            if (Stand.RemoveDevice(id)) SetWiringStatus($"{device.Name} удалено вместе с кабелями: {attached}. Ctrl+Z — отменить.");
            return;
        }
        SetWiringStatus("Порт удаляется только вместе с устройством. Выберите устройство или кабель.");
    }

    private void UpdateDeleteAvailability()
    {
        if (deleteButton == null) return;
        deleteButton.IsEnabled = Selection != null && (Stand.Cables.Any(c => c.Id == Selection.Id) || Stand.Devices.Any(d => d.Id == Selection.Id));
    }

    private void SelectIfPresent(string id)
    {
        if (Stand.Contains(id)) Select(id); else SetWiringStatus(id + " отсутствует на текущем стенде.");
    }

    private void ClearSelection()
    {
        Selection = null;
        foreach (var button in objects.Values) button.Classes.Set("selected", false);
        foreach (var line in cables.Values) line.StrokeThickness = 2;
        syncing = true; structure.SelectedItem = null; syncing = false;
        inspector.Children.Clear();
        inspector.Children.Add(PanelHeading("Инспектор", "Скрыть инспектор", () => { inspectorToggle.IsChecked = false; mainMenuButton.Focus(); }));
        inspector.Children.Add(Text("Ничего не выбрано. Добавьте устройство из каталога или инструментом «Устройство» (D).", "secondary"));
        selectionSummary.Text = "Ничего не выбрано.";
        UpdateCableVisibility(); UpdateDeleteAvailability();
    }

    private void ToolKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || Viewport.IsPanning) return;
        if (e.Source is TextBox || (e.Source as Visual)?.GetVisualAncestors().OfType<TextBox>().Any() == true) return;
        if (e.Key == Key.Escape)
        {
            if (draggedDevice != null) CancelDeviceMove();
            else if (cableStartPort != null) CancelPendingCable("Подключение отменено. Исходные соединения сохранены.");
            else if (activeTool != CanvasTool.Select) SetTool(CanvasTool.Select);
            else return;
            e.Handled = true; return;
        }
        if (e.KeyModifiers != KeyModifiers.None || !Viewport.IsVisible) return;
        CanvasTool? tool = e.Key switch { Key.V => CanvasTool.Select, Key.H => CanvasTool.Hand, Key.C => CanvasTool.Cable, Key.D => CanvasTool.Device, _ => null };
        if (tool != null) { SetTool(tool.Value); e.Handled = true; return; }
        if (e.Key is Key.Delete or Key.Back && Selection != null) { DeleteSelection(); e.Handled = true; }
    }
}
