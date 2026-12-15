using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

using AvaloniaScrollViewer = global::Avalonia.Controls.ScrollViewer;

public class ItemsRepeaterElementPreparedEventArgs : EventArgs
{
    public ItemsRepeaterElementPreparedEventArgs(Control element, int index)
    {
        Element = element;
        Index = index;
    }

    public Control Element { get; }

    public int Index { get; }
}

public sealed class ItemsRepeaterElementIndexChangedEventArgs(Control element, int oldIndex, int newIndex) : EventArgs
{
    public Control Element { get; } = element;
    public int OldIndex { get; } = oldIndex;
    public int NewIndex { get; } = newIndex;
}

public class ItemsRepeaterElementClearingEventArgs : EventArgs
{
    public ItemsRepeaterElementClearingEventArgs(Control element) => Element = element;

    public Control Element { get; }
}

public class RepeaterPanel : Panel, INavigableContainer
{
    public static readonly StyledProperty<Layout?> LayoutProperty =
        AvaloniaProperty.Register<RepeaterPanel, Layout?>(nameof(Layout));

    public Layout? Layout
    {
        get => GetValue(LayoutProperty);
        set => SetValue(LayoutProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == LayoutProperty)
        {
            if (change.GetOldValue<Layout?>() is { } old)
                old.Invalidated -= OnLayoutInvalidated;
            if (change.GetNewValue<Layout?>() is { } current)
                current.Invalidated += OnLayoutInvalidated;
            InvalidateMeasure();
        }
    }

    private void OnLayoutInvalidated(object? sender, EventArgs e) => InvalidateMeasure();

    public IInputElement? GetControl(NavigationDirection direction,
        IInputElement? from, bool wrap)
    {
        if (Children.Count == 0) return null;
        if (direction == NavigationDirection.First) return Children[0];
        if (direction == NavigationDirection.Last) return Children[^1];
        if (from is not Control origin || !Children.Contains(origin)) return null;
        int index = Children.IndexOf(origin);
        if (direction == NavigationDirection.Next)
            return index + 1 < Children.Count ? Children[index + 1] : wrap ? Children[0] : null;
        if (direction == NavigationDirection.Previous)
            return index > 0 ? Children[index - 1] : wrap ? Children[^1] : null;
        bool vertical = direction is NavigationDirection.Down or NavigationDirection.Up
            or NavigationDirection.PageDown or NavigationDirection.PageUp;
        int sign = direction is NavigationDirection.Up or NavigationDirection.Left
            or NavigationDirection.PageUp ? -1 : 1;
        var center = origin.Bounds.Center;
        var best = double.PositiveInfinity;
        Control? next = null;
        foreach (var candidate in Children)
        {
            if (candidate == origin || !candidate.IsVisible || !candidate.IsEffectivelyEnabled) continue;
            var delta = candidate.Bounds.Center - center;
            double along = sign * (vertical ? delta.Y : delta.X);
            double across = Math.Abs(vertical ? delta.X : delta.Y);
            if (along <= 0 || across > along) continue;
            if (direction is NavigationDirection.PageUp or NavigationDirection.PageDown)
                along = Math.Abs(along - (this.FindAncestorOfType<AvaloniaScrollViewer>()?.Viewport.Height ?? Bounds.Height));
            double score = along + 2 * across;
            if (score >= best) continue;
            best = score;
            next = candidate;
        }
        return next ?? (wrap ? sign > 0 ? Children[0] : Children[^1] : null);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Layout is { } layout)
            return layout.Measure(availableSize, Children);
        var width = 0.0;
        var height = 0.0;
        foreach (var child in Children)
        {
            child.Measure(availableSize);
            width = Math.Max(width, child.DesiredSize.Width);
            height += child.DesiredSize.Height;
        }
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Layout is { } layout)
        {
            layout.Arrange(finalSize, Children);
            return finalSize;
        }
        var y = 0.0;
        foreach (var child in Children)
        {
            child.Arrange(new Rect(0, y, finalSize.Width, child.DesiredSize.Height));
            y += child.DesiredSize.Height;
        }
        return finalSize;
    }
}

public class ItemsRepeater : ItemsControl
{
    private CollectionTransitionTracker? _transitions;

    public static readonly StyledProperty<ItemCollectionTransitionProvider?> ItemTransitionProviderProperty =
        AvaloniaProperty.Register<ItemsRepeater, ItemCollectionTransitionProvider?>(nameof(ItemTransitionProvider));

    public ItemCollectionTransitionProvider? ItemTransitionProvider
    {
        get => GetValue(ItemTransitionProviderProperty);
        set => SetValue(ItemTransitionProviderProperty, value);
    }

    public static readonly StyledProperty<double> HorizontalCacheLengthProperty =
        AvaloniaProperty.Register<ItemsRepeater, double>(nameof(HorizontalCacheLength), 2,
            validate: value => double.IsFinite(value) && value >= 0);
    public static readonly StyledProperty<double> VerticalCacheLengthProperty =
        AvaloniaProperty.Register<ItemsRepeater, double>(nameof(VerticalCacheLength), 2,
            validate: value => double.IsFinite(value) && value >= 0);

    public double HorizontalCacheLength
    {
        get => GetValue(HorizontalCacheLengthProperty);
        set => SetValue(HorizontalCacheLengthProperty, value);
    }

    public double VerticalCacheLength
    {
        get => GetValue(VerticalCacheLengthProperty);
        set => SetValue(VerticalCacheLengthProperty, value);
    }

    public static readonly StyledProperty<Layout?> LayoutProperty =
        AvaloniaProperty.Register<ItemsRepeater, Layout?>(nameof(Layout));

    public static readonly StyledProperty<IDataTemplateSelector?> ItemTemplateSelectorProperty =
        AvaloniaProperty.Register<ItemsRepeater, IDataTemplateSelector?>(nameof(ItemTemplateSelector));

    private readonly RepeaterPanel _panel;
    private Layout? _activeLayout;
    private bool _virtualizing;

    public ItemsRepeater()
    {
        _panel = new RepeaterPanel();
        ItemsSourceView = new ItemsSourceView(this);
        Layout = new StackLayout();
        ContainerIndexChanged += (_, args) =>
            ElementIndexChanged?.Invoke(this, new(args.Container, args.OldIndex, args.NewIndex));
        ContainerPrepared += (_, args) =>
        {
            _anchorOwner?.RegisterAnchorCandidate(args.Container);
            ElementPrepared?.Invoke(this, new ItemsRepeaterElementPreparedEventArgs(args.Container, args.Index));
        };
        ContainerClearing += (_, args) =>
        {
            _anchorOwner?.UnregisterAnchorCandidate(args.Container);
            ElementClearing?.Invoke(this, new ItemsRepeaterElementClearingEventArgs(args.Container));
        };
    }

    private ScrollViewer? _anchorOwner;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        // Never register a nested repeater's items with the outer scrolling surface.
        if (this.GetVisualAncestors().FirstOrDefault(a => a is ItemsRepeater or AvaloniaScrollViewer)
            is not ScrollPresenter { ViewerOwner: { } viewer }) return;
        _anchorOwner = viewer;
        foreach (var element in GetRealizedContainers()) viewer.RegisterAnchorCandidate(element);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_anchorOwner is { } viewer)
        {
            foreach (var element in GetRealizedContainers()) viewer.UnregisterAnchorCandidate(element);
            _anchorOwner = null;
        }
        base.OnDetachedFromVisualTree(e);
    }

    private void AttachLayout(Layout? layout)
    {
        if (_activeLayout is not null)
            _activeLayout.Invalidated -= OnActiveLayoutInvalidated;
        _activeLayout = layout;
        if (_activeLayout is not null)
            _activeLayout.Invalidated += OnActiveLayoutInvalidated;
    }

    private void OnActiveLayoutInvalidated(object? sender, EventArgs e)
    {
        if (Layout is StackLayout)
        {
            UpdateItemsPanel();
            UpdateContainerSpacing();
        }
    }

    private void UpdateItemsPanel()
    {
        if (Layout is StackLayout { IsVirtualizationEnabled: true } stack)
        {
            _virtualizing = true;
            var orientation = stack.Orientation;
            ItemsPanel = new FuncTemplate<Panel?>(() => new ItemsStackPanel
            {
                Orientation = orientation,
            });
        }
        else if (Layout is UniformGridLayout grid && grid.GetType() == typeof(UniformGridLayout))
        {
            _virtualizing = true;
            ItemsPanel = new FuncTemplate<Panel?>(() => new VirtualizingGridPanel(grid));
        }
        else
        {
            _virtualizing = false;
            _panel.Layout = Layout;
            ItemsPanel = new FuncTemplate<Panel?>(() => _panel);
        }
    }

    public Layout? Layout
    {
        get => GetValue(LayoutProperty);
        set => SetValue(LayoutProperty, value);
    }

    public ItemsSourceView ItemsSourceView { get; }

    public IDataTemplateSelector? ItemTemplateSelector
    {
        get => GetValue(ItemTemplateSelectorProperty);
        set => SetValue(ItemTemplateSelectorProperty, value);
    }

    public event EventHandler<ItemsRepeaterElementIndexChangedEventArgs>? ElementIndexChanged;
    public event EventHandler<ItemsRepeaterElementPreparedEventArgs>? ElementPrepared;
    public event EventHandler<ItemsRepeaterElementClearingEventArgs>? ElementClearing;

    public Control? GetOrCreateElement(int index)
    {
        if (index < 0 || index >= ItemCount) return null;
        if (ContainerFromIndex(index) is { } realized) return realized;
        if (!this.IsAttachedToVisualTree()) return null;
        ScrollIntoView(index);
        UpdateLayout();
        return ContainerFromIndex(index);
    }

    public Control? TryGetElement(int index)
    {
        if (index < 0 || index >= ItemCount)
            return null;
        return ContainerFromIndex(index);
    }

    public int GetElementIndex(Control element) => element is ContentPresenter presenter
        ? IndexFromContainer(presenter)
        : IndexFromContainer(element);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemTransitionProviderProperty)
        {
            _transitions?.Dispose();
            _transitions = ItemTransitionProvider == null ? null : new(this, ItemTransitionProvider);
        }
        if (change.Property == HorizontalCacheLengthProperty || change.Property == VerticalCacheLengthProperty)
            ItemsPanelRoot?.InvalidateMeasure();
        if (change.Property == LayoutProperty)
        {
            AttachLayout(Layout);
            UpdateItemsPanel();
            _panel.Layout = _virtualizing ? null : Layout;
            UpdateContainerSpacing();
            _panel.InvalidateMeasure();
        }
    }

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
    {
        recycleKey = typeof(ContentPresenter);
        return item is not ContentPresenter;
    }

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey)
        => new ContentPresenter();

    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        if (container is ContentPresenter presenter)
        {
            presenter.ContentTemplate = ItemTemplateSelector?.SelectTemplate(item, presenter) ?? ItemTemplate;
            ApplySpacing(presenter);
        }
    }

    protected override void ClearContainerForItemOverride(Control container)
    {
        if (container is ContentPresenter presenter)
            presenter.ClearValue(ContentPresenter.ContentTemplateProperty);
        base.ClearContainerForItemOverride(container);
    }

    private void ApplySpacing(ContentPresenter presenter)
    {
        if (_virtualizing && Layout is StackLayout stack && stack.Spacing > 0)
        {
            presenter.Margin = stack.Orientation == Orientation.Vertical
                ? new Thickness(0, 0, 0, stack.Spacing)
                : new Thickness(0, 0, stack.Spacing, 0);
        }
        else
        {
            presenter.Margin = default;
        }
    }

    private void UpdateContainerSpacing()
    {
        foreach (var presenter in GetRealizedContainers().OfType<ContentPresenter>())
            ApplySpacing(presenter);
    }
}
