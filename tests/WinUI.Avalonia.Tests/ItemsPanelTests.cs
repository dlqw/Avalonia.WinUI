using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class ItemsPanelTests : IDisposable
{
    private readonly Window _window = new() { Width = 420, Height = 210 };

    private ScrollViewer Mount(W.ListViewBase view)
    {
        _window.Content = view;
        _window.Show();
        Pump();
        return view.GetVisualDescendants().OfType<ScrollViewer>().First();
    }

    private void Pump()
    {
        for (int i = 0; i < 3; i++)
        {
            _window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }

    private static W.ListView Stack(IEnumerable<string> items, W.ItemsStackPanel? panel = null)
    {
        var view = new W.ListView { ItemsSource = items };
        view.ChoosingItemContainer += (_, e) => e.ItemContainer = new W.ListViewItem { Height = 40 };
        if (panel != null) view.ItemsPanel = new FuncTemplate<Panel?>(() => panel);
        return view;
    }

    [AvaloniaFact]
    public void StackSeparatesViewportAndCacheAndReusesContainers()
    {
        var view = Stack(Enumerable.Range(0, 500).Select(i => $"Item {i}").ToArray());
        var viewer = Mount(view);
        var panel = Assert.IsType<W.ItemsStackPanel>(view.ItemsPanelRoot);
        Assert.Equal(4, panel.CacheLength);
        Assert.Equal((0, 5), (panel.FirstVisibleIndex, panel.LastVisibleIndex));
        Assert.Equal(20000, viewer.Extent.Height);
        var initial = view.GetRealizedContainers().ToHashSet();
        Assert.InRange(initial.Count, 6, 30);
        viewer.Offset = new Vector(0, 850);
        Pump();
        Assert.Equal((21, 26), (panel.FirstVisibleIndex, panel.LastVisibleIndex));
        // 210 logical pixels give a cache ending exactly at the start of row 37.
        Assert.Equal((10, 36), (panel.FirstCacheIndex, panel.LastCacheIndex));
        _window.Height = 211;
        Pump();
        Assert.Equal((10, 37), (panel.FirstCacheIndex, panel.LastCacheIndex));
        Assert.Contains(view.GetRealizedContainers(), initial.Contains);
        Assert.Null(view.ContainerFromIndex(0));
        panel.CacheLength = 0;
        Pump();
        Assert.Equal((21, 26), (panel.FirstCacheIndex, panel.LastCacheIndex));
        Assert.Equal(6, view.GetRealizedContainers().Count());
        viewer.Offset = new Vector(0, 800);
        Pump();
        Assert.Equal(W.PanelScrollingDirection.Backward, panel.ScrollingDirection);
        Assert.Equal(20, panel.FirstVisibleIndex);
    }

    [AvaloniaFact]
    public void GridRealizesCompleteLinesAtLargeOffsetsAndResizes()
    {
        var grid = new W.ItemsWrapGrid { Orientation = Orientation.Horizontal, ItemWidth = 48, ItemHeight = 48 };
        var view = new W.GridView
        {
            ItemsSource = Enumerable.Range(0, 100000).ToArray(),
            ItemsPanel = new FuncTemplate<Panel?>(() => grid)
        };
        int created = 0;
        view.ChoosingItemContainer += (_, _) => created++;
        var viewer = Mount(view);
        Assert.Equal((0, 39), (grid.FirstVisibleIndex, grid.LastVisibleIndex));
        Assert.Equal(600000, viewer.Extent.Height);
        viewer.Offset = new Vector(0, 850);
        Pump();
        Assert.Equal((136, 183), (grid.FirstVisibleIndex, grid.LastVisibleIndex));
        Assert.Equal((64, 247), (grid.FirstCacheIndex, grid.LastCacheIndex));
        view.ScrollIntoView(99999);
        Pump();
        Assert.Equal(99999, grid.LastVisibleIndex);
        Assert.Equal(99999, view.ItemFromContainer(view.ContainerFromIndex(99999)!));
        Assert.InRange(created, 1, 300);
        Assert.InRange(view.GetRealizedContainers().Count(), 1, 200);
        grid.MaximumRowsOrColumns = 4;
        Pump();
        Assert.Equal(1200000, viewer.Extent.Height);
        view.ScrollIntoView(0);
        Pump();
        Assert.Equal(19, grid.LastVisibleIndex);
        Assert.Equal(48, view.ContainerFromIndex(4)!.Bounds.Top);
    }

    [AvaloniaFact]
    public void StackRetainsItemOrOffsetAcrossChanges()
    {
        var items = new ObservableCollection<string>(Enumerable.Range(0, 500).Select(i => $"Item {i}"));
        var panel = new W.ItemsStackPanel();
        var view = Stack(items, panel);
        var viewer = Mount(view);
        viewer.Offset = new Vector(0, 850);
        Pump();
        var anchor = view.ContainerFromIndex(21);
        items.Insert(0, "Inserted");
        Pump();
        Assert.Same(anchor, view.ContainerFromIndex(22));
        Assert.Equal(890, viewer.Offset.Y);
        Assert.Equal(22, panel.FirstVisibleIndex);
        panel.ItemsUpdatingScrollMode = W.ItemsUpdatingScrollMode.KeepScrollOffset;
        items.RemoveAt(0);
        Pump();
        Assert.Equal(890, viewer.Offset.Y);
        Assert.Equal(22, panel.FirstVisibleIndex);
        panel.ItemsUpdatingScrollMode = W.ItemsUpdatingScrollMode.KeepLastItemInView;
        items.Add("New end");
        Pump();
        Assert.Equal(items.Count - 1, panel.LastVisibleIndex);
        items.Clear();
        Pump();
        Assert.Equal((-1, -1, -1, -1), (panel.FirstVisibleIndex, panel.LastVisibleIndex, panel.FirstCacheIndex, panel.LastCacheIndex));
        Assert.Empty(view.GetRealizedContainers());
    }

    [AvaloniaFact]
    public void HorizontalStackUsesColumnsAndDoesNotDropSelectionOnRecycle()
    {
        var panel = new W.ItemsStackPanel { Orientation = Orientation.Horizontal, CacheLength = 0 };
        var view = new W.ListView { ItemsSource = Enumerable.Range(0, 300).ToArray(),
            ItemsPanel = new FuncTemplate<Panel?>(() => panel) };
        ScrollViewer.SetHorizontalScrollBarVisibility(view, global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(view, global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled);
        view.ChoosingItemContainer += (_, e) => e.ItemContainer = new W.ListViewItem { Width = 60 };
        var viewer = Mount(view);
        Assert.True(viewer.Extent.Width == 18000, $"panel={panel.Bounds} desired={panel.DesiredSize} item={view.ContainerFromIndex(0)?.Bounds} axis={panel.Orientation} visibility={viewer.HorizontalScrollBarVisibility} view={viewer.Viewport} extent={viewer.Extent}");
        Assert.Equal(6, panel.LastVisibleIndex);
        view.SelectedIndex = 2;
        Pump();
        viewer.Offset = new Vector(600, 0);
        Pump();
        Assert.Equal(10, panel.FirstVisibleIndex);
        Assert.Null(view.ContainerFromIndex(2));
        Assert.Equal(2, view.SelectedIndex);
        view.ScrollIntoView(2);
        Pump();
        Assert.True(((W.ListViewItem)view.ContainerFromIndex(2)!).IsSelected);
    }

    [AvaloniaFact]
    public void GroupHeadersSpanRowsAndStickyHeaderSurvivesRecycling()
    {
        var groups = new W.CollectionViewSource
        {
            IsSourceGrouped = true,
            Source = new[] { new { Key = "A", Items = Enumerable.Range(0, 600).ToArray() },
                new { Key = "B", Items = Enumerable.Range(600, 400).ToArray() } }
        };
        var panel = new W.ItemsWrapGrid
        {
            Orientation = Orientation.Horizontal, ItemHeight = 42, ItemWidth = 80,
            GroupPadding = new Thickness(10, 4), CacheLength = .5
        };
        var view = new W.GridView { ItemsPanel = new FuncTemplate<Panel?>(() => panel), GroupStyle = new W.GroupStyle(), ItemsSource = groups.View };
        var viewer = Mount(view);
        var header = Assert.IsType<W.GridViewHeaderItem>(view.ContainerFromIndex(0));
        Assert.Equal(400, header.Bounds.Width);
        Assert.Equal(10, header.Bounds.X);
        Assert.Equal(4, header.Bounds.Y);
        Assert.Equal(header.Bounds.Bottom, view.ContainerFromIndex(1)!.Bounds.Top);
        viewer.Offset = new Vector(0, 1800);
        Pump();
        Assert.Null(view.ContainerFromIndex(0));
        var sticky = view.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PART_StickyHeader");
        Assert.True(sticky.IsVisible);
        Assert.Equal("A", ((ContentControl)sticky.Child!).Content);
        panel.AreStickyGroupHeadersEnabled = false;
        Assert.False(sticky.IsVisible);
        Assert.InRange(view.GetRealizedContainers().Count(), 5, 60);
    }

    [AvaloniaFact]
    public void LogicalOffsetsInsertionPointsAndSnapEventsUseTheMeasuredRows()
    {
        var panel = new W.VirtualizingStackPanel { CacheLength = 0, AreScrollSnapPointsRegular = true };
        var view = Stack(Enumerable.Range(0, 100).Select(i => $"Row {i}").ToArray());
        view.ItemsPanel = new FuncTemplate<Panel?>(() => panel);
        int changes = 0;
        panel.VerticalSnapPointsChanged += (_, _) => changes++;
        var viewer = Mount(view);
        Assert.True(W.VirtualizingStackPanel.GetIsVirtualizing(view));
        Assert.False(W.VirtualizingStackPanel.GetIsVirtualizing(panel));
        Assert.True(panel.CanVerticallyScroll);
        Assert.False(panel.CanHorizontallyScroll);
        Assert.True(panel.AreVerticalSnapPointsRegular);
        Assert.True(changes > 0);
        Assert.Equal(100, panel.ExtentHeight);
        Assert.Equal(5.25, panel.ViewportHeight);
        Assert.Equal(40, panel.GetRegularSnapPoints(Orientation.Vertical,
            global::Avalonia.Controls.Primitives.SnapPointsAlignment.Center, out var origin));
        Assert.Equal(20, origin);
        panel.GetInsertionIndexes(new Point(6, 17), out var before, out var after);
        Assert.Equal((-1, 0), (before, after));
        panel.GetInsertionIndexes(new Point(6, 30), out before, out after);
        Assert.Equal((0, 1), (before, after));
        panel.SetVerticalOffset(21.25);
        Pump();
        Assert.Equal(850, viewer.Offset.Y);
        Assert.Equal(21.25, panel.VerticalOffset);
        panel.LineDown();
        Pump();
        Assert.Equal(866, viewer.Offset.Y);
        panel.PageUp();
        Pump();
        Assert.Equal(656, viewer.Offset.Y);
        panel.MouseWheelDown();
        Pump();
        Assert.Equal(704, viewer.Offset.Y);
        panel.CanVerticallyScroll = false;
        panel.LineUp();
        Pump();
        Assert.Equal(704, viewer.Offset.Y);
    }

    [AvaloniaFact]
    public void RecyclingCanBeCancelledAndStandardModeDoesNotReuseOldContainers()
    {
        var panel = new W.VirtualizingStackPanel { CacheLength = 0 };
        var view = Stack(Enumerable.Range(0, 200).Select(i => $"Row {i}").ToArray());
        view.ItemsPanel = new FuncTemplate<Panel?>(() => panel);
        W.VirtualizingStackPanel.SetVirtualizationMode(view, W.VirtualizationMode.Standard);
        var viewer = Mount(view);
        var original = view.GetRealizedContainers().ToHashSet();
        bool protect = true;
        int calls = 0;
        view.AddHandler(W.VirtualizingStackPanel.CleanUpVirtualizedItemEvent, (_, args) =>
        {
            if (!Equals(args.Value, "Row 0")) return;
            Assert.Same(view.ContainerFromIndex(0), args.UIElement);
            args.Cancel = protect;
            calls++;
        });
        viewer.Offset = new Vector(0, 1000);
        Pump();
        Assert.NotNull(view.ContainerFromIndex(0));
        Assert.True(calls > 0);
        Assert.DoesNotContain(view.GetRealizedContainers().Where(c => view.IndexFromContainer(c) != 0), original.Contains);
        protect = false;
        viewer.Offset = new Vector(0, 2000);
        Pump();
        Assert.Null(view.ContainerFromIndex(0));
        Assert.DoesNotContain(view.GetRealizedContainers(), original.Contains);
    }

    [AvaloniaFact]
    public void VariableHeightRowsRespectMeasuredPrefixesAndResetWhenTheSourceChanges()
    {
        var panel = new W.VirtualizingStackPanel { CacheLength = 0 };
        var view = new W.ListView
        {
            ItemsSource = Enumerable.Range(0, 200).ToArray(),
            ItemsPanel = new FuncTemplate<Panel?>(() => panel)
        };
        view.ContainerContentChanging += (_, e) =>
        {
            if (!e.InRecycleQueue) e.ItemContainer.Height = e.ItemIndex % 2 == 0 ? 40 : 60;
        };
        var viewer = Mount(view);
        var points = panel.GetIrregularSnapPoints(Orientation.Vertical,
            global::Avalonia.Controls.Primitives.SnapPointsAlignment.Near);
        Assert.Equal(new double[] { 0, 40, 100, 140, 200 }, points.Take(5));
        panel.SetVerticalOffset(1.5);
        Pump();
        Assert.Equal(70, viewer.Offset.Y);
        Assert.Equal(1.5, panel.VerticalOffset);
        view.ScrollIntoView(150);
        Pump();
        Assert.InRange(150, panel.FirstVisibleIndex, panel.LastVisibleIndex);
        view.ItemsSource = Array.Empty<int>();
        Pump();
        Assert.Equal(0, panel.ExtentHeight);
        Assert.Equal(-1, panel.FirstVisibleIndex);
    }

    [AvaloniaFact]
    public void ComboBoxHostsARecyclingCarouselAndCanReopenOnTheSelectedItem()
    {
        var combo = new W.ComboBox
        {
            Width = 240, MaxDropDownHeight = 180,
            ItemsSource = Enumerable.Range(1, 800).Select(i => $"Option {i}").ToArray(),
            SelectedIndex = 400
        };
        _window.Content = combo;
        _window.Show();
        Pump();
        for (var pass = 0; pass < 2; pass++)
        {
            combo.IsDropDownOpen = true;
            Pump();
            var panel = Assert.IsType<W.Primitives.CarouselPanel>(combo.ItemsPanelRoot);
            Assert.Equal(800, panel.ExtentHeight);
            Assert.InRange(combo.SelectedIndex, panel.FirstVisibleIndex, panel.LastVisibleIndex);
            Assert.InRange(combo.GetRealizedContainers().Count(), 1, 45);
            var initial = panel.VerticalOffset;
            panel.LineDown();
            Pump();
            Assert.True(panel.VerticalOffset > initial);
            combo.IsDropDownOpen = false;
            Pump();
            combo.SelectedIndex = 612;
        }
    }

    [AvaloniaFact]
    public void ColumnFlowScrollsHorizontallyAndHandlesIncompleteLastColumn()
    {
        var panel = new W.ItemsWrapGrid { ItemHeight = 48, ItemWidth = 64, CacheLength = 0 };
        var grid = new W.GridView
        {
            ItemsSource = Enumerable.Range(0, 10003).ToArray(),
            ItemsPanel = new FuncTemplate<Panel?>(() => panel)
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(grid, global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(grid, global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled);
        var viewer = Mount(grid);
        Assert.Equal(Orientation.Vertical, panel.Orientation);
        Assert.Equal(2501 * 64, viewer.Extent.Width);
        Assert.Equal(27, panel.LastVisibleIndex);
        grid.ScrollIntoView(10002);
        Pump();
        Assert.Equal(10002, panel.LastVisibleIndex);
        Assert.Equal(96, grid.ContainerFromIndex(10002)!.Bounds.Y);
        Assert.Null(grid.ContainerFromIndex(0));
        grid.ScrollIntoView(4);
        Pump();
        Assert.Equal(4, panel.FirstVisibleIndex);
        Assert.Equal(64, viewer.Offset.X);
    }

    [AvaloniaFact]
    public void LeftGroupHeaderReservesItsOwnColumnWhileScrolling()
    {
        var groups = new W.CollectionViewSource
        {
            IsSourceGrouped = true,
            Source = new[] { new { Key = "Files", Items = Enumerable.Range(0, 500).ToArray() } }
        };
        var panel = new W.ItemsWrapGrid
        {
            Orientation = Orientation.Horizontal, ItemHeight = 42, ItemWidth = 80,
            GroupHeaderPlacement = W.GroupHeaderPlacement.Left, CacheLength = 0
        };
        var grid = new W.GridView { GroupStyle = new W.GroupStyle(), ItemsSource = groups.View,
            ItemsPanel = new FuncTemplate<Panel?>(() => panel) };
        var viewer = Mount(grid);
        var header = Assert.IsType<W.GridViewHeaderItem>(grid.ContainerFromIndex(0));
        var start = grid.ContainerFromIndex(1)!.Bounds;
        Assert.True(start.Left >= header.Bounds.Right && start.Left > 0);
        Assert.Equal(header.Bounds.Top, start.Top);
        viewer.Offset = new Vector(0, 620);
        Pump();
        var sticky = grid.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PART_StickyHeader");
        Assert.True(sticky.IsVisible);
        Assert.InRange(sticky.Bounds.Width, 1, start.Left);
        Assert.Equal("Files", ((ContentControl)sticky.Child!).Content);
    }

    public void Dispose() => _window.Close();
}
