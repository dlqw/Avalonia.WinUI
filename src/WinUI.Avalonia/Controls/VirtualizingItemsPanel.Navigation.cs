using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public abstract partial class VirtualizingItemsPanel
{
    private int _anchor = -1;
    private double _inset;
    private bool _restoreScheduled;

    protected override void OnItemsChanged(IReadOnlyList<object?> items, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset || items.Count == 0)
            _anchor = -1;
        else if (this is not ItemsStackPanel { ItemsUpdatingScrollMode: ItemsUpdatingScrollMode.KeepScrollOffset })
        {
            if (_anchor < 0 && !_reset && _firstVisible >= 0 && ViewportBounds is { } viewport)
            {
                _anchor = _firstVisible;
                _inset = LayoutMap.Start(viewport) - LayoutMap.Start(LayoutMap.BoundsAt(_anchor));
            }
            if (_anchor >= 0) _anchor = NewIndex(_anchor, e);
        }

        if (e.Action == NotifyCollectionChangedAction.Add &&
            this is ItemsStackPanel { ItemsUpdatingScrollMode: ItemsUpdatingScrollMode.KeepLastItemInView })
        {
            _anchor = items.Count - 1;
            _inset = double.PositiveInfinity;
        }
        base.OnItemsChanged(items, e);
        ResetLayout();
        if (_anchor < 0 || _restoreScheduled) return;
        _restoreScheduled = true;
        Dispatcher.UIThread.Post(RestoreAnchor, DispatcherPriority.Loaded);
    }

    private void RestoreAnchor()
    {
        _restoreScheduled = false;
        var index = _anchor;
        _anchor = -1;
        if (index < 0 || index >= Items.Count || Viewer is not { } viewer) return;
        UpdateLayout();
        if (_reset || index >= Items.Count) return;
        if (double.IsPositiveInfinity(_inset))
        {
            ScrollIntoView(index);
            return;
        }
        var position = LayoutMap.Start(LayoutMap.BoundsAt(index)) + _inset;
        var offset = viewer.Offset;
        if (ViewportBounds is { } rect) position += (Vertical ? offset.Y : offset.X) - LayoutMap.Start(rect);
        viewer.SetCurrentValue(global::Avalonia.Controls.ScrollViewer.OffsetProperty,
            Vertical ? offset.WithY(position) : offset.WithX(position));
    }

    protected override IInputElement? GetControl(NavigationDirection direction, IInputElement? from, bool wrap)
    {
        if (_reset || Items.Count == 0) return null;
        int current = from is Control element ? IndexFromContainer(element) : -1;
        var stride = LayoutMap.SlotsAt(Math.Max(0, current));
        var length = ViewportBounds is { } viewport ? LayoutMap.Main(viewport.Size) : 0;
        int page = Math.Max(1, (int)(length / LayoutMap.Step)) * stride;
        int next = direction switch
        {
            NavigationDirection.First => 0,
            NavigationDirection.Last => Items.Count - 1,
            NavigationDirection.Next => current + 1,
            NavigationDirection.Previous => current - 1,
            NavigationDirection.Down when Vertical || this is ItemsWrapGrid => current + (Vertical ? stride : 1),
            NavigationDirection.Up when Vertical || this is ItemsWrapGrid => current - (Vertical ? stride : 1),
            NavigationDirection.Right when !Vertical || this is ItemsWrapGrid => current + (Vertical ? 1 : stride),
            NavigationDirection.Left when !Vertical || this is ItemsWrapGrid => current - (Vertical ? 1 : stride),
            NavigationDirection.PageDown => Math.Min(Items.Count - 1, current + page),
            NavigationDirection.PageUp => Math.Max(0, current - page),
            _ => current
        };
        int step = direction == NavigationDirection.First || next > current ? 1 : -1;
        for (var count = 0; count < Items.Count; count++, next += step)
        {
            if (wrap) next = (next % Items.Count + Items.Count) % Items.Count;
            if (next < 0 || next >= Items.Count) return null;
            if (Items[next] is ListViewGroupHeader) continue;
            return next == current ? null : ContainerFromIndex(next) ?? ScrollIntoView(next);
        }
        return null;
    }

    private Size MeasureStandalone(Size available)
    {
        foreach (var child in Children)
        {
            var constraint = this is ItemsWrapGrid ? Size.Infinity :
                Vertical ? new Size(available.Width, double.PositiveInfinity) :
                new Size(double.PositiveInfinity, available.Height);
            child.Measure(constraint);
        }
        return LayoutStandalone(available, false);
    }

    private Size ArrangeStandalone(Size finalSize)
    {
        LayoutStandalone(finalSize, true);
        return finalSize;
    }

    private Size LayoutStandalone(Size size, bool arrange)
    {
        var grid = this as ItemsWrapGrid;
        double limit = Vertical ? size.Width : size.Height;
        double along = 0, across = 0, depth = 0, width = 0;
        int slots = 0;
        foreach (var child in Children)
        {
            double w = grid != null && double.IsFinite(grid.ItemWidth) ? grid.ItemWidth : child.DesiredSize.Width;
            double h = grid != null && double.IsFinite(grid.ItemHeight) ? grid.ItemHeight : child.DesiredSize.Height;
            var span = Vertical ? w : h;
            var max = grid?.MaximumRowsOrColumns ?? 1;
            if (slots > 0 && (max > 0 && slots >= max || across + span > limit + .001))
            {
                along += depth;
                across = depth = slots = 0;
            }
            if (arrange)
                child.Arrange(Vertical ? new Rect(across, along, grid == null ? limit : w, h)
                    : new Rect(along, across, w, grid == null ? limit : h));
            depth = Math.Max(depth, Vertical ? h : w);
            across += span;
            width = Math.Max(width, across);
            slots++;
        }
        if (grid != null && double.IsFinite(limit)) width = limit;
        return Vertical ? new Size(width, along + depth) : new Size(along + depth, width);
    }
}
