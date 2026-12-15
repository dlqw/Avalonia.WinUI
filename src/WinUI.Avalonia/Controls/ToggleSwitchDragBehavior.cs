using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public static class ToggleSwitchDragBehavior
{
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<ToggleSwitch, bool>("IsEnabled", typeof(ToggleSwitchDragBehavior), true);

    public static bool GetIsEnabled(ToggleSwitch toggle) => toggle.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(ToggleSwitch toggle, bool value) => toggle.SetValue(IsEnabledProperty, value);
}

public partial class ToggleSwitch
{
    private const double DragThreshold = 3;
    private Control? _bounds, _curtain;
    private Panel? _knob;
    private IPointer? _pointer;
    private double _pointerStart, _knobStart, _position;
    private bool _dragging;
    private Key _heldKey;
    private IDisposable? _knobPosition, _trackFill, _trackOutline, _onFill, _offFill;
    private Control? _onKnob, _offKnob, _outline;

    public Primitives.ToggleSwitchTemplateSettings TemplateSettings { get; } = new();

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        CancelInteraction();
        base.OnApplyTemplate(e);
        _bounds = e.NameScope.Find<Control>("SwitchKnobBounds");
        _outline = e.NameScope.Find<Control>("OuterBorder");
        _knob = e.NameScope.Find<Panel>("PART_MovingKnobs");
        _onKnob = e.NameScope.Find<Control>("SwitchKnobOn");
        _offKnob = e.NameScope.Find<Control>("SwitchKnobOff");
        _curtain = e.NameScope.Find<Control>("SwitchCurtain");
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        if (_bounds != null && _knob != null)
        {
            var range = Math.Max(0, _bounds.Bounds.Width - _knob.Bounds.Width - _knob.Margin.Left - _knob.Margin.Right);
            TemplateSettings.SetRanges(range, _curtain?.Bounds.Width ?? 0);
        }
        return size;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (_pointer != null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        base.OnPointerPressed(e);
        if (!IsPressed || !ToggleSwitchDragBehavior.GetIsEnabled(this) || _knob == null ||
            TemplateSettings.KnobOnToOffOffset <= 0 || ClickMode != ClickMode.Release) return;
        _pointerStart = e.GetPosition(this).X;
        _knobStart = Canvas.GetLeft(_knob);
        if (!double.IsFinite(_knobStart)) _knobStart = IsOn ? TemplateSettings.KnobOnToOffOffset : 0;
        _pointer = e.Pointer;
        _pointer.Capture(this);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_pointer != e.Pointer || _knob == null || !IsPressed) return;
        var delta = e.GetPosition(this).X - _pointerStart;
        if (!_dragging && Math.Abs(delta) <= DragThreshold) return;
        if (!_dragging)
        {
            _dragging = true;
            _knob.Transitions = null;
            PseudoClasses.Set(":dragging", true);
        }
        MoveKnob(delta);
        e.Handled = true;
    }

    private void MoveKnob(double delta)
    {
        var range = TemplateSettings.KnobOnToOffOffset;
        if (range <= 0 || _knob == null) return;
        // Avalonia maps the pointer into the mirrored local coordinate system for RTL.
        _position = Math.Clamp(_knobStart + delta, 0, range);
        var progress = _position / range;
        TemplateSettings.SetProgress(progress);
        _knobPosition?.Dispose();
        _knobPosition = _knob.SetValue(Canvas.LeftProperty, _position, BindingPriority.Animation);
        SetOpacity(_bounds, ref _trackFill, progress);
        SetOpacity(_outline, ref _trackOutline, 1 - progress);
        SetOpacity(_onKnob, ref _onFill, progress);
        SetOpacity(_offKnob, ref _offFill, 1 - progress);
    }

    private static void SetOpacity(Control? part, ref IDisposable? lease, double value)
    {
        lease?.Dispose();
        lease = part?.SetValue(OpacityProperty, value, BindingPriority.Animation);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (_pointer != null && _pointer != e.Pointer) return;
        var dragging = _dragging;
        if (dragging) MoveKnob(e.GetPosition(this).X - _pointerStart);
        var half = TemplateSettings.KnobOnToOffOffset / 2;
        var next = IsOn ? _position > half : _position >= half;
        // Button must clear IsPressed even when a horizontal drag consumed the click.
        base.OnPointerReleased(e);
        EndDrag();
        if (dragging)
        {
            if (next != IsOn && IsEffectivelyEnabled) SetCurrentValue(IsOnProperty, next);
            e.Handled = true;
        }
    }

    protected override void OnClick()
    {
        if (!_dragging) base.OnClick();
    }

    protected override void Toggle() => SetCurrentValue(IsOnProperty, !IsOn);

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (e.Pointer == _pointer) EndDrag();
    }

    private void EndDrag()
    {
        var pointer = _pointer;
        _pointer = null;
        if (_dragging)
        {
            _dragging = false;
            PseudoClasses.Set(":dragging", false);
            if (_knob != null) _knob.Transitions = KnobTransitions;
            _knobPosition?.Dispose();
            _trackFill?.Dispose();
            _trackOutline?.Dispose();
            _onFill?.Dispose();
            _offFill?.Dispose();
            _knobPosition = _trackFill = _trackOutline = _onFill = _offFill = null;
        }
        if (pointer?.Captured == this) pointer.Capture(null);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _pointer != null)
        {
            CancelInteraction();
            e.Handled = true;
            return;
        }
        if (e.KeyModifiers == KeyModifiers.None && e.Key is Key.Left or Key.Right or Key.Up or Key.Down or Key.Home or Key.End or Key.Space)
        {
            if (_heldKey == Key.None && _pointer == null)
            {
                _heldKey = e.Key;
                PseudoClasses.Set(":key-pressed", e.Key == Key.Space);
            }
            e.Handled = true;
            return;
        }
        if (e.Key != Key.Enter) base.OnKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.Key != _heldKey || _heldKey == Key.None)
        {
            if (e.Key != Key.Space) base.OnKeyUp(e);
            return;
        }
        _heldKey = Key.None;
        PseudoClasses.Set(":key-pressed", false);
        if (_pointer != null || !IsEffectivelyEnabled) return;
        var value = e.Key switch
        {
            Key.Left => FlowDirection == FlowDirection.RightToLeft,
            Key.Right => FlowDirection != FlowDirection.RightToLeft,
            Key.Up or Key.End => true,
            Key.Space => !IsOn,
            _ => false
        };
        if (value != IsOn) OnClick();
        e.Handled = true;
    }

    private void CancelInteraction()
    {
        _heldKey = Key.None;
        PseudoClasses.Set(":key-pressed", false);
        EndDrag();
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        CancelInteraction();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        CancelInteraction();
        base.OnDetachedFromVisualTree(e);
    }
}
