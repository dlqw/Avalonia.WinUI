using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace Avalonia.WinUI.Gallery;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var preferences = GalleryPreferences.Load(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Avalonia.WinUI.Gallery", "settings.json"));
            desktop.Exit += (_, _) => preferences.Flush();
            RequestedThemeVariant = preferences.GetTheme();
            desktop.MainWindow = Program.BackdropDemoRequested
                ? new BackdropDemoWindow(Program.BackdropDemoKind)
                : new GalleryWindow(preferences);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
