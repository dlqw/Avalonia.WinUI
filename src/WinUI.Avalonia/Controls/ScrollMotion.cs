using System.Diagnostics;
using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Collections;
using Avalonia.Input;
using Avalonia.Threading;

namespace WinUI.Avalonia.Controls;

public partial class ScrollPresenter
{
    public static readonly DirectProperty<ScrollPresenter, ScrollingInteractionState> StateProperty =
        AvaloniaProperty.RegisterDirect<ScrollPresenter, ScrollingInteractionState>(nameof(State), owner => owner.State);
    private ScrollingInteractionState _state;
    private DispatcherTimer? _settleTimer;
    private Motion? _motion;
    private int _lastId;

    public ScrollingInteractionState State => _state;
    public double HorizontalOffset => Offset.X * ZoomFactor;
    public double VerticalOffset => Offset.Y * ZoomFactor;
    public double ExtentWidth => Extent.Width;
    public double ExtentHeight => Extent.Height;
    public double ViewportWidth => Viewport.Width * ZoomFactor;
    public double ViewportHeight => Viewport.Height * ZoomFactor;
    public double ScrollableWidth => Math.Max(0, (Extent.Width - Viewport.Width) * ZoomFactor);
    public double ScrollableHeight => Math.Max(0, (Extent.Height - Viewport.Height) * ZoomFactor);
    public AvaloniaList<ScrollSnapPointBase> HorizontalSnapPoints { get; } = new();
    public AvaloniaList<ScrollSnapPointBase> VerticalSnapPoints { get; } = new();
    public AvaloniaList<ZoomSnapPointBase> ZoomSnapPoints { get; } = new();

    public event EventHandler? ExtentChanged;
    public event EventHandler? StateChanged;
    public event EventHandler<ScrollingScrollCompletedEventArgs>? ScrollCompleted;
    public event EventHandler<ScrollingZoomCompletedEventArgs>? ZoomCompleted;
    public event EventHandler<ScrollingScrollAnimationStartingEventArgs>? ScrollAnimationStarting;
    public event EventHandler<ScrollingZoomAnimationStartingEventArgs>? ZoomAnimationStarting;

    private sealed class Motion(int id, bool zoom)
    {
        internal int Id { get; } = id;
        internal bool Zoom { get; } = zoom;
        internal DispatcherTimer? Timer { get; set; }
        internal TaskCompletionSource Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private void SetState(ScrollingInteractionState state)
    {
        if (SetAndRaise(StateProperty, ref _state, state))
            StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private int NextId() => _lastId = _lastId == int.MaxValue ? 1 : _lastId + 1;

    private Motion Begin(bool zoom, int? id = null)
    {
        _settleTimer?.Stop();
        if (_motion != null) StopAnimation();
        return _motion = new Motion(id ?? NextId(), zoom);
    }

    private void StopAnimation()
    {
        _settleTimer?.Stop();
        var motion = _motion;
        _motion = null;
        motion?.Timer?.Stop();
        motion?.Completion.TrySetResult();
        SetState(ScrollingInteractionState.Idle);
        if (motion == null) return;
        // Completion must be delivered after the caller receives the correlation ID.
        Dispatcher.UIThread.Post(() =>
        {
            if (motion.Zoom) ZoomCompleted?.Invoke(this, new(motion.Id));
            else ScrollCompleted?.Invoke(this, new(motion.Id));
        });
    }

    private void Animate(Motion motion, ScrollingAnimationStartingEventArgs args, Action<double> apply,
        ScrollingInteractionState state = ScrollingInteractionState.Animation)
    {
        if (_motion != motion) return;
        if (args.Duration <= TimeSpan.Zero)
        {
            apply(1);
            if (_motion == motion) StopAnimation();
            return;
        }
        SetState(state);
        if (_motion != motion) return;
        var clock = Stopwatch.StartNew();
        motion.Timer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, (_, _) =>
        {
            if (_motion != motion) return;
            double progress = Math.Min(1, clock.Elapsed.TotalMilliseconds / args.Duration.TotalMilliseconds);
            apply(progress >= 1 ? 1 : args.Easing.Ease(progress));
            if (_motion == motion && progress >= 1) StopAnimation();
        });
        motion.Timer.Start();
    }

    private static double Snap(IEnumerable<SnapPointBase> points, double value, double viewport, double min, double max)
    {
        double best = Math.Clamp(SnapPointBase.Finite(value, nameof(value)), min, max);
        double distance = double.PositiveInfinity;
        foreach (var point in points)
        {
            var candidate = Math.Clamp(point.Nearest(value, viewport), min, max);
            double delta = Math.Abs(candidate - value);
            if (delta >= distance) continue;
            best = candidate;
            distance = delta;
        }
        return best;
    }

    private Vector Resolve(Vector target, bool snap) => new(
        Snap(snap ? HorizontalSnapPoints : [], target.X, Viewport.Width, 0, Math.Max(0, Extent.Width - Viewport.Width)),
        Snap(snap ? VerticalSnapPoints : [], target.Y, Viewport.Height, 0, Math.Max(0, Extent.Height - Viewport.Height)));

    public int ScrollTo(double horizontalOffset, double verticalOffset, ScrollingScrollOptions? options = null) =>
        Move(new Vector(horizontalOffset, verticalOffset) / ZoomFactor, options?.SnapPointsMode != ScrollingSnapPointsMode.Ignore,
            options?.AnimationMode == ScrollingAnimationMode.Disabled ? ScrollViewAnimationMode.Teleportation : ScrollViewAnimationMode.Smooth).Id;

    public int ScrollBy(double horizontalOffsetDelta, double verticalOffsetDelta, ScrollingScrollOptions? options = null) =>
        ScrollTo(HorizontalOffset + horizontalOffsetDelta, VerticalOffset + verticalOffsetDelta, options);

    public Task ScrollToAsync(double horizontalOffset, double verticalOffset, TimeSpan duration) =>
        ScrollToAsync(horizontalOffset, verticalOffset, ScrollViewAnimationMode.Smooth, duration);

    public Task ScrollToAsync(double horizontalOffset, double verticalOffset,
        ScrollViewAnimationMode animation = ScrollViewAnimationMode.Smooth, TimeSpan? duration = null) =>
        Move(new Vector(horizontalOffset, verticalOffset) / ZoomFactor, true, animation, duration).Completion.Task;

    public Task ScrollByAsync(double horizontalDelta, double verticalDelta, TimeSpan duration) =>
        ScrollByAsync(horizontalDelta, verticalDelta, ScrollViewAnimationMode.Smooth, duration);

    public Task ScrollByAsync(double horizontalDelta, double verticalDelta,
        ScrollViewAnimationMode animation = ScrollViewAnimationMode.Smooth, TimeSpan? duration = null) =>
        ScrollToAsync(HorizontalOffset + horizontalDelta, VerticalOffset + verticalDelta, animation, duration);

    private Motion Move(Vector target, bool snap, ScrollViewAnimationMode animation, TimeSpan? duration = null,
        bool inertia = false, int? id = null)
    {
        var start = Offset;
        var end = Resolve(target, snap);
        var motion = Begin(false, id);
        ScrollStarting?.Invoke(this, new(motion.Id, end.X * ZoomFactor, end.Y * ZoomFactor, ZoomFactor));
        if (_motion != motion) return motion;
        var change = new ScrollingScrollAnimationStartingEventArgs(motion.Id, start * ZoomFactor, end * ZoomFactor)
        {
            Duration = animation == ScrollViewAnimationMode.Teleportation ? TimeSpan.Zero : duration ?? animation switch
            {
                ScrollViewAnimationMode.ConstantVelocity => TimeSpan.FromMilliseconds(Math.Max(80, (end - start).Length / 1.2)),
                ScrollViewAnimationMode.Accordion => TimeSpan.FromMilliseconds(420),
                _ => TimeSpan.FromMilliseconds(250)
            },
            Easing = animation switch
            {
                ScrollViewAnimationMode.ConstantVelocity => new LinearEasing(),
                ScrollViewAnimationMode.Accordion => new BackEaseOut(),
                _ => new CubicEaseOut()
            }
        };
        if (change.Duration > TimeSpan.Zero) ScrollAnimationStarting?.Invoke(this, change);
        Animate(motion, change, amount => SetCurrentValue(OffsetProperty, start + (end - start) * amount),
            inertia ? ScrollingInteractionState.Inertia : ScrollingInteractionState.Animation);
        return motion;
    }

    public int ZoomTo(double zoomFactor, Point? centerPoint = null, ScrollingZoomOptions? options = null) =>
        Scale(zoomFactor, centerPoint, options, null);

    public int ZoomBy(double zoomFactorDelta, Point? centerPoint = null, ScrollingZoomOptions? options = null) =>
        ZoomTo(ZoomFactor + zoomFactorDelta, centerPoint, options);

    private int Scale(double target, Point? centerPoint, ScrollingZoomOptions? options, TimeSpan? inertia)
    {
        double start = ZoomFactor;
        double end = Snap(options?.SnapPointsMode == ScrollingSnapPointsMode.Ignore ? [] : ZoomSnapPoints,
            target, 0, MinZoomFactor, MaxZoomFactor);
        var center = centerPoint ?? new Point(ViewportWidth / 2, ViewportHeight / 2);
        var focal = new Vector(center.X, center.Y);
        var anchor = Offset + focal / start;
        var motion = Begin(true);
        var destination = anchor * end - focal;
        ZoomStarting?.Invoke(this, new(motion.Id, end,
            Math.Clamp(destination.X, 0, Math.Max(0, ExtentWidth * end - ViewportWidth)),
            Math.Clamp(destination.Y, 0, Math.Max(0, ExtentHeight * end - ViewportHeight))));
        if (_motion != motion) return motion.Id;
        var change = new ScrollingZoomAnimationStartingEventArgs(motion.Id, start, end, center)
        {
            Duration = options?.AnimationMode == ScrollingAnimationMode.Disabled ? TimeSpan.Zero :
                inertia ?? TimeSpan.FromMilliseconds(250)
        };
        if (change.Duration > TimeSpan.Zero) ZoomAnimationStarting?.Invoke(this, change);
        Animate(motion, change, amount =>
        {
            ZoomToFactor(start + (end - start) * amount);
            // The template scales the viewport. Refresh its limits before restoring the focal position.
            UpdateLayout();
            if (_motion == motion) SetCurrentValue(OffsetProperty, anchor - focal / ZoomFactor);
        }, inertia.HasValue ? ScrollingInteractionState.Inertia : ScrollingInteractionState.Animation);
        return motion.Id;
    }

    private static (double Travel, double Seconds) Project(double velocity, double decay)
    {
        if (!double.IsFinite(velocity)) throw new ArgumentOutOfRangeException(nameof(velocity));
        if (!double.IsFinite(decay) || decay is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(decay));
        if (velocity == 0 || decay == 0) return (0, 0);
        if (decay == 1) return (velocity * 3, 3);
        var rate = -1000 * Math.Log(decay);
        var seconds = Math.Min(3, Math.Log(100) / rate);
        return (velocity * (1 - Math.Exp(-rate * seconds)) / rate, seconds);
    }

    public int AddScrollVelocity(Vector offsetsVelocity, Vector? inertiaDecayRate = null)
    {
        var rate = inertiaDecayRate ?? new Vector(0.9995, 0.9995);
        static double Speed(double v) => Math.CopySign(Math.Max(0, Math.Abs(v) - 30), v);
        var x = Project(Speed(offsetsVelocity.X), rate.X);
        var y = Project(Speed(offsetsVelocity.Y), rate.Y);
        return Move(Offset + new Vector(x.Travel, y.Travel) / ZoomFactor, true, ScrollViewAnimationMode.Smooth,
            TimeSpan.FromSeconds(Math.Max(x.Seconds, y.Seconds)), true).Id;
    }

    public int AddZoomVelocity(double zoomFactorVelocity, Point? centerPoint = null, double? inertiaDecayRate = null)
    {
        var zoom = Project(zoomFactorVelocity, inertiaDecayRate ?? 0.997);
        return Scale(ZoomFactor + zoom.Travel, centerPoint, null, TimeSpan.FromSeconds(zoom.Seconds));
    }
}
