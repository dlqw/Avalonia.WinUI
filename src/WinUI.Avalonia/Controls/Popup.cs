using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Data;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls.Primitives;

public class Popup : global::Avalonia.Controls.Primitives.Popup
{
    public static readonly StyledProperty<PopupPlacementMode> DesiredPlacementProperty =
        AvaloniaProperty.Register<Popup, PopupPlacementMode>(nameof(DesiredPlacement));
    public static readonly DirectProperty<Popup, PopupPlacementMode> ActualPlacementProperty =
        AvaloniaProperty.RegisterDirect<Popup, PopupPlacementMode>(nameof(ActualPlacement), p => p.ActualPlacement);
    public static readonly StyledProperty<bool> ShouldConstrainToRootBoundsProperty =
        FlyoutBase.ShouldConstrainToRootBoundsProperty.AddOwner<Popup>();
    public static readonly DirectProperty<Popup, bool> IsConstrainedToRootBoundsProperty =
        AvaloniaProperty.RegisterDirect<Popup, bool>(nameof(IsConstrainedToRootBounds), p => p.IsConstrainedToRootBounds);
    public static readonly StyledProperty<LightDismissOverlayMode> LightDismissOverlayModeProperty =
        AvaloniaProperty.Register<Popup, LightDismissOverlayMode>(nameof(LightDismissOverlayMode), LightDismissOverlayMode.Off);
    public static readonly StyledProperty<SystemBackdrop?> SystemBackdropProperty =
        FlyoutBase.SystemBackdropProperty.AddOwner<Popup>();
    public static readonly StyledProperty<Transitions?> ChildTransitionsProperty =
        AvaloniaProperty.Register<Popup, Transitions?>(nameof(ChildTransitions));

    private PopupPlacementMode _actual;
    private bool _constrained = true;
    private bool _pending;
    private Control? _observed;
    private PopupRoot? _host;
    private IDisposable? _overlay, _backdrop, _transitions;

    public Popup()
    {
        ShouldUseOverlayLayer = true;
        PlacementAnchor = PopupAnchor.TopLeft;
        PlacementGravity = PopupGravity.BottomRight;
        Placement = PlacementMode.AnchorAndGravity;
        Opened += OnOpened;
        Closed += OnClosed;
    }

    public event EventHandler? ActualPlacementChanged;

    public PopupPlacementMode DesiredPlacement
    {
        get => GetValue(DesiredPlacementProperty);
        set => SetValue(DesiredPlacementProperty, value);
    }

    public PopupPlacementMode ActualPlacement => _actual;
    public bool IsConstrainedToRootBounds => _constrained;

    public bool ShouldConstrainToRootBounds
    {
        get => GetValue(ShouldConstrainToRootBoundsProperty);
        set => SetValue(ShouldConstrainToRootBoundsProperty, value);
    }

    public LightDismissOverlayMode LightDismissOverlayMode
    {
        get => GetValue(LightDismissOverlayModeProperty);
        set => SetValue(LightDismissOverlayModeProperty, value);
    }

    public SystemBackdrop? SystemBackdrop
    {
        get => GetValue(SystemBackdropProperty);
        set => SetValue(SystemBackdropProperty, value);
    }

    public Transitions? ChildTransitions
    {
        get => GetValue(ChildTransitionsProperty);
        set => SetValue(ChildTransitionsProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == DesiredPlacementProperty)
        {
            SetCurrentValue(PlacementProperty, DesiredPlacement == PopupPlacementMode.Auto
                ? PlacementMode.AnchorAndGravity : Enum.Parse<PlacementMode>(DesiredPlacement.ToString()));
            if (Host != null) ScheduleMeasurement();
        }
        if (change.Property == ShouldConstrainToRootBoundsProperty)
        {
            SetCurrentValue(ShouldUseOverlayLayerProperty, ShouldConstrainToRootBounds);
            if (Host == null) SetAndRaise(IsConstrainedToRootBoundsProperty, ref _constrained, ShouldConstrainToRootBounds);
        }
        if (Host == null) return;
        if (change.Property == ChildProperty || change.Property == ChildTransitionsProperty) Observe(Child);
        if (change.Property == LightDismissOverlayModeProperty || change.Property == SystemBackdropProperty ||
            change.Property == ChildProperty || change.Property == IsLightDismissEnabledProperty)
            UpdateSurface();
    }

    private void OnOpened(object? sender, EventArgs args)
    {
        SetAndRaise(IsConstrainedToRootBoundsProperty, ref _constrained, IsUsingOverlayLayer);
        Observe(Child);
        _host = Host as PopupRoot;
        if (_host != null) _host.PositionChanged += OnLayout;
        UpdateSurface();
        SetPlacement(DesiredPlacement);
        ScheduleMeasurement();
    }

    private void OnClosed(object? sender, EventArgs args)
    {
        Observe(null);
        if (_host != null) _host.PositionChanged -= OnLayout;
        _host = null;
        _overlay?.Dispose();
        _backdrop?.Dispose();
        _overlay = _backdrop = null;
        SetAndRaise(IsConstrainedToRootBoundsProperty, ref _constrained, ShouldConstrainToRootBounds);
    }

    private void UpdateSurface()
    {
        _overlay?.Dispose();
        _backdrop?.Dispose();
        _overlay = IsLightDismissEnabled ? PopupSurface.Dim(PlacementTarget ?? this, LightDismissOverlayMode) : null;
        _backdrop = PopupSurface.Attach(this, SystemBackdrop);
    }

    private void Observe(Control? child)
    {
        if (_observed != null) _observed.LayoutUpdated -= OnLayout;
        _transitions?.Dispose();
        _observed = child;
        _transitions = ChildTransitions == null ? null : child?.SetValue(TransitionsProperty, ChildTransitions, BindingPriority.Animation);
        if (child != null) child.LayoutUpdated += OnLayout;
    }

    private void OnLayout(object? sender, EventArgs args) => ScheduleMeasurement();

    private void ScheduleMeasurement()
    {
        // The child gets its final origin only after the host has arranged its overlay.
        if (_pending) return;
        _pending = true;
        Dispatcher.UIThread.Post(() =>
        {
            _pending = false;
            MeasurePlacement();
        }, DispatcherPriority.Loaded);
    }

    private void MeasurePlacement()
    {
        if (Host == null) return;
        var mode = DesiredPlacement;
        if (mode != PopupPlacementMode.Auto && PlacementTarget is { } target && Child is { } child &&
            target.IsAttachedToVisualTree() && child.IsAttachedToVisualTree() && child.Bounds.Size != default)
        {
            var point = child.TranslatePoint(default, target) ?? target.PointToClient(child.PointToScreen(default));
            var left = point.X - HorizontalOffset;
            var top = point.Y - VerticalOffset;
            // A constraint can slide a surface along its edge without flipping the edge itself.
            var name = mode.ToString();
            var edge = name.Split("Edge")[0];
            var resolved = edge switch
            {
                "Top" when top >= target.Bounds.Height - 1 => "Bottom",
                "Bottom" when top + child.Bounds.Height <= 1 => "Top",
                "Left" when left >= target.Bounds.Width - 1 => "Right",
                "Right" when left + child.Bounds.Width <= 1 => "Left",
                _ => edge
            };
            if (resolved != edge) mode = Enum.Parse<PopupPlacementMode>(resolved + name[edge.Length..]);
        }
        SetPlacement(mode);
    }

    private void SetPlacement(PopupPlacementMode mode)
    {
        if (SetAndRaise(ActualPlacementProperty, ref _actual, mode))
            ActualPlacementChanged?.Invoke(this, EventArgs.Empty);
    }
}
