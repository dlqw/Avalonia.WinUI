using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.WindowsTests;

internal static class SplitViewChecks
{
    public static async Task RunAsync()
    {
        var pane = new Button
        {
            Content = "Mail", HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        var content = new Border { Background = Brushes.Transparent };
        var view = new W.SplitView
        {
            Width = 520, Height = 300, OpenPaneLength = 280, IsPaneOpen = true, Pane = pane, Content = content,
            DisplayMode = W.SplitViewDisplayMode.CompactInline, PanePlacement = W.SplitViewPanePlacement.Right
        };
        var layout = new W.UniformGridLayout
        {
            MinItemWidth = 80, MinItemHeight = 40, MinColumnSpacing = 8, MinRowSpacing = 8,
            ItemsJustification = W.UniformGridLayoutItemsJustification.Center
        };
        var repeater = new W.ItemsRepeater
        {
            Width = 416, Layout = layout, ItemsSource = Enumerable.Range(0, 6).ToArray()
        };
        var window = new Window
        {
            Width = 620, Height = 530, Content = new StackPanel { Children = { view, repeater } },
            Opacity = 0, ShowActivated = false, ShowInTaskbar = false
        };
        window.Show();
        Program.ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            var layer = view.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PART_LightDismissLayer");
            async Task SetOpen(bool open)
            {
                var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                void Finish(object? sender, EventArgs args) => done.TrySetResult();
                view.PaneOpened += Finish;
                view.PaneClosed += Finish;
                view.IsPaneOpen = open;
                await done.Task.WaitAsync(TimeSpan.FromSeconds(3));
                view.PaneOpened -= Finish;
                view.PaneClosed -= Finish;
                window.UpdateLayout();
                await Task.Delay(60);
            }

            // The layout and the compositor commit separately in a hidden window.
            async Task WaitForHit(Func<bool> condition)
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                while (!condition() && clock.ElapsedMilliseconds < 1500)
                {
                    view.InvalidateVisual();
                    window.UpdateLayout();
                    await Task.Delay(32);
                }
            }

            bool Hit(Control target, double x) =>
                window.InputHitTest(view.TranslatePoint(new Point(x, 140), window)!.Value) is Visual hit &&
                (hit == target || target.IsVisualAncestorOf(hit));

            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                view.DisplayMode = W.SplitViewDisplayMode.CompactInline;
                await SetOpen(false);
                await WaitForHit(() => Hit(content, 350) && Hit(pane, 505));
                Program.Check(content.Bounds.Width == 472 && Hit(content, 350) && Hit(pane, 505),
                    $"{theme} SplitView closed width={content.Bounds.Width} contentHit={Hit(content, 350)} railHit={Hit(pane, 505)}");
                await SetOpen(true);
                await WaitForHit(() => Hit(pane, 350) && Hit(pane, 505));
                Program.Check(content.Bounds.Width == 240 && Hit(pane, 350) && Hit(pane, 505),
                    $"{theme} SplitView reopened width={content.Bounds.Width} centerHit={Hit(pane, 350)} edgeHit={Hit(pane, 505)}");
                view.DisplayMode = W.SplitViewDisplayMode.CompactOverlay;
                view.LightDismissOverlayMode = W.LightDismissOverlayMode.On;
                window.UpdateLayout();
                await WaitForHit(() => Hit(layer, 40) && Hit(pane, 350));
                var paneColor = (view.PaneBackground as ISolidColorBrush)?.Color;
                var overlay = (layer.Background as ISolidColorBrush)?.Color;
                Program.Check(content.Bounds.Width == 472 && Hit(layer, 40) && Hit(pane, 350) &&
                    overlay == Color.Parse(theme == ThemeVariant.Light ? "#99FFFFFF" : "#99000000") &&
                    paneColor == Color.Parse(theme == ThemeVariant.Light ? "#FFF2F2F2" : "#FF171717"),
                    $"{theme} SplitView overlay={overlay} pane={paneColor} dismiss={Hit(layer, 40)}");
                var a = repeater.TryGetElement(4)!.Bounds;
                var b = repeater.TryGetElement(5)!.Bounds;
                Program.Check(Math.Abs(a.X - 124) <= 1 && Math.Abs(b.X - 212) <= 1 && Math.Abs(a.Y - 48) <= 1,
                    $"{theme} UniformGridLayout final row={a} and {b}");
            }
        }
        finally { window.Close(); }
    }
}
