using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

using AvaloniaScrollViewer = global::Avalonia.Controls.ScrollViewer;

public class BreadcrumbBarItemClickedEventArgs : RoutedEventArgs
{
    public BreadcrumbBarItemClickedEventArgs(int index, object? item)
    {
        Index = index;
        Item = item;
    }

    public int Index { get; }
    public object? Item { get; }
}

public class BreadcrumbBar : ItemsControl
{
    public static readonly RoutedEvent<BreadcrumbBarItemClickedEventArgs> ItemClickedEvent =
        RoutedEvent.Register<BreadcrumbBar, BreadcrumbBarItemClickedEventArgs>(nameof(ItemClicked), RoutingStrategies.Bubble);

    public event EventHandler<BreadcrumbBarItemClickedEventArgs>? ItemClicked
    {
        add => AddHandler(ItemClickedEvent, value);
        remove => RemoveHandler(ItemClickedEvent, value);
    }

    private AvaloniaScrollViewer? _scrollViewer;
    private Button? _ellipsisButton;
    private double _lastWidth = -1;
    private bool _overflowApplied;
    private bool _updatingOverflow;
    private double _fullWidth;

    public BreadcrumbBar()
    {
        ItemsPanel = new FuncTemplate<Panel?>(() => new StackPanel { Orientation = Orientation.Horizontal });
        ContainerPrepared += (_, _) =>
        {
            UpdateLastContainer();
            _overflowApplied = false;
            Dispatcher.UIThread.Post(UpdateOverflow, DispatcherPriority.Loaded);
        };
        ContainerClearing += (_, _) =>
        {
            UpdateLastContainer();
            _overflowApplied = false;
        };
        SizeChanged += OnSizeChanged;
        Items.CollectionChanged += (_, _) =>
        {
            UpdateLastContainer();
            _overflowApplied = false;
            Dispatcher.UIThread.Post(UpdateOverflow, DispatcherPriority.Loaded);
        };
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _scrollViewer = e.NameScope.Find<AvaloniaScrollViewer>("PART_ScrollViewer");
        _ellipsisButton = e.NameScope.Find<Button>("PART_EllipsisButton");
        Dispatcher.UIThread.Post(UpdateOverflow, DispatcherPriority.Loaded);
    }

    private void OnSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (Math.Abs(e.NewSize.Width - _lastWidth) < 0.5)
            return;
        _lastWidth = e.NewSize.Width;
        if (_overflowApplied)
            return;
        _overflowApplied = false;
        SetAllVisible(true);
        if (_ellipsisButton is not null)
            _ellipsisButton.IsVisible = false;
        Dispatcher.UIThread.Post(UpdateOverflow, DispatcherPriority.Loaded);
    }

    private void UpdateOverflow()
    {
        if (_updatingOverflow)
            return;
        _updatingOverflow = true;
        try
        {
            if (_scrollViewer is null || _ellipsisButton is null || ItemCount < 3)
            {
                SetAllVisible(true);
                if (_ellipsisButton is not null)
                    _ellipsisButton.IsVisible = false;
                _overflowApplied = false;
                return;
            }

            if (_overflowApplied)
                return;

            var totalWidth = 0.0;
            for (var i = 0; i < ItemCount; i++)
            {
                if (ContainerFromIndex(i) is BreadcrumbBarItem item && item.IsVisible)
                    totalWidth += item.Bounds.Width;
            }
            if (totalWidth <= 0 || totalWidth <= _scrollViewer.Viewport.Width + 0.5)
            {
                SetAllVisible(true);
                _ellipsisButton.IsVisible = false;
                _overflowApplied = false;
                return;
            }

            _fullWidth = totalWidth;
            _overflowApplied = true;
            for (var i = 0; i < ItemCount; i++)
            {
                if (ContainerFromIndex(i) is BreadcrumbBarItem item)
                    item.IsVisible = i == 0 || i == ItemCount - 1;
            }

            if (ContainerFromIndex(0) is BreadcrumbBarItem first)
            {
                first.Margin = new Thickness(0, 0, 32, 0);
                _ellipsisButton.Margin = new Thickness(first.Bounds.Width + 4, 0, 0, 0);
            }

            _ellipsisButton.IsVisible = true;
            var flyout = new MenuFlyout();
            for (var i = ItemCount - 2; i >= 1; i--)
            {
                if (ContainerFromIndex(i) is not BreadcrumbBarItem item)
                    continue;
                var menuItem = new MenuFlyoutItem { Header = item.Content };
                menuItem.Click += (_, _) => RaiseItemClicked(item);
                flyout.Items.Add(menuItem);
            }
            _ellipsisButton.Flyout = flyout;
        }
        finally
        {
            _updatingOverflow = false;
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (_overflowApplied && availableSize.Width > _fullWidth + 0.5)
        {
            _overflowApplied = false;
            SetAllVisible(true);
            if (_ellipsisButton is not null)
                _ellipsisButton.IsVisible = false;
        }
        return base.MeasureOverride(availableSize);
    }

    private void SetAllVisible(bool visible)
    {
        for (var i = 0; i < ItemCount; i++)
        {
            if (ContainerFromIndex(i) is BreadcrumbBarItem item)
            {
                item.IsVisible = visible;
                if (i == 0)
                    item.Margin = default;
            }
        }
    }

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
    {
        recycleKey = typeof(BreadcrumbBarItem);
        return item is not BreadcrumbBarItem;
    }

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey)
    {
        return new BreadcrumbBarItem();
    }

    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        if (container is BreadcrumbBarItem breadcrumbItem)
        {
            breadcrumbItem.Index = index;
            breadcrumbItem.IsLast = index == ItemCount - 1;
        }
    }

    private void UpdateLastContainer()
    {
        var count = ItemCount;
        for (var i = 0; i < count; i++)
        {
            if (ContainerFromIndex(i) is BreadcrumbBarItem item)
            {
                item.Index = i;
                item.IsLast = i == count - 1;
            }
        }
    }

    internal void RaiseItemClicked(BreadcrumbBarItem item)
    {
        RaiseEvent(new BreadcrumbBarItemClickedEventArgs(item.Index, item.Content) { RoutedEvent = ItemClickedEvent });
    }
}

public class BreadcrumbBarItem : ContentControl
{
    public static readonly StyledProperty<int> IndexProperty =
        AvaloniaProperty.Register<BreadcrumbBarItem, int>(nameof(Index));
    public static readonly StyledProperty<bool> IsLastProperty =
        AvaloniaProperty.Register<BreadcrumbBarItem, bool>(nameof(IsLast));

    private Button? _button;

    public int Index
    {
        get => GetValue(IndexProperty);
        set => SetValue(IndexProperty, value);
    }

    public bool IsLast
    {
        get => GetValue(IsLastProperty);
        set => SetValue(IsLastProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_button is not null)
            _button.Click -= OnButtonClick;
        base.OnApplyTemplate(e);
        _button = e.NameScope.Find<Button>("PART_Button");
        if (_button is not null)
            _button.Click += OnButtonClick;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsLastProperty)
            PseudoClasses.Set(":last", IsLast);
    }

    private void OnButtonClick(object? sender, RoutedEventArgs e)
    {
        if (IsLast)
            return;
        if (ItemsControl.ItemsControlFromItemContainer(this) is BreadcrumbBar bar)
        {
            bar.RaiseItemClicked(this);
            return;
        }

        if (this.FindAncestorOfType<BreadcrumbBar>() is { } owner)
        {
            var outer = this.FindAncestorOfType<BreadcrumbBarItem>();
            if (outer is not null && !ReferenceEquals(outer, this))
                owner.RaiseItemClicked(outer);
        }
    }
}
