using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvSandbox;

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
w.Close(); Console.WriteLine($"{checks} checks passed");
