using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.WindowsTests;

internal static class SliderChecks
{
    public static async Task RunAsync()
    {
        var slider = new W.Slider { Width = 280, Value = 33.7 };
        var vertical = new W.Slider { Height = 210, Orientation = Orientation.Vertical, Header = "Volume", Value = 25 };
        var ticks = new W.Slider { Width = 280, Header = "Volume", TickFrequency = 10, Value = 24,
            TickPlacement = W.TickPlacement.Outside };
        var color = new W.ColorPickerSlider { Width = 260, Value = 25 };
        var panel = new StackPanel { Spacing = 8, Margin = new Thickness(24), Children = { slider, vertical, ticks, color } };
        foreach (var control in panel.Children) control.HorizontalAlignment = HorizontalAlignment.Left;
        var window = new Window
        {
            Width = 420, Height = 520, Content = panel, ShowActivated = false, ShowInTaskbar = false, Opacity = 0
        };
        window.Show();
        Program.ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            bool Near(double actual, double native) => Math.Abs(actual - native) <= 1 / window.RenderScaling + .001;
            async Task Settle()
            {
                window.UpdateLayout();
                await Task.Delay(80);
            }

            async Task CheckThumb(W.Slider owner, double x, double y, double width, double height)
            {
                var grip = owner.GetVisualDescendants().OfType<Grid>().Single(c => c.Name == "PART_Thumb");
                var position = grip.TranslatePoint(default, owner)!.Value;
                var p = grip.TranslatePoint(new Point(grip.Bounds.Width / 2, grip.Bounds.Height / 2), window)!.Value;
                bool Hit() => window.InputHitTest(p) is Visual target && owner.IsVisualAncestorOf(target);
                // Wait for the hidden window's first compositor frame, independent of the layout pass.
                var clock = System.Diagnostics.Stopwatch.StartNew();
                while (!Hit() && clock.ElapsedMilliseconds < 1500)
                {
                    owner.InvalidateVisual();
                    await Task.Delay(30);
                }
                var hit = Hit();
                var expected = Math.Abs(window.RenderScaling - 1.25) >= .01 ||
                    Near(position.X, x) && Near(position.Y, y) && Near(grip.Bounds.Width, width) && Near(grip.Bounds.Height, height);
                Program.Check(expected && hit && grip.IsEffectivelyVisible,
                    $"{window.RequestedThemeVariant} {owner.GetType().Name} {owner.Orientation} value={owner.Value} " +
                    $"pos={position} thumb={grip.Bounds.Size} hit={hit} target={window.InputHitTest(p)?.GetType().Name} wait={clock.ElapsedMilliseconds}");
            }

            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                slider.IsDirectionReversed = false;
                slider.Value = 33.7;
                color.Orientation = Orientation.Horizontal;
                color.Value = 25;
                color.Height = double.NaN;
                color.Width = 260;
                await Settle();
                await CheckThumb(slider, 88, 7.2, 18.4, 18.4);
                await CheckThumb(vertical, 7.2, 149.6, 18.4, 18.4);
                await CheckThumb(ticks, 62.4, 30.4, 18.4, 18.4);
                await CheckThumb(color, 63.2, 4, 8, 24);
                slider.IsDirectionReversed = true;
                slider.Value = 95;
                color.Width = double.NaN;
                color.Height = 128;
                color.Orientation = Orientation.Vertical;
                color.Value = 0;
                await Settle();
                await CheckThumb(slider, 12.8, 7.2, 18.4, 18.4);
                await CheckThumb(color, 4, 120, 24, 8);
            }
        }
        finally { window.Close(); }
    }
}
