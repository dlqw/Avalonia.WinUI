using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public enum ScrollingContentOrientation { Vertical, Horizontal, None, Both }
public enum ScrollingChainMode { Auto, Always, Never }
public enum ScrollingRailMode { Enabled, Disabled }

[Flags]
public enum ScrollingInputKinds
{
    None = 0,
    Touch = 1,
    Pen = 2,
    MouseWheel = 4,
    Keyboard = 8,
    Gamepad = 16,
    All = 255
}

public sealed class ScrollingScrollStartingEventArgs(int id, double x, double y, double factor) : EventArgs
{
    public int CorrelationId { get; } = id;
    public double HorizontalOffset { get; } = x;
    public double VerticalOffset { get; } = y;
    public double ZoomFactor { get; } = factor;
}

public sealed class ScrollingZoomStartingEventArgs(int id, double factor, double x, double y) : EventArgs
{
    public int CorrelationId { get; } = id;
    public double ZoomFactor { get; } = factor;
    public double HorizontalOffset { get; } = x;
    public double VerticalOffset { get; } = y;
}

public partial class ScrollPresenter
{
    public static readonly StyledProperty<ScrollingContentOrientation> ContentOrientationProperty =
        AvaloniaProperty.Register<ScrollPresenter, ScrollingContentOrientation>(nameof(ContentOrientation), ScrollingContentOrientation.Vertical);
    public ScrollingContentOrientation ContentOrientation
    {
        get => GetValue(ContentOrientationProperty);
        set => SetValue(ContentOrientationProperty, value);
    }

    public static readonly StyledProperty<ScrollingInputKinds> IgnoredInputKindsProperty =
        AvaloniaProperty.Register<ScrollPresenter, ScrollingInputKinds>(nameof(IgnoredInputKinds), ScrollingInputKinds.None);
    public ScrollingInputKinds IgnoredInputKinds
    {
        get => GetValue(IgnoredInputKindsProperty);
        set => SetValue(IgnoredInputKindsProperty, value);
    }

    public static readonly StyledProperty<ScrollingChainMode> HorizontalScrollChainModeProperty =
        AvaloniaProperty.Register<ScrollPresenter, ScrollingChainMode>(nameof(HorizontalScrollChainMode), ScrollingChainMode.Auto);
    public ScrollingChainMode HorizontalScrollChainMode
    {
        get => GetValue(HorizontalScrollChainModeProperty);
        set => SetValue(HorizontalScrollChainModeProperty, value);
    }

    public static readonly StyledProperty<ScrollingChainMode> VerticalScrollChainModeProperty =
        AvaloniaProperty.Register<ScrollPresenter, ScrollingChainMode>(nameof(VerticalScrollChainMode), ScrollingChainMode.Auto);
    public ScrollingChainMode VerticalScrollChainMode
    {
        get => GetValue(VerticalScrollChainModeProperty);
        set => SetValue(VerticalScrollChainModeProperty, value);
    }

    public static readonly StyledProperty<ScrollingChainMode> ZoomChainModeProperty =
        AvaloniaProperty.Register<ScrollPresenter, ScrollingChainMode>(nameof(ZoomChainMode), ScrollingChainMode.Auto);
    public ScrollingChainMode ZoomChainMode
    {
        get => GetValue(ZoomChainModeProperty);
        set => SetValue(ZoomChainModeProperty, value);
    }

    public static readonly StyledProperty<ScrollingRailMode> HorizontalScrollRailModeProperty =
        AvaloniaProperty.Register<ScrollPresenter, ScrollingRailMode>(nameof(HorizontalScrollRailMode), ScrollingRailMode.Enabled);
    public ScrollingRailMode HorizontalScrollRailMode
    {
        get => GetValue(HorizontalScrollRailModeProperty);
        set => SetValue(HorizontalScrollRailModeProperty, value);
    }

    public static readonly StyledProperty<ScrollingRailMode> VerticalScrollRailModeProperty =
        AvaloniaProperty.Register<ScrollPresenter, ScrollingRailMode>(nameof(VerticalScrollRailMode), ScrollingRailMode.Enabled);
    public ScrollingRailMode VerticalScrollRailMode
    {
        get => GetValue(VerticalScrollRailModeProperty);
        set => SetValue(VerticalScrollRailModeProperty, value);
    }

    public static readonly StyledProperty<bool> CanContentRenderOutsideBoundsProperty =
        AvaloniaProperty.Register<ScrollPresenter, bool>(nameof(CanContentRenderOutsideBounds), false);
    public bool CanContentRenderOutsideBounds
    {
        get => GetValue(CanContentRenderOutsideBoundsProperty);
        set => SetValue(CanContentRenderOutsideBoundsProperty, value);
    }

    public static readonly StyledProperty<double> HorizontalAnchorRatioProperty =
        AvaloniaProperty.Register<ScrollPresenter, double>(nameof(HorizontalAnchorRatio), 0, validate: v => v >= 0 && v <= 1);
    public double HorizontalAnchorRatio
    {
        get => GetValue(HorizontalAnchorRatioProperty);
        set => SetValue(HorizontalAnchorRatioProperty, value);
    }

    public static readonly StyledProperty<double> VerticalAnchorRatioProperty =
        AvaloniaProperty.Register<ScrollPresenter, double>(nameof(VerticalAnchorRatio), 0, validate: v => v >= 0 && v <= 1);
    public double VerticalAnchorRatio
    {
        get => GetValue(VerticalAnchorRatioProperty);
        set => SetValue(VerticalAnchorRatioProperty, value);
    }

    public static readonly DirectProperty<ScrollPresenter, ScrollMode> ComputedHorizontalScrollModeProperty =
        AvaloniaProperty.RegisterDirect<ScrollPresenter, ScrollMode>(nameof(ComputedHorizontalScrollMode), s => s.ComputedHorizontalScrollMode);
    public static readonly DirectProperty<ScrollPresenter, ScrollMode> ComputedVerticalScrollModeProperty =
        AvaloniaProperty.RegisterDirect<ScrollPresenter, ScrollMode>(nameof(ComputedVerticalScrollMode), s => s.ComputedVerticalScrollMode);

    private ScrollMode _computedHorizontal = ScrollMode.Disabled;
    private ScrollMode _computedVertical = ScrollMode.Disabled;
    public ScrollMode ComputedHorizontalScrollMode => _computedHorizontal;
    public ScrollMode ComputedVerticalScrollMode => _computedVertical;
    public event EventHandler<ScrollingScrollStartingEventArgs>? ScrollStarting;
    public event EventHandler<ScrollingZoomStartingEventArgs>? ZoomStarting;

    private void UpdateComputedModes()
    {
        static ScrollMode ResolveMode(ScrollMode mode, double range, bool canZoom) =>
            mode != ScrollMode.Auto ? mode : canZoom || range > .001 ? ScrollMode.Enabled : ScrollMode.Disabled;
        var zoom = ZoomMode == ScrollViewZoomMode.Enabled;
        SetAndRaise(ComputedHorizontalScrollModeProperty, ref _computedHorizontal,
            ResolveMode(HorizontalScrollMode, ScrollableWidth, zoom));
        SetAndRaise(ComputedVerticalScrollModeProperty, ref _computedVertical,
            ResolveMode(VerticalScrollMode, ScrollableHeight, zoom));
    }

    internal ScrollViewer? ViewerOwner { get; set; }
    private PointerType _pointerType;
    private int? _gesture;
    private Orientation? _rail;
    private double? _pinchStart;
    private long _pinchTimestamp;
    private double _zoomVelocity;
    private Point _pinchCenter;

    private void SetupInput()
    {
        AddHandler(PointerPressedEvent, OnInputPressed, RoutingStrategies.Tunnel, true);
        AddHandler(Gestures.ScrollGestureEvent, OnPan);
        AddHandler(Gestures.ScrollGestureEndedEvent, OnPanEnded);
        AddHandler(Gestures.PinchEvent, OnPinch);
        AddHandler(Gestures.PinchEndedEvent, OnPinchEnded);
    }

    private void OnInputPressed(object? sender, PointerPressedEventArgs e)
    {
        _pointerType = e.Pointer.Type;
        _pinchStart = null;
        _pinchTimestamp = 0;
        _zoomVelocity = 0;
        _rail = null;
        if (_motion != null && !IgnorePointer) StopAnimation();
    }

    private bool IgnorePointer => _pointerType switch
    {
        PointerType.Pen => IgnoredInputKinds.HasFlag(ScrollingInputKinds.Pen),
        _ => IgnoredInputKinds.HasFlag(ScrollingInputKinds.Touch)
    };

    private void OnPan(object? sender, ScrollGestureEventArgs e)
    {
        if (e.Handled || IgnorePointer || _pinchStart.HasValue) return;
        if (_gesture != e.Id)
        {
            _gesture = e.Id;
            _rail = null;
            var x = Math.Abs(e.Delta.X);
            var y = Math.Abs(e.Delta.Y);
            if (x > y * 2 && HorizontalScrollRailMode == ScrollingRailMode.Enabled)
                _rail = Orientation.Horizontal;
            if (y > x * 2 && VerticalScrollRailMode == ScrollingRailMode.Enabled)
                _rail = Orientation.Vertical;
        }
        var delta = new Vector(_rail == Orientation.Vertical ? 0 : e.Delta.X,
                               _rail == Orientation.Horizontal ? 0 : e.Delta.Y);
        e.Handled = PanBy(delta, false);
    }

    private void OnPanEnded(object? sender, ScrollGestureEndedEventArgs e)
    {
        if (_gesture != e.Id) return;
        _gesture = null;
        _rail = null;
        SettleScroll();
    }

    private void OnPinch(object? sender, PinchEventArgs e)
    {
        if (e.Handled || IgnorePointer || ZoomMode != ScrollViewZoomMode.Enabled) return;
        _pinchStart ??= ZoomFactor;
        var center = (e.Source as Visual)?.TranslatePoint(e.ScaleOrigin, this) ?? e.ScaleOrigin;
        var before = ZoomFactor;
        e.Handled = ZoomGesture(_pinchStart.Value * e.Scale, center);
        var time = Environment.TickCount64;
        var elapsed = time - _pinchTimestamp;
        _zoomVelocity = _pinchTimestamp != 0 && elapsed is > 0 and < 120
            ? Math.Clamp((ZoomFactor - before) * 1000 / elapsed, -4, 4) : 0;
        _pinchCenter = center;
        _pinchTimestamp = time;
    }

    private void OnPinchEnded(object? sender, PinchEndedEventArgs e)
    {
        if (_pinchStart == null) return;
        _pinchStart = null;
        if (ViewerOwner?.IsZoomInertiaEnabled == true && ZoomMode == ScrollViewZoomMode.Enabled &&
            Environment.TickCount64 - _pinchTimestamp < 100 && Math.Abs(_zoomVelocity) > .08)
            AddZoomVelocity(_zoomVelocity, _pinchCenter, .992);
        else
            SettleScroll();
        _pinchTimestamp = 0;
        _zoomVelocity = 0;
    }

    private bool ZoomGesture(double value, Point center)
    {
        var before = ZoomFactor;
        if (double.IsFinite(value) && Math.Clamp(value, MinZoomFactor, MaxZoomFactor) != before)
        {
            if (ViewerOwner is { } viewer)
            {
                if (_motion != null) StopAnimation();
                _settleTimer?.Stop();
                SetState(ScrollingInteractionState.Interaction);
                viewer.ZoomAt(center, Math.Clamp(value, MinZoomFactor, MaxZoomFactor));
                if (_pinchStart == null) QueueSettle();
            }
            else ZoomTo(value, center, new(ScrollingAnimationMode.Disabled));
        }
        return ZoomChainMode == ScrollingChainMode.Never ||
            ZoomChainMode == ScrollingChainMode.Auto && ZoomFactor != before;
    }

    internal void HandleWheel(PointerWheelEventArgs e)
    {
        if (e.Handled || IgnoredInputKinds.HasFlag(ScrollingInputKinds.MouseWheel)) return;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            if (ZoomMode == ScrollViewZoomMode.Enabled)
                e.Handled = ZoomGesture(ZoomFactor * Math.Pow(1.12, e.Delta.Y), e.GetPosition(this));
            return;
        }
        var delta = e.Delta;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Shift) && delta.X == 0)
            delta = new Vector(delta.Y, 0);
        e.Handled = PanBy(-delta * (48 / ZoomFactor), true);
    }

    private bool PanBy(Vector delta, bool wheel)
    {
        var before = Offset;
        var target = before + new Vector(
            ComputedHorizontalScrollMode == ScrollMode.Enabled ? delta.X : 0,
            ComputedVerticalScrollMode == ScrollMode.Enabled ? delta.Y : 0);
        var after = Resolve(target, false);
        if (before != after)
        {
            if (_motion != null) StopAnimation();
            _settleTimer?.Stop();
            SetState(ScrollingInteractionState.Interaction);
            SetCurrentValue(OffsetProperty, after);
            if (wheel) QueueSettle();
        }
        var chain = Math.Abs(delta.X) > Math.Abs(delta.Y) ? HorizontalScrollChainMode : VerticalScrollChainMode;
        return chain == ScrollingChainMode.Never || chain == ScrollingChainMode.Auto && before != after;
    }

    internal void StopInteraction()
    {
        _pinchStart = null;
        _gesture = null;
        _rail = null;
        StopAnimation();
    }

    private void QueueSettle()
    {
        _settleTimer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(140), DispatcherPriority.Input,
            (_, _) => SettleScroll());
        _settleTimer.Start();
    }

    private void SettleScroll()
    {
        _settleTimer?.Stop();
        if (_motion != null) return;
        if (Resolve(Offset, true) != Offset) Move(Offset, true, ScrollViewAnimationMode.Smooth);
        else SetState(ScrollingInteractionState.Idle);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!IgnoredInputKinds.HasFlag(ScrollingInputKinds.Keyboard))
        {
            if (e.Key is Key.Left or Key.Right && ComputedHorizontalScrollMode == ScrollMode.Disabled) return;
            if (e.Key is Key.Up or Key.Down or Key.PageUp or Key.PageDown &&
                ComputedVerticalScrollMode == ScrollMode.Disabled) return;
            base.OnKeyDown(e);
        }
    }
}
