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
Button Button(string text) => w.GetVisualDescendants().OfType<Button>().First(b => (Avalonia.Automation.AutomationProperties.GetName(b) ?? (b.Content is TextBlock t ? t.Text : b.Content?.ToString())) == text);
void Click(string text) { var b = Button(text); if(b is ToggleButton toggle) toggle.IsChecked = toggle.IsChecked != true; b.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent)); Dispatcher.UIThread.RunJobs(); }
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
    foreach (var name in new[] { "Каталог / структура", "Инспектор", "Журнал", "Схема", "План", "3D", "Экспорт PDF", "Масштаб схемы", "Уменьшить масштаб", "Увеличить масштаб", "Весь стенд", "К выбранному", "Запуск", "Пауза", "Шаг", "Сброс" })
    {
        var button = Button(name); var point = button.TranslatePoint(default,w)!.Value;
        Check(new Rect(w.ClientSize).Contains(new Rect(point,button.Bounds.Size)), "context action fits viewport: " + name);
        Check(ToolTip.GetTip(button) != null, "context action has tooltip: " + name);
    }
    var menu = w.GetVisualDescendants().OfType<Menu>().Single();
    Check(menu.Items.Cast<MenuItem>().Select(m => m.Header?.ToString()).SequenceEqual(new[] { "_Файл", "_Правка", "_Вид", "_Справка" }), "title menu has four accessible desktop sections");
    Check(w.WindowDecorations == WindowDecorations.Full, "window uses system title bar and caption controls");
    Check(w.Icon != null, "window carries the application icon");
    var viewMenu = (MenuItem)menu.Items[2]!;
    var menuCatalog = (MenuItem)viewMenu.Items[0]!;
    menuCatalog.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent)); Dispatcher.UIThread.RunJobs();
    Check(!w.GetVisualDescendants().OfType<ListBox>().Single().IsEffectivelyVisible, "View menu hides structure");
    menuCatalog.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent)); Dispatcher.UIThread.RunJobs();
    Check(w.GetVisualDescendants().OfType<ListBox>().Single().IsEffectivelyVisible, "View menu restores structure");
    var tabs = w.GetVisualDescendants().OfType<TabItem>().ToArray();
    Check(tabs.Length == 2 && Math.Abs(tabs[0].TranslatePoint(default,w)!.Value.Y-tabs[1].TranslatePoint(default,w)!.Value.Y)<1, "browser tabs share a compact horizontal row");
    var hdmi = w.GetVisualDescendants().OfType<CheckBox>().Single(c => Avalonia.Automation.AutomationProperties.GetName(c) == "Кабели: HDMI");
    var control = w.GetVisualDescendants().OfType<CheckBox>().Single(c => Avalonia.Automation.AutomationProperties.GetName(c) == "Кабели: Control · RS-232");
    foreach (var filter in new[] { hdmi, control })
    {
        var point = filter.TranslatePoint(default, w)!.Value;
        Check(new Rect(w.ClientSize).Contains(new Rect(point, filter.Bounds.Size)), "cable filter fits viewport: " + filter.Content);
        Check(!string.IsNullOrWhiteSpace(Avalonia.Automation.AutomationProperties.GetName(filter)), "cable filter has accessible scope: " + filter.Content);
    }
    w.Select("C02"); var filterCamera = (w.Viewport.Zoom, w.Viewport.Offset);
    hdmi.Focus();
    w.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.None, null); w.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.None, null); Dispatcher.UIThread.RunJobs();
    Check(hdmi.IsChecked == false && !Button("C02 · HDMI").IsEffectivelyVisible && Button("C04 · Control RS-232").IsEffectivelyVisible, "keyboard filter hides only HDMI cables");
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
    var imageToggle = w.GetVisualDescendants().OfType<CheckBox>().Single(c=>Avalonia.Automation.AutomationProperties.GetName(c)=="Изображения устройств");
    var togglePosition = imageToggle.TranslatePoint(default,w)!.Value;
    Check(new Rect(w.ClientSize).Contains(new Rect(togglePosition,imageToggle.Bounds.Size)) && ToolTip.GetTip(imageToggle)!=null,"image toggle is visible and explained at this viewport size");
    var cameraBeforeImages = (w.Viewport.Zoom,w.Viewport.Offset,w.Selection);
    var framesBeforeImages = w.Viewport.Scene.Children.OfType<Border>().Where(b=>b.Tag?.ToString()?.StartsWith("device-frame:")==true).Select(b=>(b.Tag,Canvas.GetLeft(b),Canvas.GetTop(b),b.Bounds.Size)).ToArray();
    var cablesBeforeImages = topologyLabels.Select(l=>string.Join(";",l.Points)).ToArray();
    imageToggle.Focus(); w.KeyPress(Key.Space,RawInputModifiers.None,PhysicalKey.None,null); w.KeyRelease(Key.Space,RawInputModifiers.None,PhysicalKey.None,null); Dispatcher.UIThread.RunJobs();
    Check(imageToggle.IsChecked==false && equipmentImages.All(i=>!i.IsVisible),"Space toggles all external equipment images off");
    Check(cameraBeforeImages==(w.Viewport.Zoom,w.Viewport.Offset,w.Selection) && cablesBeforeImages.SequenceEqual(topologyLabels.Select(l=>string.Join(";",l.Points))),"hiding images preserves camera, selection and cable geometry");
    Check(framesBeforeImages.SequenceEqual(w.Viewport.Scene.Children.OfType<Border>().Where(b=>b.Tag?.ToString()?.StartsWith("device-frame:")==true).Select(b=>(b.Tag,Canvas.GetLeft(b),Canvas.GetTop(b),b.Bounds.Size))),"image toggle does not move or resize device frames");
    Click("План"); Click("Схема"); Check(imageToggle.IsChecked==false && equipmentImages.All(i=>!i.IsVisible),"view switching preserves the images-off preference");
    using(var frame = w.CaptureRenderedFrame()) using(var stream = File.Create(System.IO.Path.Combine(output,$"images-off-{size.Width}x{size.Height}.png"))) frame!.Save(stream,new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
    imageToggle.Focus(); w.KeyPress(Key.Space,RawInputModifiers.None,PhysicalKey.None,null); w.KeyRelease(Key.Space,RawInputModifiers.None,PhysicalKey.None,null); Dispatcher.UIThread.RunJobs();
    Check(imageToggle.IsChecked==true && equipmentImages.All(i=>i.IsVisible),"Space toggles equipment images back on");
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
    Click("Масштаб схемы");
    var presets = Button("Масштаб схемы").ContextMenu!;
    Check(presets.IsOpen, "zoom percentage opens scale menu");
    ((MenuItem)presets.Items.Cast<object>().OfType<MenuItem>().Single(i=>i.Header?.ToString()=="150%")).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
    presets.Close(); Dispatcher.UIThread.RunJobs();
    Check(w.Viewport.Zoom == 1.5, "zoom preset selects an exact scale");
    w.Viewport.FitScene(); w.Viewport.Focus();
    w.KeyPress(Key.Space,RawInputModifiers.None,PhysicalKey.None,null); Button("Схема").Focus(); Dispatcher.UIThread.RunJobs();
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
    Check(!w.OwnedWindows.Any() && w.FocusManager?.GetFocusedElement() == Button("Дисплей A"), "device panel Escape restores selection focus");
    var selectionBeforeClose = w.Selection;
    Click("Скрыть инспектор"); Check(((ToggleButton)Button("Инспектор")).IsChecked == false && w.Selection == selectionBeforeClose, "local inspector close preserves selection and toggle"); Click("Инспектор");
    Click("Скрыть каталог"); Check(((ToggleButton)Button("Каталог / структура")).IsChecked == false, "local browser close syncs toggle"); Click("Каталог / структура");
    Check(!Button("Запуск").IsEnabled && !Button("Шаг").IsEnabled, "no fabricated simulation controls");
}
w.Width = 1440; w.Height = 900; w.Select("display-a"); Dispatcher.UIThread.RunJobs(); w.Viewport.FitScene();
using(var frame = w.CaptureRenderedFrame()) using(var stream = File.Create(System.IO.Path.Combine(output,"workspace-1440x900.png"))) frame!.Save(stream, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
// Export must include hidden cables without mutating the user's camera, filters or selection.
var exportHdmi = w.GetVisualDescendants().OfType<CheckBox>().Single(c => Avalonia.Automation.AutomationProperties.GetName(c)=="Кабели: HDMI");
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
var pdfImageToggle = w.GetVisualDescendants().OfType<CheckBox>().Single(c=>Avalonia.Automation.AutomationProperties.GetName(c)=="Изображения устройств");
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
Console.WriteLine($"{checks} checks passed");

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
    editor.Close();
}
