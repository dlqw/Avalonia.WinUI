using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public partial class Slider
{
    private IPointer? _pointer;
    private double _thumbOffset;

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Handled || _pointer is not null || _presenter?.Child is not { } thumb ||
            !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        var point = e.GetPosition(_presenter);
        if (!new Rect(_presenter.Bounds.Size).Contains(point)) return;

        Focus(NavigationMethod.Pointer);
        _keyboard = false;
        _pointer = e.Pointer;
        e.Pointer.Capture(this);
        e.PreventGestureRecognition();
        PseudoClasses.Set(":pressed", true);
        // Preserve the grab point inside the thumb. Pressing elsewhere jumps directly to the pointer.
        var onThumb = thumb.Bounds.Contains(point);
        _thumbOffset = onThumb ? Coordinate(point) - Coordinate(thumb.Bounds.Center) : 0;
        if (!onThumb) MoveTo(point);
        UpdateTip();
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (e.Pointer != _pointer || _presenter is null) return;
        MoveTo(e.GetPosition(_presenter));
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Pointer != _pointer || e.InitialPressMouseButton != MouseButton.Left) return;
        EndDrag();
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        if (e.Pointer == _pointer) EndDrag();
        base.OnPointerCaptureLost(e);
    }

    private void EndDrag()
    {
        if (_pointer is not { } pointer) return;
        _pointer = null;
        PseudoClasses.Set(":pressed", false);
        if (pointer.Captured == this) pointer.Capture(null);
        SetCurrentValue(IntermediateValueProperty, Value);
        UpdateTip();
    }

    private double Coordinate(Point point) => Horizontal ? point.X : point.Y;

    private void MoveTo(Point point)
    {
        if (_presenter?.Child is not { } thumb) return;
        var length = Horizontal ? _presenter.Bounds.Width : _presenter.Bounds.Height;
        var grip = Horizontal ? thumb.Bounds.Width : thumb.Bounds.Height;
        var position = Math.Clamp((Coordinate(point) - _thumbOffset - grip / 2) / Math.Max(1, length - grip), 0, 1);
        var raw = Minimum + (Maximum - Minimum) * (Inverted ? 1 - position : position);
        var interval = SnapsTo == SliderSnapsTo.Ticks ? TickFrequency : StepFrequency;
        _processingInput = true;
        try
        {
            SetCurrentValue(IntermediateValueProperty, raw);
            SetCurrentValue(ValueProperty, Closest(raw, interval));
        }
        finally { _processingInput = false; }
    }

    // WinUI aligns multiples to zero and includes the two endpoints even for partial intervals.
    private double Closest(double value, double interval)
    {
        if (value <= Minimum || value >= Maximum || interval <= 0 || !double.IsFinite(value / interval))
            return Math.Clamp(value, Minimum, Maximum);
        var lower = Math.Max(Minimum, Math.Floor(value / interval) * interval);
        var upper = Math.Min(Maximum, Math.Ceiling(value / interval) * interval);
        return upper - value < value - lower - interval * 1e-12 ? upper : lower;
    }

    protected virtual double StepFromKey(bool forward, KeyModifiers modifiers)
    {
        var delta = SnapsTo == SliderSnapsTo.Ticks ? TickFrequency : SmallChange;
        if (delta <= 0 || !double.IsFinite(delta)) return Value;
        if (!forward && Value == Maximum && double.IsFinite(Value / delta))
        {
            var previous = Math.Floor(Value / delta) * delta;
            if (Maximum - previous > delta * 1e-12) return Math.Max(Minimum, previous);
        }
        return Closest(Value + (forward ? delta : -delta), delta);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !IsEffectivelyEnabled) return;
        var invert = IsDirectionReversed ^ (FlowDirection == FlowDirection.RightToLeft);
        var next = e.Key switch
        {
            Key.Home => Minimum,
            Key.End => Maximum,
            Key.Left => StepFromKey(invert, e.KeyModifiers),
            Key.Right => StepFromKey(!invert, e.KeyModifiers),
            Key.Up => StepFromKey(!IsDirectionReversed, e.KeyModifiers),
            Key.Down => StepFromKey(IsDirectionReversed, e.KeyModifiers),
            _ => double.NaN
        };
        if (!double.IsFinite(next)) return;
        SetCurrentValue(ValueProperty, next);
        _keyboard = true;
        UpdateTip();
        e.Handled = true;
    }
}
