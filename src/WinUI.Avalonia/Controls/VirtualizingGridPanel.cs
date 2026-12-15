using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

using AvaloniaScrollViewer = global::Avalonia.Controls.ScrollViewer;

/// <summary>Realizes the visible lines of a uniform grid, including its configured cache.</summary>
internal sealed class VirtualizingGridPanel(UniformGridLayout layout) : RecyclingPanel
{
    private readonly UniformGridLayout _layout = layout;
    private UniformGridLayout.Metrics _metrics;
    private Size _natural;
    private Size? _naturalConstraint;
    private bool Horizontal => _layout.Orientation == Orientation.Horizontal;

    protected override void OnItemsControlChanged(ItemsControl? oldValue)
    {
        if (oldValue != null) _layout.Invalidated -= LayoutChanged;
        base.OnItemsControlChanged(oldValue);
        if (ItemsControl != null) _layout.Invalidated += LayoutChanged;
    }

    private void LayoutChanged(object? sender, EventArgs args)
    {
        _naturalConstraint = null;
        InvalidateMeasure();
    }

    protected override void OnItemsChanged(IReadOnlyList<object?> items, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset || e.NewStartingIndex == 0 || e.OldStartingIndex == 0)
            _naturalConstraint = null;
        base.OnItemsChanged(items, e);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Items.Count == 0) return default;
        if (_layout.UsesNaturalSize && (_naturalConstraint != availableSize ||
            Cells.TryGetValue(0, out var first) && !first.Element.IsMeasureValid))
        {
            _natural = _layout.MeasureFirst(Realize(0), availableSize);
            _naturalConstraint = availableSize;
        }
        var m = _metrics = _layout.Calculate(availableSize, Items.Count, _natural);
        var start = 0;
        var end = Items.Count;
        var step = m.Depth + m.RowGap;
        var viewport = ViewportBounds;
        if (viewport == null && this.FindAncestorOfType<AvaloniaScrollViewer>() is { } viewer)
        {
            double length = Horizontal ? viewer.Viewport.Height : viewer.Viewport.Width;
            // Before the first arrange, only one line is needed to establish the extent.
            if (length <= 0) length = step;
            viewport = new Rect(0, 0, length, length);
        }
        if (viewport is { } rect && step > 0)
        {
            double origin = Horizontal ? rect.Top : rect.Left;
            double length = Horizontal ? rect.Height : rect.Width;
            double extra = ItemsControl is ItemsRepeater repeater
                ? (Horizontal ? repeater.VerticalCacheLength : repeater.HorizontalCacheLength) / 2 : 0.5;
            if (double.IsFinite(origin) && double.IsFinite(length))
            {
                start = (int)Math.Clamp(Math.Floor((origin - length * extra) / step) * m.Slots, 0, Items.Count);
                end = (int)Math.Clamp(Math.Ceiling((origin + length * (1 + extra)) / step) * m.Slots, start, Items.Count);
            }
        }
        RecycleOutside(start, end);
        var size = Horizontal ? new Size(m.Length, m.Depth) : new Size(m.Depth, m.Length);
        for (int index = start; index < end; index++) Realize(index).Measure(size);
        if (RequestedIndex >= 0 && RequestedIndex < Items.Count) Realize(RequestedIndex).Measure(size);
        return Horizontal ? new Size(m.Required, m.Cross) : new Size(m.Cross, m.Required);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Items.Count == 0) return finalSize;
        _metrics = _layout.Calculate(finalSize, Items.Count, _natural);
        foreach (var (index, cell) in Cells)
            cell.Element.Arrange(_metrics.Cell(index, Horizontal));
        return finalSize;
    }

    internal Rect? GetCellBounds(int index) => _metrics.Slots > 0 && index >= 0 && index < Items.Count
        ? _metrics.Cell(index, Horizontal) : null;

    protected override IInputElement? GetControl(NavigationDirection direction, IInputElement? from, bool wrap)
    {
        if (Items.Count == 0) return null;
        int current = from is Control c ? IndexFromContainer(c) : -1;
        int stride = Math.Max(1, _metrics.Slots);
        int page = Math.Max(1, (int)((Horizontal ? ViewportBounds?.Height : ViewportBounds?.Width) ?? 0) /
            (int)Math.Max(1, _metrics.Depth + _metrics.RowGap)) * stride;
        int next = direction switch
        {
            NavigationDirection.First => 0, NavigationDirection.Last => Items.Count - 1,
            NavigationDirection.Next => current + 1, NavigationDirection.Previous => current - 1,
            NavigationDirection.Down => current + (Horizontal ? stride : 1),
            NavigationDirection.Up => current - (Horizontal ? stride : 1),
            NavigationDirection.Right => current + (Horizontal ? 1 : stride),
            NavigationDirection.Left => current - (Horizontal ? 1 : stride),
            NavigationDirection.PageDown => Math.Min(Items.Count - 1, current + page),
            NavigationDirection.PageUp => Math.Max(0, current - page),
            _ => current
        };
        if (wrap) next = (next % Items.Count + Items.Count) % Items.Count;
        return next == current ? null : ContainerFromIndex(next) ?? ScrollIntoView(next);
    }
}
