using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.Gallery;

using ScrollViewer = global::Avalonia.Controls.ScrollViewer;

public sealed class GallerySettingsPage : UserControl
{
    public GallerySettingsPage(GalleryPreferences state, Control host)
    {
        var theme = new global::Avalonia.Controls.ComboBox
        {
            ItemsSource = new[] { "System", "Light", "Dark", "High contrast" }, SelectedItem = state.Theme, Width = 155
        };
        theme.SelectionChanged += (_, _) =>
        {
            if (theme.SelectedItem is not string choice) return;
            state.Theme = choice;
            Application.Current!.RequestedThemeVariant = state.GetTheme();
            state.Save();
        };
        var compact = new Controls.ToggleSwitch { IsOn = state.Compact };
        compact.Toggled += (_, _) =>
        {
            state.Compact = compact.IsOn;
            CompactSizing.SetIsCompact(host, state.Compact);
            state.Save();
        };
        var visits = new Controls.ToggleSwitch { IsOn = state.RememberVisits };
        visits.Toggled += (_, _) =>
        {
            state.RememberVisits = visits.IsOn;
            state.Save();
        };
        var clear = new Button { Content = "Clear history", IsEnabled = state.Recent.Count != 0 };
        clear.Click += (_, _) =>
        {
            state.Recent.Clear();
            state.Save();
            clear.IsEnabled = false;
        };

        Content = new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(36, 24), Spacing = 6,
                Children =
                {
                    new TextBlock { Text = "Settings", FontSize = 28, FontWeight = FontWeight.SemiBold },
                    Heading("Appearance"),
                    Card("\uE790", "App theme", "Choose a color scheme for the gallery.", theme),
                    Card("\uE740", "Compact sizing", "Reduce control heights and spacing.", compact),
                    Heading("Home"),
                    Card("\uE81C", "Recently visited", "Remember up to eight samples on this device.", visits),
                    Card("\uE74D", "Browsing history", "Clear recent samples and keep your favorites.", clear),
                    Heading("About"),
                    Card("\uE946", GalleryCatalog.Title, GalleryCatalog.Version,
                        new TextBlock { Text = $"Avalonia {typeof(Control).Assembly.GetName().Version}" })
                }
            }
        };
    }

    private static TextBlock Heading(string text) => new()
    {
        Text = text, FontSize = 15, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 20, 0, 6)
    };

    private static SettingsCard Card(string glyph, string header, string description, Control action) => new()
    {
        Header = header, Description = description, Icon = new FontIcon { Glyph = glyph, FontSize = 20 },
        ActionContent = action
    };
}
