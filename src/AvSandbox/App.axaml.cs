using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
namespace AvSandbox;
public class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)         {
            // Settings are loaded only for the real app so headless checks keep the 100% baseline.
            var window = new MainWindow { UiScale = UiSettings.Load().Scale };
            window.UiScaleChanged += () => new UiSettings(window.UiScale).Save();
            desktop.MainWindow = window;
        }
        base.OnFrameworkInitializationCompleted();
    }
}
