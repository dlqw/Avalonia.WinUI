using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class ListInteractionTests
{
    private sealed class TestHost : IDisposable
    {
        public readonly Window Window;
        public readonly ListViewBase List;

        public TestHost(ListViewBase view)
        {
            List = view;
            Window = new Window { Width = 420, Height = 460, Content = view };
            Window.Show();
            Layout();
        }

        public void Layout()
        {
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();
        }

        public ListViewItem Row(int index) => Assert.IsAssignableFrom<ListViewItem>(List.ContainerFromIndex(index));
        public Point PointAt(int index) => Row(index).TranslatePoint(new Point(20, 16), Window)!.Value;

        public void Click(int index, RawInputModifiers keys = RawInputModifiers.None)
        {
            var pos = PointAt(index);
            Window.MouseMove(pos);
            Window.MouseDown(pos, MouseButton.Left, keys);
            Window.MouseUp(pos, MouseButton.Left, keys);
            Layout();
        }

        public void Press(PhysicalKey key, RawInputModifiers keys = RawInputModifiers.None)
        {
            Window.KeyPressQwerty(key, keys);
            Window.KeyReleaseQwerty(key, keys);
            Layout();
        }

        public void Dispose() => Window.Close();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void MultipleSelectionTogglesWithoutControlAndDoesNotStealFocus(bool grid)
    {
        ListViewBase list = grid ? new GridView() : new ListView();
        list.SelectionMode = ListViewSelectionMode.Multiple;
        list.IsItemClickEnabled = true;
        for (int i = 0; i < 5; i++)
        {
            ListViewItem item = grid ? new GridViewItem { Width = 144, Height = 76 } : new ListViewItem();
            item.Content = $"Row {i}";
            list.Items.Add(item);
        }
        using var host = new TestHost(list);
        var invoked = new List<object?>();
        list.ItemClick += (_, args) => invoked.Add(args.ClickedItem);
        host.Click(0);
        host.Click(1);
        Assert.Equal(new[] { 0, 1 }, list.Selection.SelectedIndexes);
        var row = host.Row(1);
        var presenter = Assert.Single(row.GetVisualDescendants().OfType<ListViewItemPresenter>());
        var check = presenter.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PART_CheckBox");
        var label = presenter.GetVisualDescendants().OfType<TextBlock>().First();
        Assert.True(check.IsVisible);
        Assert.Equal(new Size(20, 20), check.Bounds.Size);
        if (grid)
        {
            Assert.IsType<GridViewItemPresenter>(presenter);
            Assert.Equal(4, check.TranslatePoint(default, row)!.Value.Y);
            Assert.Equal(120, check.TranslatePoint(default, row)!.Value.X);
        }
        else
        {
            Assert.Equal(40, row.Bounds.Height);
            Assert.Equal(44, label.TranslatePoint(default, row)!.Value.X);
        }
        host.Click(1);
        Assert.Equal(0, Assert.Single(list.Selection.SelectedIndexes));
        Assert.Equal(3, invoked.Count);
        Assert.Same(row, invoked.Last());
        list.IsMultiSelectCheckBoxEnabled = false;
        host.Layout();
        Assert.False(check.IsVisible);
        if (!grid) Assert.Equal(16, label.TranslatePoint(default, row)!.Value.X);
        list.SelectionMode = ListViewSelectionMode.None;
        host.Click(1);
        Assert.Empty(list.SelectedItems!);
        Assert.Equal(4, invoked.Count);
    }

    [AvaloniaFact]
    public void KeyFocusCanMoveIndependentlyAndSkipsDisabledRows()
    {
        var list = new ListView { ItemsSource = new[] { "One", "Two", "Three", "Four" }, SingleSelectionFollowsFocus = false };
        using var host = new TestHost(list);
        host.Row(1).IsEnabled = false;
        host.Click(0);
        host.Press(PhysicalKey.ArrowDown);
        Assert.True(host.Row(2).IsFocused);
        Assert.Equal(0, list.SelectedIndex);
        host.Press(PhysicalKey.Enter);
        Assert.Equal(2, list.SelectedIndex);
        list.SingleSelectionFollowsFocus = true;
        host.Press(PhysicalKey.ArrowUp);
        Assert.Equal(0, list.SelectedIndex);
        list.SelectionMode = ListViewSelectionMode.Multiple;
        host.Press(PhysicalKey.ArrowDown);
        Assert.Equal(0, Assert.Single(list.Selection.SelectedIndexes));
        host.Press(PhysicalKey.Space);
        Assert.Equal(new[] { 0, 2 }, list.Selection.SelectedIndexes);
    }

    [AvaloniaFact]
    public void ExtendedSelectionTracksAnchorAcrossInsertionsAndShrinkingRanges()
    {
        var data = new ObservableCollection<int>(Enumerable.Range(0, 9));
        var list = new ListView { ItemsSource = data, SelectionMode = ListViewSelectionMode.Extended };
        using var host = new TestHost(list);
        host.Click(2);
        host.Click(5, RawInputModifiers.Shift);
        Assert.Equal(new ItemIndexRange(2, 4), Assert.Single(list.SelectedRanges));
        host.Click(4, RawInputModifiers.Shift);
        Assert.Equal(new ItemIndexRange(2, 3), Assert.Single(list.SelectedRanges));
        host.Click(7, RawInputModifiers.Control);
        data.Insert(0, -1);
        host.Layout();
        Assert.Equal(new[] { new ItemIndexRange(3, 3), new ItemIndexRange(8, 1) }, list.SelectedRanges);
        host.Click(6, RawInputModifiers.Shift);
        Assert.Equal(new ItemIndexRange(6, 3), Assert.Single(list.SelectedRanges));
        list.DeselectRange(new(7, 1));
        Assert.Equal(new[] { 6, 8 }, list.Selection.SelectedIndexes);
        list.SelectRange(new(8, 32));
        Assert.Equal(new[] { 6, 8, 9 }, list.Selection.SelectedIndexes);
    }

    [AvaloniaFact]
    public void ReorderPreservesSelectionAndDoesNotInvokeItemWhenDragging()
    {
        var data = new ObservableCollection<string>(["A", "B", "C", "D", "E"]);
        var list = new ListView
        {
            ItemsSource = data, SelectionMode = ListViewSelectionMode.Multiple, IsItemClickEnabled = true,
            CanDragItems = true, CanReorderItems = true, AllowDrop = true
        };
        using var host = new TestHost(list);
        list.SelectRange(new(1, 2));
        int invoked = 0, drops = 0;
        list.ItemClick += (_, _) => invoked++;
        list.DragItemsCompleted += (_, _) => drops++;
        var from = host.PointAt(1);
        var to = host.PointAt(4);
        host.Window.MouseMove(from);
        host.Window.MouseDown(from, MouseButton.Left);
        host.Window.MouseMove(to, RawInputModifiers.LeftMouseButton);
        Assert.True(list.IsDragSource());
        host.Window.MouseUp(to, MouseButton.Left);
        host.Layout();
        Assert.False(list.IsDragSource());
        Assert.Equal(0, invoked);
        Assert.Equal(1, drops);
        Assert.Equal(new[] { "A", "D", "E", "B", "C" }, data);
        Assert.Equal(new[] { 3, 4 }, list.Selection.SelectedIndexes);
    }

    [AvaloniaFact]
    public void DeferredContentTracksContainersAndCancelsStaleCallbacks()
    {
        var source = new ObservableCollection<string>(Enumerable.Range(0, 500).Select(i => $"Row {i}"));
        var list = new ListView { ItemsSource = source, Height = 160 };
        var phases = new List<uint>();
        var recycled = new HashSet<object?>();
        var rendered = new List<object?>();
        list.ChoosingItemContainer += (_, args) => args.ItemContainer = new ListViewItem { Tag = "from factory" };
        list.ContainerContentChanging += (_, args) =>
        {
            if (args.InRecycleQueue)
            {
                recycled.Add(args.Item);
                return;
            }
            args.RegisterUpdateCallback(3, (_, next) =>
            {
                Assert.Same(next.ItemContainer, list.ContainerFromIndex(next.ItemIndex));
                Assert.Equal(next.Item, next.ItemContainer.Content);
                phases.Add(next.Phase);
                rendered.Add(next.Item);
            });
            args.RegisterUpdateCallback((_, next) => phases.Add(next.Phase));
        };
        using var host = new TestHost(list);
        Assert.Equal("from factory", host.Row(0).Tag);
        Assert.NotEmpty(phases);
        Assert.Equal(phases.Order(), phases);
        source.Insert(0, "Temporary");
        host.Window.UpdateLayout();
        source.RemoveAt(0);
        host.Window.UpdateLayout();
        host.Layout();
        Assert.DoesNotContain("Temporary", rendered);
        list.ScrollIntoView(460);
        host.Layout();
        Assert.Contains("Row 0", recycled);
        Assert.Contains("Row 460", rendered);
        Assert.True(list.GetRealizedContainers().Count() < 40);
    }

    private sealed class Loader : ObservableCollection<string>, ISupportIncrementalLoading
    {
        public bool HasMoreItems => Count == 0;
        public int Calls { get; private set; }
        public readonly TaskCompletionSource<int> Result = new();
        public async Task<int> LoadMoreItemsAsync(int count)
        {
            Calls++;
            int size = await Result.Task;
            for (int i = 0; i < size; i++) Add($"Row {i}");
            return size;
        }
    }

    [AvaloniaFact]
    public async Task IncrementalLoadingCoalescesRequestsAndResetsOnSourceChange()
    {
        var loader = new Loader();
        var list = new ListView { ItemsSource = loader, IncrementalLoadingTrigger = IncrementalLoadingTrigger.None };
        var request = list.LoadMoreItemsAsync();
        Assert.Same(request, list.LoadMoreItemsAsync());
        Assert.Equal(1, loader.Calls);
        var next = new Loader();
        list.ItemsSource = next;
        var other = list.LoadMoreItemsAsync();
        loader.Result.SetResult(3);
        Assert.Equal(3, await request);
        Assert.Same(other, list.LoadMoreItemsAsync());
        next.Result.SetResult(4);
        Assert.Equal(4, await other);
        Assert.Equal(4, list.ItemCount);
        Assert.Equal(0, await list.LoadMoreItemsAsync());
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void RepeaterCreatesOffScreenElementAndRecyclesDistantRows(bool grid)
    {
        var repeater = new ItemsRepeater { ItemsSource = Enumerable.Range(0, 5000).ToArray() };
        if (grid) repeater.Layout = new UniformGridLayout { MinItemWidth = 90, MinItemHeight = 48 };
        var host = new ItemsRepeaterScrollHost { Height = 160, Content = repeater };
        var window = new Window { Width = 400, Height = 320, Content = host };
        window.Show();
        try
        {
            window.UpdateLayout();
            Assert.NotNull(repeater.TryGetElement(0));
            Assert.Null(repeater.TryGetElement(2000));
            var row = repeater.GetOrCreateElement(2000);
            Assert.NotNull(row);
            Assert.Equal(2000, repeater.GetElementIndex(row));
            Assert.True(repeater.GetRealizedContainers().Count() < 100);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ItemsViewGridKeepsSelectionAndReindexesAfterInsertAndRemove()
    {
        var source = new ObservableCollection<int>(Enumerable.Range(0, 1500));
        var view = new ItemsView
        {
            Width = 400, Height = 240, ItemsSource = source, SelectionMode = ListViewSelectionMode.Multiple,
            Layout = new UniformGridLayout { MinItemWidth = 90, MinItemHeight = 70, HorizontalSpacing = 8, VerticalSpacing = 8 }
        };
        using var host = new TestHost(view);
        Assert.NotNull(view.ScrollView);
        Assert.True(view.TryGetItemIndex(0.02, 0.03, out var index));
        Assert.Equal(0, index);
        var row = host.Row(2);
        view.Select(2);
        source.Insert(1, -1);
        host.Layout();
        Assert.Same(row, host.Row(3));
        Assert.True(view.IsSelected(3));
        source.Move(3, 7);
        host.Layout();
        Assert.Same(row, host.Row(7));
        source.RemoveAt(0);
        host.Layout();
        Assert.Same(row, host.Row(6));
        view.DeselectAll();
        view.Select(42);
        view.InvertSelection();
        Assert.Equal(1499, view.SelectedItems!.Count);
        Assert.False(view.IsSelected(42));
        view.DeselectAll();
        view.Select(1200);
        view.StartBringItemIntoView(1200, new BringIntoViewOptions { VerticalAlignmentRatio = 0 });
        host.Layout();
        Assert.True(view.TryGetItemIndex(0.02, 0.03, out index));
        Assert.Equal(1200, index);
        Assert.True(host.Row(1200).IsSelected);
        Assert.True(view.GetRealizedContainers().Count() < 64);
        view.StartBringItemIntoView(0);
        host.Layout();
        Assert.False(host.Row(0).IsSelected);
        Assert.Equal(1200, view.SelectedIndex);
    }

    [AvaloniaFact]
    public void StandaloneItemContainerHonorsIndependentInvocationAndSelection()
    {
        var row = new ItemContainer
        {
            Child = new TextBlock { Text = "Open" },
            CanUserSelect = ItemContainerUserSelectMode.UserCannotSelect,
            CanUserInvoke = ItemContainerUserInvokeMode.UserCanInvoke
        };
        var events = new List<ItemContainerInteractionTrigger>();
        row.ItemInvoked += (_, args) => events.Add(args.InteractionTrigger);
        var window = new Window { Width = 260, Height = 100, Content = row };
        window.Show();
        try
        {
            window.UpdateLayout();
            row.Focus();
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Assert.False(row.IsSelected);
            Assert.Equal(ItemContainerInteractionTrigger.EnterKey, Assert.Single(events));
            row.CanUserInvoke = ItemContainerUserInvokeMode.UserCannotInvoke;
            row.CanUserSelect = ItemContainerUserSelectMode.UserCanSelect;
            window.MouseDown(new Point(20, 20), MouseButton.Left);
            window.MouseUp(new Point(20, 20), MouseButton.Left);
            Assert.True(row.IsSelected);
            Assert.Single(events);
        }
        finally { window.Close(); }
    }
}
