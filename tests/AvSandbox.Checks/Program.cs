using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvSandbox;
using AvSandbox.Demo;

AppBuilder.Configure<App>().UseSkia().UseHarfBuzz().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
var output = args.Length > 0 ? args[0] : "artifacts/ui-checks";
Directory.CreateDirectory(output);
int checks = 0;
void Check(bool condition, string description) { if (!condition) throw new Exception(description); checks++; Console.WriteLine("PASS " + description); }
var w = new MainWindow(); w.Show(); Dispatcher.UIThread.RunJobs();
string ButtonName(Button b) => Avalonia.Automation.AutomationProperties.GetName(b) ?? (b.Content is TextBlock t ? t.Text : b.Content?.ToString()) ?? "";
Button Button(string text) => w.GetVisualDescendants().OfType<Button>().First(b => ButtonName(b) == text);
// Commands that are not visible buttons live in the single main-menu dropdown.
void Click(string text)
{
    var b = w.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => ButtonName(b) == text);
    if (b == null) { Choose(Menu(w, text)); return; }
    if(b is ToggleButton toggle) toggle.IsChecked = toggle.IsChecked != true; b.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent)); Dispatcher.UIThread.RunJobs();
}
IEnumerable<MenuItem> MenuItems(IEnumerable<object?> items) => items.OfType<MenuItem>().SelectMany(m => new[] { m }.Concat(MenuItems(m.Items.Cast<object?>())));
string MenuName(MenuItem m) => Avalonia.Automation.AutomationProperties.GetName(m) ?? (m.Header as string)?.Replace("_", "") ?? "";
MenuItem Menu(MainWindow window, string name) => MenuItems(window.MainMenu.Items.Cast<object?>()).First(m => MenuName(m) == name);
// Mirrors Avalonia's menu interaction handler: a check item toggles, a radio item checks, then Click is raised.
void Choose(MenuItem item)
{
    if (item.ToggleType == MenuItemToggleType.CheckBox) item.IsChecked = !item.IsChecked;
    else if (item.ToggleType == MenuItemToggleType.Radio && !item.IsChecked) item.IsChecked = true;
    item.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent)); Dispatcher.UIThread.RunJobs();
}
bool TextPresent(string text) => w.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text?.Contains(text) == true);
Check(w.Stand.Devices.SelectMany(d => d.Ports).Select(p => p.Id).Distinct().Count() == 9, "fixture has nine unique ports");
Check(w.Stand.Cables.All(c => w.Stand.Contains(c.From) && w.Stand.Contains(c.To)), "every endpoint resolves");
Check(w.Stand.CableFor("display-a:hdmi-in-2") == null, "HDMI 2 is free");
Check(w.Stand.DeviceFor("src-01").Name == "Ноутбук" && w.Stand.DeviceFor("da-01").Name == "HDMI-распределитель", "equipment names identify concrete types without invented manufacturer models");
foreach(var item in w.GetVisualDescendants().OfType<ListBox>().Single().Items.Cast<ListBoxItem>())
    Check(!string.IsNullOrWhiteSpace(Avalonia.Automation.AutomationProperties.GetName(item)), "structure has explicit accessible name: " + item.Tag);
foreach (var icon in new[] { "panel-left", "panel-right", "scroll-text", "monitor", "cable", "box", "play", "pause", "step-forward", "rotate-ccw", "minus", "plus", "maximize", "locate-fixed", "x", "layout-grid", "list-tree", "map", "cuboid", "external-link" })
{
    var geometry = (Avalonia.Media.Geometry)Application.Current!.FindResource("Icon-" + icon)!;
    Check(new Rect(0,0,24,24).Contains(geometry.Bounds), "icon geometry inside source viewbox: " + icon);
}
foreach (var size in new[] { new Size(1440,900), new Size(1024,640) })
{
    w.Width = size.Width; w.Height = size.Height; Dispatcher.UIThread.RunJobs();
    Check(w.ClientSize == size, "client viewport " + size);
    foreach (var name in new[] { "Главное меню", "Журнал", "Запуск", "Пауза", "Шаг", "Сброс" })
    {
        var button = Button(name); var point = button.TranslatePoint(default,w)!.Value;
        Check(new Rect(w.ClientSize).Contains(new Rect(point,button.Bounds.Size)), "context action fits viewport: " + name);
        Check(ToolTip.GetTip(button) != null, "context action has tooltip: " + name);
    }
    foreach (var name in new[] { "Каталог / структура", "Инспектор", "Журнал", "Схема", "План", "3D", "Экспорт PDF", "Автоподключение…", "Отменить · Ctrl+Z", "Масштаб схемы", "Уменьшить масштаб", "Увеличить масштаб", "Весь стенд · Shift+1", "К выбранному", "Кабели: HDMI", "Кабели: Control · RS-232", "Изображения устройств", "Анимация направления кабелей" })
        Check(Menu(w, name) != null, "former top-bar command is in the main menu: " + name);
    Check(!w.GetVisualDescendants().OfType<Menu>().Any() && w.MainMenu.Items.Count == 6, "no top menu bar: one dropdown holds six sections");
    var menuButton = Button("Главное меню"); var canvasTop = w.Viewport.TranslatePoint(default, w)!.Value.Y;
    Check(canvasTop <= 16 && menuButton.TranslatePoint(default, w.Viewport) is { } menuPoint && new Rect(w.Viewport.Bounds.Size).Contains(new Rect(menuPoint, menuButton.Bounds.Size)), "canvas starts at the workspace top; the menu floats over its corner");
    Check(w.WindowDecorations == WindowDecorations.Full, "window uses system title bar and caption controls");
    Check(w.Icon != null, "window carries the application icon");
    var menuCatalog = Menu(w, "Каталог / структура");
    Choose(menuCatalog);
    Check(!w.GetVisualDescendants().OfType<ListBox>().Single().IsEffectivelyVisible, "View menu hides structure");
    Choose(menuCatalog);
    Check(w.GetVisualDescendants().OfType<ListBox>().Single().IsEffectivelyVisible, "View menu restores structure");
    var tabs = w.GetVisualDescendants().OfType<TabItem>().ToArray();
    Check(tabs.Length == 2 && Math.Abs(tabs[0].TranslatePoint(default,w)!.Value.Y-tabs[1].TranslatePoint(default,w)!.Value.Y)<1, "browser tabs share a compact horizontal row");
    var hdmi = Menu(w, "Кабели: HDMI");
    var control = Menu(w, "Кабели: Control · RS-232");
    foreach (var filter in new[] { hdmi, control })
        Check(filter.ToggleType == MenuItemToggleType.CheckBox && ToolTip.GetTip(filter) != null, "cable filter is a checkable, explained menu item: " + MenuName(filter));
    w.Select("C02"); var filterCamera = (w.Viewport.Zoom, w.Viewport.Offset);
    Choose(hdmi);
    Check(hdmi.IsChecked == false && !Button("C02 · HDMI").IsEffectivelyVisible && Button("C04 · Control RS-232").IsEffectivelyVisible && MenuName(Menu(w, "Кабели: видимые 1 из 4")) != "", "menu filter hides only HDMI cables and updates the count");
    Check(w.Selection?.Id == "C02" && TextPresent("C02 скрыт фильтром") && Button("Показать выбранное").IsEffectivelyVisible, "hidden selected cable remains explicitly recoverable");
    Check(filterCamera == (w.Viewport.Zoom, w.Viewport.Offset) && w.Stand.Cables.Length == 4, "filter preserves camera and topology");
    Check(Button("● HDMI OUT 1 · C02").IsEffectivelyVisible && TextPresent("da-01:hdmi-out-1"), "filter preserves occupied ports and inspector endpoints");
    using(var frame = w.CaptureRenderedFrame()) using(var stream = File.Create(System.IO.Path.Combine(output,$"filtered-{size.Width}x{size.Height}.png"))) frame!.Save(stream, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
    Click("План"); Click("3D"); Click("Схема");
    Check(hdmi.IsChecked == false && w.Selection?.Id == "C02" && Button("Показать выбранное").IsEffectivelyVisible, "view switching preserves filters and hidden selection");
    control.IsChecked = false; Dispatcher.UIThread.RunJobs();
    Click("Показать выбранное");
    Check(hdmi.IsChecked == true && control.IsChecked == false && w.FocusManager?.GetFocusedElement() == Button("C02 · HDMI"), "explicit reveal restores only selected family and focuses cable");
    w.Select("display-a"); hdmi.IsChecked = false; Dispatcher.UIThread.RunJobs();
    Check(TextPresent("Все кабели скрыты фильтрами") && !Button("Показать выбранное").IsEffectivelyVisible, "all-hidden state explains preserved connections");
    var topologyLabels = w.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Polyline>().Where(l => l.Tag is string tag && tag.StartsWith("cable:")).ToArray();
    Check(topologyLabels.All(line => !line.IsEffectivelyVisible), "all-hidden filter hides cable geometry");
    Click("Показать все кабели");
    Check(hdmi.IsChecked == true && control.IsChecked == true && topologyLabels.All(line => line.IsEffectivelyVisible), "reset restores all cable families");
    Click("C02 · HDMI"); Check(w.Selection?.Id == "C02", "select C02 through button");
    Check(TextPresent("da-01:hdmi-out-1") && TextPresent("display-a:hdmi-in-1"), "both exact endpoints in inspector");
    using(var frame = w.CaptureRenderedFrame()) using(var stream = File.Create(System.IO.Path.Combine(output,$"schema-{size.Width}x{size.Height}.png"))) frame!.Save(stream, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
    Click("Найти Дисплей A / HDMI 1 IN"); Check(w.Selection?.Id == "display-a:hdmi-in-1", "locate precise input");
    Check(w.FocusManager?.GetFocusedElement() == Button("● HDMI 1 IN · C02"), "locate focuses canvas port");
    Click("Все порты устройства"); Check(w.Selection?.Id == "display-a", "return to device");
    Check(TextPresent("2 занято / 1 свободно"), "device occupancy counts");
    Click("HDMI 2 IN · свободен"); Check(w.Selection?.Id == "display-a:hdmi-in-2" && TextPresent("Свободен"), "free port selection");
    foreach (var view in new[] { "План", "3D" }) { Click(view); Check(w.Selection?.Id == "display-a:hdmi-in-2" && TextPresent("Этот вид пока недоступен"), view + " preserves selection"); }
    Click("Вернуться к схеме");
    Click("Журнал");
    Check(Button("Дисплей A: в макете выбран HDMI 2, C02 приходит в HDMI 1").IsEffectivelyVisible, "log visible");
    using(var frame = w.CaptureRenderedFrame()) using(var stream = File.Create(System.IO.Path.Combine(output,$"log-{size.Width}x{size.Height}.png"))) frame!.Save(stream, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
    Click("Скрыть журнал");
    Check(!Button("Дисплей A: в макете выбран HDMI 2, C02 приходит в HDMI 1").IsEffectivelyVisible && ((ToggleButton)Button("Журнал")).IsChecked == false, "log close syncs toggle");
    var list = w.GetVisualDescendants().OfType<ListBox>().Single();
    list.SelectedIndex = 0; Dispatcher.UIThread.RunJobs();
    Check(list.IsEffectivelyVisible, "structure selection does not hide focused region");
    Click("Каталог / структура"); Click("Инспектор");
    var fullWidth = w.Viewport.Bounds.Width;
    Click("C02 · HDMI");
    Check(!list.IsEffectivelyVisible && !Button("Найти Дисплей A / HDMI 1 IN").IsEffectivelyVisible, "selection respects hidden panels");
    Click("Каталог / структура"); Check(list.IsEffectivelyVisible && !Button("Найти Дисплей A / HDMI 1 IN").IsEffectivelyVisible, "catalog toggles independently");
    Click("Инспектор"); Check(Button("Найти Дисплей A / HDMI 1 IN").IsEffectivelyVisible, "inspector reopens independently");
    Check(w.Viewport.Bounds.Width >= 480 && fullWidth > w.Viewport.Bounds.Width, "hidden panels release canvas space; narrow canvas >=480");
    w.Viewport.FitScene();
    var equipmentImages = w.Viewport.Scene.GetVisualDescendants().OfType<Image>().ToArray();
    Check(equipmentImages.Length == w.Stand.Devices.Length && equipmentImages.All(i => i.Source is Avalonia.Media.DrawingImage), "every device has a local vector equipment illustration");
    foreach (var image in equipmentImages)
    {
        var equipment = w.Stand.DeviceFor((string)image.Tag!);
        var imageTop = image.TranslatePoint(default,w.Viewport.Scene)!.Value;
        var nameTop = Button(equipment.Name).TranslatePoint(default,w.Viewport.Scene)!.Value;
        Check(imageTop.Y + image.Bounds.Height <= nameTop.Y, "equipment image is above its name: " + equipment.Id);
        var frame = w.Viewport.Scene.Children.OfType<Border>().Single(b=>b.Tag?.ToString()=="device-frame:"+equipment.Id);
        Check(image.Parent == w.Viewport.Scene && imageTop.Y + image.Bounds.Height < Canvas.GetTop(frame), "equipment image is completely outside and above its frame: " + equipment.Id);
        Check(!string.IsNullOrWhiteSpace(Avalonia.Automation.AutomationProperties.GetName(image)) && ToolTip.GetTip(image) != null, "equipment illustration has an accessible description: " + equipment.Id);
    }
    var laptopImage = equipmentImages.Single(i => (string)i.Tag! == "src-01");
    var imagePoint = laptopImage.TranslatePoint(new Point(laptopImage.Bounds.Width/2,laptopImage.Bounds.Height/2),w)!.Value;
    w.MouseDown(imagePoint,MouseButton.Left); w.MouseUp(imagePoint,MouseButton.Left); Dispatcher.UIThread.RunJobs();
    Check(w.Selection?.Id == "src-01" && TextPresent("Ноутбук"), "clicking equipment illustration selects its device and inspector");
    var imageToggle = Menu(w, "Изображения устройств");
    Check(imageToggle.ToggleType == MenuItemToggleType.CheckBox && ToolTip.GetTip(imageToggle)!=null,"image toggle is a checkable, explained View menu item");
    var cameraBeforeImages = (w.Viewport.Zoom,w.Viewport.Offset,w.Selection);
    var framesBeforeImages = w.Viewport.Scene.Children.OfType<Border>().Where(b=>b.Tag?.ToString()?.StartsWith("device-frame:")==true).Select(b=>(b.Tag,Canvas.GetLeft(b),Canvas.GetTop(b),b.Bounds.Size)).ToArray();
    var cablesBeforeImages = topologyLabels.Select(l=>string.Join(";",l.Points)).ToArray();
    Choose(imageToggle);
    Check(imageToggle.IsChecked==false && equipmentImages.All(i=>!i.IsVisible),"menu toggles all external equipment images off");
    Check(cameraBeforeImages==(w.Viewport.Zoom,w.Viewport.Offset,w.Selection) && cablesBeforeImages.SequenceEqual(topologyLabels.Select(l=>string.Join(";",l.Points))),"hiding images preserves camera, selection and cable geometry");
    Check(framesBeforeImages.SequenceEqual(w.Viewport.Scene.Children.OfType<Border>().Where(b=>b.Tag?.ToString()?.StartsWith("device-frame:")==true).Select(b=>(b.Tag,Canvas.GetLeft(b),Canvas.GetTop(b),b.Bounds.Size))),"image toggle does not move or resize device frames");
    Click("План"); Click("Схема"); Check(imageToggle.IsChecked==false && equipmentImages.All(i=>!i.IsVisible),"view switching preserves the images-off preference");
    using(var frame = w.CaptureRenderedFrame()) using(var stream = File.Create(System.IO.Path.Combine(output,$"images-off-{size.Width}x{size.Height}.png"))) frame!.Save(stream,new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
    Choose(imageToggle);
    Check(imageToggle.IsChecked==true && equipmentImages.All(i=>i.IsVisible),"menu toggles equipment images back on");
    foreach (var cable in w.Stand.Cables)
    {
        var line = topologyLabels.Single(l => (string)l.Tag! == "cable:" + cable.Id);
        var fromSocket = Button("Коннектор " + w.Stand.PortLabel(cable.From));
        var toSocket = Button("Коннектор " + w.Stand.PortLabel(cable.To));
        var fromCenter = fromSocket.TranslatePoint(new Point(fromSocket.Bounds.Width/2,fromSocket.Bounds.Height/2),w.Viewport.Scene)!.Value;
        var toCenter = toSocket.TranslatePoint(new Point(toSocket.Bounds.Width/2,toSocket.Bounds.Height/2),w.Viewport.Scene)!.Value;
        Check(Math.Abs(line.Points[0].X-fromCenter.X)+Math.Abs(line.Points[0].Y-fromCenter.Y)+Math.Abs(line.Points[^1].X-toCenter.X)+Math.Abs(line.Points[^1].Y-toCenter.Y) < .01, "cable endpoints stay attached after equipment header grows: " + cable.Id);
        foreach (var endpoint in new[] { (cable.From, fromCenter), (cable.To, toCenter) })
        {
            var portRow = w.Viewport.Scene.GetVisualDescendants().OfType<Button>().Single(b => b.Classes.Contains("port") && b.Tag?.ToString()==endpoint.Item1);
            var rowCenter = portRow.TranslatePoint(new Point(0,portRow.Bounds.Height/2),w.Viewport.Scene)!.Value;
            Check(Math.Abs(rowCenter.Y-endpoint.Item2.Y) <= 1.1,"socket matches the actual port row after adding image: " + endpoint.Item1);
        }
        var originalStroke = line.Stroke;
        w.Select(cable.Id);
        Check(line.Stroke == originalStroke && line.StrokeThickness == 3, "selection preserves family color: " + cable.Id);
        Check(w.Viewport.Scene.Children.OfType<Avalonia.Controls.Shapes.Polyline>().Single(l => l.Tag?.ToString()=="selection-outline").IsVisible, "selected cable has separate outline: " + cable.Id);
    }
    Check(topologyLabels.Single(l => (string)l.Tag! == "cable:C01").Stroke != topologyLabels.Single(l => (string)l.Tag! == "cable:C04").Stroke, "HDMI and RS232 use distinct colors");
    Check(topologyLabels.Single(l => (string)l.Tag! == "cable:C01").StrokeDashArray == null && topologyLabels.Single(l => (string)l.Tag! == "cable:C04").StrokeDashArray!.SequenceEqual(new double[]{4,3}), "cable types remain distinguishable without color");
    w.Select("C02");
    using(var frame = w.CaptureRenderedFrame()) using(var stream = File.Create(System.IO.Path.Combine(output,$"fit-{size.Width}x{size.Height}.png"))) frame!.Save(stream, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
    // Drive routed pointer events through the real Avalonia input pipeline.
    var sceneAnchor = new Point(100, 80);
    var viewportPoint = w.Viewport.TranslatePoint(sceneAnchor, w)!.Value;
    var beforeZoom = w.Viewport.Zoom; var beforeOffset = w.Viewport.Offset;
    w.MouseWheel(viewportPoint, new Vector(0, 1));
    Check(w.Viewport.Zoom > beforeZoom, "wheel zooms canvas");
    var beforeScenePoint = new Point((sceneAnchor.X-beforeOffset.X)/beforeZoom, (sceneAnchor.Y-beforeOffset.Y)/beforeZoom);
    var afterScenePoint = new Point((sceneAnchor.X-w.Viewport.Offset.X)/w.Viewport.Zoom, (sceneAnchor.Y-w.Viewport.Offset.Y)/w.Viewport.Zoom);
    Check(Math.Sqrt(Math.Pow(beforeScenePoint.X-afterScenePoint.X,2)+Math.Pow(beforeScenePoint.Y-afterScenePoint.Y,2)) < .001, "wheel preserves scene point under cursor");
    var panBefore = w.Viewport.Offset; var selectionBefore = w.Selection;
    w.MouseDown(viewportPoint, MouseButton.Middle); w.MouseMove(viewportPoint + new Vector(40, 24), Avalonia.Input.RawInputModifiers.MiddleMouseButton); w.MouseUp(viewportPoint + new Vector(40,24), MouseButton.Middle);
    Check((w.Viewport.Offset-panBefore-new Vector(40,24)).Length < .001, "middle drag pans exact delta");
    Check(!w.Viewport.IsPanning && w.Selection == selectionBefore, "pan release clears capture without selection changes");
    panBefore = w.Viewport.Offset;
    w.MouseDown(viewportPoint, MouseButton.Middle); w.MouseMove(viewportPoint+new Vector(30, 10), Avalonia.Input.RawInputModifiers.MiddleMouseButton);
    w.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null); w.KeyRelease(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null); w.MouseUp(viewportPoint+new Vector(30,10),MouseButton.Middle);
    Check(!w.Viewport.IsPanning && w.Viewport.Offset == panBefore, "Escape cancels active pan");
    var zoomBefore = w.Viewport.Zoom;
    w.Viewport.Focus(); w.KeyPress(Key.OemPlus, RawInputModifiers.None, PhysicalKey.None, null); w.KeyRelease(Key.OemPlus, RawInputModifiers.None, PhysicalKey.None, null);
    Check(w.Viewport.Zoom > zoomBefore, "keyboard zoom");
    w.Viewport.ZoomAt(new Point(0,0), 1e6); Check(w.Viewport.Zoom == 2.5, "upper zoom bound");
    w.Viewport.ZoomAt(new Point(0,0), 1e-6); Check(w.Viewport.Zoom == .35, "lower zoom bound");
    w.Viewport.FitScene();
    // Middle drag must work over a port without activating it.
    var portButton = Button("● HDMI IN · C01");
    var portPoint = portButton.TranslatePoint(new Point(portButton.Bounds.Width/2,portButton.Bounds.Height/2),w)!.Value;
    var portSelectionBefore = w.Selection;
    panBefore = w.Viewport.Offset;
    w.MouseDown(portPoint,MouseButton.Middle); w.MouseMove(portPoint+new Vector(-24,16),RawInputModifiers.MiddleMouseButton); w.MouseUp(portPoint+new Vector(-24,16),MouseButton.Middle);
    Check(w.Selection == portSelectionBefore && (w.Viewport.Offset-panBefore-new Vector(-24,16)).Length < .001, "middle pan over port does not activate it");
    // Navigation from the live reference must not trigger the port's button/wiring gesture.
    w.Viewport.Focus();
    portPoint = portButton.TranslatePoint(new Point(portButton.Bounds.Width/2,portButton.Bounds.Height/2),w)!.Value;
    var topologyBeforePan = string.Join(";", w.Stand.Cables.Select(c => $"{c.Id}:{c.From}:{c.To}"));
    panBefore = w.Viewport.Offset;
    w.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.None, null);
    w.MouseDown(portPoint, MouseButton.Left); w.MouseMove(portPoint+new Vector(36,20),RawInputModifiers.LeftMouseButton);
    // Releasing Space during a drag must still let the original mouse button finish it.
    w.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.None, null);
    w.MouseUp(portPoint+new Vector(36,20),MouseButton.Left);
    Check((w.Viewport.Offset-panBefore-new Vector(36,20)).Length < .001 && !w.Viewport.IsPanning, "Space left drag over port pans and releases cleanly");
    Check(w.Selection == portSelectionBefore && topologyBeforePan == string.Join(";",w.Stand.Cables.Select(c => $"{c.Id}:{c.From}:{c.To}")), "Space pan preserves selection and topology");
    Check(w.Viewport.Cursor == null, "Space release restores cursor");
    panBefore = w.Viewport.Offset;
    w.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.None, null);
    w.MouseDown(viewportPoint, MouseButton.Left); w.MouseMove(viewportPoint+new Vector(24,16),RawInputModifiers.LeftMouseButton);
    var zoomDuringPan = w.Viewport.Zoom;
    w.MouseWheel(viewportPoint,new Vector(0,1));
    Check(w.Viewport.Zoom == zoomDuringPan, "wheel cannot change zoom during pan");
    w.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null); w.KeyRelease(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null);
    w.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.None, null); w.MouseUp(viewportPoint+new Vector(24,16),MouseButton.Left);
    Check(w.Viewport.Offset == panBefore && !w.Viewport.IsPanning && w.Viewport.Cursor == null, "Escape restores Space pan start and clears hand mode");
    panBefore = w.Viewport.Offset; zoomBefore = w.Viewport.Zoom;
    w.MouseWheel(viewportPoint,new Vector(0,1),RawInputModifiers.Shift);
    Check(w.Viewport.Zoom == zoomBefore && (w.Viewport.Offset-panBefore-new Vector(48,0)).Length < .001, "Shift wheel pans horizontally without zoom");
    w.MouseWheel(viewportPoint,new Vector(-1,0));
    Check(w.Viewport.Offset == panBefore, "horizontal wheel pans without zoom");
    w.Viewport.Focus();
    w.KeyPress(Key.D0,RawInputModifiers.Shift,PhysicalKey.None,null); w.KeyRelease(Key.D0,RawInputModifiers.Shift,PhysicalKey.None,null);
    Check(w.Viewport.Zoom == 1, "Shift 0 resets to actual size");
    w.KeyPress(Key.D1,RawInputModifiers.Shift,PhysicalKey.None,null); w.KeyRelease(Key.D1,RawInputModifiers.Shift,PhysicalKey.None,null);
    Check(w.Viewport.Zoom <= 1 && new Rect(w.Viewport.Bounds.Size).Contains(new Rect(w.Viewport.Offset.X,w.Viewport.Offset.Y,w.Viewport.Scene.Width*w.Viewport.Zoom,w.Viewport.Scene.Height*w.Viewport.Zoom)), "Shift 1 fits the complete stand");
    Click("150%");
    Check((string)Menu(w, "Масштаб схемы").Header! == "Масштаб схемы · 150%", "zoom menu header shows the current scale");
    Check(w.Viewport.Zoom == 1.5, "zoom preset selects an exact scale");
    w.Viewport.FitScene(); w.Viewport.Focus();
    // Focus leaves the canvas for an off-canvas control where a stray Space release changes nothing.
    w.KeyPress(Key.Space,RawInputModifiers.None,PhysicalKey.None,null); w.GetVisualDescendants().OfType<TabItem>().First(t => t.IsSelected).Focus(); Dispatcher.UIThread.RunJobs();
    Check(w.Viewport.Cursor == null, "leaving canvas clears Space mode even if key release is missed");
    w.KeyRelease(Key.Space,RawInputModifiers.None,PhysicalKey.None,null);
    w.Viewport.FitScene(); portButton.Focus(); Dispatcher.UIThread.RunJobs();
    portPoint = portButton.TranslatePoint(new Point(portButton.Bounds.Width/2,portButton.Bounds.Height/2),w)!.Value;
    panBefore = w.Viewport.Offset;
    w.KeyPress(Key.Space,RawInputModifiers.None,PhysicalKey.None,null);
    w.MouseDown(portPoint,MouseButton.Left); w.MouseMove(portPoint+new Vector(20,12),RawInputModifiers.LeftMouseButton); w.MouseUp(portPoint+new Vector(20,12),MouseButton.Left);
    w.KeyRelease(Key.Space,RawInputModifiers.None,PhysicalKey.None,null);
    Check((w.Viewport.Offset-panBefore-new Vector(20,12)).Length < .001 && w.Selection == portSelectionBefore, "Space navigation also works from a focused port without activating it");
    var editor = new TextBox { Width = 100, Height = 32 };
    w.Viewport.Scene.Children.Add(editor); Dispatcher.UIThread.RunJobs(); editor.Focus(); Dispatcher.UIThread.RunJobs();
    var editorCamera = (w.Viewport.Zoom,w.Viewport.Offset);
    w.KeyPress(Key.Space,RawInputModifiers.None,PhysicalKey.None,null); w.KeyRelease(Key.Space,RawInputModifiers.None,PhysicalKey.None,null);
    w.KeyPress(Key.D0,RawInputModifiers.Shift,PhysicalKey.None,null); w.KeyRelease(Key.D0,RawInputModifiers.Shift,PhysicalKey.None,null);
    Check(w.Viewport.Cursor == null && editorCamera == (w.Viewport.Zoom,w.Viewport.Offset), "canvas shortcuts do not steal text editor keys");
    w.Viewport.Scene.Children.Remove(editor); w.Viewport.Focus(); w.Viewport.FitScene();
    var cameraBeforeView = (w.Viewport.Zoom,w.Viewport.Offset); Click("План"); Click("Схема");
    Check(cameraBeforeView == (w.Viewport.Zoom,w.Viewport.Offset), "view switching preserves camera");
    Click("Найти Дисплей A / HDMI 1 IN");
    w.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.None, null); w.KeyRelease(Key.Tab, RawInputModifiers.None, PhysicalKey.None, null); w.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null); w.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
    Check(w.Selection?.Id == "display-a:hdmi-in-2", "Tab and Enter select free port");
    Click("Все порты устройства"); Click("Подробная панель устройства");
    var details = w.OwnedWindows.Single();
    Check(details.GetVisualDescendants().OfType<TextBlock>().Any(t=>t.Text == "display-a:hdmi-in-2"), "device panel includes free port ID");
    Click("Подробная панель устройства"); Check(w.OwnedWindows.Count() == 1, "device panel reused");
    details.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null); w.KeyRelease(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null); Dispatcher.UIThread.RunJobs();
    Check(!w.OwnedWindows.Any() && w.FocusManager?.GetFocusedElement() == Button("Подробная панель устройства"), "device panel Escape returns focus to its opener");
    var selectionBeforeClose = w.Selection;
    Click("Скрыть инспектор"); Check(Menu(w, "Инспектор").IsChecked == false && w.Selection == selectionBeforeClose, "local inspector close preserves selection and toggle"); Click("Инспектор");
    Click("Скрыть каталог"); Check(Menu(w, "Каталог / структура").IsChecked == false, "local browser close syncs toggle"); Click("Каталог / структура");
    Check(!Button("Запуск").IsEnabled && !Button("Шаг").IsEnabled, "no fabricated simulation controls");
}
w.Width = 1440; w.Height = 900; w.Select("display-a"); Dispatcher.UIThread.RunJobs(); w.Viewport.FitScene();
using(var frame = w.CaptureRenderedFrame()) using(var stream = File.Create(System.IO.Path.Combine(output,"workspace-1440x900.png"))) frame!.Save(stream, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
// Export must include hidden cables without mutating the user's camera, filters or selection.
var exportHdmi = Menu(w, "Кабели: HDMI");
exportHdmi.IsChecked = false; w.Select("C02"); w.Viewport.PanBy(new Vector(-200,80));
var exportState = (w.Selection,w.Viewport.Zoom,w.Viewport.Offset);
using (var pdf = File.Create(System.IO.Path.Combine(output,"AV-wiring-diagram.pdf")))
{
    var export = w.ExportPdfAsync(pdf);
    var limit = System.Diagnostics.Stopwatch.StartNew();
    while (!export.IsCompleted && limit.Elapsed < TimeSpan.FromSeconds(30)) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(10); }
    Check(export.IsCompleted,"PDF rendering completes without a visible print window"); export.GetAwaiter().GetResult();
}
Check(exportState == (w.Selection,w.Viewport.Zoom,w.Viewport.Offset) && exportHdmi.IsChecked == false,"PDF export preserves hidden selection, filters and camera");
Check(new FileInfo(System.IO.Path.Combine(output,"AV-wiring-diagram.pdf")).Length > 1000,"PDF export writes a nonempty document");
var pdfImageToggle = Menu(w, "Изображения устройств");
pdfImageToggle.IsChecked=false;
using (var noImagesPdf = File.Create(System.IO.Path.Combine(output,"no-images.pdf")))
{
    var export = w.ExportPdfAsync(noImagesPdf); var limit = System.Diagnostics.Stopwatch.StartNew();
    while (!export.IsCompleted && limit.Elapsed < TimeSpan.FromSeconds(30)) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(10); }
    Check(export.IsCompleted,"PDF export supports the images-off setting"); export.GetAwaiter().GetResult();
}
Check(pdfImageToggle.IsChecked==false && exportState==(w.Selection,w.Viewport.Zoom,w.Viewport.Offset),"PDF export preserves image toggle and scene state");
foreach (var cable in w.Stand.Cables) w.Stand.Disconnect(cable.Id);
using (var emptyPdf = File.Create(System.IO.Path.Combine(output,"empty-graph.pdf")))
{
    var export = w.ExportPdfAsync(emptyPdf); var limit = System.Diagnostics.Stopwatch.StartNew();
    while (!export.IsCompleted && limit.Elapsed < TimeSpan.FromSeconds(30)) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(10); }
    Check(export.IsCompleted,"PDF export handles a graph with no cables"); export.GetAwaiter().GetResult();
}
Check(w.Viewport.Scene.GetVisualDescendants().OfType<Image>().Count()==5 && !w.Viewport.Scene.Children.OfType<Avalonia.Controls.Shapes.Polyline>().Any(l=>l.IsVisible),"topology refresh preserves equipment images and removes stale cable geometry");
Check(w.Viewport.Scene.GetVisualDescendants().OfType<Image>().All(i=>!i.IsVisible),"topology refresh preserves the images-off preference");
pdfImageToggle.IsChecked=true;
Check(w.Viewport.Scene.GetVisualDescendants().OfType<Image>().All(i=>i.IsVisible),"images-on restores the current visuals after topology refresh");
Check(w.Stand.TryConnect("controller-01:com-1","display-a:rs232",null,out var recreatedControl,out _),"control connection can be recreated for styling regression");
var recreatedLine = w.Viewport.Scene.Children.OfType<Avalonia.Controls.Shapes.Polyline>().Single(l=>l.Tag?.ToString()=="cable:"+recreatedControl!.Id);
Check(recreatedControl!.Id != "C04" && recreatedLine.StrokeDashArray!.SequenceEqual(new double[]{4,3}),"new RS232 cables use their family pattern independently of cable ID");
Check(w.Stand.TryConnect("src-01:hdmi-out","da-01:hdmi-in",null,out _,out _) && w.Stand.TryConnect("da-01:hdmi-out-1","display-a:hdmi-in-1",null,out _,out _) && w.Stand.TryConnect("da-01:hdmi-out-2","display-b:hdmi-in-1",null,out _,out _),"demo connections can be recreated with new IDs");
var recreatedLabels = w.Stand.Cables.Select(c => Button(c.Id+" · "+c.Family)).ToArray();
Check(recreatedLabels.Select(b=>(Canvas.GetLeft(b),Canvas.GetTop(b))).Distinct().Count()==4,"recreated cable labels keep distinct positions instead of overlapping by ID fallback");
w.Close();
CheckWiring();
CheckTools();
CheckNavigation();
CheckGestures();
CheckUiScale();
CheckExampleScenes();
Console.WriteLine($"{checks} checks passed");

void CheckExampleScenes()
{
    var app = new MainWindow { Width = 1600, Height = 1000 };
    app.Show(); Dispatcher.UIThread.RunJobs();
    var scene = app.Viewport.Scene;
    foreach (var kind in Enum.GetValues<EquipmentKind>())
        Check(Application.Current!.FindResource("Equipment-" + kind) is Avalonia.Media.DrawingImage, "every equipment kind has a vector illustration: " + kind);
    Check(DemoStand.Catalog.Select(t => t.IdPrefix).Distinct().Count() == DemoStand.Catalog.Length, "catalog profiles have distinct id prefixes");
    var basic = (Devices: app.Stand.Devices, Cables: app.Stand.Cables);

    var nav = MenuItems(app.MainMenu.Items.Cast<object?>()).First(m => MenuName(m) == "Extron NAV WindoWall · AVoIP-видеостена");
    nav.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Dispatcher.UIThread.RunJobs();
    var devices = app.Stand.Devices; var cables = app.Stand.Cables;
    Check(devices.Length == 29 && cables.Length == 37, "NAV WindoWall example loads 29 devices and 37 cables");
    Check(devices.Count(d => d.Equipment == EquipmentKind.Decoder) == 8 && devices.Count(d => d.Equipment == EquipmentKind.VideoWallTile) == 8
        && devices.Count(d => d.Equipment == EquipmentKind.Encoder) == 4 && devices.Count(d => d.Equipment == EquipmentKind.NetworkSwitch) == 2,
        "the example has eight decoders and tiles, four encoders and two switches");
    Check(cables.Count(c => c.Family == "HDMI") == 12 && cables.Count(c => c.Family == "Control RS-232") == 8 && cables.Count(c => c.Family == "Ethernet") == 16 && cables.Count(c => c.Family == "Fiber 10G") == 1,
        "the example has 12 HDMI, 8 RS-232, 16 Ethernet and one 10G fiber cable");
    Check(cables.All(c => app.Stand.ConnectionError(c.From, c.To, c.Id) == null && c.Family == DemoStand.CableFamily(app.Stand.Port(c.From).Family)),
        "every example cable passes the editor's own compatibility rules");
    Check(app.Viewport.Zoom < 1 && app.Selection != null, "loading an example fits the stand and keeps a selection");

    var markers = scene.Children.OfType<Polygon>().Select(p => p.Tag as string).Where(t => t?.StartsWith("direction:") == true).ToArray();
    Check(markers.Length == 20 && cables.Where(c => c.Family is "Ethernet" or "Fiber 10G").All(c => !markers.Contains("direction:" + c.Id)),
        "network cables have no direction arrow; HDMI and RS-232 keep theirs");
    Polyline Line(string id) => scene.Children.OfType<Polyline>().Single(l => l.Tag as string == "cable:" + id);
    var ethernet = cables.First(c => c.Family == "Ethernet"); var fiber = cables.Single(c => c.Family == "Fiber 10G");
    Check(Line(ethernet.Id).StrokeDashArray!.SequenceEqual(new double[] { 10, 4 }) && Line(fiber.Id).StrokeDashArray!.SequenceEqual(new double[] { 10, 3, 2, 3 }),
        "Ethernet and fiber use their own dash patterns");

    Rect Frame(string id) { var b = scene.Children.OfType<Border>().Single(x => x.Tag as string == "device-frame:" + id); return new Rect(Canvas.GetLeft(b), Canvas.GetTop(b), b.Bounds.Width, b.Bounds.Height); }
    Point Socket(string portId) { var s = scene.Children.OfType<Button>().Single(b => b.Tag as string == portId && b.Content is Ellipse); return new Point(Canvas.GetLeft(s) + s.Bounds.Width / 2, Canvas.GetTop(s) + s.Bounds.Height / 2); }
    Check(Math.Abs(Socket("sw-02:port-1").X - Frame("sw-02").Right) < .5 && Math.Abs(Socket("dec-01:nav-lan").X - Frame("dec-01").X) < .5
        && Math.Abs(Socket("sw-01:port-1").X - Frame("sw-01").X) < .5 && Math.Abs(Socket("sw-01:sfp-1").X - Frame("sw-01").Right) < .5,
        "bidirectional sockets face the device at the other end of their cable");
    Check(Math.Abs(Socket("sw-02:port-12").X - Frame("sw-02").Right) < .5, "a free bidirectional socket sits on the right edge");

    var frames = devices.Select(d => (d.Id, Rect: Frame(d.Id))).ToArray();
    var images = scene.Children.OfType<Image>().Where(i => i.Tag is string).Select(i => (Id: (string)i.Tag!, Rect: new Rect(Canvas.GetLeft(i), Canvas.GetTop(i), i.Width, i.Height))).ToArray();
    var blocks = frames.Concat(images).ToArray();
    Check(blocks.All(a => blocks.All(b => a.Id == b.Id || !a.Rect.Intersects(b.Rect))), "example device frames and illustrations do not overlap");
    // Axis-aligned routes: no segment may cross a card or illustration, its own endpoint cards included (they start at the edge).
    bool Crosses(Point p, Point q, Rect r)
    {
        var inner = r.Deflate(1);
        var segment = new Rect(new Point(Math.Min(p.X, q.X), Math.Min(p.Y, q.Y)), new Point(Math.Max(p.X, q.X), Math.Max(p.Y, q.Y)));
        return segment.Width == 0 ? segment.X > inner.X && segment.X < inner.Right && segment.Y < inner.Bottom && segment.Bottom > inner.Y
            : segment.Y > inner.Y && segment.Y < inner.Bottom && segment.X < inner.Right && segment.Right > inner.X;
    }
    var crossings = cables.SelectMany(c => { var pts = Line(c.Id).Points; return Enumerable.Range(1, pts.Count - 1).SelectMany(i => blocks.Where(b => Crosses(pts[i - 1], pts[i], b.Rect)).Select(b => c.Id + "→" + b.Id)); }).ToArray();
    Check(crossings.Length == 0, "no example cable runs through a device card or illustration" + (crossings.Length > 0 ? ": " + string.Join(", ", crossings.Take(6)) : ""));
    var wallLanes = Enumerable.Range(1, 8).Select(i => Line(app.Stand.CableFor($"sw-02:port-{i}")!.Id).Points[1].X).ToArray();
    Check(wallLanes.Distinct().Count() == 8 && wallLanes.All(x => x > Frame("sw-02").Right && x < Frame("dec-01").X), "each decoder run has its own lane between the wall switch and the decoders");
    Check(cables.All(c => { var pts = Line(c.Id).Points; return Distance(pts[0], Socket(c.From)) < .5 && Distance(pts[^1], Socket(c.To)) < .5; }), "every example cable ends exactly on its two sockets");

    var withoutEthernet = $"Кабели: видимые {37 - 16} из 37";
    var ethernetFilter = MenuItems(app.MainMenu.Items.Cast<object?>()).First(m => MenuName(m) == "Кабели: Ethernet · AVoIP");
    Choose(ethernetFilter);
    Check(ethernetFilter.IsChecked == false && !Line(ethernet.Id).IsVisible && Line(fiber.Id).IsVisible && MenuItems(app.MainMenu.Items.Cast<object?>()).Any(m => MenuName(m) == withoutEthernet),
        "the Ethernet filter hides only Ethernet cables and updates the count");
    Choose(ethernetFilter);

    Check(app.Stand.ConnectionError("sw-02:port-10", "sw-01:port-8") == null && app.Stand.ConnectionError("sw-02:port-10", "sw-01:sfp-2")!.StartsWith("Несовместимые типы")
        && app.Stand.ConnectionError("sw-02:port-10", "enc-01:hdmi-loop")!.StartsWith("Несовместимые типы"), "Ethernet joins only Ethernet; fiber and HDMI are refused");
    Check(app.Stand.TryConnect("sw-02:port-10", "sw-01:port-8", null, out var trunk, out _) && trunk!.Id == "C38" && trunk.Family == "Ethernet" && trunk.From == "sw-02:port-10",
        "a new Ethernet cable keeps the order the user gave and the next free ID");
    Dispatcher.UIThread.RunJobs();
    Check(!scene.Children.OfType<Polygon>().Any(p => p.Tag as string == "direction:C38") && Math.Abs(Socket("sw-02:port-10").X - Frame("sw-02").X) < .5,
        "a new Ethernet cable gets no arrow and its socket turns toward the peer");
    app.Stand.Undo(); Dispatcher.UIThread.RunJobs();

    using (var frame = app.CaptureRenderedFrame()) using (var stream = File.Create(System.IO.Path.Combine(output, "nav-windowall-1600x1000.png"))) frame!.Save(stream, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
    using (var pdf = File.Create(System.IO.Path.Combine(output, "nav-windowall.pdf")))
    {
        var export = app.ExportPdfAsync(pdf); var limit = System.Diagnostics.Stopwatch.StartNew();
        while (!export.IsCompleted && limit.Elapsed < TimeSpan.FromSeconds(30)) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(10); }
        Check(export.IsCompleted, "PDF export renders the NAV WindoWall example"); export.GetAwaiter().GetResult();
    }
    Check(new FileInfo(System.IO.Path.Combine(output, "nav-windowall.pdf")).Length > 1000, "NAV WindoWall PDF is nonempty");

    app.Stand.Undo(); Dispatcher.UIThread.RunJobs();
    Check(app.Stand.Devices.SequenceEqual(basic.Devices) && app.Stand.Cables.SequenceEqual(basic.Cables), "one Undo returns the stand that was open before the example");
    app.Stand.Redo(); Dispatcher.UIThread.RunJobs();
    Check(app.Stand.Devices.Length == 29 && app.Stand.Cables.Length == 37, "Redo brings the example back");
    var basicItem = MenuItems(app.MainMenu.Items.Cast<object?>()).First(m => MenuName(m) == "Учебный HDMI-стенд");
    basicItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Dispatcher.UIThread.RunJobs();
    Check(app.Stand.Devices.SequenceEqual(basic.Devices) && app.Stand.Cables.SequenceEqual(basic.Cables), "the basic example restores the original training stand");
    Check(app.Stand.TryConnect("da-01:hdmi-out-1", "display-a:hdmi-in-2", "C02", out var moved, out _) && moved!.Id == "C02", "the basic stand keeps working after a scene swap");
    app.Close();
}
static double Distance(Point a, Point b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));

void CheckNavigation()
{
    var app = new MainWindow { Width = 1440, Height = 900 };
    app.Show(); Dispatcher.UIThread.RunJobs(); app.Viewport.FitScene(); Dispatcher.UIThread.RunJobs();
    string NameOf(Control control) => Avalonia.Automation.AutomationProperties.GetName(control) ?? "";
    Button Named(Visual root, string name) => root.GetVisualDescendants().OfType<Button>().First(button => NameOf(button) == name);
    Control? Focused() => app.FocusManager?.GetFocusedElement() as Control;
    void Press(Key key) { app.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null); app.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null); Dispatcher.UIThread.RunJobs(); }
    // The user returns to the panel (activating it) before pressing Escape there.
    void EscapePanel(Window panel) { panel.Activate(); Dispatcher.UIThread.RunJobs(); panel.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null); app.KeyRelease(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null); Dispatcher.UIThread.RunJobs(); }
    void Invoke(Button button) { button.RaiseEvent(new RoutedEventArgs(Avalonia.Controls.Button.ClickEvent)); Dispatcher.UIThread.RunJobs(); }
    (double, Vector) Camera() => (app.Viewport.Zoom, app.Viewport.Offset);
    string Project() => string.Join(";", app.Stand.Devices.Select(d => $"{d.Id}:{d.X}:{d.Y}")) + "|" + string.Join(";", app.Stand.Cables.Select(c => $"{c.Id}:{c.From}:{c.To}")) + $"|{app.Stand.CanUndo}:{app.Stand.CanRedo}";
    bool InView(Control control) => control.TranslatePoint(default, app.Viewport) is { } point && new Rect(app.Viewport.Bounds.Size).Contains(new Rect(point, control.Bounds.Size * app.Viewport.Zoom));
    Window OpenPanel() { app.Select("display-a"); var opener = Named(app, "Подробная панель устройства"); opener.Focus(); Press(Key.Enter); return app.OwnedWindows.Single(); }
    var hdmi = Menu(app, "Кабели: HDMI");
    var project = Project();

    // 1. Closing the device panel is not navigation: only focus moves, back to the opener.
    app.Select("display-a"); app.Viewport.SetZoom(.75); app.Viewport.PanBy(new Vector(-260, 140)); Dispatcher.UIThread.RunJobs();
    foreach (var close in new[] { "Escape", "Закрыть" })
    {
        var camera = Camera();
        var panel = OpenPanel(); var opener = Named(app, "Подробная панель устройства");
        Check(panel.Tag as string == "display-a" && camera == Camera(), "Enter on the inspector opens the device panel without moving the camera");
        if (close == "Escape") EscapePanel(panel); else Invoke(Named(panel, "Закрыть"));
        Check(!app.OwnedWindows.Any() && Focused() == opener, $"closing the device panel ({close}) returns focus to its opener");
        Check(camera == Camera() && app.Selection?.Id == "display-a" && hdmi.IsChecked == true && Project() == project, $"closing the device panel ({close}) keeps camera, zoom, selection, filters and history");
    }

    // 2. Explicit go-to from the panel shows and focuses the exact cable or port.
    var details = OpenPanel();
    app.Viewport.PanBy(new Vector(2400, 0)); Dispatcher.UIThread.RunJobs();
    var c02Label = Named(app, "C02 · HDMI"); var zoom = app.Viewport.Zoom;
    Check(!InView(c02Label), "go-to regression starts with C02 outside the viewport");
    Invoke(Named(details, "Показать соединение C02"));
    Check(app.Selection?.Id == "C02" && Focused() == c02Label && InView(c02Label) && app.Viewport.Zoom == zoom, "panel «Показать соединение C02» selects, shows and focuses the exact cable at the same zoom");
    Check(Project() == project && hdmi.IsChecked == true && app.OwnedWindows.Count() == 1, "go-to keeps history and filters and leaves the panel open");
    app.Viewport.PanBy(new Vector(0, -2400)); Choose(Menu(app, "План"));
    var freePort = app.Viewport.Scene.GetVisualDescendants().OfType<Button>().Single(b => b.Classes.Contains("port") && b.Tag as string == "display-a:hdmi-in-2");
    Invoke(Named(details, "Выбрать HDMI 2 IN в схеме"));
    Check(app.Viewport.IsVisible && app.Selection?.Id == "display-a:hdmi-in-2" && Focused() == freePort && InView(freePort), "panel port go-to from «План» opens the schema and focuses the exact free port");
    var cameraAfterGoTo = Camera();
    EscapePanel(details);
    Check(!app.OwnedWindows.Any() && cameraAfterGoTo == Camera() && Focused() == freePort && app.Selection?.Id == "display-a:hdmi-in-2", "closing the panel after a go-to keeps the target, camera and focus");
    hdmi.IsChecked = false; Dispatcher.UIThread.RunJobs();
    details = OpenPanel();
    Invoke(Named(details, "Показать соединение C02"));
    var showSelected = Named(app, "Показать выбранное");
    Check(app.Selection?.Id == "C02" && hdmi.IsChecked == false && !c02Label.IsEffectivelyVisible && Focused() == showSelected, "go-to a filtered cable keeps the filter and focuses «Показать выбранное»");
    Press(Key.Enter);
    Check(hdmi.IsChecked == true && Focused() == c02Label && InView(c02Label) && Project() == project, "«Показать выбранное» by keyboard reveals that family and focuses the cable");
    details.Close(); Dispatcher.UIThread.RunJobs();

    // 3. Other views keep the hidden schema's camera, selection and filters.
    app.Select("C02"); hdmi.IsChecked = false; app.Viewport.SetZoom(1.5); app.Viewport.PanBy(new Vector(-120, 40)); Dispatcher.UIThread.RunJobs();
    var schemaCamera = Camera();
    // Every schema camera command now lives in the main menu: the «Масштаб схемы» section and all of its items.
    var cameraSection = Menu(app, "Масштаб схемы");
    var cameraItems = new[] { cameraSection }.Concat(cameraSection.Items.OfType<MenuItem>()).ToArray();
    Check(cameraItems.Select(MenuName).Intersect(new[] { "Уменьшить масштаб", "Увеличить масштаб", "35%", "250%", "Весь стенд · Shift+1", "К выбранному" }).Count() == 6, "the schema camera section holds zoom, presets, fit and «К выбранному»");
    foreach (var view in new[] { "План", "3D" })
    {
        Choose(Menu(app, view));
        Check(!app.Viewport.IsVisible && cameraItems.All(m => !m.IsEnabled), view + " disables schema camera commands");
        foreach (var item in cameraItems.Skip(1)) { item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Dispatcher.UIThread.RunJobs(); }
        Check(Camera() == schemaCamera && hdmi.IsChecked == false && app.Selection?.Id == "C02", view + ": camera commands keep the hidden schema camera, filter and selection");
    }
    Choose(Menu(app, "Схема"));
    Check(app.Viewport.IsVisible && Camera() == schemaCamera && app.Selection?.Id == "C02" && hdmi.IsChecked == false && Named(app, "Показать выбранное").IsEffectivelyVisible && cameraItems.All(m => m.IsEnabled),
        "return to the schema restores camera, selection, filter and the reveal command");
    Choose(Menu(app, "К выбранному"));
    Check(hdmi.IsChecked == false && app.Selection?.Id == "C02", "«К выбранному» is camera-only and never changes filters");
    Check(Project() == project, "navigation never changes the project history");

    // 4. A device panel never outlives its device: removal closes it, and Undo does not bring back stale content.
    OpenPanel();
    app.Stand.RemoveDevice("display-a"); Dispatcher.UIThread.RunJobs();
    Check(!app.Stand.Contains("display-a") && !app.OwnedWindows.Any(), "removing a device closes its open device panel");
    app.Stand.Undo(); Dispatcher.UIThread.RunJobs();
    Check(app.Stand.Contains("display-a") && !app.OwnedWindows.Any(), "Undo restores the device without a stale panel");
    app.Close();
}

void CheckGestures()
{
    var app = new MainWindow { Width = 1440, Height = 900 };
    app.Show(); Dispatcher.UIThread.RunJobs(); app.Viewport.FitScene(); Dispatcher.UIThread.RunJobs();
    string NameOf(Control control) => Avalonia.Automation.AutomationProperties.GetName(control) ?? "";
    Point Center(Control control) => control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), app)!.Value;
    Button Socket(string id) => app.Viewport.Scene.GetVisualDescendants().OfType<Button>().Single(b => b.Tag as string == id && b.Content is Ellipse);
    Button PortRow(string id) => app.Viewport.Scene.GetVisualDescendants().OfType<Button>().Single(b => b.Tag as string == id && b.Classes.Contains("port"));
    Border Frame(string id) => app.Viewport.Scene.Children.OfType<Border>().Single(b => b.Tag as string == "device-frame:" + id);
    Button Header(string id) => Frame(id).GetVisualDescendants().OfType<Button>().Single(b => b.Classes.Contains("device"));
    Control? Focused() => app.FocusManager?.GetFocusedElement() as Control;
    void Tap(Key key, bool down = true, bool up = true) { if (down) app.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null); if (up) app.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null); Dispatcher.UIThread.RunJobs(); }
    void ClickAt(Point point) { app.MouseDown(point, MouseButton.Left); app.MouseUp(point, MouseButton.Left); Dispatcher.UIThread.RunJobs(); }
    void Drag(Point from, Point to) { app.MouseDown(from, MouseButton.Left); app.MouseMove(from + (to - from) / 2, RawInputModifiers.LeftMouseButton); app.MouseMove(to, RawInputModifiers.LeftMouseButton); app.MouseUp(to, MouseButton.Left); Dispatcher.UIThread.RunJobs(); }
    string Project() => string.Join(";", app.Stand.Devices.Select(d => $"{d.Id}:{d.X}:{d.Y}")) + "|" + string.Join(";", app.Stand.Cables.Select(c => $"{c.Id}:{c.From}:{c.To}")) + $"|{app.Stand.CanUndo}"; // Redo after an Undo is expected and not compared.
    Point Empty() => app.Viewport.TranslatePoint(new Point(app.Viewport.Bounds.Width - 12, 12), app)!.Value;
    var project = Project();

    // Space: a tap activates the focused canvas button; hold + drag pans and activates nothing.
    app.Select("src-01"); PortRow("display-a:hdmi-in-2").Focus(); Dispatcher.UIThread.RunJobs();
    var camera = (app.Viewport.Zoom, app.Viewport.Offset);
    Tap(Avalonia.Input.Key.Space);
    Check(app.Selection?.Id == "display-a:hdmi-in-2" && camera == (app.Viewport.Zoom, app.Viewport.Offset) && app.Viewport.Cursor == null, "Space tap activates the focused port row without panning");
    Header("display-b").Focus(); Dispatcher.UIThread.RunJobs(); Tap(Avalonia.Input.Key.Space);
    Check(app.Selection?.Id == "display-b", "Space tap activates the focused device header");
    app.Viewport.Focus(); var selected = app.Selection; Tap(Avalonia.Input.Key.Space);
    Check(app.Selection == selected && Project() == project, "Space tap on the bare canvas changes nothing");

    // Picking a tool with the pointer returns focus to the canvas, so Space then pans instead of re-pressing the tool.
    var cableTool = app.GetVisualDescendants().OfType<ToggleButton>().Single(b => NameOf(b) == "Кабель · C");
    ClickAt(Center(cableTool));
    Check(app.ActiveTool == CanvasTool.Cable && Focused() == app.Viewport, "pointer tool pick activates the tool and focuses the canvas");
    ClickAt(Center(Socket("display-b:hdmi-in-1")));
    var offset = app.Viewport.Offset;
    Tap(Avalonia.Input.Key.Space, up: false);
    Check(app.Viewport.Cursor != null && app.ActiveTool == CanvasTool.Cable, "holding Space shows the temporary hand over the cable tool");
    Drag(Empty(), Empty() + new Vector(-40, 30));
    Tap(Avalonia.Input.Key.Space, down: false);
    Check((app.Viewport.Offset - offset - new Vector(-40, 30)).Length < .001 && app.ActiveTool == CanvasTool.Cable && app.Viewport.Cursor != null && cableTool.IsChecked == true,
        "releasing Space returns to the cable tool with its cursor after a temporary hand pan");
    ClickAt(Center(Socket("display-a:hdmi-in-2")));
    Check(app.Stand.CableFor("display-a:hdmi-in-2")?.Id == "C03" && app.Stand.CableFor("display-b:hdmi-in-1") == null, "the pending cable survives the temporary hand and completes on the second port");
    app.Stand.Undo(); Dispatcher.UIThread.RunJobs();
    Check(Project() == project, "one Undo reverts the cable completed after a temporary hand");
    Tap(Avalonia.Input.Key.V);

    // Cable drop over the floating toolbar or outside the canvas cancels; it is never a bare-background disconnect.
    var toolbar = app.GetVisualDescendants().OfType<Border>().Single(b => NameOf(b) == "Инструменты холста");
    var overToolbar = Center(toolbar) + new Vector(toolbar.Bounds.Width / 2 - 6, 0);
    Check(new Rect(app.Viewport.TranslatePoint(default, app)!.Value, app.Viewport.Bounds.Size).Contains(overToolbar), "toolbar regression point lies inside the canvas bounds");
    Drag(Center(Socket("display-a:hdmi-in-1")), overToolbar);
    Check(Project() == project, "releasing an occupied cable end over the toolbar keeps C02, both ports and history");
    var inspectorPoint = new Point(app.ClientSize.Width - 40, app.ClientSize.Height / 2);
    Drag(Center(Socket("display-a:hdmi-in-1")), inspectorPoint);
    Check(Project() == project && !app.Viewport.Scene.Children.OfType<Polyline>().Any(l => l.Tag == null), "releasing a cable end outside the canvas keeps topology and history and removes the preview");

    // Device move: live follow, one Undo step, Escape and capture loss restore the start.
    var c03 = app.Viewport.Scene.Children.OfType<Polyline>().Single(l => l.Tag as string == "cable:C03");
    var c03Before = c03.Points[^1]; var frameBefore = (Canvas.GetLeft(Frame("display-b")), Canvas.GetTop(Frame("display-b")));
    var grab = Center(Header("display-b")); var zoom = app.Viewport.Zoom;
    app.MouseDown(grab, MouseButton.Left); app.MouseMove(grab + new Vector(80, 50), RawInputModifiers.LeftMouseButton); Dispatcher.UIThread.RunJobs();
    var movingSocket = Socket("display-b:hdmi-in-1");
    var socketNow = movingSocket.TranslatePoint(new Point(movingSocket.Bounds.Width / 2, movingSocket.Bounds.Height / 2), app.Viewport.Scene)!.Value;
    Check(Math.Abs(Canvas.GetLeft(Frame("display-b")) - frameBefore.Item1 - 80 / zoom) < .01 && c03.Points[^1] != c03Before && ((Vector)(c03.Points[^1] - socketNow)).Length < 1 && Project() == project,
        "while dragging, the card, socket and cable follow live and nothing is committed");
    app.MouseUp(grab + new Vector(80, 50), MouseButton.Left); Dispatcher.UIThread.RunJobs();
    Check(app.Stand.CanUndo && Project() != project, "release commits the move");
    app.Stand.Undo(); Dispatcher.UIThread.RunJobs();
    Check(Project() == project, "one Undo restores the moved device; the move was a single history step");
    void LoseCapture(object? sender, PointerEventArgs e) { if (e.Pointer.Captured != null) e.Pointer.Capture(null); }
    grab = Center(Header("display-b"));
    app.MouseDown(grab, MouseButton.Left); app.MouseMove(grab + new Vector(10, 0), RawInputModifiers.LeftMouseButton);
    app.Viewport.AddHandler(InputElement.PointerMovedEvent, LoseCapture, RoutingStrategies.Tunnel, handledEventsToo: true);
    app.MouseMove(grab + new Vector(60, 40), RawInputModifiers.LeftMouseButton);
    app.Viewport.RemoveHandler(InputElement.PointerMovedEvent, LoseCapture);
    app.MouseUp(grab + new Vector(60, 40), MouseButton.Left); Dispatcher.UIThread.RunJobs();
    Check(Project() == project && (Canvas.GetLeft(Frame("display-b")), Canvas.GetTop(Frame("display-b"))) == frameBefore, "losing capture during a device move restores its position and history");

    // Ctrl+wheel (Windows touchpad pinch) zooms around the pointer like the wheel.
    var anchor = app.Viewport.TranslatePoint(new Point(app.Viewport.Bounds.Width / 2, app.Viewport.Bounds.Height / 2), app)!.Value; var before = app.TranslatePoint(anchor, app.Viewport.Scene)!.Value; var zoomBefore = app.Viewport.Zoom;
    app.MouseWheel(anchor, new Vector(0, 1), RawInputModifiers.Control); Dispatcher.UIThread.RunJobs();
    Check(app.Viewport.Zoom > zoomBefore && ((Vector)(app.TranslatePoint(anchor, app.Viewport.Scene)!.Value - before)).Length < .01, "Ctrl+wheel zooms around the pointer");
    // Driver noise (an extreme or non-finite delta) never throws from the wheel handler or corrupts the camera.
    app.MouseWheel(anchor, new Vector(0, 1e4)); Dispatcher.UIThread.RunJobs();
    Check(app.Viewport.Zoom == 2.5 && double.IsFinite(app.Viewport.Offset.X) && double.IsFinite(app.Viewport.Offset.Y), "an extreme wheel delta clamps the zoom instead of throwing");
    var noiseCamera = (app.Viewport.Zoom, app.Viewport.Offset);
    app.MouseWheel(anchor, new Vector(double.NaN, double.NaN)); app.MouseWheel(anchor, new Vector(double.PositiveInfinity, 0), RawInputModifiers.Shift); Dispatcher.UIThread.RunJobs();
    Check((app.Viewport.Zoom, app.Viewport.Offset) == noiseCamera, "a non-finite wheel delta leaves the camera unchanged");

    // The same gestures at working zoom and 35%, in a wide and a narrow window.
    foreach (var size in new[] { new Size(1440, 900), new Size(1024, 640) })
        foreach (var scale in new[] { 1.0, .35 })
        {
            app.Width = size.Width; app.Height = size.Height; Dispatcher.UIThread.RunJobs();
            app.Viewport.SetZoom(scale); app.Viewport.CenterOn(new Rect(Canvas.GetLeft(Frame("display-a")), Canvas.GetTop(Frame("display-a")), Frame("display-a").Bounds.Width, Frame("display-a").Bounds.Height)); Dispatcher.UIThread.RunJobs();
            var label = $"{size.Width}x{size.Height} at {scale * 100:0}%";
            Drag(Center(Socket("display-a:hdmi-in-1")), Center(Socket("display-a:hdmi-in-2")));
            Check(app.Stand.CableFor("display-a:hdmi-in-2")?.Id == "C02" && app.Stand.CableFor("display-a:hdmi-in-1") == null, label + ": dragging a cable end rewires the exact port and keeps C02");
            app.Stand.Undo(); Dispatcher.UIThread.RunJobs();
            app.MouseDown(Center(Socket("display-a:hdmi-in-1")), MouseButton.Left); app.MouseMove(Center(Socket("display-a:hdmi-in-2")), RawInputModifiers.LeftMouseButton);
            Tap(Avalonia.Input.Key.Escape); app.MouseUp(Center(Socket("display-a:hdmi-in-2")), MouseButton.Left); Dispatcher.UIThread.RunJobs();
            Check(Project() == project, label + ": Escape cancels a cable drag without history");
            // The rewire above re-centred the camera on C02 (go-to); bring the card back before grabbing its header.
            app.Viewport.CenterOn(new Rect(Canvas.GetLeft(Frame("display-a")), Canvas.GetTop(Frame("display-a")), Frame("display-a").Bounds.Width, Frame("display-a").Bounds.Height)); Dispatcher.UIThread.RunJobs();
            grab = Center(Header("display-a")); var origin = app.Stand.DeviceFor("display-a");
            Drag(grab, grab + new Vector(30, 20));
            var moved = app.Stand.DeviceFor("display-a");
            Check(Math.Abs(moved.X - origin.X - 30 / scale) < 1 && Math.Abs(moved.Y - origin.Y - 20 / scale) < 1, label + ": header drag moves the device by the pointer delta");
            app.Stand.Undo(); Dispatcher.UIThread.RunJobs();
            Check(Project() == project, label + ": one Undo restores the device");
        }
    app.Close();
}

void CheckUiScale()
{
    // FullHD at Windows 135% leaves ~1422x800 DIPs; the UI scale must give the canvas back that space.
    var shell = new MainWindow { Width = 1402, Height = 790 };
    shell.Show(); Dispatcher.UIThread.RunJobs();
    Check(shell.UiScale == 1, "UI scale defaults to 100% without loading user settings");
    var scaleChanges = 0; shell.UiScaleChanged += () => scaleChanges++;
    var viewportAt100 = shell.Viewport.Bounds.Size;
    shell.KeyPress(Key.OemMinus, RawInputModifiers.Control, PhysicalKey.None, null); Dispatcher.UIThread.RunJobs();
    shell.KeyPress(Key.OemMinus, RawInputModifiers.Control, PhysicalKey.None, null); Dispatcher.UIThread.RunJobs();
    Check(shell.UiScale == .8 && scaleChanges == 2, "Ctrl+Minus steps the UI scale down through presets");
    var viewportAt80 = shell.Viewport.Bounds.Size;
    Check(viewportAt80.Height > viewportAt100.Height * 1.1 && viewportAt80.Width > viewportAt100.Width, "smaller UI scale gives the diagram more layout space");
    var host = shell.GetVisualDescendants().OfType<LayoutTransformControl>().First();
    Check(host.LayoutTransform is Avalonia.Media.ScaleTransform { ScaleX: .8, ScaleY: .8 }, "UI scale is a uniform layout transform over the shell");
    var footerText = shell.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text?.Contains("Windows") == true);
    Check(footerText.Text!.EndsWith("UI 80%"), "status bar reports the UI scale");
    var menuScale = Menu(shell, "Масштаб интерфейса").Items.OfType<MenuItem>().ToArray();
    Check(menuScale.Single(m => m.IsChecked).Header?.ToString() == "80%", "View menu marks the active UI scale");
    menuScale.Single(m => m.Header?.ToString() == "125%").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent)); Dispatcher.UIThread.RunJobs();
    Check(shell.UiScale == 1.25 && shell.GetVisualDescendants().OfType<Button>().Single(b => Avalonia.Automation.AutomationProperties.GetName(b) == "Главное меню").IsEffectivelyVisible, "View menu applies a preset and the shell still lays out");
    shell.KeyPress(Key.OemPlus, RawInputModifiers.Control, PhysicalKey.None, null); Dispatcher.UIThread.RunJobs();
    Check(shell.UiScale == 1.25, "Ctrl+Plus stops at the largest preset");
    shell.KeyPress(Key.D0, RawInputModifiers.Control, PhysicalKey.None, null); Dispatcher.UIThread.RunJobs();
    Check(shell.UiScale == 1, "Ctrl+0 resets the UI scale");
    shell.UiScale = .8; Dispatcher.UIThread.RunJobs();
    using (var frame = shell.CaptureRenderedFrame()) using (var stream = File.Create(System.IO.Path.Combine(output, "ui-scale-80-1402x790.png"))) frame!.Save(stream, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
    shell.Close();
}

void CheckTools()
{
    var editor = new MainWindow { Width = 1440, Height = 900 };
    editor.Show(); Dispatcher.UIThread.RunJobs(); editor.Viewport.FitScene(); Dispatcher.UIThread.RunJobs();
    string NameOf(Control control) => Avalonia.Automation.AutomationProperties.GetName(control) ?? "";
    Point Center(Control control) => control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), editor)!.Value;
    Button Named(string name) => editor.GetVisualDescendants().OfType<Button>().First(button => NameOf(button) == name);
    Point Socket(string id) => Center(editor.GetVisualDescendants().OfType<Button>().Single(button => button.Tag as string == id && button.Content is Ellipse));
    bool TextIn(string text) => editor.GetVisualDescendants().OfType<TextBlock>().Any(block => block.Text?.Contains(text) == true);
    void Press(Key key) { editor.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null); editor.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null); Dispatcher.UIThread.RunJobs(); }
    void ClickAt(Point point) { editor.MouseDown(point, MouseButton.Left); editor.MouseUp(point, MouseButton.Left); Dispatcher.UIThread.RunJobs(); }
    void DragAt(Point from, Point to)
    {
        editor.MouseDown(from, MouseButton.Left); editor.MouseMove(from + (to - from) / 2, RawInputModifiers.LeftMouseButton);
        editor.MouseMove(to, RawInputModifiers.LeftMouseButton); editor.MouseUp(to, MouseButton.Left); Dispatcher.UIThread.RunJobs();
    }
    void Invoke(Button button) { button.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent)); Dispatcher.UIThread.RunJobs(); }
    string Topology() => string.Join(";", editor.Stand.Cables.Select(c => $"{c.Id}:{c.From}:{c.To}"));
    string Layout() => string.Join(";", editor.Stand.Devices.Select(d => $"{d.Id}:{d.X}:{d.Y}"));
    Border Frame(string id) => editor.Viewport.Scene.Children.OfType<Border>().Single(border => border.Tag as string == "device-frame:" + id);
    const string deleteName = "Удалить выбранное · Delete";

    // Toolbar presence, layout and initial state.
    var toolNames = new[] { "Выбор и перемещение · V", "Рука · H", "Кабель · C", "Устройство · D" };
    var viewportRect = new Rect(editor.Viewport.TranslatePoint(default, editor)!.Value, editor.Viewport.Bounds.Size);
    foreach (var name in toolNames.Append(deleteName))
    {
        var button = Named(name);
        Check(viewportRect.Contains(new Rect(button.TranslatePoint(default, editor)!.Value, button.Bounds.Size)) && ToolTip.GetTip(button) != null, "toolbar control floats inside the canvas with a tooltip: " + name);
    }
    Check(editor.ActiveTool == CanvasTool.Select && toolNames.All(n => ((ToggleButton)Named(n)).IsChecked == (n == toolNames[0])), "Select is the only active tool at start");
    var toolbar = editor.GetVisualDescendants().OfType<Border>().Single(border => NameOf(border) == "Инструменты холста");
    var toolbarTop = toolbar.TranslatePoint(default, editor)!.Value.Y;
    Check(editor.Stand.Devices.All(d => Frame(d.Id).TranslatePoint(new Point(0, Frame(d.Id).Bounds.Height), editor)!.Value.Y < toolbarTop), "fit keeps every device above the floating toolbar");
    using (var frame = editor.CaptureRenderedFrame()) using (var stream = File.Create(System.IO.Path.Combine(output, "tools-1440x900.png"))) frame!.Save(stream, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());

    // Hand tool: plain left drag pans even over a port, without wiring or selecting.
    editor.Viewport.Focus(); Press(Key.H);
    Check(editor.ActiveTool == CanvasTool.Hand && editor.Viewport.HandTool && editor.Viewport.Cursor != null && ((ToggleButton)Named("Рука · H")).IsChecked == true, "H activates the hand tool with its cursor");
    var topologyBefore = Topology(); var selectionBefore = editor.Selection; var offsetBefore = editor.Viewport.Offset;
    var portPoint = Socket("display-a:hdmi-in-2");
    DragAt(portPoint, portPoint + new Vector(40, 24));
    Check((editor.Viewport.Offset - offsetBefore - new Vector(40, 24)).Length < .001 && !editor.Viewport.IsPanning && Topology() == topologyBefore && editor.Selection == selectionBefore, "hand drag over a port pans without wiring or selecting");
    Press(Key.Escape);
    Check(editor.ActiveTool == CanvasTool.Select && !editor.Viewport.HandTool && editor.Viewport.Cursor == null, "Escape returns from hand to select");
    var textBox = new TextBox { Width = 100, Height = 32 };
    editor.Viewport.Scene.Children.Add(textBox); Dispatcher.UIThread.RunJobs(); textBox.Focus(); Press(Key.H);
    Check(editor.ActiveTool == CanvasTool.Select, "tool shortcuts do not steal text input");
    editor.Viewport.Scene.Children.Remove(textBox); editor.Viewport.Focus(); editor.Viewport.FitScene(); Dispatcher.UIThread.RunJobs();

    // Select tool: click selects, drag moves the device and keeps cables attached, Undo/Redo cover the move.
    var layoutBefore = Layout(); var original = editor.Stand.DeviceFor("display-b");
    Button DeviceName(string id) => Frame(id).GetVisualDescendants().OfType<Button>().Single(button => button.Classes.Contains("device"));
    ClickAt(Center(DeviceName("display-b")));
    Check(editor.Selection?.Id == "display-b" && Layout() == layoutBefore, "plain click on a device card selects it without moving");
    var zoom = editor.Viewport.Zoom; var grab = Center(DeviceName("display-b"));
    DragAt(grab, grab + new Vector(-80, 60));
    var moved = editor.Stand.DeviceFor("display-b");
    Check(Math.Abs(moved.X - (original.X - 80 / zoom)) <= 1 && Math.Abs(moved.Y - (original.Y + 60 / zoom)) <= 1 && editor.Selection?.Id == "display-b", "dragging a device card moves it by the pointer delta in scene units");
    Check(editor.Stand.CanUndo && Topology() == topologyBefore, "moving a device keeps every cable and endpoint");
    var c03 = editor.Viewport.Scene.Children.OfType<Polyline>().Single(line => line.Tag as string == "cable:C03");
    var c03Socket = editor.GetVisualDescendants().OfType<Button>().Single(button => button.Tag as string == "display-b:hdmi-in-1" && button.Content is Ellipse);
    var c03End = c03Socket.TranslatePoint(new Point(c03Socket.Bounds.Width / 2, c03Socket.Bounds.Height / 2), editor.Viewport.Scene)!.Value;
    Check(Math.Abs(c03.Points[^1].X - c03End.X) + Math.Abs(c03.Points[^1].Y - c03End.Y) < .01, "moved device keeps its cable attached to the socket");
    Check(editor.Stand.Undo() && Layout() == layoutBefore, "Undo restores the device position"); Dispatcher.UIThread.RunJobs();
    Check(editor.Stand.Redo() && editor.Stand.DeviceFor("display-b") == moved, "Redo repeats the move"); Dispatcher.UIThread.RunJobs();
    layoutBefore = Layout();
    var laptopImage = editor.Viewport.Scene.Children.OfType<Image>().Single(image => image.Tag as string == "src-01");
    var imageCenter = Center(laptopImage);
    editor.MouseDown(imageCenter, MouseButton.Left); editor.MouseMove(imageCenter + new Vector(50, 50), RawInputModifiers.LeftMouseButton); Dispatcher.UIThread.RunJobs();
    Check(Canvas.GetLeft(laptopImage) != editor.Stand.DeviceFor("src-01").X, "dragging an equipment image previews the move live");
    Press(Key.Escape); editor.MouseUp(imageCenter + new Vector(50, 50), MouseButton.Left); Dispatcher.UIThread.RunJobs();
    Check(Layout() == layoutBefore && Canvas.GetLeft(laptopImage) == editor.Stand.DeviceFor("src-01").X, "Escape cancels a device move and restores its visuals");

    // Device tool: profile menu, placement preview, click placement and return to select.
    var deviceTool = (ToggleButton)Named("Устройство · D");
    var laptopProfile = ((MenuFlyout)deviceTool.Flyout!).Items.OfType<MenuItem>().Single(item => NameOf(item) == "Профиль: Ноутбук");
    laptopProfile.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent)); Dispatcher.UIThread.RunJobs();
    Check(editor.ActiveTool == CanvasTool.Device && editor.PlacementTemplate.Equipment == EquipmentKind.Laptop && deviceTool.IsChecked == true && editor.Viewport.Cursor != null, "device profile menu arms placement of that profile");
    var empty = editor.Viewport.TranslatePoint(new Point(editor.Viewport.Bounds.Width - 130, 100), editor)!.Value;
    Check(!editor.Stand.Devices.Any(d => new Rect(Frame(d.Id).TranslatePoint(default, editor)!.Value, Frame(d.Id).Bounds.Size * editor.Viewport.Zoom).Inflate(20).Contains(empty)), "placement regression point is empty canvas");
    editor.MouseMove(empty, RawInputModifiers.None); Dispatcher.UIThread.RunJobs();
    Check(editor.Viewport.Scene.Children.OfType<Rectangle>().Any(r => r.Tag as string == "placement-ghost"), "device tool previews the placement footprint");
    var sceneTarget = editor.TranslatePoint(empty, editor.Viewport.Scene)!.Value; var devicesBefore = editor.Stand.Devices.Length;
    ClickAt(empty);
    var added = editor.Stand.Devices.Last();
    Check(editor.Stand.Devices.Length == devicesBefore + 1 && added.Id == "src-02" && added.Name == "Ноутбук 2" && added.Ports.Single().Id == "src-02:hdmi-out", "click places a new laptop with stable device and port ids");
    Check(Math.Abs(added.X - (sceneTarget.X - 110)) <= 1 && Math.Abs(added.Y - (sceneTarget.Y - 34)) <= 1, "placement is centered on the pointer");
    Check(editor.ActiveTool == CanvasTool.Select && editor.Selection?.Id == "src-02" && !editor.Viewport.Scene.Children.OfType<Rectangle>().Any(r => r.Tag as string == "placement-ghost"), "placement selects the new device and returns to select");
    Check(editor.Viewport.Scene.Children.OfType<Image>().Any(i => i.Tag as string == "src-02") && editor.GetVisualDescendants().OfType<ListBoxItem>().Any(i => i.Tag as string == "src-02") && TextIn("Учебный стенд · 6 устройств"), "new device appears on canvas, in structure and in the summary");
    Check(editor.Stand.Undo() && !editor.Stand.Contains("src-02") && TextIn("Учебный стенд · 5 устройств"), "Undo removes the placed device"); Dispatcher.UIThread.RunJobs();
    Check(editor.Stand.Redo() && editor.Stand.Contains("src-02"), "Redo places it again"); Dispatcher.UIThread.RunJobs();

    // Cable tool: click start, preview, Escape, then click-click connect with one undo step.
    editor.Viewport.Focus(); Press(Key.C);
    Check(editor.ActiveTool == CanvasTool.Cable && editor.Viewport.Cursor != null, "C activates the cable tool");
    var cablesBefore = editor.Stand.Cables.Length;
    ClickAt(Socket("src-02:hdmi-out"));
    Check(editor.Stand.Cables.Length == cablesBefore && editor.Selection?.Id == "src-02:hdmi-out", "first cable click only picks the start port");
    editor.MouseMove(Socket("display-a:hdmi-in-2"), RawInputModifiers.None); Dispatcher.UIThread.RunJobs();
    Check(editor.Viewport.Scene.Children.OfType<Polyline>().Any(l => l.Tag as string == "cable-preview"), "pending cable previews to the pointer");
    Press(Key.Escape);
    Check(editor.Stand.Cables.Length == cablesBefore && editor.ActiveTool == CanvasTool.Cable && !editor.Viewport.Scene.Children.OfType<Polyline>().Any(l => l.Tag as string == "cable-preview"), "Escape drops the pending cable and keeps the cable tool");
    ClickAt(Socket("src-02:hdmi-out")); ClickAt(Socket("display-a:hdmi-in-2"));
    var created = editor.Stand.CableFor("display-a:hdmi-in-2");
    Check(created is { From: "src-02:hdmi-out", Family: "HDMI" } && editor.Stand.Cables.Length == cablesBefore + 1, "two clicks connect an output to an input");
    Check(editor.Stand.Undo() && editor.Stand.CableFor("display-a:hdmi-in-2") == null, "Undo removes the clicked cable in one step"); Dispatcher.UIThread.RunJobs();
    Check(editor.Stand.Redo() && editor.Stand.CableFor("display-a:hdmi-in-2") == created, "Redo restores the clicked cable"); Dispatcher.UIThread.RunJobs();
    ClickAt(Socket("display-b:hdmi-in-1")); ClickAt(editor.Viewport.TranslatePoint(new Point(8, 8), editor)!.Value);
    Check(!editor.Viewport.Scene.Children.OfType<Polyline>().Any(l => l.Tag as string == "cable-preview") && Topology().Contains("C03:da-01:hdmi-out-2:display-b:hdmi-in-1"), "clicking empty canvas abandons a pending cable without disconnecting");

    // Delete: device with its cables as one edit, cable alone, ports never alone, empty stand.
    Press(Key.V); editor.Select("src-02"); editor.Viewport.Focus(); Press(Key.Delete);
    Check(!editor.Stand.Contains("src-02") && editor.Stand.CableFor("display-a:hdmi-in-2") == null && editor.Selection != null && editor.Stand.Contains(editor.Selection.Id), "Delete removes the device with its cables and keeps a valid selection");
    Check(editor.Stand.Undo() && editor.Stand.Contains("src-02") && editor.Stand.CableFor("display-a:hdmi-in-2") == created, "Undo restores the device and its cable together"); Dispatcher.UIThread.RunJobs();
    editor.Select(created!.Id); Invoke(Named(deleteName));
    Check(editor.Stand.CableFor("display-a:hdmi-in-2") == null && editor.Stand.Contains("src-02"), "toolbar delete removes only the selected cable");
    editor.Select("display-a:hdmi-in-1");
    Check(!Named(deleteName).IsEnabled, "a port cannot be deleted on its own");
    var removals = editor.Stand.Devices.Length;
    foreach (var device in editor.Stand.Devices) editor.Stand.RemoveDevice(device.Id);
    Dispatcher.UIThread.RunJobs();
    Check(editor.Stand.Devices.Length == 0 && editor.Stand.Cables.Length == 0 && editor.Selection == null && !Named(deleteName).IsEnabled && TextIn("Ничего не выбрано"), "removing every device leaves an explicit empty selection");
    Invoke(Named("Дисплей A: в макете выбран HDMI 2, C02 приходит в HDMI 1"));
    Check(TextIn("display-a отсутствует"), "log shortcuts tolerate deleted objects");
    for (var i = 0; i < removals; i++) editor.Stand.Undo();
    Dispatcher.UIThread.RunJobs();
    Check(editor.Stand.Devices.Length == removals && editor.Stand.Contains("C01"), "Undo rebuilds the whole stand after deleting everything");

    // Catalog, negative coordinates, fit and PDF for an edited layout.
    var catalogTab = editor.GetVisualDescendants().OfType<TabItem>().Single(tab => tab.Header as string == "Каталог");
    catalogTab.IsSelected = true; Dispatcher.UIThread.RunJobs();
    var beforeCatalog = editor.Stand.Devices.Length;
    Invoke(Named("Добавить: Дисплей"));
    Check(editor.Stand.Devices.Length == beforeCatalog + 1 && editor.Selection?.Id == editor.Stand.Devices.Last().Id && editor.Stand.Devices.Last().Ports.Length == 3, "catalog adds a profile to the canvas centre");
    editor.Stand.MoveDevice("src-01", -400, -300); Dispatcher.UIThread.RunJobs(); editor.Viewport.FitScene(); Dispatcher.UIThread.RunJobs();
    var farFrame = Frame("src-01");
    Check(new Rect(editor.Viewport.Bounds.Size).Contains(new Rect(farFrame.TranslatePoint(default, editor.Viewport)!.Value, farFrame.Bounds.Size * editor.Viewport.Zoom)), "fit includes devices moved above and left of the origin");
    var pdfPath = System.IO.Path.Combine(output, "edited-layout.pdf");
    using (var pdf = File.Create(pdfPath))
    {
        var export = editor.ExportPdfAsync(pdf); var limit = System.Diagnostics.Stopwatch.StartNew();
        while (!export.IsCompleted && limit.Elapsed < TimeSpan.FromSeconds(30)) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(10); }
        Check(export.IsCompleted, "PDF export completes for an edited layout"); export.GetAwaiter().GetResult();
    }
    Check(new FileInfo(pdfPath).Length > 1000, "PDF export writes an edited layout with negative coordinates");
    using (var frame = editor.CaptureRenderedFrame()) using (var stream = File.Create(System.IO.Path.Combine(output, "tools-edited-1440x900.png"))) frame!.Save(stream, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
    editor.Close();
}

void CheckWiring()
{
    const string input1 = "display-a:hdmi-in-1", input2 = "display-a:hdmi-in-2";
    var editor = new MainWindow { Width = 1440, Height = 900 };
    editor.Show(); Dispatcher.UIThread.RunJobs(); editor.Viewport.FitScene();

    Point Center(Control control) => control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), editor)!.Value;
    Point Socket(string id) => Center(editor.GetVisualDescendants().OfType<Button>().Single(button => button.Tag as string == id && button.Content is Ellipse));
    Point InViewport(Point point) => editor.Viewport.TranslatePoint(point, editor)!.Value;
    void ClickAt(Point point)
    {
        editor.MouseDown(point, MouseButton.Left); editor.MouseUp(point, MouseButton.Left); Dispatcher.UIThread.RunJobs();
    }
    (DemoCable[] Cables, bool Undo, bool Redo) Snapshot() => (editor.Stand.Cables, editor.Stand.CanUndo, editor.Stand.CanRedo);
    void CheckUnchanged((DemoCable[] Cables, bool Undo, bool Redo) before, string description)
    {
        var after = Snapshot();
        Check(before.Cables.SequenceEqual(after.Cables) && before.Undo == after.Undo && before.Redo == after.Redo, description);
    }
    void Drag(Point from, Point to, bool escape = false)
    {
        editor.MouseDown(from, MouseButton.Left); editor.MouseMove(to, RawInputModifiers.LeftMouseButton);
        if (!editor.Viewport.Scene.Children.OfType<Polyline>().Any(line => line.Tag == null))
            throw new InvalidOperationException($"Wiring test could not start a drag from {from}.");
        if (escape)
        {
            editor.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null);
            editor.KeyRelease(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null);
        }
        editor.MouseUp(to, MouseButton.Left); Dispatcher.UIThread.RunJobs();
    }

    var initial = Snapshot();
    var c02 = initial.Cables.Single(cable => cable.Id == "C02");
    var laptopImage = editor.GetVisualDescendants().OfType<Image>().Single(image => image.Tag as string == "src-01");
    var laptopCard = editor.GetVisualDescendants().OfType<Border>().Single(border => border.Tag as string == "device-frame:src-01");
    var laptopName = laptopCard.GetVisualDescendants().OfType<Button>().Single(button => button.Classes.Contains("device"));
    Drag(Socket(input1), Center(laptopImage));
    CheckUnchanged(initial, "drop on equipment image preserves every cable ID, endpoint and history");
    Drag(Socket(input1), Center(laptopName));
    CheckUnchanged(initial, "drop on equipment card heading preserves topology and history");
    Drag(Socket(input1), Socket("display-b:hdmi-in-1"));
    CheckUnchanged(initial, "drop on occupied port preserves topology and history");
    Drag(Socket(input1), Socket("display-a:rs232"));
    CheckUnchanged(initial, "drop on incompatible port preserves topology and history");
    Drag(Socket(input1), Socket(input2), escape: true);
    CheckUnchanged(initial, "Escape preserves topology and history");
    void LoseCapture(object? sender, PointerEventArgs e) => e.Pointer.Capture(null);
    editor.MouseDown(Socket(input1), MouseButton.Left);
    editor.Viewport.AddHandler(InputElement.PointerMovedEvent, LoseCapture, RoutingStrategies.Tunnel, handledEventsToo: true);
    editor.MouseMove(Socket(input2), RawInputModifiers.LeftMouseButton);
    editor.Viewport.RemoveHandler(InputElement.PointerMovedEvent, LoseCapture);
    editor.MouseUp(Socket(input2), MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
    CheckUnchanged(initial, "losing pointer capture preserves topology and history");

    var right = InViewport(new Point(editor.Viewport.Bounds.Width, 0)).X;
    editor.Viewport.PanBy(new Vector(right + 18 - Socket(input2).X, 0));
    Check(Socket("da-01:hdmi-in").X < right && Socket(input2).X > right, "clipped-port regression places the target outside the viewport");
    Drag(Socket("da-01:hdmi-in"), Socket(input2));
    CheckUnchanged(initial, "release beyond viewport cannot reconnect to a clipped port");
    editor.Viewport.PanBy(new Vector(-15, 0));
    Drag(Socket("da-01:hdmi-in"), Socket(input2) - new Vector(6, 0));
    CheckUnchanged(initial, "partially visible socket rim cannot accept a cable when its center is clipped");

    editor.Viewport.FitScene(); editor.Viewport.SetZoom(.35); Dispatcher.UIThread.RunJobs();
    editor.Select("src-01");
    ClickAt(Socket(input1) - new Vector(5.5, 12.5));
    Check(editor.Selection?.Id == "src-01", "35% zoom does not select a port outside its 24-unit hit area");
    ClickAt(Socket(input1) - new Vector(5.5, 11.5));
    Check(editor.Selection?.Id == input1, "35% zoom preserves hit reach near the edge of the 24-unit area");
    var expandedTarget = Socket(input2) - new Vector(5.5, 0);
    ClickAt(expandedTarget);
    Check(editor.Selection?.Id == input2, "35% zoom accepts an unambiguous hit outside the scaled port button");
    var overlap = new Point(expandedTarget.X, (Socket(input1).Y + Socket(input2).Y) / 2);
    Drag(Socket(input1), overlap);
    CheckUnchanged(initial, "35% zoom overlap selects neither port and preserves topology and history");
    var denseChoice = editor.ConnectionChoice?.Items.OfType<MenuItem>().Where(i => i.IsEnabled).Select(i => i.Header as string).ToArray() ?? [];
    Check(denseChoice.SequenceEqual(new[] { editor.Stand.PortLabel(input2) + " · " + input2 }), "35% overlap offers the exact compatible free port with its ID at the pointer");
    editor.ConnectionChoice!.Close(); Dispatcher.UIThread.RunJobs();
    CheckUnchanged(initial, "closing the dense-target choice changes nothing");
    Drag(Socket(input1), expandedTarget);
    var rewired = c02 with { To = input2 };
    Check(editor.Stand.Cables.SequenceEqual(initial.Cables.Select(cable => cable.Id == "C02" ? rewired : cable)) &&
        editor.Stand.CanUndo && !editor.Stand.CanRedo, "35% zoom rewire preserves cable ID and fixed port with one undoable edit");
    Check(editor.Stand.Undo() && editor.Stand.Cables.SequenceEqual(initial.Cables) && !editor.Stand.CanUndo && editor.Stand.CanRedo,
        "Undo restores cable ID and original endpoints in one step");
    Dispatcher.UIThread.RunJobs();
    var beforeCancel = Snapshot();
    Drag(Socket(input1), Socket(input2), escape: true);
    CheckUnchanged(beforeCancel, "Escape preserves an existing redo branch");
    Check(editor.Stand.Redo() && editor.Stand.CableFor(input2) == rewired, "Redo restores cable ID and both new endpoints");
    Dispatcher.UIThread.RunJobs();

    var blank = InViewport(new Point(8, 8));
    Drag(Socket(input2), blank);
    Check(editor.Stand.Cables.SequenceEqual(initial.Cables.Where(cable => cable.Id != "C02")) && editor.Stand.CanUndo,
        "dropping an occupied end on bare background disconnects only that cable");
    Check(editor.Stand.Undo() && editor.Stand.CableFor(input2) == rewired, "Undo restores both endpoints after deliberate disconnect");
    Dispatcher.UIThread.RunJobs();
    editor.Select("src-01");
    var exactPortRow = editor.Viewport.Scene.GetVisualDescendants().OfType<Button>()
        .Single(button => button.Tag as string == input2 && button.Classes.Contains("port"));
    exactPortRow.Focus();
    editor.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
    editor.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
    Check(editor.Selection?.Id == input2, "keyboard can select the exact port at 35% zoom");

    // Linking without aiming (task-01-r23): magnet, card drop, choice at the pointer, device-to-device drag and F.
    editor.Viewport.FitScene(); Dispatcher.UIThread.RunJobs();
    Point Card(string deviceId) => Center(editor.Viewport.Scene.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == deviceId && t.Classes.Contains("technical")));
    Button SocketButton(string id) => editor.Viewport.Scene.GetVisualDescendants().OfType<Button>().Single(b => b.Tag as string == id && b.Content is Ellipse);
    bool StatusHas(string text) => editor.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text?.Contains(text) == true);
    MenuItem[] ChoiceItems() => editor.ConnectionChoice?.Items.OfType<MenuItem>().Where(item => item.IsEnabled).ToArray() ?? [];
    void PickChoice(int index) { ChoiceItems()[index].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Dispatcher.UIThread.RunJobs(); }
    void RightDrag(Point from, Point to, bool escape = false)
    {
        editor.MouseDown(from, MouseButton.Right); editor.MouseMove(to, RawInputModifiers.RightMouseButton);
        if (escape) { editor.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null); editor.KeyRelease(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null); }
        editor.MouseUp(to, MouseButton.Right); Dispatcher.UIThread.RunJobs();
    }
    void UndoStep() { editor.Stand.Undo(); Dispatcher.UIThread.RunJobs(); }

    Check(editor.Stand.CableFor(input2) == rewired && editor.Stand.CableFor(input1) == null, "linking checks start with C02 on HDMI 2 and HDMI 1 free");
    var beforeMagnet = Snapshot();
    Drag(Socket(input2), Socket(input1) - new Vector(20, 0));
    Check(editor.Stand.CableFor(input1) == rewired with { To = input1 } && editor.Stand.CableFor(input2) == null,
        "release 20 px beside a compatible free socket snaps the moved end to it and keeps C02");
    UndoStep();
    Check(editor.Stand.Cables.SequenceEqual(beforeMagnet.Cables), "one Undo reverts the magnetic reconnect");

    editor.MouseDown(Socket(input2), MouseButton.Left); editor.MouseMove(Socket(input2) + new Vector(-40, 30), RawInputModifiers.LeftMouseButton); Dispatcher.UIThread.RunJobs();
    Check(SocketButton(input1).Opacity == 1 && ((Ellipse)SocketButton(input1).Content!).Stroke == Application.Current!.FindResource("FocusBrush") &&
        SocketButton("display-b:hdmi-in-1").Opacity < 1 && SocketButton("src-01:hdmi-out").Opacity < 1 && SocketButton("da-01:hdmi-out-1").Opacity == 1,
        "during a cable drag the compatible free port carries the focus rim, the fixed end stays and the rest fade");
    editor.MouseMove(Socket(input1) - new Vector(20, 0), RawInputModifiers.LeftMouseButton); Dispatcher.UIThread.RunJobs();
    Check(((Ellipse)SocketButton(input1).Content!).Width == 12 && StatusHas("Отпустите: "), "near a compatible socket the preview snaps to it and names both ports before release");
    using (var frame = editor.CaptureRenderedFrame()) using (var stream = File.Create(System.IO.Path.Combine(output, "wiring-magnet-1440x900.png"))) frame!.Save(stream, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
    editor.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null); editor.KeyRelease(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null);
    editor.MouseUp(Socket(input2) + new Vector(-40, 30), MouseButton.Left); Dispatcher.UIThread.RunJobs();
    Check(editor.Viewport.Scene.GetVisualDescendants().OfType<Button>().Where(b => b.Content is Ellipse).All(b => b.Opacity == 1 && ((Ellipse)b.Content!).Width == 8),
        "cancelling the drag restores every port's look");
    CheckUnchanged(beforeMagnet, "cancelled highlighted drag changes nothing");

    Drag(Socket(input2), Card("display-a"));
    Check(editor.Stand.CableFor(input1)?.Id == "C02" && editor.Stand.CableFor(input2) == null, "dropping a moved end on its card picks the only compatible free port");
    UndoStep();
    Drag(Socket(input2), Card("display-b"));
    CheckUnchanged(beforeMagnet, "dropping on a card without a free compatible port keeps topology and history");
    Check(StatusHas("нет свободного совместимого порта"), "card refusal explains the missing free compatible port");

    var display3 = editor.Stand.AddDevice(DemoStand.Catalog.Single(t => t.Equipment == EquipmentKind.Display), 830, 44);
    editor.Viewport.FitScene(); Dispatcher.UIThread.RunJobs();
    var beforeChoice = Snapshot();
    Drag(Socket(input2), Card(display3.Id));
    Check(ChoiceItems().Select(i => i.Header as string).SequenceEqual(new[] { editor.Stand.PortLabel(display3.Id + ":hdmi-in-1"), editor.Stand.PortLabel(display3.Id + ":hdmi-in-2") }),
        "a card with two compatible free ports offers exactly those ports at the pointer");
    CheckUnchanged(beforeChoice, "opening the port choice changes nothing");
    PickChoice(1);
    Check(editor.Stand.CableFor(display3.Id + ":hdmi-in-2")?.Id == "C02" && editor.Stand.CableFor(input2) == null && editor.ConnectionChoice == null,
        "picking the second port moves C02 to that exact port and closes the choice");
    UndoStep();
    Check(editor.Stand.Cables.SequenceEqual(beforeChoice.Cables), "one Undo reverts a reconnect chosen from the menu");

    var laptop2 = editor.Stand.AddDevice(DemoStand.Catalog.Single(t => t.Equipment == EquipmentKind.Laptop), 24, 422);
    editor.Viewport.FitScene(); Dispatcher.UIThread.RunJobs();
    var beforeLazy = Snapshot();
    editor.MouseDown(Card(laptop2.Id), MouseButton.Right); editor.MouseUp(Card(laptop2.Id), MouseButton.Right); Dispatcher.UIThread.RunJobs();
    CheckUnchanged(beforeLazy, "right click without a drag changes nothing");
    RightDrag(Card(laptop2.Id), Card(display3.Id), escape: true);
    CheckUnchanged(beforeLazy, "Escape cancels a device-to-device drag");
    Check(!editor.Viewport.Scene.GetVisualDescendants().OfType<Line>().Any(l => l.Tag as string == "lazy-preview") && editor.ConnectionChoice == null, "cancelled device-to-device drag leaves no preview or choice");
    RightDrag(Card(laptop2.Id), Card("display-b"));
    CheckUnchanged(beforeLazy, "device-to-device drag without a free compatible pair changes nothing");
    Check(StatusHas("нет свободной совместимой пары"), "device-to-device refusal names the missing pair");
    RightDrag(Card(laptop2.Id), Card(display3.Id));
    Check(ChoiceItems().Length == 2 && editor.Stand.Cables.SequenceEqual(beforeLazy.Cables), "two free compatible pairs open a choice instead of guessing");
    PickChoice(0);
    var lazyCable = editor.Stand.CableFor(laptop2.Id + ":hdmi-out");
    Check(lazyCable != null && lazyCable.To == display3.Id + ":hdmi-in-1" && editor.Stand.Cables.Length == beforeLazy.Cables.Length + 1, "chosen pair becomes one new cable from the laptop output");
    UndoStep();
    Check(editor.Stand.Cables.SequenceEqual(beforeLazy.Cables), "one Undo removes the device-to-device cable");

    editor.Stand.Disconnect("C03"); Dispatcher.UIThread.RunJobs();
    var beforeF = Snapshot();
    // Go-to after the previous connection re-centred the camera; F needs the hovered card on the canvas, not under a panel.
    editor.Viewport.FitScene(); Dispatcher.UIThread.RunJobs();
    Check(new Rect(editor.Viewport.TranslatePoint(default, editor)!.Value, editor.Viewport.Bounds.Size).Contains(Card("display-b")), "F regression hovers display-b inside the canvas");
    editor.Select("da-01");
    editor.MouseMove(Card("display-b"), RawInputModifiers.None); Dispatcher.UIThread.RunJobs();
    editor.KeyPress(Key.F, RawInputModifiers.None, PhysicalKey.None, null); editor.KeyRelease(Key.F, RawInputModifiers.None, PhysicalKey.None, null); Dispatcher.UIThread.RunJobs();
    Check(editor.Stand.CableFor("display-b:hdmi-in-1")?.From == "da-01:hdmi-out-2" && editor.Stand.Cables.Length == beforeF.Cables.Length + 1 && editor.ConnectionChoice == null,
        "F connects the selected device to the hovered one through its only free pair");
    UndoStep();
    RightDrag(Card("da-01"), Card("display-b"));
    Check(editor.Stand.CableFor("display-b:hdmi-in-1")?.From == "da-01:hdmi-out-2" && editor.ConnectionChoice == null, "device-to-device drag with one free pair connects without a menu");
    editor.Close();
}
