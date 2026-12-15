using System.Diagnostics;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public sealed record ScrollViewerView(double HorizontalOffset, double VerticalOffset, float ZoomFactor);

public sealed class ScrollViewerViewChangingEventArgs(ScrollViewerView next, ScrollViewerView final, bool inertial) : EventArgs
{
    public ScrollViewerView NextView { get; } = next;
    public ScrollViewerView FinalView { get; } = final;
    public bool IsInertial { get; } = inertial;
}

public sealed class ScrollViewerViewChangedEventArgs(bool isIntermediate) : EventArgs
{
    public bool IsIntermediate { get; } = isIntermediate;
}

public partial class ScrollViewer
{
    private sealed record Request(double? X, double? Y, float? Zoom, bool Immediate);
    private Request? _queued;
    private ScrollViewerView? _gestureStart;
    private Point? _zoomCenter;
    private DispatcherTimer? _animation;
    private bool _applying;
    private bool _intermediate;
    private int _generation;
    private ScrollViewerView Current => new(HorizontalOffset, VerticalOffset, ZoomFactor);
    public AvaloniaList<float> ZoomSnapPoints { get; } = new();
    public event EventHandler<ScrollViewerViewChangingEventArgs>? ViewChanging;
    public event EventHandler<ScrollViewerViewChangedEventArgs>? ViewChanged;

    public void ScrollToHorizontalOffset(double offset) => ChangeView(offset, null, null, true);
    public void ScrollToVerticalOffset(double offset) => ChangeView(null, offset, null, true);
    public void ZoomToFactor(float zoomFactor) => ChangeView(null, null, zoomFactor, true);

    public bool ChangeView(double? horizontalOffset, double? verticalOffset, float? zoomFactor) =>
        ChangeView(horizontalOffset, verticalOffset, zoomFactor, false);

    public bool ChangeView(double? horizontalOffset, double? verticalOffset, float? zoomFactor, bool disableAnimation)
    {
        if (horizontalOffset == null && verticalOffset == null && zoomFactor == null ||
            horizontalOffset.HasValue && !double.IsFinite(horizontalOffset.Value) ||
            verticalOffset.HasValue && !double.IsFinite(verticalOffset.Value) ||
            zoomFactor.HasValue && !float.IsFinite(zoomFactor.Value)) return false;

        if (_manipulating && !_applying)
        {
            _host?.StopInteraction();
            EndManipulation();
        }
        var request = new Request(horizontalOffset ?? _queued?.X, verticalOffset ?? _queued?.Y,
            zoomFactor ?? _queued?.Zoom, disableAnimation);
        if (_host == null || ViewportWidth <= 0 || ViewportHeight <= 0 || _applying)
        {
            _queued = request;
            return true;
        }
        var end = ResolveRequest(request);
        if (Current == end && _animation == null && _queued == null) return false;
        CancelTransition();
        _queued = request;
        if (disableAnimation && end.ZoomFactor == ZoomFactor)
            ViewChanging?.Invoke(this, new(end, end, false));
        Dispatcher.UIThread.Post(FlushRequest, DispatcherPriority.Loaded);
        return true;
    }

    private void FlushRequest()
    {
        if (_queued is not { } request || _host is null || _applying || !this.IsAttachedToVisualTree()) return;
        _queued = null;
        var start = Current;
        var end = ResolveRequest(request);
        var generation = _generation;
        if (request.Immediate)
        {
            if (start.ZoomFactor != end.ZoomFactor)
                ViewChanging?.Invoke(this, new(end, end, false));
            if (_generation == generation) Commit(end, false);
            return;
        }
        if (start == end)
        {
            FinishChanges();
            return;
        }
        var clock = Stopwatch.StartNew();
        var timer = _animation = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        timer.Tick += (_, _) =>
        {
            if (generation != _generation) return;
            double t = Math.Min(1, clock.Elapsed.TotalMilliseconds / 250d);
            double amount = 1 - Math.Pow(1 - t, 3);
            var next = t >= 1 ? end : new ScrollViewerView(
                start.HorizontalOffset + (end.HorizontalOffset - start.HorizontalOffset) * amount,
                start.VerticalOffset + (end.VerticalOffset - start.VerticalOffset) * amount,
                (float)(start.ZoomFactor + (end.ZoomFactor - start.ZoomFactor) * amount));
            ViewChanging?.Invoke(this, new(next, end, true));
            if (generation != _generation) return;
            if (t >= 1) CancelTransition();
            Commit(next, t < 1);
        };
        timer.Start();
    }

    private void CancelTransition()
    {
        ++_generation;
        _animation?.Stop();
        _animation = null;
    }

    private void Commit(ScrollViewerView next, bool intermediate)
    {
        if (_host == null) return;
        _applying = true;
        try
        {
            _host.ApplyView(next.HorizontalOffset, next.VerticalOffset,
                next.ZoomFactor == ZoomFactor ? null : next.ZoomFactor);
            Synchronize(intermediate, true);
        }
        finally
        {
            _applying = false;
            if (_queued != null) Dispatcher.UIThread.Post(FlushRequest, DispatcherPriority.Loaded);
        }
    }

    private ScrollViewerView ResolveRequest(Request request, bool interaction = false)
    {
        // Single snap points are relative to the gesture origin, even after inertia.
        var start = interaction ? _gestureStart : null;
        var zoom = Math.Clamp(request.Zoom ?? ZoomFactor, MinZoomFactor, MaxZoomFactor);
        if (request.Zoom != null)
            zoom = (float)Pick(ZoomSnapPoints.Select(z => (double)z), zoom, start?.ZoomFactor ?? ZoomFactor,
                ZoomSnapPointsType, interaction, MinZoomFactor, MaxZoomFactor, zoom * .05);
        if (interaction && _zoomCenter is { } center && zoom != ZoomFactor)
        {
            double ratio = (double)zoom / ZoomFactor;
            request = request with
            {
                X = (HorizontalOffset + center.X) * ratio - center.X,
                Y = (VerticalOffset + center.Y) * ratio - center.Y
            };
        }
        var natural = _surface?.NaturalSize ?? default;
        double x = HorizontalScrollBarVisibility == ScrollBarVisibility.Disabled ? 0 :
            Axis(request.X, start?.HorizontalOffset ?? HorizontalOffset, Orientation.Horizontal, natural.Width, ViewportWidth, zoom, interaction);
        double y = VerticalScrollBarVisibility == ScrollBarVisibility.Disabled ? 0 :
            Axis(request.Y, start?.VerticalOffset ?? VerticalOffset, Orientation.Vertical, natural.Height, ViewportHeight, zoom, interaction);
        return new(x, y, zoom);
    }

    private double Axis(double? requested, double current, Orientation axis, double extent, double viewport,
        float zoom, bool interaction)
    {
        double limit = Math.Max(0, extent * zoom - viewport);
        double offset = Math.Clamp(requested ?? current, 0, limit);
        bool horizontal = axis == Orientation.Horizontal;
        var kind = horizontal ? HorizontalSnapPointsType : VerticalSnapPointsType;
        if (kind == SnapPointsType.None || requested == null || _surface?.Body is not IScrollSnapPointsInfo source)
            return offset;
        var align = horizontal ? HorizontalSnapPointsAlignment : VerticalSnapPointsAlignment;
        double alignment = align switch { SnapPointsAlignment.Center => .5, SnapPointsAlignment.Far => 1, _ => 0 };
        double header = horizontal ? _surface.HeaderSize.X : _surface.HeaderSize.Y;
        double shift = header * zoom - viewport * alignment;
        IEnumerable<double> points;
        if (horizontal ? source.AreHorizontalSnapPointsRegular : source.AreVerticalSnapPointsRegular)
        {
            double distance = source.GetRegularSnapPoints(axis, align, out double origin) * zoom;
            if (!double.IsFinite(distance) || distance <= 0) return offset;
            double first = origin * zoom + shift;
            double targetIndex = Math.Max(0, Math.Floor((offset - first) / distance));
            double index = Math.Max(0, Math.Floor((current - first) / distance));
            points = new[] { targetIndex, targetIndex + 1, index - 1, index, index + 1 }
                .Where(i => i >= 0).Select(i => first + i * distance);
        }
        else points = source.GetIrregularSnapPoints(axis, align).Select(v => v * zoom + shift);
        return Pick(points, offset, current, kind, interaction, 0, limit, 12);
    }

    private static double Pick(IEnumerable<double> points, double value, double current, SnapPointsType kind,
        bool interaction, double min, double max, double tolerance)
    {
        bool optional = kind is SnapPointsType.Optional or SnapPointsType.OptionalSingle;
        if (kind == SnapPointsType.None || optional && !interaction) return value;
        bool single = interaction && kind is SnapPointsType.OptionalSingle or SnapPointsType.MandatorySingle;
        double best = value, distance = double.PositiveInfinity;
        foreach (var point in points)
        {
            if (!double.IsFinite(point)) continue;
            double candidate = Math.Clamp(point, min, max);
            if (single && (value - current) * (candidate - current) <= 0) continue;
            double delta = Math.Abs(candidate - (single ? current : value));
            if (delta >= distance) continue;
            distance = delta;
            best = candidate;
        }
        return optional && Math.Abs(best - value) > tolerance ? value : best;
    }

    internal void ZoomAt(Point center, double factor)
    {
        _zoomCenter = center;
        var offset = new Vector(HorizontalOffset, VerticalOffset);
        var anchor = (offset + (Vector)center) / ZoomFactor;
        var target = anchor * factor - (Vector)center;
        var view = new ScrollViewerView(
            HorizontalScrollBarVisibility == ScrollBarVisibility.Disabled ? 0 :
                Math.Clamp(target.X, 0, Math.Max(0, ExtentWidth * factor / ZoomFactor - ViewportWidth)),
            VerticalScrollBarVisibility == ScrollBarVisibility.Disabled ? 0 :
                Math.Clamp(target.Y, 0, Math.Max(0, ExtentHeight * factor / ZoomFactor - ViewportHeight)),
            (float)factor);
        ViewChanging?.Invoke(this, new(view, view, false));
        Commit(view, true);
    }

    private void OnHostState(object? sender, EventArgs e)
    {
        if (_applying || _host == null) return;
        if (_host.State == ScrollingInteractionState.Interaction)
        {
            CancelTransition();
            _queued = null;
            if (_manipulating) return;
            _gestureStart = Current;
            _zoomCenter = null;
            DirectManipulationStarted?.Invoke(this, EventArgs.Empty);
        }
        else if (_host.State == ScrollingInteractionState.Idle)
        {
            Synchronize();
            if (_manipulating)
            {
                var end = ResolveRequest(new(HorizontalOffset, VerticalOffset, ZoomFactor, true), true);
                if (end != Current)
                {
                    ViewChanging?.Invoke(this, new(end, end, false));
                    Commit(end, false);
                }
            }
            FinishChanges();
            EndManipulation();
        }
    }

    private void EndManipulation()
    {
        if (!_manipulating) return;
        _gestureStart = null;
        _zoomCenter = null;
        DirectManipulationCompleted?.Invoke(this, EventArgs.Empty);
    }

    private void FinishChanges()
    {
        if (!_intermediate) return;
        _intermediate = false;
        ViewChanged?.Invoke(this, new(false));
    }

    private void HostViewChanged(object? sender, ScrollViewViewChangedEventArgs e)
    {
        if (!_applying) Synchronize(e.IsIntermediate);
    }

    private void Synchronize(bool intermediate = false, bool announced = false)
    {
        if (_host is not { } host || _surface == null) return;
        double factor = host.ZoomFactor;
        double x = host.HorizontalOffset, y = host.VerticalOffset;
        bool changed = x != HorizontalOffset || y != VerticalOffset || (float)factor != ZoomFactor;
        if (changed && !announced && ViewChanging is { } changing)
        {
            var next = new ScrollViewerView(x, y, (float)factor);
            changing(this, new(next, next, host.State == ScrollingInteractionState.Inertia));
        }
        ZoomFactor = (float)factor;
        HorizontalOffset = x;
        VerticalOffset = y;
        ExtentWidth = _surface.NaturalSize.Width * factor;
        ExtentHeight = _surface.NaturalSize.Height * factor;
        ViewportWidth = host.Bounds.Width > 0 && host.AllowAutoHide ? host.Bounds.Width : host.ViewportWidth;
        ViewportHeight = host.Bounds.Height > 0 && host.AllowAutoHide ? host.Bounds.Height : host.ViewportHeight;
        ScrollableWidth = Math.Max(0, ExtentWidth - ViewportWidth);
        ScrollableHeight = Math.Max(0, ExtentHeight - ViewportHeight);
        ComputedHorizontalScrollBarVisibility = Bar(HorizontalScrollBarVisibility, ScrollableWidth);
        ComputedVerticalScrollBarVisibility = Bar(VerticalScrollBarVisibility, ScrollableHeight);
        if (changed)
        {
            _intermediate = intermediate;
            ViewChanged?.Invoke(this, new(intermediate));
        }
        else if (announced && !intermediate) FinishChanges();

        static Visibility Bar(ScrollBarVisibility setting, double range) =>
            setting == ScrollBarVisibility.Visible || setting == ScrollBarVisibility.Auto && range > .001
                ? Visibility.Visible : Visibility.Collapsed;
    }
}

