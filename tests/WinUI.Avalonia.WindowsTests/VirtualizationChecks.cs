using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.WindowsTests;

internal static class VirtualizationChecks
{
    public static async Task RunAsync()
    {
        var items = Enumerable.Range(1, 500).Select(i => $"Entry {i}").ToArray();
        var list = new W.ListView { Width = 310, Height = 210, ItemsSource = items };
        list.ChoosingItemContainer += (_, e) => e.ItemContainer = new W.ListViewItem { Height = 40 };
        var layout = new W.ItemsWrapGrid { Orientation = Orientation.Horizontal, ItemWidth = 48, ItemHeight = 48 };
        var grid = new W.GridView
        {
            Width = 420, Height = 210, ItemsSource = items,
            ItemsPanel = new FuncTemplate<Panel?>(() => layout)
        };
        var window = new Window
        {
            Width = 620, Height = 530, Content = new StackPanel { Spacing = 8, Children = { list, grid } },
            Opacity = 0, ShowActivated = false, ShowInTaskbar = false
        };
        window.Show();
        Program.ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            var stack = (W.ItemsStackPanel)list.ItemsPanelRoot!;
            var listHost = list.GetVisualDescendants().OfType<ScrollViewer>().First();
            var gridHost = grid.GetVisualDescendants().OfType<ScrollViewer>().First();
            async Task Scroll(double offset)
            {
                listHost.Offset = gridHost.Offset = new Vector(0, offset);
                window.UpdateLayout();
                await Task.Delay(65);
                window.UpdateLayout();
            }

            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                await Scroll(0);
                Program.Check(stack.FirstVisibleIndex == 0 && stack.LastVisibleIndex == 5 &&
                    listHost.Extent.Height == 20000, $"{theme} ItemsStackPanel visible=0..{stack.LastVisibleIndex} " +
                    $"cache={stack.FirstCacheIndex}..{stack.LastCacheIndex} extent={listHost.Extent.Height}");
                Program.Check(layout.FirstVisibleIndex == 0 && layout.LastVisibleIndex == 39 &&
                    gridHost.Extent.Height == 3024, $"{theme} ItemsWrapGrid visible=0..{layout.LastVisibleIndex} " +
                    $"cache={layout.FirstCacheIndex}..{layout.LastCacheIndex} extent={gridHost.Extent.Height}");
                await Scroll(850);
                int expectedLast = listHost.Offset.Y + listHost.Viewport.Height * 3 > 1480 ? 37 : 36;
                Program.Check(stack.FirstVisibleIndex == 21 && stack.LastVisibleIndex == 26 &&
                    stack.FirstCacheIndex == 10 && stack.LastCacheIndex == expectedLast,
                    $"{theme} ItemsStackPanel offset={listHost.Offset.Y} viewport={listHost.Viewport.Height} " +
                    $"visible={stack.FirstVisibleIndex}..{stack.LastVisibleIndex} cache={stack.FirstCacheIndex}..{stack.LastCacheIndex}");
                Program.Check(layout.FirstVisibleIndex == 136 && layout.LastVisibleIndex == 183 &&
                    layout.FirstCacheIndex == 64 && layout.LastCacheIndex == 247,
                    $"{theme} ItemsWrapGrid offset={gridHost.Offset.Y} viewport={gridHost.Viewport.Height} " +
                    $"visible={layout.FirstVisibleIndex}..{layout.LastVisibleIndex} cache={layout.FirstCacheIndex}..{layout.LastCacheIndex}");
                layout.CacheLength = 0;
                window.UpdateLayout();
                Program.Check(grid.GetRealizedContainers().Count() == 48 && grid.ContainerFromIndex(135) == null,
                    $"{theme} ItemsWrapGrid uncached={grid.GetRealizedContainers().Count()}");
                grid.ScrollIntoView(499);
                await Task.Delay(65);
                window.UpdateLayout();
                Program.Check(layout.LastVisibleIndex == 499 && grid.ContainerFromIndex(499) != null,
                    $"{theme} ItemsWrapGrid end={layout.LastVisibleIndex}");
                layout.CacheLength = 4;
            }
        }
        finally { window.Close(); }
    }
}
