using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvScrollViewer = Avalonia.Controls.ScrollViewer;

namespace WinUI.Avalonia.Controls;

/// <summary>Maps viewport coordinates to item positions, independently of container lifetime.</summary>
public abstract partial class VirtualizingItemsPanel : RecyclingPanel
{
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<VirtualizingItemsPanel, Orientation>(nameof(Orientation), Orientation.Vertical);
    public static readonly StyledProperty<double> CacheLengthProperty =
        AvaloniaProperty.Register<VirtualizingItemsPanel, double>(nameof(CacheLength), 4,
            validate: value => double.IsFinite(value) && value >= 0);
    public static readonly StyledProperty<bool> AreStickyGroupHeadersEnabledProperty =
        AvaloniaProperty.Register<VirtualizingItemsPanel, bool>(nameof(AreStickyGroupHeadersEnabled), true);
    public static readonly StyledProperty<GroupHeaderPlacement> GroupHeaderPlacementProperty =
        AvaloniaProperty.Register<VirtualizingItemsPanel, GroupHeaderPlacement>(nameof(GroupHeaderPlacement));
    public static readonly StyledProperty<Thickness> GroupPaddingProperty =
        AvaloniaProperty.Register<VirtualizingItemsPanel, Thickness>(nameof(GroupPadding));

    public static readonly DirectProperty<VirtualizingItemsPanel, int> FirstCacheIndexProperty =
        AvaloniaProperty.RegisterDirect<VirtualizingItemsPanel, int>(nameof(FirstCacheIndex), p => p.FirstCacheIndex, unsetValue: -1);
    public static readonly DirectProperty<VirtualizingItemsPanel, int> LastCacheIndexProperty =
        AvaloniaProperty.RegisterDirect<VirtualizingItemsPanel, int>(nameof(LastCacheIndex), p => p.LastCacheIndex, unsetValue: -1);
    public static readonly DirectProperty<VirtualizingItemsPanel, int> FirstVisibleIndexProperty =
        AvaloniaProperty.RegisterDirect<VirtualizingItemsPanel, int>(nameof(FirstVisibleIndex), p => p.FirstVisibleIndex, unsetValue: -1);
    public static readonly DirectProperty<VirtualizingItemsPanel, int> LastVisibleIndexProperty =
        AvaloniaProperty.RegisterDirect<VirtualizingItemsPanel, int>(nameof(LastVisibleIndex), p => p.LastVisibleIndex, unsetValue: -1);
    public static readonly DirectProperty<VirtualizingItemsPanel, PanelScrollingDirection> ScrollingDirectionProperty =
        AvaloniaProperty.RegisterDirect<VirtualizingItemsPanel, PanelScrollingDirection>(nameof(ScrollingDirection), p => p.ScrollingDirection);

    private int _firstCache = -1, _lastCache = -1, _firstVisible = -1, _lastVisible = -1;
    private PanelScrollingDirection _direction;
    private DispatcherTimer? _settleTimer;
    private bool _reset = true;
    private bool _cacheReady, _cachePending;
    private double _breadth;
    private Size _itemSize;
    private readonly List<int> _headers = [];
    private protected PanelItemLayout LayoutMap { get; } = new();

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public double CacheLength
    {
        get => GetValue(CacheLengthProperty);
        set => SetValue(CacheLengthProperty, value);
    }

    public bool AreStickyGroupHeadersEnabled
    {
        get => GetValue(AreStickyGroupHeadersEnabledProperty);
        set => SetValue(AreStickyGroupHeadersEnabledProperty, value);
    }

    public GroupHeaderPlacement GroupHeaderPlacement
    {
        get => GetValue(GroupHeaderPlacementProperty);
        set => SetValue(GroupHeaderPlacementProperty, value);
    }

    public Thickness GroupPadding
    {
        get => GetValue(GroupPaddingProperty);
        set => SetValue(GroupPaddingProperty, value);
    }

    public int FirstCacheIndex => _firstCache;
    public int LastCacheIndex => _lastCache;
    public int FirstVisibleIndex => _firstVisible;
    public int LastVisibleIndex => _lastVisible;
    public PanelScrollingDirection ScrollingDirection => _direction;
    internal bool Vertical => this is ItemsWrapGrid ? Orientation == Orientation.Horizontal : Orientation == Orientation.Vertical;
    private protected AvScrollViewer? Viewer => this.FindAncestorOfType<AvScrollViewer>();

    internal void ResetLayout()
    {
        _reset = true;
        InvalidateMeasure();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var property = change.Property;
        if (property == OrientationProperty || property == GroupHeaderPlacementProperty || property == GroupPaddingProperty)
            ResetLayout();
        if (property == CacheLengthProperty) InvalidateMeasure();
        if (property == AreStickyGroupHeadersEnabledProperty && ItemsControl is ListViewBase list) list.UpdateStickyHeader();
    }

    protected override void OnItemsControlChanged(ItemsControl? oldValue)
    {
        base.OnItemsControlChanged(oldValue);
        _cacheReady = false;
        UpdateRanges(0, 0, 0, 0);
        ResetLayout();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopScrolling();
        base.OnDetachedFromVisualTree(e);
    }

    private void StopScrolling()
    {
        _settleTimer?.Stop();
        SetAndRaise(ScrollingDirectionProperty, ref _direction, PanelScrollingDirection.None);
    }

    private protected override void OnViewportChanged(Rect? previous, Rect current)
    {
        if (previous is not { } old || old.Size == default) return;
        double delta = Vertical ? current.Y - old.Y : current.X - old.X;
        if (Math.Abs(delta) < .001) return;
        SetAndRaise(ScrollingDirectionProperty, ref _direction,
            delta > 0 ? PanelScrollingDirection.Forward : PanelScrollingDirection.Backward);
        if (_settleTimer == null)
        {
            _settleTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
            _settleTimer.Tick += (_, _) => StopScrolling();
        }
        _settleTimer.Stop();
        _settleTimer.Start();
    }

    private void UpdateRanges(int start, int end, int first, int last)
    {
        SetAndRaise(FirstCacheIndexProperty, ref _firstCache, start < end ? start : -1);
        SetAndRaise(LastCacheIndexProperty, ref _lastCache, start < end ? end - 1 : -1);
        SetAndRaise(FirstVisibleIndexProperty, ref _firstVisible, first < last ? first : -1);
        SetAndRaise(LastVisibleIndexProperty, ref _lastVisible, first < last ? last - 1 : -1);
    }

    private void InitializeLayout(double breadth)
    {
        _reset = false;
        _breadth = breadth;
        _headers.Clear();
        if (ItemsControl is ListViewBase { GroupStyle: not null } || Items[0] is ListViewGroupHeader)
            for (var i = 0; i < Items.Count; i++)
                if (Items[i] is ListViewGroupHeader) _headers.Add(i);

        LayoutMap.Reset(Items.Count, _headers, Vertical, this is not ItemsWrapGrid);
        int sample = 0;
        while (sample < Items.Count && Items[sample] is ListViewGroupHeader) sample++;
        var grid = this as ItemsWrapGrid;
        double width = grid?.ItemWidth ?? double.NaN;
        double height = grid?.ItemHeight ?? double.NaN;
        if (double.IsNaN(width) || double.IsNaN(height))
        {
            var first = Realize(Math.Min(sample, Items.Count - 1));
            var size = LayoutMap.SizeOf(double.PositiveInfinity, breadth);
            if (grid != null) size = new(double.IsNaN(width) ? double.PositiveInfinity : width,
                double.IsNaN(height) ? double.PositiveInfinity : height);
            first.Measure(size);
            if (double.IsNaN(width)) width = first.DesiredSize.Width;
            if (double.IsNaN(height)) height = first.DesiredSize.Height;
        }
        _itemSize = new Size(Math.Max(1, width), Math.Max(1, height));
    }

    private double ConfigureLayout()
    {
        var grid = this as ItemsWrapGrid;
        var limit = grid?.MaximumRowsOrColumns ?? 1;
        var available = _breadth;
        if (!double.IsFinite(available))
        {
            int slots = limit > 0 ? Math.Min(Items.Count, limit) : Items.Count;
            available = LayoutMap.Cross(_itemSize) * slots;
        }
        LayoutMap.Configure(available, _itemSize, limit, GroupPadding, GroupHeaderPlacement);
        return available;
    }

    private (double Start, double Length) WindowRange(Size available)
    {
        if (ViewportBounds is { } viewport && double.IsFinite(LayoutMap.Main(viewport.Size)))
            return (LayoutMap.Start(viewport), LayoutMap.Main(viewport.Size));
        if (Viewer is { } viewer)
        {
            var length = LayoutMap.Main(viewer.Viewport);
            return (Vertical ? viewer.Offset.Y : viewer.Offset.X, length > 0 ? length : LayoutMap.Step);
        }
        return (0, Math.Min(LayoutMap.Length, LayoutMap.Main(available)));
    }

    private double EffectiveCacheLength => ItemsControl is ItemsRepeater repeater
        ? (Vertical ? repeater.VerticalCacheLength : repeater.HorizontalCacheLength)
        : CacheLength;

    private void ScheduleCache()
    {
        if (_cacheReady || _cachePending || EffectiveCacheLength <= 0 || ViewportBounds == null) return;
        _cachePending = true;
        Dispatcher.UIThread.Post(() =>
        {
            _cachePending = false;
            if (ItemsControl == null || !this.IsAttachedToVisualTree()) return;
            _cacheReady = true;
            InvalidateMeasure();
            // Prepare cached rows before the owner's deferred content phases run.
            UpdateLayout();
        }, DispatcherPriority.Loaded);
    }

    private bool MeasureItem(int index, double available)
    {
        var element = Realize(index);
        Size constraint;
        if (Items[index] is ListViewGroupHeader)
        {
            var inline = Vertical == (GroupHeaderPlacement == GroupHeaderPlacement.Top);
            var padding = Vertical ? GroupPadding.Left + GroupPadding.Right : GroupPadding.Top + GroupPadding.Bottom;
            constraint = inline ? LayoutMap.SizeOf(double.PositiveInfinity, Math.Max(0, available - padding)) : Size.Infinity;
        }
        else if (this is ItemsWrapGrid) constraint = _itemSize;
        else constraint = LayoutMap.SizeOf(double.PositiveInfinity,
            double.IsFinite(_breadth) ? LayoutMap.BreadthAt(index) : _breadth);
        element.Measure(constraint);
        return LayoutMap.Record(index, element.DesiredSize);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (ItemsControl == null) return MeasureStandalone(availableSize);
        if (Items.Count == 0)
        {
            LayoutMap.Reset(0, Array.Empty<int>(), Vertical, this is not ItemsWrapGrid);
            RecycleOutside(0, 0);
            UpdateRanges(0, 0, 0, 0);
            return default;
        }
        var breadth = Vertical ? availableSize.Width : availableSize.Height;
        if (_reset || breadth != _breadth) InitializeLayout(breadth);
        var available = ConfigureLayout();
        var (start, length) = WindowRange(availableSize);
        ScheduleCache();
        var extra = _cacheReady ? EffectiveCacheLength * length * .5 : 0;
        (int First, int End) CacheRange()
        {
            // At an edge, spend the unused half of the buffer on the other side.
            // A clipped viewport never creates rows beyond the collection.
            var capacity = length + extra * 2;
            var low = Math.Clamp(start - extra, 0, Math.Max(0, LayoutMap.Length - capacity));
            return LayoutMap.Range(low, low + capacity);
        }
        var range = CacheRange();
        // Measure visible items first. If the first measured row differed from the estimate,
        // cover any additional rows exposed by the updated positions before arranging.
        var initialRange = range;
        RecycleOutside(range.First, range.End);
        var visible = LayoutMap.Range(start, start + length);
        for (var i = visible.First; i < visible.End; i++) Realize(i);
        while (true)
        {
            bool changed = false;
            for (int index = range.First; index < range.End; index++)
                changed |= MeasureItem(index, available);
            if (RequestedIndex >= 0 && RequestedIndex < Items.Count &&
                (RequestedIndex < range.First || RequestedIndex >= range.End))
                changed |= MeasureItem(RequestedIndex, available);
            if (!changed) break;
            ConfigureLayout();
            var next = CacheRange();
            if (next == range) break;
            range = next;
        }
        if (range != initialRange) RecycleOutside(range.First, range.End);
        visible = LayoutMap.Range(start, start + length);
        UpdateRanges(range.First, range.End, visible.First, visible.End);
        if (this is not ItemsWrapGrid)
        {
            // An off-screen auto-sized panel still needs a nonzero cross-axis extent.
            // Otherwise the effective viewport stays empty when the panel scrolls back in.
            var max = Cells.Values.Select(cell => LayoutMap.Cross(cell.Element.DesiredSize))
                .DefaultIfEmpty(LayoutMap.Cross(_itemSize)).Max();
            available = double.IsFinite(_breadth) ? Math.Min(max, _breadth) : max;
        }
        return LayoutMap.SizeOf(LayoutMap.Length, available);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (ItemsControl == null) return ArrangeStandalone(finalSize);
        if (Items.Count == 0)
        {
            OnLayoutReady();
            return finalSize;
        }
        if (_reset) return finalSize;
        LayoutMap.Configure(LayoutMap.Cross(finalSize), _itemSize, (this as ItemsWrapGrid)?.MaximumRowsOrColumns ?? 1,
            GroupPadding, GroupHeaderPlacement);
        foreach (var (index, cell) in Cells)
            cell.Element.Arrange(LayoutMap.BoundsAt(index));
        OnLayoutReady();
        return finalSize;
    }

    private protected virtual void OnLayoutReady()
    {
        if (ItemsControl is ListViewBase { GroupStyle: not null } list) list.UpdateStickyHeader();
    }

    internal bool TryGetStickySection(out int header, out Rect bounds, out double next)
    {
        header = -1;
        bounds = default;
        next = double.PositiveInfinity;
        if (_reset || _firstVisible < 0 || _firstVisible >= Items.Count || _headers.Count == 0) return false;
        header = LayoutMap.HeaderAt(_firstVisible);
        if (header < 0) return false;
        bounds = LayoutMap.BoundsAt(header);
        int position = _headers.BinarySearch(header);
        if (position >= 0 && position + 1 < _headers.Count)
            next = LayoutMap.Start(LayoutMap.BoundsAt(_headers[position + 1]));
        return true;
    }
}
