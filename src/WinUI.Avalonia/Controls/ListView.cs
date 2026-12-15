using Avalonia;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Threading;
using System;
using System.Collections;
using System.Linq;

namespace WinUI.Avalonia.Controls;

using AvaloniaScrollViewer = global::Avalonia.Controls.ScrollViewer;

public class DragItemsStartingEventArgs : EventArgs
{
    public DragItemsStartingEventArgs(IReadOnlyList<object> items) => Items = items;

    public IReadOnlyList<object> Items { get; }

    public bool Cancel { get; set; }
}

public class DragItemsCompletedEventArgs : EventArgs
{
    public DragItemsCompletedEventArgs(IReadOnlyList<object?> items) => Items = items;

    public IReadOnlyList<object?> Items { get; }
    public ListViewBase? DropTarget { get; internal init; }
    public int DropIndex { get; internal init; } = -1;
    public bool Reordered { get; internal init; }
}

public class ItemClickEventArgs : RoutedEventArgs
{
    public ItemClickEventArgs(object? clickedItem) => ClickedItem = clickedItem;

    public object? ClickedItem { get; }
}

public enum ListViewSelectionMode
{
    None,
    Single,
    Multiple,
    Extended
}

public enum IncrementalLoadingTrigger
{
    None,
    Edge
}

public partial class ListViewBase : ListBox, ISemanticZoomInformation
{
    public new static readonly StyledProperty<ListViewSelectionMode> SelectionModeProperty =
        AvaloniaProperty.Register<ListViewBase, ListViewSelectionMode>(nameof(SelectionMode), ListViewSelectionMode.Single);

    public new ListViewSelectionMode SelectionMode
    {
        get => GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    public static readonly StyledProperty<bool> CanReorderItemsProperty =
        AvaloniaProperty.Register<ListViewBase, bool>(nameof(CanReorderItems));

    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<ListViewBase, object?>(nameof(Header));

    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<ListViewBase, IDataTemplate?>(nameof(HeaderTemplate));

    public static readonly StyledProperty<object?> FooterProperty =
        AvaloniaProperty.Register<ListViewBase, object?>(nameof(Footer));

    public static readonly StyledProperty<IDataTemplate?> FooterTemplateProperty =
        AvaloniaProperty.Register<ListViewBase, IDataTemplate?>(nameof(FooterTemplate));

    public static readonly StyledProperty<bool> IsItemClickEnabledProperty =
        AvaloniaProperty.Register<ListViewBase, bool>(nameof(IsItemClickEnabled));

    public static readonly StyledProperty<GroupStyle?> GroupStyleProperty =
        AvaloniaProperty.Register<ListViewBase, GroupStyle?>(nameof(GroupStyle));

    public static readonly StyledProperty<IDataTemplateSelector?> ItemTemplateSelectorProperty =
        AvaloniaProperty.Register<ListViewBase, IDataTemplateSelector?>(nameof(ItemTemplateSelector));

    public static readonly StyledProperty<bool> AreStickyGroupHeadersEnabledProperty =
        AvaloniaProperty.Register<ListViewBase, bool>(nameof(AreStickyGroupHeadersEnabled), true);

    public static readonly StyledProperty<bool> ShowsScrollingPlaceholdersProperty =
        AvaloniaProperty.Register<ListViewBase, bool>(nameof(ShowsScrollingPlaceholders), true);

    public static readonly StyledProperty<bool> CanDragItemsProperty =
        AvaloniaProperty.Register<ListViewBase, bool>(nameof(CanDragItems));

    public static readonly StyledProperty<bool> AllowDropProperty =
        AvaloniaProperty.Register<ListViewBase, bool>(nameof(AllowDrop));

    public static readonly StyledProperty<IncrementalLoadingTrigger> IncrementalLoadingTriggerProperty =
        AvaloniaProperty.Register<ListViewBase, IncrementalLoadingTrigger>(nameof(IncrementalLoadingTrigger), IncrementalLoadingTrigger.Edge);

    public static readonly StyledProperty<double> DataFetchSizeProperty =
        AvaloniaProperty.Register<ListViewBase, double>(nameof(DataFetchSize), 3);

    public static readonly StyledProperty<double> IncrementalLoadingThresholdProperty =
        AvaloniaProperty.Register<ListViewBase, double>(nameof(IncrementalLoadingThreshold), 1);

    public static readonly StyledProperty<Style?> ItemContainerStyleProperty =
        AvaloniaProperty.Register<ListViewBase, Style?>(nameof(ItemContainerStyle));

    private static readonly Cursor DragCursor = new(StandardCursorType.SizeAll);
    private Cursor? _savedCursor;
    private ListBoxItem? _dragSource;
    private ListBoxItem? _dropTarget;
    private Point _dragOrigin;
    private int _dragSourceIndex = -1;
    private bool _dragging;
    private bool _dragCanReorder;
    private IReadOnlyList<object> _dragItems = Array.Empty<object>();
    private AvaloniaScrollViewer? _scrollViewer;
    private Border? _stickyHeader;
    private ContentControl? _stickyHeaderContent;
    private Task<int>? _loadTask;

    public ListViewBase()
    {
        base.SelectionMode = global::Avalonia.Controls.SelectionMode.Single;
        ItemsPanel = new FuncTemplate<Panel?>(() => new ItemsStackPanel());
        AddHandler(PointerPressedEvent, OnReorderPointerPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(PointerMovedEvent, OnReorderPointerMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(PointerReleasedEvent, OnReorderPointerReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
        SelectionChanged += (_, e) =>
        {
            if (e.Source != this || SelectedItems is null) return;
            if (SelectionMode == ListViewSelectionMode.None && e.AddedItems.Count > 0)
            {
                Selection.Clear();
                return;
            }
            foreach (var header in e.AddedItems.OfType<ListViewGroupHeader>().ToArray())
                SelectedItems.Remove(header);
        };
    }

    public bool CanReorderItems
    {
        get => GetValue(CanReorderItemsProperty);
        set => SetValue(CanReorderItemsProperty, value);
    }

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public IDataTemplate? HeaderTemplate
    {
        get => GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    public object? Footer
    {
        get => GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    public IDataTemplate? FooterTemplate
    {
        get => GetValue(FooterTemplateProperty);
        set => SetValue(FooterTemplateProperty, value);
    }

    public bool IsItemClickEnabled
    {
        get => GetValue(IsItemClickEnabledProperty);
        set => SetValue(IsItemClickEnabledProperty, value);
    }

    public GroupStyle? GroupStyle
    {
        get => GetValue(GroupStyleProperty);
        set => SetValue(GroupStyleProperty, value);
    }

    public IDataTemplateSelector? ItemTemplateSelector
    {
        get => GetValue(ItemTemplateSelectorProperty);
        set => SetValue(ItemTemplateSelectorProperty, value);
    }

    public bool AreStickyGroupHeadersEnabled
    {
        get => GetValue(AreStickyGroupHeadersEnabledProperty);
        set => SetValue(AreStickyGroupHeadersEnabledProperty, value);
    }

    public bool ShowsScrollingPlaceholders
    {
        get => GetValue(ShowsScrollingPlaceholdersProperty);
        set => SetValue(ShowsScrollingPlaceholdersProperty, value);
    }

    public bool CanDragItems
    {
        get => GetValue(CanDragItemsProperty);
        set => SetValue(CanDragItemsProperty, value);
    }

    public bool AllowDrop
    {
        get => GetValue(AllowDropProperty);
        set => SetValue(AllowDropProperty, value);
    }

    public Style? ItemContainerStyle
    {
        get => GetValue(ItemContainerStyleProperty);
        set => SetValue(ItemContainerStyleProperty, value);
    }

    public IncrementalLoadingTrigger IncrementalLoadingTrigger
    {
        get => GetValue(IncrementalLoadingTriggerProperty);
        set => SetValue(IncrementalLoadingTriggerProperty, value);
    }

    public double DataFetchSize
    {
        get => GetValue(DataFetchSizeProperty);
        set => SetValue(DataFetchSizeProperty, value);
    }

    public double IncrementalLoadingThreshold
    {
        get => GetValue(IncrementalLoadingThresholdProperty);
        set => SetValue(IncrementalLoadingThresholdProperty, value);
    }

    public event EventHandler<DragItemsStartingEventArgs>? DragItemsStarting;
    public event EventHandler<DragItemsCompletedEventArgs>? DragItemsCompleted;
    public event EventHandler? ReorderCompleted;

    public event EventHandler<ItemClickEventArgs>? ItemClick;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_scrollViewer is not null)
            _scrollViewer.ScrollChanged -= OnScrollChanged;
        _scrollViewer = e.NameScope.Find<AvaloniaScrollViewer>("PART_ScrollViewer");
        _stickyHeader = e.NameScope.Find<Border>("PART_StickyHeader");
        _stickyHeaderContent = e.NameScope.Find<ContentControl>("PART_StickyHeaderContent");
        if (_scrollViewer is not null)
            _scrollViewer.ScrollChanged += OnScrollChanged;
    }

    private async void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        UpdateStickyHeader();
        if (_loadTask != null || _scrollViewer is null || IncrementalLoadingTrigger == IncrementalLoadingTrigger.None)
            return;
        if (ItemsSource is not ISupportIncrementalLoading { HasMoreItems: true }) return;
        var horizontal = ItemsPanelRoot is VirtualizingItemsPanel { Vertical: false };
        var length = horizontal ? _scrollViewer.Viewport.Width : _scrollViewer.Viewport.Height;
        var extent = horizontal ? _scrollViewer.Extent.Width : _scrollViewer.Extent.Height;
        var offset = horizontal ? _scrollViewer.Offset.X : _scrollViewer.Offset.Y;
        if (offset + length < extent - Math.Max(0, IncrementalLoadingThreshold) * length)
            return;
        try
        {
            int count = await LoadMoreItemsAsync();
            if (count > 0 && this.IsAttachedToVisualTree()) InvalidateMeasure();
        }
        catch (Exception error)
        {
            IncrementalLoadingFailed?.Invoke(this, error);
        }
    }

    public event EventHandler<Exception>? IncrementalLoadingFailed;

    public Task<int> LoadMoreItemsAsync()
    {
        if (_loadTask != null) return _loadTask;
        if (ItemsSource is not ISupportIncrementalLoading { HasMoreItems: true } loader) return Task.FromResult(0);
        var visible = _scrollViewer is null ? 0 : GetRealizedContainers().Count(item =>
            item.TranslatePoint(default, _scrollViewer) is { } p &&
            p.Y + item.Bounds.Height > 0 && p.Y < _scrollViewer.Viewport.Height &&
            p.X + item.Bounds.Width > 0 && p.X < _scrollViewer.Viewport.Width);
        var size = Math.Max(1, (int)Math.Ceiling(DataFetchSize * (visible == 0 ? 8 : visible)));
        var result = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        _loadTask = result.Task;
        _ = FetchAsync();
        return result.Task;

        async Task FetchAsync()
        {
            try { result.TrySetResult(await loader.LoadMoreItemsAsync(size)); }
            catch (OperationCanceledException ex) { result.TrySetCanceled(ex.CancellationToken); }
            catch (Exception ex) { result.TrySetException(ex); }
            finally { if (_loadTask == result.Task) _loadTask = null; }
        }
    }

    internal void UpdateStickyHeader()
    {
        if (_stickyHeader is null || _stickyHeaderContent is null || _scrollViewer is null)
            return;
        var stickyEnabled = AreStickyGroupHeadersEnabled && ItemsPanelRoot is not VirtualizingItemsPanel { AreStickyGroupHeadersEnabled: false };
        if (!stickyEnabled || GroupStyle is null)
        {
            _stickyHeader.IsVisible = false;
            return;
        }

        if (ItemsPanelRoot is VirtualizingItemsPanel panel)
        {
            UpdateVirtualizedHeader(panel);
            return;
        }
        GroupHeaderListItem? current = null;
        GroupHeaderListItem? next = null;
        var currentY = double.NegativeInfinity;
        var nextY = double.PositiveInfinity;
        foreach (var header in GetRealizedContainers().OfType<GroupHeaderListItem>())
        {
            var origin = header.TranslatePoint(new Point(0, 0), _scrollViewer);
            if (origin is null)
                continue;
            var y = origin.Value.Y;
            if (y <= 0.5 && y > currentY)
            {
                current = header;
                currentY = y;
            }
            else if (y > 0.5 && y < nextY)
            {
                next = header;
                nextY = y;
            }
        }

        if (current is null && ItemsPanelRoot is VirtualizingPanel)
        {
            // A long group can outlive its recycled header container.
            var first = GetRealizedContainers().Select(IndexFromContainer).Where(i => i >= 0).DefaultIfEmpty(-1).Min();
            ListViewGroupHeader? group = null;
            for (var i = first - 1; i >= 0 && group is null; i--) group = Items[i] as ListViewGroupHeader;
            if (group is null)
            {
                _stickyHeader.IsVisible = false;
                return;
            }
            _stickyHeaderContent.Content = HeaderContent(group);
            _stickyHeaderContent.ContentTemplate = GroupStyle.HeaderTemplate;
        }
        else if (current is not null && currentY < -0.5)
        {
            _stickyHeaderContent.Content = current.Content;
            _stickyHeaderContent.ContentTemplate = current.ContentTemplate;
        }
        else
        {
            _stickyHeader.IsVisible = false;
            return;
        }
        _stickyHeader.IsVisible = true;
        var height = current?.Bounds.Height ?? _stickyHeader.Bounds.Height;
        var shift = next is not null && nextY < height ? nextY - height : 0;
        _stickyHeader.RenderTransform = new TranslateTransform(0, Math.Min(0, shift));
    }

    private void UpdateVirtualizedHeader(VirtualizingItemsPanel panel)
    {
        if (_stickyHeader == null || _stickyHeaderContent == null || _scrollViewer == null) return;
        var origin = panel.TranslatePoint(default, _scrollViewer);
        var vertical = panel.Vertical;
        if (origin == null || !panel.TryGetStickySection(out var header, out var bounds, out var next) ||
            header >= Items.Count || Items[header] is not ListViewGroupHeader group ||
            (vertical ? origin.Value.Y + bounds.Top : origin.Value.X + bounds.Left) >= -.5)
        {
            _stickyHeader.IsVisible = false;
            return;
        }

        _stickyHeaderContent.Content = HeaderContent(group);
        _stickyHeaderContent.ContentTemplate = GroupStyle?.HeaderTemplate;
        _stickyHeader.HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left;
        _stickyHeader.VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top;
        _stickyHeader.Width = bounds.Width;
        _stickyHeader.Height = bounds.Height;
        var along = vertical ? origin.Value.Y : origin.Value.X;
        var cross = vertical ? origin.Value.X + bounds.Left : origin.Value.Y + bounds.Top;
        double shift = Math.Min(0, next + along - (vertical ? bounds.Height : bounds.Width));
        var x = vertical ? cross : shift;
        var y = vertical ? shift : cross;
        if (_stickyHeader.RenderTransform is not TranslateTransform transform || transform.X != x || transform.Y != y)
            _stickyHeader.RenderTransform = new TranslateTransform(x, y);
        _stickyHeader.IsVisible = true;
    }

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
    {
        if (item is ListViewGroupHeader)
        {
            recycleKey = typeof(GroupHeaderListItem);
            return true;
        }
        return NeedsContainer<ListViewItem>(item, out recycleKey);
    }

    private object HeaderContent(ListViewGroupHeader header) =>
        GroupStyle?.HeaderTemplate is null ? header.Key ?? header.Group : header.Group;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemsSourceProperty) _loadTask = null;
        if (change.Property == SelectionModeProperty)
        {
            var mode = change.GetNewValue<ListViewSelectionMode>();
            base.SelectionMode = mode switch
            {
                ListViewSelectionMode.Multiple => global::Avalonia.Controls.SelectionMode.Multiple |
                                                  global::Avalonia.Controls.SelectionMode.Toggle,
                ListViewSelectionMode.Extended => global::Avalonia.Controls.SelectionMode.Multiple,
                _ => global::Avalonia.Controls.SelectionMode.Single
            };
            if (mode == ListViewSelectionMode.None) Selection.Clear();
            return;
        }
        if (change.Property == AreStickyGroupHeadersEnabledProperty) UpdateStickyHeader();
        if (change.Property == GroupStyleProperty)
        {
            if (ItemsPanelRoot is VirtualizingItemsPanel panel) panel.ResetLayout();
            UpdateStickyHeader();
        }
        if (change.Property == ItemContainerStyleProperty)
        {
            foreach (var container in GetRealizedContainers().OfType<ListViewItem>().Where(c => c is not GroupItem))
            {
                if (change.OldValue is Style previous) container.Styles.Remove(previous);
                if (ItemContainerStyle is { } style && !container.Styles.Contains(style)) container.Styles.Add(style);
            }
        }
        if (change.Property == ItemTemplateSelectorProperty)
        {
            foreach (var container in GetRealizedContainers().OfType<ListViewItem>().Where(c => c is not GroupItem))
                container.ContentTemplate = ItemTemplateSelector?.SelectTemplate(ItemFromContainer(container), container) ?? ItemTemplate;
        }
    }

    private void OnReorderPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if ((!(CanReorderItems && AllowDrop) && !CanDragItems) || e.GetCurrentPoint(this).Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed)
            return;
        var container = (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true);
        if (container is null or GroupItem || IndexFromContainer(container) < 0)
            return;
        _dragSource = container;
        _dragSourceIndex = IndexFromContainer(container);
        _dragCanReorder = CanReorderItems && AllowDrop;
        _dragOrigin = e.GetPosition(this);
    }

    private void OnReorderPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_dragSource is null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        var position = e.GetPosition(this);
        if (_dragging)
        {
            UpdateDropTarget(position);
            return;
        }
        if (Math.Abs(position.X - _dragOrigin.X) < 4 && Math.Abs(position.Y - _dragOrigin.Y) < 4)
            return;

        var pressedItem = _dragSourceIndex >= 0 && _dragSourceIndex < Items.Count ? Items[_dragSourceIndex] : null;
        var selected = SelectedItems?.Cast<object>().ToList() ?? new List<object>();
        _dragItems = pressedItem is not null && selected.Contains(pressedItem)
            ? selected
            : pressedItem is null ? Array.Empty<object>() : new[] { pressedItem };
        var startArgs = new DragItemsStartingEventArgs(_dragItems);
        (_dragSource as ListViewItem)?.CancelPress();
        if (CanDragItems) DragItemsStarting?.Invoke(this, startArgs);
        if (startArgs.Cancel)
        {
            ClearDragState();
            return;
        }

        if (_dragSource is not ListViewItem source || IndexFromContainer(source) != _dragSourceIndex)
        {
            ClearDragState();
            return;
        }
        source.TemplateSettings.DragItemsCount = _dragItems.Count;
        source.Classes.Add("dragging");
        _dragging = true;
        e.Pointer.Capture(this);
        _savedCursor = Cursor;
        SetCurrentValue(CursorProperty, DragCursor);
        UpdateDropTarget(position);
    }

    private void OnReorderPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_dragging || _dragSource is null)
        {
            ClearDragState();
            return;
        }

        var destination = FindDropTarget(e.GetPosition(this));
        var sourceIndex = _dragSourceIndex;
        var items = _dragItems;
        var canReorder = _dragCanReorder && destination.View == this &&
            IndexFromContainer(_dragSource) == sourceIndex && GroupStyle == null;
        ClearDragState();
        e.Pointer.Capture(null);
        bool moved = false;
        var list = ItemsSource as IList ?? Items;
        if (canReorder && destination.Index >= 0 && destination.Index != sourceIndex &&
            !list.IsReadOnly && !list.IsFixedSize && sourceIndex >= 0 && sourceIndex < list.Count)
        {
            int[] indexes = Selection.IsSelected(sourceIndex) ? Selection.SelectedIndexes.Order().ToArray() : [sourceIndex];
            if (!indexes.Contains(destination.Index))
            {
                Reorder(list, indexes, Math.Min(destination.Index, list.Count - 1));
                moved = true;
                ReorderCompleted?.Invoke(this, EventArgs.Empty);
            }
        }
        if (CanDragItems)
            DragItemsCompleted?.Invoke(this, new(items)
            {
                DropTarget = destination.View, DropIndex = destination.Index, Reordered = moved
            });
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (!ReferenceEquals(e.Source, this) || !_dragging) return;
        var items = _dragItems;
        ClearDragState();
        if (CanDragItems) DragItemsCompleted?.Invoke(this, new(items));
    }

    public bool MoveItem(int sourceIndex, int targetIndex)
    {
        var list = ItemsSource as IList ?? Items;
        if (list is null || list.IsReadOnly || list.IsFixedSize || GroupStyle != null)
            return false;
        if (sourceIndex < 0 || sourceIndex >= list.Count)
            return false;
        if (targetIndex < 0)
            targetIndex = 0;
        if (targetIndex >= list.Count)
            targetIndex = list.Count - 1;
        if (targetIndex == sourceIndex)
            return false;

        Reorder(list, [sourceIndex], targetIndex);
        ReorderCompleted?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private void UpdateDropTarget(Point position)
    {
        var target = FindDropTarget(position).Row;
        if (ReferenceEquals(target, _dropTarget)) return;
        _dropTarget?.Classes.Remove("reorderTarget");
        _dropTarget = target;
        _dropTarget?.Classes.Add("reorderTarget");
    }

    private (ListViewBase? View, ListViewItem? Row, int Index) FindDropTarget(Point position)
    {
        var root = TopLevel.GetTopLevel(this);
        if (root == null || this.TranslatePoint(position, root) is not { } location) return (null, null, -1);
        var visual = root.GetVisualAt(location);
        var view = visual?.FindAncestorOfType<ListViewBase>(includeSelf: true);
        if (view?.AllowDrop != true) return (null, null, -1);
        var row = visual?.FindAncestorOfType<ListViewItem>(includeSelf: true);
        int index = row == null ? -1 : view.IndexFromContainer(row);
        return (view, row, index >= 0 ? index : view.ItemCount);
    }

    private void ClearDragState()
    {
        if (_dropTarget is not null)
            _dropTarget.Classes.Remove("reorderTarget");
        _dropTarget = null;
        _dragSource?.Classes.Remove("dragging");
        if (_dragSource is ListViewItem source) source.TemplateSettings.DragItemsCount = 0;
        _dragSource = null;
        _dragSourceIndex = -1;
        _dragging = false;
        _dragCanReorder = false;
        _dragItems = Array.Empty<object>();
        if (ReferenceEquals(Cursor, DragCursor)) SetCurrentValue(CursorProperty, _savedCursor);
        _savedCursor = null;
    }
}

public class ListView : ListViewBase { }

public class GroupItem : ListViewItem
{
    protected override Type StyleKeyOverride => typeof(ListBoxItem);

    public GroupItem()
    {
        Classes.Add("groupHeader");
        Focusable = false;
        IsHitTestVisible = false;
    }
}

public class GroupHeaderListItem : GroupItem { }
public class ListViewBaseHeaderItem : GroupHeaderListItem { }
public class ListViewHeaderItem : ListViewBaseHeaderItem { }
public class GridViewHeaderItem : ListViewBaseHeaderItem { }

public class GridViewItem : ListViewItem
{
    public override GridViewItemTemplateSettings TemplateSettings { get; } = new();
}

public class GridView : ListView
{
    protected override ListViewItem CreateDefaultItem() => new GridViewItem();

    public GridView()
    {
        ItemsPanel = new FuncTemplate<Panel?>(() => new ItemsWrapGrid { Orientation = global::Avalonia.Layout.Orientation.Horizontal });
    }

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
        => item is ListViewGroupHeader
            ? base.NeedsContainerOverride(item, index, out recycleKey)
            : NeedsContainer<GridViewItem>(item, out recycleKey);
}
