using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.WindowsTests;

internal static class ContentDialogChecks
{
    internal static async Task RunAsync()
    {
        var trigger = new Button { Content = "Open" };
        var dialog = new W.ContentDialog { Title = "Save your work?", PrimaryButtonText = "Save",
            CloseButtonText = "Cancel", Content = "Lorem ipsum dolor sit amet, adipisicing elit." };
        var host = new Grid { Width = 482, Height = 394, Margin = new Thickness(20),
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
            Children = { trigger, dialog } };
        var window = new Window { Width = 794, Height = 698, Opacity = 0, Content = host,
            ShowActivated = false, ShowInTaskbar = false };
        window.Show();
        Program.ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            var tolerance = Math.Abs(window.RenderScaling - 1.25) < .01 ? 1.61 : 3.1;
            bool Near(double actual, double expected) => Math.Abs(actual - expected) <= tolerance;
            T Part<T>(string name) where T : Control =>
                window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name && c.IsEffectivelyVisible);

            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                foreach (var placement in new[] { W.ContentDialogPlacement.InPlace, W.ContentDialogPlacement.Popup })
                {
                    trigger.Focus();
                    var task = dialog.ShowAsync(placement);
                    await Task.Delay(225);
                    window.UpdateLayout();
                    var card = Part<Border>("PART_Dialog");
                    var action = Part<Button>("PART_PrimaryButton");
                    var center = card.TranslatePoint(new Point(card.Bounds.Width / 2, card.Bounds.Height / 2), window)!.Value;
                    var inline = placement == W.ContentDialogPlacement.InPlace;
                    var target = inline ? host.TranslatePoint(new Point(host.Bounds.Width / 2, host.Bounds.Height / 2), window)!.Value
                        : new Point(window.ClientSize.Width / 2, window.ClientSize.Height / 2);
                    Program.Check(Near(card.Bounds.Width, 320) && Near(card.Bounds.Height, 188.8)
                        && Near(center.X, target.X) && Near(center.Y, target.Y),
                        $"{theme} ContentDialog {placement} card={card.Bounds.Size} center={center} expected={target}");
                    Program.Check(Near(action.Bounds.Width, 131.2) && Near(action.Bounds.Height, 32) && action.IsFocused,
                        $"{theme} ContentDialog {placement} primary={action.Bounds.Size} focus={action.IsFocused}");
                    dialog.Hide();
                    await task.WaitAsync(TimeSpan.FromSeconds(3));
                    window.UpdateLayout();
                    Program.Check(trigger.IsFocused && !W.ContentDialog.IsOpen(window)
                        && dialog.Bounds.Size == default && dialog.Parent == host && OverlayLayer.GetOverlayLayer(window)!.Children.Count == 0,
                        $"{theme} ContentDialog {placement} focus restored={trigger.IsFocused} closed={dialog.Bounds.Size}");
                }
            }
        }
        finally { window.Close(); }
    }
}
