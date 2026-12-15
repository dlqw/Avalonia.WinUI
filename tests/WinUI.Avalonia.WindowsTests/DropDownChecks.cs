using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Styling;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;
using P = WinUI.Avalonia.Controls.Primitives;

namespace WinUI.Avalonia.WindowsTests;

internal static class DropDownChecks
{
    internal static async Task RunAsync()
    {
        string[] regions = ["Canada", "China", "Japan", "Singapore", "USA"];
        var combo = new W.ComboBox { Width = 248, Header = "Region", Description = "Current area",
            PlaceholderText = "Select an area", ItemsSource = regions };
        var suggestions = new W.AutoSuggestBox { Width = 248, Header = "Find", Description = "Regions",
            PlaceholderText = "Select a region", ItemsSource = regions };
        var panel = new StackPanel { Margin = new Thickness(32), Spacing = 16, Children = { combo, suggestions } };
        var window = new Window
        {
            Width = 560, Height = 620, Content = panel, Opacity = 0, ShowActivated = false, ShowInTaskbar = false
        };
        window.Show();
        Program.ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            // The reference window was measured at 125%. Other scales round each row independently.
            bool Near(double actual, double expected, int rows = 1)
            {
                var tolerance = Math.Abs(window.RenderScaling - 1.25) <= .01
                    ? 1 / window.RenderScaling + .01 : (rows + 1) * (1 / window.RenderScaling + .8);
                return Math.Abs(actual - expected) <= tolerance;
            }
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                window.UpdateLayout();
                var input = combo.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PART_Background");
                var editor = suggestions.GetVisualDescendants().OfType<TextBox>().Single();
                var popup = combo.GetVisualDescendants().OfType<Popup>().Single();
                var list = suggestions.GetVisualDescendants().OfType<Popup>().Single();
                var radius = input.CornerRadius;
                var editorRadius = editor.CornerRadius;
                Program.Check(Near(combo.Bounds.Height, 79.2) && Near(suggestions.Bounds.Height, 79.2),
                    $"{theme} ComboBox size={combo.Bounds.Size} AutoSuggestBox size={suggestions.Bounds.Size}");
                foreach (bool overlay in new[] { false, true })
                {
                    popup.ShouldUseOverlayLayer = list.ShouldUseOverlayLayer = overlay;
                    combo.LightDismissOverlayMode = overlay ? W.LightDismissOverlayMode.On : W.LightDismissOverlayMode.Off;
                    combo.SelectedIndex = 2;
                    combo.IsDropDownOpen = true;
                    await Task.Delay(130);
                    var settings = combo.TemplateSettings;
                    var tile = combo.ContainerFromIndex(2)!;
                    var chrome = tile.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_Root");
                    Program.Check((TopLevel.GetTopLevel(tile) is PopupRoot) != overlay && popup.IsOpen &&
                        settings.DropDownContentMinWidth == 80 && Near(settings.DropDownClosedHeight, 32) &&
                        Near(settings.DropDownOpenedHeight, 193.6, 5) && Near(tile.Bounds.Height, 36.8),
                        $"{theme} ComboBox overlay={overlay} box={input.Bounds.Size} menu={popup.Child!.Bounds.Size} " +
                        $"row={tile.Bounds} chrome={chrome.Bounds} offset={settings.DropDownOffset}");
                    combo.IsDropDownOpen = false;
                    Program.Check(!popup.IsOpen && input.CornerRadius == radius && !combo.IsSelectionBoxHighlighted,
                        $"{theme} ComboBox overlay={overlay} restored input");
                    P.AutoSuggestBoxHelper.SetKeepInteriorCornersSquare(suggestions, true);
                    suggestions.IsSuggestionListOpen = true;
                    await Task.Delay(130);
                    var menu = list.Child!;
                    var item = menu.GetVisualDescendants().OfType<ListBoxItem>().First();
                    Program.Check((TopLevel.GetTopLevel(item) is PopupRoot) != overlay && list.IsOpen &&
                        Near(item.Bounds.Height + item.Margin.Top + item.Margin.Bottom, 40) && Near(menu.Bounds.Height, 205.6, 5),
                        $"{theme} AutoSuggestBox overlay={overlay} menu={menu.Bounds.Size} row={item.Bounds} margin={item.Margin}");
                    suggestions.IsSuggestionListOpen = false;
                    Program.Check(!list.IsOpen && editor.CornerRadius == editorRadius,
                        $"{theme} AutoSuggestBox overlay={overlay} restored editor");
                }
            }
        }
        finally { window.Close(); }
    }
}
