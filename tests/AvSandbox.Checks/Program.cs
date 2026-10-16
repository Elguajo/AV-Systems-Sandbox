using Avalonia;
using Avalonia.Controls;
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
Button Button(string text) => w.GetVisualDescendants().OfType<Button>().First(b => b.Content is TextBlock t && t.Text == text);
void Click(string text) { var b = Button(text); b.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent)); Dispatcher.UIThread.RunJobs(); }
bool TextPresent(string text) => w.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text?.Contains(text) == true);
Check(w.Stand.Devices.SelectMany(d => d.Ports).Select(p => p.Id).Distinct().Count() == 9, "fixture has nine unique ports");
Check(w.Stand.Cables.All(c => w.Stand.Contains(c.From) && w.Stand.Contains(c.To)), "every endpoint resolves");
Check(w.Stand.CableFor("display-a:hdmi-in-2") == null, "HDMI 2 is free");
foreach (var size in new[] { new Size(1440,900), new Size(1024,640) })
{
    w.Width = size.Width; w.Height = size.Height; Dispatcher.UIThread.RunJobs();
    Check(w.ClientSize == size, "client viewport " + size);
    Click("C02 · HDMI"); Check(w.Selection?.Id == "C02", "select C02 through button");
    Check(TextPresent("da-01:hdmi-out-1") && TextPresent("display-a:hdmi-in-1"), "both exact endpoints in inspector");
    using(var frame = w.CaptureRenderedFrame()) using(var stream = File.Create(System.IO.Path.Combine(output,$"schema-{size.Width}x{size.Height}.png"))) frame!.Save(stream);
    Click("Найти Дисплей A / HDMI 1 IN"); Check(w.Selection?.Id == "display-a:hdmi-in-1", "locate precise input");
    Check(w.FocusManager?.GetFocusedElement() == Button("● HDMI 1 IN · C02"), "locate focuses canvas port");
    Click("Все порты устройства"); Check(w.Selection?.Id == "display-a", "return to device");
    Check(TextPresent("2 занято / 1 свободно"), "device occupancy counts");
    Click("HDMI 2 IN · свободен"); Check(w.Selection?.Id == "display-a:hdmi-in-2" && TextPresent("Свободен"), "free port selection");
    foreach (var view in new[] { "План", "3D" }) { Click(view); Check(w.Selection?.Id == "display-a:hdmi-in-2" && TextPresent("Этот вид пока недоступен"), view + " preserves selection"); }
    Click("Вернуться к схеме");
    var log = w.GetVisualDescendants().OfType<Expander>().Single(); log.IsExpanded = true; Dispatcher.UIThread.RunJobs();
    Check(Button("Дисплей A: в макете выбран HDMI 2, C02 приходит в HDMI 1").IsEffectivelyVisible, "log expanded");
    using(var frame = w.CaptureRenderedFrame()) using(var stream = File.Create(System.IO.Path.Combine(output,$"log-{size.Width}x{size.Height}.png"))) frame!.Save(stream);
    log.IsExpanded = false;
    Click("Каталог / структура"); Click("Свойства"); Check(Button("Все порты устройства").IsEffectivelyVisible, "inspector reopens");
    Check(!Button("Запуск").IsEnabled && !Button("Шаг").IsEnabled, "no fabricated simulation controls");
}
w.Close(); Console.WriteLine($"{checks} checks passed");
