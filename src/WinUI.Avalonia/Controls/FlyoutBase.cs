using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvPopup = Avalonia.Controls.Primitives.Popup;

namespace WinUI.Avalonia.Controls.Primitives;

public abstract class FlyoutBase : PopupFlyoutBase
{
    private sealed class InputState
    {
        internal bool Primary;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TopLevel, InputState> Devices = new();

    static FlyoutBase()
    {
        InputElement.PointerPressedEvent.AddClassHandler<TopLevel>((root, e) =>
            Devices.GetOrCreateValue(root).Primary = e.Pointer.Type is PointerType.Touch or PointerType.Pen,
            RoutingStrategies.Tunnel, handledEventsToo: true);
        InputElement.KeyDownEvent.AddClassHandler<TopLevel>((root, _) =>
            Devices.GetOrCreateValue(root).Primary = false, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    public static readonly StyledProperty<ElementSoundMode> ElementSoundModeProperty =
        AvaloniaProperty.Register<FlyoutBase, ElementSoundMode>(nameof(ElementSoundMode));
    public static readonly DirectProperty<FlyoutBase, bool> InputDevicePrefersPrimaryCommandsProperty =
        AvaloniaProperty.RegisterDirect<FlyoutBase, bool>(nameof(InputDevicePrefersPrimaryCommands),
            f => f.InputDevicePrefersPrimaryCommands);
    private bool _prefersPrimary;
    public bool InputDevicePrefersPrimaryCommands => _prefersPrimary;
    public ElementSoundMode ElementSoundMode
    {
        get => GetValue(ElementSoundModeProperty);
        set => SetValue(ElementSoundModeProperty, value);
    }

    public new static readonly StyledProperty<FlyoutPlacementMode> PlacementProperty =
        AvaloniaProperty.Register<FlyoutBase, FlyoutPlacementMode>(nameof(Placement), FlyoutPlacementMode.Top);
    public new static readonly StyledProperty<FlyoutShowMode> ShowModeProperty =
        AvaloniaProperty.Register<FlyoutBase, FlyoutShowMode>(nameof(ShowMode), FlyoutShowMode.Standard);
    public static readonly StyledProperty<bool> ShouldConstrainToRootBoundsProperty =
        AvaloniaProperty.Register<FlyoutBase, bool>(nameof(ShouldConstrainToRootBounds), true);
    public static readonly StyledProperty<bool> AreOpenCloseAnimationsEnabledProperty =
        AvaloniaProperty.Register<FlyoutBase, bool>(nameof(AreOpenCloseAnimationsEnabled), true);
    public static readonly StyledProperty<bool> AllowFocusOnInteractionProperty =
        AvaloniaProperty.Register<FlyoutBase, bool>(nameof(AllowFocusOnInteraction), true);
    public static readonly StyledProperty<bool> AllowFocusWhenDisabledProperty =
        AvaloniaProperty.Register<FlyoutBase, bool>(nameof(AllowFocusWhenDisabled));
    public static readonly StyledProperty<LightDismissOverlayMode> LightDismissOverlayModeProperty =
        AvaloniaProperty.Register<FlyoutBase, LightDismissOverlayMode>(nameof(LightDismissOverlayMode));
    public static readonly StyledProperty<SystemBackdrop?> SystemBackdropProperty =
        AvaloniaProperty.Register<FlyoutBase, SystemBackdrop?>(nameof(SystemBackdrop));
    public static readonly StyledProperty<ControlTheme?> FlyoutPresenterThemeProperty =
        AvaloniaProperty.Register<FlyoutBase, ControlTheme?>(nameof(FlyoutPresenterTheme));
    public static readonly DirectProperty<FlyoutBase, bool> IsConstrainedToRootBoundsProperty =
        AvaloniaProperty.RegisterDirect<FlyoutBase, bool>(nameof(IsConstrainedToRootBounds), f => f.IsConstrainedToRootBounds);

    private FlyoutShowOptions? _request;
    private Point? _position;
    private Rect? _exclusion;
    private bool _closing, _opening, _pendingHide, _canceling;
    private Control? _restore;
    private IDisposable? _width, _height, _overlay, _backdrop;
    private TopLevel? _root;
    private string[] _appliedClasses = [];

    public new event EventHandler<FlyoutBaseClosingEventArgs>? Closing;

    public new FlyoutPlacementMode Placement
    {
        get => GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    public new FlyoutShowMode ShowMode
    {
        get => GetValue(ShowModeProperty);
        set => SetValue(ShowModeProperty, value);
    }

    public bool ShouldConstrainToRootBounds
    {
        get => GetValue(ShouldConstrainToRootBoundsProperty);
        set => SetValue(ShouldConstrainToRootBoundsProperty, value);
    }

    public bool IsConstrainedToRootBounds => IsOpen ? Popup.IsUsingOverlayLayer : ShouldConstrainToRootBounds;

    public bool AreOpenCloseAnimationsEnabled
    {
        get => GetValue(AreOpenCloseAnimationsEnabledProperty);
        set => SetValue(AreOpenCloseAnimationsEnabledProperty, value);
    }

    public bool AllowFocusOnInteraction
    {
        get => GetValue(AllowFocusOnInteractionProperty);
        set => SetValue(AllowFocusOnInteractionProperty, value);
    }

    public bool AllowFocusWhenDisabled
    {
        get => GetValue(AllowFocusWhenDisabledProperty);
        set => SetValue(AllowFocusWhenDisabledProperty, value);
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

    public Classes FlyoutPresenterClasses { get; } = new();

    public ControlTheme? FlyoutPresenterTheme
    {
        get => GetValue(FlyoutPresenterThemeProperty);
        set => SetValue(FlyoutPresenterThemeProperty, value);
    }

    public TopLevel? XamlRoot => _root ?? (Target is { } target ? TopLevel.GetTopLevel(target) : null);
    internal AvPopup PopupHost => Popup;
    protected PlacementMode EffectivePlacement { get; private set; }

    public void ShowAt(Control target, FlyoutShowOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        Show(target, false, options);
    }

    protected override bool ShowAtCore(Control placementTarget, bool showAtPointer = false) =>
        Show(placementTarget, showAtPointer, null);

    private bool Show(Control target, bool atPointer, FlyoutShowOptions? options)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (_closing)
        {
            // PopupFlyoutBase clears Target after Closed handlers return.
            Dispatcher.UIThread.Post(() =>
            {
                if (!IsOpen && target.IsAttachedToVisualTree()) Show(target, atPointer, options);
            });
            return true;
        }
        if (_opening || !target.IsAttachedToVisualTree()) return false;
        if (IsOpen)
        {
            if (ReferenceEquals(Target, target) && options == null) return false;
            if (!HideCore()) return false;
        }
        _opening = true;
        _request = options;
        try
        {
            SetAndRaise(InputDevicePrefersPrimaryCommandsProperty, ref _prefersPrimary,
                TopLevel.GetTopLevel(target) is { } root && Devices.TryGetValue(root, out var state) && state.Primary);
            if (options != null)
                SetCurrentValue(ShowModeProperty, options.ShowMode == FlyoutShowMode.Auto
                    ? FlyoutShowMode.Standard : options.ShowMode);
            var opened = base.ShowAtCore(target, atPointer);
            if (!opened)
            {
                ResetLayout();
                Popup.PlacementTarget = null;
                ((ISetLogicalParent)Popup).SetParent(null);
                Target = null;
            }
            return opened;
        }
        finally
        {
            _request = null;
            _opening = false;
            if (_pendingHide)
            {
                _pendingHide = false;
                Hide();
            }
        }
    }

    protected override bool HideCore(bool canCancel = true)
    {
        if (_opening && IsOpen && canCancel)
        {
            // Let Avalonia finish installing its target handlers before tearing them down.
            _pendingHide = true;
            return true;
        }
        if (_closing) return false;
        return base.HideCore(canCancel);
    }

    protected override void OnOpening(CancelEventArgs args)
    {
        base.OnOpening(args);
        if (args.Cancel || Target is not { } target || Popup.Child is not { } child) return;
        _root = TopLevel.GetTopLevel(target);
        _restore = _root?.FocusManager?.GetFocusedElement() as Control;
        var requested = _request?.Placement ?? FlyoutPlacementMode.Auto;
        EffectivePlacement = FlyoutPlacement.Map(requested == FlyoutPlacementMode.Auto ? Placement : requested);
        _position = _request?.Position;
        _exclusion = _request?.ExclusionRect;
        SetCurrentValue(PopupFlyoutBase.PlacementProperty, PlacementMode.Custom);
        CustomPopupPlacementCallback = PositionSurface;
        SetCurrentValue(PopupFlyoutBase.ShowModeProperty, FlyoutPlacement.Map(AllowFocusOnInteraction &&
            (target.IsEffectivelyEnabled || AllowFocusWhenDisabled)
            ? ShowMode : FlyoutShowMode.Transient));
        Popup.ShouldUseOverlayLayer = ShouldConstrainToRootBounds || EffectivePlacement == PlacementMode.Center;
        foreach (var name in _appliedClasses) child.Classes.Remove(name);
        _appliedClasses = FlyoutPresenterClasses.ToArray();
        child.Classes.AddRange(_appliedClasses);
        child.Classes.Set("noFlyoutAnimations", !AreOpenCloseAnimationsEnabled);
        child.Theme = FlyoutPresenterTheme;
        if (EffectivePlacement == PlacementMode.Center && _root != null)
        {
            UpdateFullSize();
            _root.SizeChanged += RootSizeChanged;
        }
    }

    private void PositionSurface(CustomPopupPlacement placement)
    {
        if (Target == null || _root == null) return;
        // Avalonia intersects PlacementRect with the anchor control. Exclusion rectangles,
        // full-window placement and the four-DIP gap must survive that intersection.
        if (EffectivePlacement == PlacementMode.Center)
            placement.AnchorRectangle = new Rect(_root.ClientSize);
        else if (Target.TransformToVisual(_root) is { } transform)
            placement.AnchorRectangle = FlyoutPlacement.Anchor(Target.Bounds.Size, EffectivePlacement,
                _position, _exclusion).TransformToAABB(transform);
        (placement.Anchor, placement.Gravity) = FlyoutPlacement.Edges(EffectivePlacement);
    }

    private void RootSizeChanged(object? sender, SizeChangedEventArgs args) => UpdateFullSize();

    private void UpdateFullSize()
    {
        if (_root == null || Target == null || Popup.Child == null) return;
        var size = _root.ClientSize;
        _width?.Dispose();
        _height?.Dispose();
        _width = Popup.Child.SetValue(Layoutable.WidthProperty, Math.Min(456, size.Width), BindingPriority.Animation);
        _height = Popup.Child.SetValue(Layoutable.HeightProperty, size.Height, BindingPriority.Animation);
    }

    protected override void OnOpened()
    {
        if (ShouldConstrainToRootBounds != Popup.IsUsingOverlayLayer)
            RaisePropertyChanged(IsConstrainedToRootBoundsProperty, ShouldConstrainToRootBounds, Popup.IsUsingOverlayLayer);
        UpdateSurface();
        Popup.Child?.AddHandler(InputElement.GotFocusEvent, OnFocus, RoutingStrategies.Bubble, handledEventsToo: true);
        ElementSoundPlayer.Play(ElementSoundKind.Show, ElementSoundMode, Target);
        base.OnOpened();
    }

    private void OnFocus(object? sender, GotFocusEventArgs e) =>
        ElementSoundPlayer.Play(ElementSoundKind.Focus, ElementSoundMode, e.Source as Control);

    private void UpdateSurface()
    {
        _overlay?.Dispose();
        _backdrop?.Dispose();
        _overlay = _backdrop = null;
        if (Target == null || !IsOpen) return;
        _overlay = PopupSurface.Dim(Target, LightDismissOverlayMode);
        _backdrop = PopupSurface.Attach(Popup, SystemBackdrop);
    }

    protected override void OnClosing(CancelEventArgs args)
    {
        if (_canceling)
        {
            args.Cancel = true;
            return;
        }
        _canceling = true;
        try
        {
            base.OnClosing(args);
            var closing = new FlyoutBaseClosingEventArgs { Cancel = args.Cancel };
            Closing?.Invoke(this, closing);
            args.Cancel |= closing.Cancel;
        }
        finally { _canceling = false; }
    }

    protected override void OnClosed()
    {
        _closing = true;
        try
        {
            Popup.Child?.RemoveHandler(InputElement.GotFocusEvent, OnFocus);
            ElementSoundPlayer.Play(ElementSoundKind.Hide, ElementSoundMode, Target);
            var previous = _restore;
            ResetLayout();
            base.OnClosed();
            if (previous is { IsEffectivelyVisible: true } &&
                TopLevel.GetTopLevel(previous)?.FocusManager?.GetFocusedElement() is null)
                previous.Focus(NavigationMethod.Tab);
        }
        finally { _closing = false; }
    }

    private void ResetLayout()
    {
        if (_root != null) _root.SizeChanged -= RootSizeChanged;
        _root = null;
        _restore = null;
        _width?.Dispose();
        _height?.Dispose();
        _overlay?.Dispose();
        _backdrop?.Dispose();
        _width = _height = _overlay = _backdrop = null;
        _position = null;
        _exclusion = null;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ShouldConstrainToRootBoundsProperty && !IsOpen)
            RaisePropertyChanged(IsConstrainedToRootBoundsProperty, change.GetOldValue<bool>(), change.GetNewValue<bool>());
        if (IsOpen && (change.Property == LightDismissOverlayModeProperty || change.Property == SystemBackdropProperty))
            UpdateSurface();
    }

    public virtual bool TryInvokeKeyboardAccelerator(KeyEventArgs args)
    {
        if (args.Handled || Popup.Child == null) return false;
        return KeyboardAcceleratorHost.TryInvoke(Popup.Child.GetVisualDescendants().OfType<Control>(), args, true);
    }
}
