using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Diagnostics;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Data;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NativeTip = Avalonia.Controls.ToolTip;
using WinPlacement = WinUI.Avalonia.Controls.Primitives.FlyoutPlacement;

namespace WinUI.Avalonia.Controls;

public sealed class ToolTipTemplateSettings : AvaloniaObject
{
    // The current WinUI template fades in place, so both translation offsets stay at zero.
    public static readonly DirectProperty<ToolTipTemplateSettings, double> FromHorizontalOffsetProperty =
        AvaloniaProperty.RegisterDirect<ToolTipTemplateSettings, double>(nameof(FromHorizontalOffset), x => x.FromHorizontalOffset);
    public static readonly DirectProperty<ToolTipTemplateSettings, double> FromVerticalOffsetProperty =
        AvaloniaProperty.RegisterDirect<ToolTipTemplateSettings, double>(nameof(FromVerticalOffset), x => x.FromVerticalOffset);
    public double FromHorizontalOffset => 0;
    public double FromVerticalOffset => 0;
}

public class ToolTip : NativeTip
{
    public static new readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<ToolTip, bool>(nameof(IsOpen), defaultBindingMode: BindingMode.TwoWay);

    public static readonly DirectProperty<ToolTip, ToolTipTemplateSettings> TemplateSettingsProperty =
        AvaloniaProperty.RegisterDirect<ToolTip, ToolTipTemplateSettings>(nameof(TemplateSettings), x => x.TemplateSettings);

    private Control? _owner;
    private IDisposable? _duration;
    private IDisposable? _standalone;
    private readonly List<IDisposable?> _position = new();
    private bool _sync;
    private bool _showing;
    private Rect? _lastAnchor;

    static ToolTip()
    {
        NativeTip.TipProperty.Changed.AddClassHandler<Control>((control, change) =>
        {
            if (change.OldValue is ToolTip before && before._owner == control) before.Connect(null);
            if (change.NewValue is ToolTip after) after.Connect(control);
        });
    }

    public ToolTip()
    {
        ((IPopupHostProvider)this).PopupHostChanged += HostChanged;
    }

    protected override Type StyleKeyOverride => typeof(NativeTip);

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public ToolTipTemplateSettings TemplateSettings { get; } = new();
    public event EventHandler? Opened;
    public event EventHandler? Closed;

    private void Connect(Control? owner)
    {
        if (owner == _owner) return;
        if (_owner is { } previous)
        {
            previous.AttachedToVisualTree -= OwnerAttached;
            previous.DetachedFromVisualTree -= OwnerDetached;
            if (NativeTip.GetIsOpen(previous)) NativeTip.SetIsOpen(previous, false);
            ResetPlacement();
        }
        _owner = owner;
        if (owner is null) return;
        owner.AttachedToVisualTree += OwnerAttached;
        owner.DetachedFromVisualTree += OwnerDetached;
        UpdatePlacement();
        if (IsOpen && !_sync) RequestVisibility();
    }

    private void OwnerAttached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (IsOpen && !_sync) RequestVisibility();
    }

    private void OwnerDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (_owner is { } owner && NativeTip.GetIsOpen(owner)) NativeTip.SetIsOpen(owner, false);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var p = change.Property;
        if (p == IsOpenProperty && !_sync) RequestVisibility();
        if (p == PlacementTargetProperty || p == PlacementRectProperty || p == PlacementProperty ||
            p == HorizontalOffsetProperty || p == VerticalOffsetProperty)
        {
            UpdatePlacement();
            if (p == PlacementTargetProperty && IsOpen && _owner is null) RequestVisibility();
        }
    }

    private void RequestVisibility()
    {
        if (!IsOpen && _standalone is not null && !_showing)
        {
            ReleaseStandalone();
            return;
        }
        if (_owner is null && IsOpen && PlacementTarget is { } target)
        {
            // A directly opened tip must not overwrite the target's existing tooltip binding.
            if (NativeTip.GetIsOpen(target)) NativeTip.SetIsOpen(target, false);
            _sync = true;
            try { _standalone = target.SetValue(NativeTip.TipProperty, this, BindingPriority.Animation); }
            finally { _sync = false; }
        }
        if (_owner is not { } owner || !owner.IsAttachedToVisualTree()) return;
        if (NativeTip.GetIsOpen(owner) != IsOpen) NativeTip.SetIsOpen(owner, IsOpen);
        if (IsOpen && !NativeTip.GetIsOpen(owner))
        {
            SetCurrentValue(IsOpenProperty, false);
            ReleaseStandalone();
        }
    }

    private void ReleaseStandalone()
    {
        var lease = _standalone;
        _standalone = null;
        lease?.Dispose();
    }

    private void HostChanged(IPopupHost? host)
    {
        var open = host is not null;
        if (_showing == open) return;
        _showing = open;
        _sync = true;
        try { SetCurrentValue(IsOpenProperty, open); }
        finally { _sync = false; }
        RestartDuration();
        if (open)
        {
            if (_owner is not null) _owner.LayoutUpdated += OnLayoutUpdated;
            Opened?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            if (_owner is not null) _owner.LayoutUpdated -= OnLayoutUpdated;
            ReleaseStandalone();
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }

    internal void RestartDuration()
    {
        _duration?.Dispose();
        _duration = null;
        if (!_showing || _owner is not { } owner || _standalone is not null) return;
        var duration = ToolTipService.GetShowDuration(owner);
        if (duration > 0)
            _duration = DispatcherTimer.RunOnce(() => SetCurrentValue(IsOpenProperty, false),
                TimeSpan.FromMilliseconds(duration));
    }

    private void ResetPlacement()
    {
        foreach (var setting in _position) setting?.Dispose();
        _position.Clear();
    }

    private Rect? GetAnchor()
    {
        if (_owner is not { } owner || TopLevel.GetTopLevel(owner) is not { } root) return null;
        var target = PlacementTarget ?? ToolTipService.GetPlacementTarget(owner) ?? owner;
        if (target.TransformToVisual(root) is not { } matrix) return null;
        var rect = PlacementRect ?? ToolTipService.GetPlacementRect(owner) ?? new Rect(target.Bounds.Size);
        return rect.TransformToAABB(matrix);
    }

    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (GetAnchor() != _lastAnchor) UpdatePlacement();
    }

    internal void UpdatePlacement()
    {
        if (_owner is not { } owner) return;
        ResetPlacement();
        var mode = IsSet(PlacementProperty) && Placement is { } chosen ? chosen : ToolTipService.GetPlacement(owner);
        _lastAnchor = GetAnchor();
        if (mode != PlacementMode.Pointer)
        {
            var side = mode;
            void Place(CustomPopupPlacement popup)
            {
                _lastAnchor = GetAnchor();
                if (_lastAnchor is { } anchor) popup.AnchorRectangle = anchor.Inflate(4);
                (popup.Anchor, popup.Gravity) = WinPlacement.Edges(side);
            }
            _position.Add(owner.SetValue(NativeTip.CustomPopupPlacementCallbackProperty, Place, BindingPriority.Animation));
            mode = PlacementMode.Custom;
        }
        _position.Add(owner.SetValue(NativeTip.PlacementProperty, mode, BindingPriority.Animation));
        _position.Add(owner.SetValue(NativeTip.HorizontalOffsetProperty, HorizontalOffset, BindingPriority.Animation));
        _position.Add(owner.SetValue(NativeTip.VerticalOffsetProperty, VerticalOffset, BindingPriority.Animation));
    }

    public static readonly StyledProperty<Control?> PlacementTargetProperty =
        AvaloniaProperty.Register<ToolTip, Control?>(nameof(PlacementTarget));

    public static readonly StyledProperty<Rect?> PlacementRectProperty =
        AvaloniaProperty.Register<ToolTip, Rect?>(nameof(PlacementRect));

    public static new readonly StyledProperty<PlacementMode?> PlacementProperty =
        AvaloniaProperty.Register<ToolTip, PlacementMode?>(nameof(Placement), PlacementMode.Top);

    public static new readonly StyledProperty<double> HorizontalOffsetProperty =
        AvaloniaProperty.Register<ToolTip, double>(nameof(HorizontalOffset));

    public static new readonly StyledProperty<double> VerticalOffsetProperty =
        AvaloniaProperty.Register<ToolTip, double>(nameof(VerticalOffset));

    public PlacementMode? Placement
    {
        get => GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    public double HorizontalOffset
    {
        get => GetValue(HorizontalOffsetProperty);
        set => SetValue(HorizontalOffsetProperty, value);
    }

    public double VerticalOffset
    {
        get => GetValue(VerticalOffsetProperty);
        set => SetValue(VerticalOffsetProperty, value);
    }

    public Control? PlacementTarget
    {
        get => GetValue(PlacementTargetProperty);
        set => SetValue(PlacementTargetProperty, value);
    }

    public Rect? PlacementRect
    {
        get => GetValue(PlacementRectProperty);
        set => SetValue(PlacementRectProperty, value);
    }
}
