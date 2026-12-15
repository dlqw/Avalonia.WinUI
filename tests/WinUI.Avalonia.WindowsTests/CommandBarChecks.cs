using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Styling;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.WindowsTests;

internal static class CommandBarChecks
{
    // Reference dimensions measured in WinUI 2.7.2. Fractional values are rounded at the window scale.
    public static async Task RunAsync()
    {
        var window = new Window { Width = 640, Height = 600, Opacity = 0, ShowActivated = false, ShowInTaskbar = false };
        window.Show();
        Program.ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            bool Near(double actual, double expected) => Math.Abs(actual - expected) <= 1 / window.RenderScaling + .01;
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                var one = new W.AppBarButton { Label = "Confirm", Icon = new W.SymbolIcon { Symbol = W.Symbol.Accept } };
                var two = new W.AppBarButton { Label = "Cancel", Icon = new W.SymbolIcon { Symbol = W.Symbol.Cancel } };
                var share = new W.AppBarButton { Label = "Share", Icon = new W.SymbolIcon { Symbol = W.Symbol.Share } };
                var pin = new W.AppBarToggleButton { Label = "Keep open" };
                var bar = new W.CommandBar { Width = 450, PrimaryCommands = { one, two }, SecondaryCommands = { share, pin } };
                var anchor = new Button { Content = "Show", Margin = new Thickness(180, 224, 0, 0) };
                window.Content = new StackPanel { Children = { bar, anchor } };
                await Task.Delay(120);
                window.UpdateLayout();
                var more = bar.GetVisualDescendants().OfType<Button>().Single(x => x.Name == "PART_OverflowButton");
                Program.Check(Near(bar.Bounds.Height, 48) && Near(one.Bounds.Width, 68) && Near(more.Bounds.Width, 48) && Near(more.Bounds.Height, 48) && one.IsCompact,
                    $"{theme} CommandBar compact={bar.Bounds.Size} button={one.Bounds.Size} more={more.Bounds.Size}");
                var start = anchor.TranslatePoint(default, window)!.Value;
                bar.IsOpen = true;
                await Task.Delay(100);
                window.UpdateLayout();
                var ts = bar.CommandBarTemplateSettings;
                Program.Check(Near(ts.ContentHeight, 64) && Near(bar.TemplateSettings.CompactVerticalDelta, -16) &&
                    !one.IsCompact && anchor.TranslatePoint(default, window)!.Value == start,
                    $"{theme} CommandBar expanded={ts.ContentHeight} delta={bar.TemplateSettings.CompactVerticalDelta}");
                Program.Check(Near(ts.OverflowContentClipRect.Width, 160) && Near(ts.OverflowContentClipRect.Height, 73.6) &&
                    Near(ts.OverflowContentHeight, 89.6) && Near(ts.OverflowContentHorizontalOffset, bar.Bounds.Width - 160),
                    $"{theme} CommandBar menu={ts.OverflowContentClipRect} offset={ts.OverflowContentHorizontalOffset}");
                bar.IsOpen = false;
                bar.DefaultLabelPosition = W.CommandBarDefaultLabelPosition.Right;
                bar.SecondaryCommands.Clear();
                window.UpdateLayout();
                Program.Check(!more.IsVisible && Near(two.TranslatePoint(new Point(two.Bounds.Width, 0), bar)!.Value.X, bar.Bounds.Width),
                    $"{theme} CommandBar right={two.TranslatePoint(new Point(two.Bounds.Width, 0), bar)} more={more.IsVisible}");

                var edit = new W.AppBarButton { Label = "Edit", Icon = new W.SymbolIcon { Symbol = W.Symbol.Edit } };
                var toggle = new W.AppBarToggleButton { Label = "Pin", Icon = new W.SymbolIcon { Symbol = W.Symbol.Pin } };
                var flyout = new W.CommandBarFlyout
                {
                    ShouldConstrainToRootBounds = true,
                    PrimaryCommands = { edit, toggle },
                    SecondaryCommands = { share, pin }
                };
                flyout.ShowAt(anchor);
                await Task.Delay(180);
                window.UpdateLayout();
                var floating = flyout.CommandBar;
                var settings = floating.FlyoutTemplateSettings;
                Program.Check(floating.IsOpen && Near(edit.Bounds.Width, 60) && Near(edit.Bounds.Height, 52) &&
                    Near(floating.Bounds.Height, 60) && Near(floating.Bounds.Width, 168.8),
                    $"{theme} Floating toolbar={floating.Bounds.Size} command={edit.Bounds.Size}");
                Program.Check(Near(settings.ExpandUpAnimationHoldPosition, 71.2) &&
                    Near(share.Bounds.Height, 32) && Near(pin.Bounds.Height, 32),
                    $"{theme} Floating menu={settings.ExpandUpAnimationHoldPosition} rows={share.Bounds.Height},{pin.Bounds.Height}");
                var editPosition = edit.TranslatePoint(default, window)!.Value;
                var pinPosition = pin.TranslatePoint(default, window)!.Value;
                Program.Check(pinPosition.Y < editPosition.Y && pinPosition.Y >= 0, $"{theme} Floating up={pinPosition} primary={editPosition}");
                flyout.Hide();
                anchor.Margin = new Thickness(180, 0, 0, 0);
                window.UpdateLayout();
                flyout.ShowMode = W.Primitives.FlyoutShowMode.Transient;
                flyout.ShowAt(anchor);
                await Task.Delay(120);
                Program.Check(flyout.IsOpen && !floating.IsOpen && !share.IsAttachedToVisualTree(),
                    $"{theme} Floating transient={flyout.IsOpen} menu={floating.IsOpen}");
                floating.IsOpen = true;
                await Task.Delay(120);
                var bottom = pin.TranslatePoint(default, window)!.Value;
                Program.Check(bottom.Y > edit.TranslatePoint(default, window)!.Value.Y && bottom.Y < window.Bounds.Height,
                    $"{theme} Floating down={bottom}");
                flyout.Hide();
                Program.Check(!flyout.IsOpen && !floating.IsOpen && !pin.IsAttachedToVisualTree(),
                    $"{theme} Floating menu disconnected");
            }
        }
        finally { window.Close(); }
    }
}
