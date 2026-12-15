using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public sealed class BringIntoViewOptions
{
    public bool AnimationDesired { get; set; }
    public double HorizontalAlignmentRatio { get; set; } = double.NaN;
    public double VerticalAlignmentRatio { get; set; } = double.NaN;
    public double HorizontalOffset { get; set; }
    public double VerticalOffset { get; set; }
    public Rect? TargetRect { get; set; }
}

public class ItemsViewItemInvokedEventArgs : EventArgs
{
    public ItemsViewItemInvokedEventArgs(object? invokedItem, ItemsViewItem? container)
    {
        InvokedItem = invokedItem;
        InvokedItemContainer = container;
    }

    public object? InvokedItem { get; }

    public ItemsViewItem? InvokedItemContainer { get; }
}

public class ItemsViewItem : ItemContainer
{
}

public class ItemsView : ListView
{
    private CollectionTransitionTracker? _transitions;

    public static readonly StyledProperty<ItemCollectionTransitionProvider?> ItemTransitionProviderProperty =
        AvaloniaProperty.Register<ItemsView, ItemCollectionTransitionProvider?>(nameof(ItemTransitionProvider));

    public ItemCollectionTransitionProvider? ItemTransitionProvider
    {
        get => GetValue(ItemTransitionProviderProperty);
        set => SetValue(ItemTransitionProviderProperty, value);
    }

    public static readonly StyledProperty<Layout?> LayoutProperty =
        AvaloniaProperty.Register<ItemsView, Layout?>(nameof(Layout));

    public static readonly StyledProperty<bool> IsItemInvokedEnabledProperty =
        AvaloniaProperty.Register<ItemsView, bool>(nameof(IsItemInvokedEnabled));

    public static readonly StyledProperty<IScrollController?> VerticalScrollControllerProperty =
        AvaloniaProperty.Register<ItemsView, IScrollController?>(nameof(VerticalScrollController));
    public static readonly DirectProperty<ItemsView, int> CurrentItemIndexProperty =
        AvaloniaProperty.RegisterDirect<ItemsView, int>(nameof(CurrentItemIndex), view => view.CurrentItemIndex);

    public IScrollController? VerticalScrollController
    {
        get => GetValue(VerticalScrollControllerProperty);
        set => SetValue(VerticalScrollControllerProperty, value);
    }

    public ScrollView? ScrollView { get; private set; }
    private int _currentItemIndex = -1;
    public int CurrentItemIndex
    {
        get => _currentItemIndex;
        private set => SetAndRaise(CurrentItemIndexProperty, ref _currentItemIndex, value);
    }

    private readonly RepeaterPanel _panel;

    public ItemsView()
    {
        // Explicit alignment requests must survive selection changes queued in the same frame.
        SetCurrentValue(AutoScrollToSelectedItemProperty, false);
        _panel = new RepeaterPanel();
        Layout = new StackLayout();
        GotFocus += (_, e) =>
        {
            if (e.Source is Visual v && v.FindAncestorOfType<ItemContainer>(true) is { } row && IndexFromContainer(row) >= 0)
                CurrentItemIndex = IndexFromContainer(row);
        };
        ContainerIndexChanged += (_, args) =>
        {
            if (args.Container.IsKeyboardFocusWithin) CurrentItemIndex = args.NewIndex;
        };
        Items.CollectionChanged += (_, _) =>
        {
            if (CurrentItemIndex >= ItemCount) CurrentItemIndex = ItemCount - 1;
        };
    }

    protected override void OnApplyTemplate(global::Avalonia.Controls.Primitives.TemplateAppliedEventArgs e)
    {
        if (ScrollView != null) ScrollView.VerticalScrollController = null;
        base.OnApplyTemplate(e);
        ScrollView = e.NameScope.Find<ScrollView>("PART_ScrollViewer");
        if (ScrollView != null) ScrollView.VerticalScrollController = VerticalScrollController;
    }

    public void Select(int itemIndex)
    {
        if (itemIndex < 0 || itemIndex >= ItemCount) throw new ArgumentOutOfRangeException(nameof(itemIndex));
        if (SelectionMode != ListViewSelectionMode.None) Selection.Select(itemIndex);
    }

    public void Deselect(int itemIndex) => Selection.Deselect(itemIndex);
    public bool IsSelected(int itemIndex) => Selection.IsSelected(itemIndex);
    public void DeselectAll() => Selection.Clear();

    public void InvertSelection()
    {
        if (SelectionMode is not (ListViewSelectionMode.Extended or ListViewSelectionMode.Multiple)) return;
        var ranges = SelectedRanges;
        Selection.BeginBatchUpdate();
        try
        {
            Selection.SelectAll();
            foreach (var range in ranges) Selection.DeselectRange(range.FirstIndex, range.LastIndex);
        }
        finally { Selection.EndBatchUpdate(); }
    }

    public bool TryGetItemIndex(double horizontalViewportRatio, double verticalViewportRatio, out int index)
    {
        static bool Legal(double ratio) => double.IsFinite(ratio) && ratio is >= 0 and <= 1;
        index = -1;
        if (ScrollView == null || !Legal(horizontalViewportRatio) || !Legal(verticalViewportRatio)) return false;
        var size = ScrollView.Viewport;
        var point = new Point(size.Width * horizontalViewportRatio, size.Height * verticalViewportRatio);
        double best = double.PositiveInfinity;
        foreach (var item in GetRealizedContainers())
        {
            if (item.TranslatePoint(default, ScrollView) is not { } origin) continue;
            var bounds = new Rect(origin, item.Bounds.Size);
            if (!new Rect(size).Intersects(bounds)) continue;
            var closest = new Point(Math.Clamp(point.X, bounds.Left, bounds.Right), Math.Clamp(point.Y, bounds.Top, bounds.Bottom));
            var distance = ((Vector)(closest - point)).Length;
            if (distance >= best) continue;
            index = IndexFromContainer(item);
            best = distance;
        }
        return index >= 0;
    }

    public void StartBringItemIntoView(int index, BringIntoViewOptions? options = null)
    {
        if (index < 0 || index >= ItemCount) throw new ArgumentOutOfRangeException(nameof(index));
        if (options == null || ScrollView == null)
        {
            ScrollIntoView(index);
            return;
        }
        Visual reference;
        Rect rect;
        if (ItemsPanelRoot is VirtualizingGridPanel grid && grid.GetCellBounds(index) is { } cell)
        {
            reference = grid;
            rect = options.TargetRect is { } sub ? sub.Translate((Vector)cell.Position) : cell;
        }
        else
        {
            if (ContainerFromIndex(index) == null) ScrollIntoView(index);
            if (ContainerFromIndex(index) is not { } element) return;
            reference = element;
            rect = options.TargetRect ?? new Rect(element.Bounds.Size);
        }
        if (reference.TranslatePoint(rect.Position, ScrollView) is not { } point) return;
        static double Delta(double origin, double extent, double size, double ratio) =>
            double.IsNaN(ratio) ? Math.Min(0, origin) + Math.Max(0, origin + extent - size) :
            origin - Math.Clamp(ratio, 0, 1) * (size - extent);
        ScrollView.ScrollBy(
            Delta(point.X, rect.Width, ScrollView.Viewport.Width, options.HorizontalAlignmentRatio) - options.HorizontalOffset,
            Delta(point.Y, rect.Height, ScrollView.Viewport.Height, options.VerticalAlignmentRatio) - options.VerticalOffset,
            new(options.AnimationDesired ? ScrollingAnimationMode.Enabled : ScrollingAnimationMode.Disabled));
    }

    public Layout? Layout
    {
        get => GetValue(LayoutProperty);
        set => SetValue(LayoutProperty, value);
    }

    public bool IsItemInvokedEnabled
    {
        get => GetValue(IsItemInvokedEnabledProperty);
        set => SetValue(IsItemInvokedEnabledProperty, value);
    }

    public event EventHandler<ItemsViewItemInvokedEventArgs>? ItemInvoked;

    protected override ListViewItem CreateDefaultItem() => new ItemsViewItem();

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
        => NeedsContainer<ItemContainer>(item, out recycleKey);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemTransitionProviderProperty)
        {
            _transitions?.Dispose();
            _transitions = ItemTransitionProvider == null ? null : new(this, ItemTransitionProvider);
        }
        if (change.Property == VerticalScrollControllerProperty && ScrollView != null)
            ScrollView.VerticalScrollController = VerticalScrollController;
        if (change.Property != LayoutProperty) return;
        if (change.OldValue is StackLayout previous) previous.Invalidated -= UpdateLayoutPanel;
        if (Layout is StackLayout current) current.Invalidated += UpdateLayoutPanel;
        UpdateLayoutPanel(this, EventArgs.Empty);
    }

    private void UpdateLayoutPanel(object? sender, EventArgs args)
    {
        _panel.Layout = null;
        if (Layout is UniformGridLayout grid && grid.GetType() == typeof(UniformGridLayout))
            ItemsPanel = new FuncTemplate<Panel?>(() => new VirtualizingGridPanel(grid));
        else if (Layout is StackLayout { IsVirtualizationEnabled: true, Spacing: 0 } stack)
            ItemsPanel = new FuncTemplate<Panel?>(() => new ItemsStackPanel { Orientation = stack.Orientation });
        else
        {
            _panel.Layout = Layout;
            ItemsPanel = new FuncTemplate<Panel?>(() => _panel);
        }
    }

    protected override void OnItemActivated(ListViewItem item, int index, int clickCount)
    {
        base.OnItemActivated(item, index, clickCount);
        CurrentItemIndex = index;
        if (item is not ItemContainer container || !IsItemInvokedEnabled ||
            clickCount < 0 || clickCount == 1 && SelectionMode != ListViewSelectionMode.None) return;
        if (container.Invoke(item, clickCount))
            ItemInvoked?.Invoke(this, new ItemsViewItemInvokedEventArgs(ItemFromContainer(item), item as ItemsViewItem));
    }
}
