using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public sealed class ScrollingAnchorRequestedEventArgs(IReadOnlyList<Control> candidates) : EventArgs
{
    public IReadOnlyList<Control> AnchorCandidates { get; } = candidates;
    public Control? AnchorElement { get; set; }
}

public sealed class ScrollingBringingIntoViewEventArgs(
    RequestBringIntoViewEventArgs request, int id, Vector target) : EventArgs
{
    public RequestBringIntoViewEventArgs RequestEventArgs { get; } = request;
    public int CorrelationId { get; } = id;
    public double TargetHorizontalOffset { get; } = target.X;
    public double TargetVerticalOffset { get; } = target.Y;
    public ScrollingSnapPointsMode SnapPointsMode { get; set; } = ScrollingSnapPointsMode.Ignore;
    public bool Cancel { get; set; }
}

public partial class ScrollPresenter : IScrollAnchorProvider
{
    private readonly HashSet<Control> _candidates = [];
    private Control? _bringHost;
    private Control? _anchor;
    private Point _anchorPoint;
    private Vector _lastOffset;
    private double _lastZoom;

    public event EventHandler<ScrollingAnchorRequestedEventArgs>? AnchorRequested;
    public event EventHandler<ScrollingBringingIntoViewEventArgs>? BringingIntoView;
    public new Control? CurrentAnchor => _anchor;

    public new void RegisterAnchorCandidate(Control element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (_candidates.Add(element)) InvalidateArrange();
    }

    public new void UnregisterAnchorCandidate(Control element)
    {
        _candidates.Remove(element);
        if (_anchor == element) ResetAnchor();
    }

    internal void ResetAnchor()
    {
        _anchor = null;
        ViewerOwner?.RepeaterHost?.UpdateAnchor(null);
        InvalidateArrange();
    }

    private void ChangeBringHost(Control? host)
    {
        if (_bringHost != null) _bringHost.RemoveHandler(RequestBringIntoViewEvent, HandleBring);
        _bringHost = host;
        if (_bringHost != null) _bringHost.AddHandler(RequestBringIntoViewEvent, HandleBring);
    }

    private void HandleBring(object? sender, RequestBringIntoViewEventArgs e)
    {
        if (BringingIntoView == null || e.Handled || e.TargetObject is not { } visual ||
            visual.TranslatePoint(e.TargetRect.TopLeft, this) is not { } origin) return;
        static double Shift(double start, double end, double viewport) =>
            start < 0 ? start : end > viewport ? Math.Min(start, end - viewport) : 0;
        var delta = new Vector(Shift(origin.X, origin.X + e.TargetRect.Width * ZoomFactor, ViewportWidth),
            Shift(origin.Y, origin.Y + e.TargetRect.Height * ZoomFactor, ViewportHeight));
        var target = Resolve(Offset + delta / ZoomFactor, false);
        int id = NextId();
        var args = new ScrollingBringingIntoViewEventArgs(e, id, target * ZoomFactor);
        BringingIntoView(this, args);
        e.Handled = true;
        if (!args.Cancel)
            Move(target, args.SnapPointsMode != ScrollingSnapPointsMode.Ignore,
                ScrollViewAnimationMode.Teleportation, id: id);
    }

    // Anchor the arranged slot, not the transient RenderTransform used when rows
    // animate in or move. The parent's transform still accounts for scrolling and zoom.
    private Point? LayoutPoint(Control control, double x, double y)
    {
        if (!control.IsEffectivelyVisible || !this.IsVisualAncestorOf(control)) return null;
        var bounds = control.Bounds;
        return control.GetVisualParent()?.TranslatePoint(
            new Point(bounds.X + bounds.Width * x, bounds.Y + bounds.Height * y), this);
    }

    private Point? AnchorPoint(Control control) => LayoutPoint(control, HorizontalAnchorRatio, VerticalAnchorRatio);

    // Measure the anchor after the child has arranged. Comparing against the previous
    // screen position also handles prepends in panels that only re-arrange their children.
    private void OnContentLayout(object? sender, EventArgs args)
    {
        if (_candidates.Count == 0 && AnchorRequested == null) return;
        if (_anchor != null && _lastZoom == ZoomFactor && Offset == _lastOffset && _motion == null &&
            AnchorPoint(_anchor) is { } current)
        {
            var delta = (Vector)(current - _anchorPoint) / ZoomFactor;
            if (delta.Length > .01)
            {
                var corrected = Resolve(Offset + delta, false);
                if (corrected != Offset)
                {
                    // The next layout establishes a new baseline after pixel rounding.
                    // Reapplying the residual would repeatedly invalidate the same slot.
                    SetCurrentValue(OffsetProperty, corrected);
                    return;
                }
            }
        }

        _lastOffset = Offset;
        _lastZoom = ZoomFactor;
        var visible = new Rect(0, 0, ViewportWidth, ViewportHeight);
        var focus = new Point(ViewportWidth * HorizontalAnchorRatio, ViewportHeight * VerticalAnchorRatio);
        var nearest = _candidates.Where(c => c.IsEffectivelyVisible &&
                LayoutPoint(c, 0, 0) is { } p &&
                visible.Intersects(new Rect(p, c.Bounds.Size * ZoomFactor)))
            .OrderBy(c => AnchorPoint(c) is { } pt ? ((Vector)(pt - focus)).Length : double.MaxValue)
            .ToArray();
        var request = new ScrollingAnchorRequestedEventArgs(nearest);
        AnchorRequested?.Invoke(this, request);
        _anchor = request.AnchorElement ?? nearest.FirstOrDefault();
        if (_anchor != null && AnchorPoint(_anchor) is { } point) _anchorPoint = point;
        else _anchor = null;
        ViewerOwner?.RepeaterHost?.UpdateAnchor(_anchor);
    }
}

