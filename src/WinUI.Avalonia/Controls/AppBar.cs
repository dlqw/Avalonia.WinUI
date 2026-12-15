using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public enum AppBarClosedDisplayMode { Compact, Minimal, Hidden }

public class AppBar : ContentControl
{
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<AppBar, bool>(nameof(IsOpen), defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<bool> IsStickyProperty =
        AvaloniaProperty.Register<AppBar, bool>(nameof(IsSticky));
    public static readonly StyledProperty<AppBarClosedDisplayMode> ClosedDisplayModeProperty =
        AvaloniaProperty.Register<AppBar, AppBarClosedDisplayMode>(nameof(ClosedDisplayMode));
    public static readonly StyledProperty<LightDismissOverlayMode> LightDismissOverlayModeProperty =
        AvaloniaProperty.Register<AppBar, LightDismissOverlayMode>(nameof(LightDismissOverlayMode));

    public AppBarTemplateSettings TemplateSettings { get; } = new();

    private Button? _more;
    private TopLevel? _root;
    private Border? _scrim;

    public bool IsOpen { get => GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    public bool IsSticky { get => GetValue(IsStickyProperty); set => SetValue(IsStickyProperty, value); }
    public AppBarClosedDisplayMode ClosedDisplayMode
    {
        get => GetValue(ClosedDisplayModeProperty);
        set => SetValue(ClosedDisplayModeProperty, value);
    }
    public LightDismissOverlayMode LightDismissOverlayMode
    {
        get => GetValue(LightDismissOverlayModeProperty);
        set => SetValue(LightDismissOverlayModeProperty, value);
    }

    public event EventHandler? Opening;
    public event EventHandler? Opened;
    public event EventHandler? Closing;
    public event EventHandler? Closed;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_more is not null) _more.Click -= Toggle;
        base.OnApplyTemplate(e);
        _more = e.NameScope.Find<Button>("PART_OverflowButton");
        if (_more is not null) _more.Click += Toggle;
        UpdateDisplay();
    }

    private void Toggle(object? sender, RoutedEventArgs e) => SetCurrentValue(IsOpenProperty, !IsOpen);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsOpenProperty)
        {
            var opening = IsOpen;
            (opening ? Opening : Closing)?.Invoke(this, EventArgs.Empty);
            if (opening != IsOpen) return;
            UpdateDisplay();
            OnOpenChanged();
            if (opening == IsOpen) (opening ? Opened : Closed)?.Invoke(this, EventArgs.Empty);
        }
        else if (change.Property == ClosedDisplayModeProperty || change.Property == LightDismissOverlayModeProperty ||
                 change.Property == IsStickyProperty) UpdateDisplay();
    }

    protected virtual void OnOpenChanged() { }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _root = TopLevel.GetTopLevel(this);
        UpdateDisplay();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (IsOpen) SetCurrentValue(IsOpenProperty, false);
        ClearDismissHandlers();
        _root = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void UpdateDisplay()
    {
        PseudoClasses.Set(":open", IsOpen);
        PseudoClasses.Set(":minimal", !IsOpen && ClosedDisplayMode == AppBarClosedDisplayMode.Minimal);
        PseudoClasses.Set(":hidden", !IsOpen && ClosedDisplayMode == AppBarClosedDisplayMode.Hidden);
        ClearDismissHandlers();
        if (!IsOpen || IsSticky || _root is null || this is CommandBarFlyoutCommandBar) return;
        _root.AddHandler(PointerPressedEvent, OnRootPressed, RoutingStrategies.Tunnel, true);
        _root.AddHandler(KeyDownEvent, OnRootKey, RoutingStrategies.Tunnel, true);
        if (LightDismissOverlayMode == LightDismissOverlayMode.On && OverlayLayer.GetOverlayLayer(this) is { } layer)
        {
            _scrim = new Border { Background = global::Avalonia.Media.Brush.Parse("#50000000"), IsHitTestVisible = false };
            layer.Children.Add(_scrim);
            layer.SizeChanged += ResizeScrim;
            PositionScrim(layer);
        }
    }

    private void ResizeScrim(object? sender, SizeChangedEventArgs e) => PositionScrim((OverlayLayer)sender!);

    private void PositionScrim(OverlayLayer layer)
    {
        if (_scrim is null) return;
        _scrim.Width = layer.Bounds.Width;
        _scrim.Height = layer.Bounds.Height;
        if (this.TranslatePoint(default, layer) is { } origin)
            _scrim.Clip = new global::Avalonia.Media.CombinedGeometry(global::Avalonia.Media.GeometryCombineMode.Exclude,
                new global::Avalonia.Media.RectangleGeometry(new Rect(layer.Bounds.Size)),
                new global::Avalonia.Media.RectangleGeometry(new Rect(origin, Bounds.Size)));
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        if (this is not CommandBar) TemplateSettings.Update(e.NewSize, false);
        if (_scrim?.Parent is OverlayLayer layer) PositionScrim(layer);
    }

    private void ClearDismissHandlers()
    {
        _root?.RemoveHandler(PointerPressedEvent, OnRootPressed);
        _root?.RemoveHandler(KeyDownEvent, OnRootKey);
        if (_scrim?.Parent is OverlayLayer layer)
        {
            layer.SizeChanged -= ResizeScrim;
            layer.Children.Remove(_scrim);
        }
        _scrim = null;
    }

    private void OnRootPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is Visual source && !ReferenceEquals(source, this) && !this.IsVisualAncestorOf(source)
            && !IsPopupSource(source)) SetCurrentValue(IsOpenProperty, false);
    }

    protected virtual bool IsPopupSource(Visual source) => false;

    private void OnRootKey(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || e.Handled) return;
        SetCurrentValue(IsOpenProperty, false);
        _more?.Focus(NavigationMethod.Tab);
        e.Handled = true;
    }
}
