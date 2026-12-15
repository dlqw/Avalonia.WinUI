using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;
using Mode = WinUI.Avalonia.Controls.TeachingTipPlacementMode;

namespace WinUI.Avalonia.WindowsTests;

internal static class TeachingTipChecks
{
    public static async Task RunAsync()
    {
        // Surface origin relative to the target's top-left corner, Windows App SDK 2.7.2 at 125%.
        (Mode Mode, double X, double Y)[] cases =
        [
            (Mode.Auto, -84.4, -123), (Mode.Top, -84.4, -123), (Mode.Bottom, -84.4, 55),
            (Mode.Left, -315, -38), (Mode.Right, 154.2, -38),
            (Mode.TopRight, 46.8, -123), (Mode.TopLeft, -215.6, -123),
            (Mode.BottomRight, 46.8, 55), (Mode.BottomLeft, -215.6, 55),
            (Mode.LeftTop, -315, -71.2), (Mode.LeftBottom, -315, -4.8),
            (Mode.RightTop, 154.2, -71.2), (Mode.RightBottom, 154.2, -4.8), (Mode.Center, -84.4, -107)
        ];
        var target = new Button { Content = "Show TeachingTip", Width = 135.2, Height = 32,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var tip = new W.TeachingTip { Target = target, Title = "This is the title", Subtitle = "And this is the subtitle",
            PlacementMargin = new Thickness(3, 7, 11, 15), IsLightDismissEnabled = true,
            ActionButtonContent = "Action button", CloseButtonContent = "Close button" };
        var window = new Window { Width = 1120, Height = 810, Content = new Grid { Children = { target, tip } },
            ShowActivated = false, ShowInTaskbar = false, Opacity = 0 };
        window.Show();
        Program.ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            var popup = tip.GetVisualDescendants().OfType<Popup>().Single();
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                foreach (var (mode, x, y) in cases)
                {
                    tip.PreferredPlacement = mode;
                    tip.IsOpen = true;
                    await Task.Delay(45);
                    window.UpdateLayout();
                    var controls = popup.Child!.GetVisualDescendants().OfType<Control>().ToList();
                    var surface = controls.Single(c => c.Name == "PART_Surface");
                    var actual = new Rect(surface.TranslatePoint(default, target)!.Value, surface.Bounds.Size);
                    var epsilon = 1 / window.RenderScaling + .001;
                    bool Near(double a, double b) => Math.Abs(a - b) <= epsilon;
                    if (Math.Abs(window.RenderScaling - 1.25) < .01)
                    {
                        var buttons = controls.OfType<Button>().Where(c => c.Name is "PART_ActionButton" or "PART_CloseButton").ToArray();
                        Program.Check(Near(actual.X, x) && Near(actual.Y, y) && Near(actual.Width, 304) && Near(actual.Height, 108)
                            && buttons.Length == 2 && buttons.All(b => Near(b.Bounds.Width, 135.2) && Near(b.Bounds.Height, 32)),
                            $"{theme} {mode} TeachingTip at {actual}, native {x}, {y}, 304, 108");
                    }
                    else Program.Check(actual.Width > 0 && actual.Height > 0, $"{theme} {mode} TeachingTip visible");
                    tip.IsOpen = false;
                }
            }
        }
        finally { window.Close(); }
    }
}
