using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.WindowsTests;

internal static class ScrollViewerChecks
{
    // Compare content and header positions to a Windows App SDK 2.7.2 window at 125%.
    public static async Task RunAsync()
    {
        var window = new Window { Width = 720, Height = 600, ShowActivated = false, ShowInTaskbar = false, Opacity = 0 };
        window.Show();
        Program.ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                var content = new Border
                {
                    Width = 650, Height = 480, HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top
                };
                var view = new W.ScrollViewer { Width = 300, Height = 200, Content = content };
                window.Content = view;
                async Task Layout()
                {
                    await Task.Delay(55);
                    window.UpdateLayout();
                }
                bool Near(double a, double b) => Math.Abs(a - b) <= 1 / window.RenderScaling + .001;
                void CheckPoint(string title, Control element, double x, double y)
                {
                    var position = element.TranslatePoint(default, view)!.Value;
                    Program.Check(Near(position.X, x) && Near(position.Y, y),
                        $"{theme} ScrollViewer {title} z={view.ZoomFactor} {position}, expected {x},{y}");
                }

                await Layout();
                var presenter = view.GetVisualDescendants().OfType<W.ScrollContentPresenter>().Single();
                Program.Check(ReferenceEquals(presenter.ScrollOwner, view) && !presenter.CanHorizontallyScroll &&
                    Near(view.ExtentWidth, 300) && Near(view.ExtentHeight, 480) && Near(view.ScrollableHeight, 280),
                    $"{theme} ScrollViewer default extent={view.ExtentWidth},{view.ExtentHeight} range={view.ScrollableHeight}");

                var top = new Border { Width = 650, Height = 36 };
                var left = new Border { Width = 60, Height = 480 };
                var corner = new Border { Width = 60, Height = 36 };
                view.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
                view.TopHeader = top;
                view.LeftHeader = left;
                view.TopLeftHeader = corner;
                await Layout();
                foreach (var (x, y, zoom) in new[] { (0,0,1), (50,75,1), (90,80,2) })
                {
                    view.ChangeView(x, y, zoom, true);
                    await Layout();
                    var width = Math.Abs(window.RenderScaling - 1.25) < .01 ? 710.4 : 60 + content.Bounds.Width;
                    Program.Check(Near(view.ExtentWidth, width * zoom) && Near(view.ExtentHeight, 516 * zoom) &&
                        Near(view.ViewportWidth, 300) && Near(view.ViewportHeight, 200),
                        $"{theme} ScrollViewer z={zoom} extent={view.ExtentWidth},{view.ExtentHeight} viewport={view.ViewportWidth},{view.ViewportHeight}");
                    CheckPoint("content", content, 60 * zoom - x, 36 * zoom - y);
                    CheckPoint("left", left, 0, 36 * zoom - y);
                    CheckPoint("top", top, 60 * zoom - x, 0);
                    CheckPoint("corner", corner, 0, 0);
                }

                var intermediate = 0;
                var finals = 0;
                var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                view.ViewChanged += (_, args) =>
                {
                    if (args.IsIntermediate) intermediate++;
                    else { finals++; completed.TrySetResult(); }
                };
                view.ChangeView(140, 110, 1.5f);
                await completed.Task.WaitAsync(TimeSpan.FromSeconds(3));
                await Layout();
                Program.Check(intermediate > 0 && finals == 1 && Near(view.HorizontalOffset, 140) &&
                    Near(view.VerticalOffset, 110) && view.ZoomFactor == 1.5f,
                    $"{theme} ScrollViewer animation intermediate={intermediate} final={finals} at {view.HorizontalOffset},{view.VerticalOffset} z={view.ZoomFactor}");
            }
        }
        finally { window.Close(); }
    }
}