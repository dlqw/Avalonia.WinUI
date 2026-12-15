using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.WindowsTests;

internal static class NavigationChecks
{
    public static async Task RunAsync()
    {
        var window = new Window { Width = 640, Height = 550, Opacity = 0, ShowActivated = false, ShowInTaskbar = false };
        window.Show();
        Program.ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                var pivot = new W.Pivot
                {
                    Title = "EMAIL", LeftHeader = "Left", RightHeader = "Right", Width = 520, Height = 185
                };
                foreach (string name in new[] { "Today", "Upcoming", "Calendar" })
                    pivot.Items.Add(new W.PivotItem { Header = name, Content = "events " + name });
                var pager = new W.PagerControl { NumberOfPages = 20, DisplayMode = W.PagerControlDisplayMode.ButtonPanel };
                var pips = new W.PipsPager
                {
                    PreviousButtonVisibility = W.PipsPagerButtonVisibility.VisibleOnPointerOver,
                    NextButtonVisibility = W.PipsPagerButtonVisibility.VisibleOnPointerOver,
                    NumberOfPages = 13, SelectedPageIndex = 4
                };
                var flip = new W.FlipView { Width = 420, Height = 155, ItemsSource = new[] { "One", "Two", "Three" } };
                window.Content = new StackPanel { Children = { pivot, pager, pips, flip } };
                await Task.Delay(100);
                window.UpdateLayout();
                bool Near(double v, double expected) => Math.Abs(v - expected) <= 1 / window.RenderScaling + .001;
                bool nativeDpi = Math.Abs(window.RenderScaling - 1.25) < .01;

                var headers = pivot.GetVisualDescendants().OfType<ContentPresenter>().Where(p => p.Name == "PART_Header").ToArray();
                var first = headers[0].TranslatePoint(default, pivot)!.Value;
                var second = headers[1].TranslatePoint(default, pivot)!.Value;
                var body = pivot.GetVisualDescendants().OfType<ContentPresenter>().Single(p => p.Name == "PART_SelectedContent");
                var location = body.TranslatePoint(default, pivot)!.Value;
                Program.Check(pivot.SelectedIndex == 0 && headers.Length == 3 && Near(second.X - first.X - headers[0].Bounds.Width, 24),
                    $"{theme} Pivot first={first} second={second} gap={second.X - first.X - headers[0].Bounds.Width}");
                Program.Check(Equals(body.Content, "events Today") && Near(location.X, 12) &&
                    (!nativeDpi || Near(first.Y, 54.4) && Near(location.Y, 94.4)),
                    $"{theme} Pivot headerY={first.Y} content={location}");
                Program.Check(Near(pips.Bounds.Width, 108) && Near(pips.Bounds.Height, 24),
                    $"{theme} PipsPager horizontal={pips.Bounds.Size}");
                var pipRow = pips.GetVisualDescendants().OfType<StackPanel>().Single(p => p.Name == "PART_Pips");
                var position = pipRow.TranslatePoint(default, pips)!.Value.X;
                pips.SelectedPageIndex = 0;
                pips.NextButtonVisibility = W.PipsPagerButtonVisibility.Visible;
                window.UpdateLayout();
                Program.Check(Near(position, 24) && Near(pipRow.TranslatePoint(default, pips)!.Value.X, position),
                    $"{theme} PipsPager edge and hover origin={position}");
                pips.Orientation = Orientation.Vertical;
                pager.SelectedPageIndex = 10;
                pivot.SelectedIndex = 2;
                flip.SelectedIndex = 1;
                await Task.Delay(475);
                window.UpdateLayout();
                Program.Check(Near(pips.Bounds.Width, 24) && Near(pips.Bounds.Height, 108),
                    $"{theme} PipsPager vertical={pips.Bounds.Size}");
                var marker = pager.GetVisualDescendants().Single(v => v is Border { Name: "NumberPanelCurrentPageIndicator" });
                var target = pager.TemplateSettings.NumberPanelItems.Single(v => v.Tag is 10);
                var offset = marker.TranslatePoint(default, target)!.Value.X;
                Program.Check(Near(offset, 0) && Near(marker.Bounds.Width, target.Bounds.Width),
                    $"{theme} PagerControl indicator dx={offset} width={marker.Bounds.Width}");
                Program.Check(Equals(body.Content, "events Calendar") && Near(body.TranslatePoint(default, pivot)!.Value.X, 12),
                    $"{theme} Pivot selected={pivot.SelectedIndex} body={body.Content}");
                var current = flip.ContainerFromIndex(1)!;
                Program.Check(current.IsVisible && !flip.ContainerFromIndex(0)!.IsVisible &&
                    Near(current.TranslatePoint(default, flip)!.Value.X, 0),
                    $"{theme} FlipView active={flip.SelectedIndex} bounds={current.Bounds}");
            }
        }
        finally { window.Close(); }
    }
}
