using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.WindowsTests;

internal static class FrameChecks
{
    internal static async Task RunAsync()
    {
        var frame = new W.Frame { ClipToBounds = true };
        var window = new Window
        {
            Width = 480, Height = 300, Content = frame, Opacity = 0, ShowActivated = false, ShowInTaskbar = false
        };
        var first = new Button { Content = "First" };
        var second = new Button { Content = "Second" };
        frame.Navigate(first);
        window.Show();
        Program.ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                foreach (var info in new W.NavigationTransitionInfo[]
                {
                    new W.EntranceNavigationTransitionInfo(), new W.DrillInNavigationTransitionInfo(),
                    new W.SlideNavigationTransitionInfo { Effect = W.SlideNavigationTransitionEffect.FromRight },
                    new W.CommonNavigationTransitionInfo(), new W.ContinuumNavigationTransitionInfo()
                })
                {
                    frame.Navigate(second, info);
                    window.UpdateLayout();
                    await Task.Delay(40);
                    var current = second.GetVisualAncestors().OfType<ContentPresenter>().First();
                    var outgoing = first.GetVisualAncestors().OfType<ContentPresenter>().FirstOrDefault();
                    Program.Check(current.IsVisible && current.IsHitTestVisible &&
                        (outgoing == null || !outgoing.IsVisible || !outgoing.IsHitTestVisible),
                        $"Frame {theme} {info.GetType().Name} leaves only the incoming page interactive");
                    frame.GoBack();
                    window.UpdateLayout();
                    await Task.Delay(30);
                    frame.GoForward();
                    window.UpdateLayout();
                    await Task.Delay(30);
                    frame.GoBack(new W.SuppressNavigationTransitionInfo());
                    window.UpdateLayout();
                    await Task.Delay(60);
                    await Verify(first, "rapid reversal and suppression");
                }

                frame.Navigate(second, new W.SlideNavigationTransitionInfo());
                window.UpdateLayout();
                await Task.Delay(430);
                await Verify(second, "completed slide");
                frame.GoBack();
                window.UpdateLayout();
                await Task.Delay(430);
                await Verify(first, "completed reverse slide");
            }
        }
        finally { window.Close(); }

        async Task Verify(Button button, string action)
        {
            var host = button.GetVisualAncestors().OfType<ContentPresenter>().First();
            bool Hit()
            {
                var point = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window);
                return point.HasValue && window.InputHitTest(point.Value) is Visual hit &&
                    (hit == button || button.IsVisualAncestorOf(hit));
            }
            for (var i = 0; i < 20 && !Hit(); i++) await Task.Delay(30);
            Program.Check(frame.Content == button && host.Opacity == 1 && host.IsVisible &&
                host.RenderTransform == null && host.IsHitTestVisible && Hit(),
                $"Frame {window.RequestedThemeVariant} {action} restores {button.Content} and its hit target");
        }
    }
}
