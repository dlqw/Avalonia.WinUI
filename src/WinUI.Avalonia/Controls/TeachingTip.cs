using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Controls.Presenters;
using Avalonia.Layout;
using Avalonia.VisualTree;
using System.Windows.Input;

namespace WinUI.Avalonia.Controls;

public enum TeachingTipTailVisibility
{
    Auto,
    Visible,
    Collapsed
}

public enum TeachingTipHeroContentPlacementMode
{
    Auto,
    Top,
    Bottom
}

public enum TeachingTipPlacementMode
{
    Auto,
    Top,
    Bottom,
    Left,
    Right,
    TopRight,
    TopLeft,
    BottomRight,
    BottomLeft,
    LeftTop,
    LeftBottom,
    RightTop,
    RightBottom,
    Center
}

public partial class TeachingTip : ContentControl
{
    public static readonly StyledProperty<object?> TitleProperty =
        AvaloniaProperty.Register<TeachingTip, object?>(nameof(Title));

    public static readonly StyledProperty<string?> SubtitleProperty =
        AvaloniaProperty.Register<TeachingTip, string?>(nameof(Subtitle));

    public static readonly StyledProperty<IconSource?> IconSourceProperty =
        AvaloniaProperty.Register<TeachingTip, IconSource?>(nameof(IconSource));

    public static readonly StyledProperty<Control?> TargetProperty =
        AvaloniaProperty.Register<TeachingTip, Control?>(nameof(Target));

    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<TeachingTip, bool>(nameof(IsOpen), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> IsLightDismissEnabledProperty =
        AvaloniaProperty.Register<TeachingTip, bool>(nameof(IsLightDismissEnabled));

    public static readonly StyledProperty<TeachingTipPlacementMode> PreferredPlacementProperty =
        AvaloniaProperty.Register<TeachingTip, TeachingTipPlacementMode>(
            nameof(PreferredPlacement), TeachingTipPlacementMode.Auto);

    public static readonly StyledProperty<object?> ActionButtonContentProperty =
        AvaloniaProperty.Register<TeachingTip, object?>(nameof(ActionButtonContent));

    public static readonly StyledProperty<ICommand?> ActionButtonCommandProperty =
        AvaloniaProperty.Register<TeachingTip, ICommand?>(nameof(ActionButtonCommand));

    public static readonly StyledProperty<object?> ActionButtonCommandParameterProperty =
        AvaloniaProperty.Register<TeachingTip, object?>(nameof(ActionButtonCommandParameter));

    public static readonly StyledProperty<object?> HeroContentProperty =
        AvaloniaProperty.Register<TeachingTip, object?>(nameof(HeroContent));

    public static readonly StyledProperty<IDataTemplate?> HeroContentTemplateProperty =
        AvaloniaProperty.Register<TeachingTip, IDataTemplate?>(nameof(HeroContentTemplate));

    public static readonly StyledProperty<object?> CloseButtonContentProperty =
        AvaloniaProperty.Register<TeachingTip, object?>(nameof(CloseButtonContent));

    public static readonly StyledProperty<IDataTemplate?> CloseButtonContentTemplateProperty =
        AvaloniaProperty.Register<TeachingTip, IDataTemplate?>(nameof(CloseButtonContentTemplate));

    public static readonly StyledProperty<Thickness> PlacementMarginProperty =
        AvaloniaProperty.Register<TeachingTip, Thickness>(nameof(PlacementMargin));

    public static readonly StyledProperty<ControlTheme?> ActionButtonStyleProperty =
        AvaloniaProperty.Register<TeachingTip, ControlTheme?>(nameof(ActionButtonStyle));

    public static readonly StyledProperty<ControlTheme?> CloseButtonStyleProperty =
        AvaloniaProperty.Register<TeachingTip, ControlTheme?>(nameof(CloseButtonStyle));

    public static readonly DirectProperty<TeachingTip, TeachingTipTemplateSettings> TemplateSettingsProperty =
        AvaloniaProperty.RegisterDirect<TeachingTip, TeachingTipTemplateSettings>(nameof(TemplateSettings), tip => tip.TemplateSettings);

    public TeachingTipTemplateSettings TemplateSettings { get; } = new();

    public ControlTheme? ActionButtonStyle
    {
        get => GetValue(ActionButtonStyleProperty);
        set => SetValue(ActionButtonStyleProperty, value);
    }

    public ControlTheme? CloseButtonStyle
    {
        get => GetValue(CloseButtonStyleProperty);
        set => SetValue(CloseButtonStyleProperty, value);
    }

    public static readonly StyledProperty<ICommand?> CloseButtonCommandProperty =
        AvaloniaProperty.Register<TeachingTip, ICommand?>(nameof(CloseButtonCommand));

    public static readonly StyledProperty<object?> CloseButtonCommandParameterProperty =
        AvaloniaProperty.Register<TeachingTip, object?>(nameof(CloseButtonCommandParameter));

    public static readonly StyledProperty<TeachingTipHeroContentPlacementMode> HeroContentPlacementProperty =
        AvaloniaProperty.Register<TeachingTip, TeachingTipHeroContentPlacementMode>(nameof(HeroContentPlacement));

    public static readonly StyledProperty<bool> ShouldConstrainToRootBoundsProperty =
        AvaloniaProperty.Register<TeachingTip, bool>(nameof(ShouldConstrainToRootBounds), true);

    public static readonly StyledProperty<TeachingTipTailVisibility> TailVisibilityProperty =
        AvaloniaProperty.Register<TeachingTip, TeachingTipTailVisibility>(nameof(TailVisibility));

    private Popup? _popup;
    private Border? _beak;
    private ContentPresenter? _hero;
    private Button? _dismissButton;
    private Button? _closeButton;
    private Button? _actionButton;

    public object? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Subtitle
    {
        get => GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public IconSource? IconSource
    {
        get => GetValue(IconSourceProperty);
        set => SetValue(IconSourceProperty, value);
    }

    public Control? Target
    {
        get => GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public bool IsLightDismissEnabled
    {
        get => GetValue(IsLightDismissEnabledProperty);
        set => SetValue(IsLightDismissEnabledProperty, value);
    }

    public TeachingTipPlacementMode PreferredPlacement
    {
        get => GetValue(PreferredPlacementProperty);
        set => SetValue(PreferredPlacementProperty, value);
    }

    public object? ActionButtonContent
    {
        get => GetValue(ActionButtonContentProperty);
        set => SetValue(ActionButtonContentProperty, value);
    }

    public ICommand? ActionButtonCommand
    {
        get => GetValue(ActionButtonCommandProperty);
        set => SetValue(ActionButtonCommandProperty, value);
    }

    public object? ActionButtonCommandParameter
    {
        get => GetValue(ActionButtonCommandParameterProperty);
        set => SetValue(ActionButtonCommandParameterProperty, value);
    }

    public object? HeroContent
    {
        get => GetValue(HeroContentProperty);
        set => SetValue(HeroContentProperty, value);
    }

    public IDataTemplate? HeroContentTemplate
    {
        get => GetValue(HeroContentTemplateProperty);
        set => SetValue(HeroContentTemplateProperty, value);
    }

    public object? CloseButtonContent
    {
        get => GetValue(CloseButtonContentProperty);
        set => SetValue(CloseButtonContentProperty, value);
    }

    public IDataTemplate? CloseButtonContentTemplate
    {
        get => GetValue(CloseButtonContentTemplateProperty);
        set => SetValue(CloseButtonContentTemplateProperty, value);
    }

    public Thickness PlacementMargin
    {
        get => GetValue(PlacementMarginProperty);
        set => SetValue(PlacementMarginProperty, value);
    }

    public ICommand? CloseButtonCommand
    {
        get => GetValue(CloseButtonCommandProperty);
        set => SetValue(CloseButtonCommandProperty, value);
    }

    public object? CloseButtonCommandParameter
    {
        get => GetValue(CloseButtonCommandParameterProperty);
        set => SetValue(CloseButtonCommandParameterProperty, value);
    }

    public TeachingTipHeroContentPlacementMode HeroContentPlacement
    {
        get => GetValue(HeroContentPlacementProperty);
        set => SetValue(HeroContentPlacementProperty, value);
    }

    public bool ShouldConstrainToRootBounds
    {
        get => GetValue(ShouldConstrainToRootBoundsProperty);
        set => SetValue(ShouldConstrainToRootBoundsProperty, value);
    }

    public TeachingTipTailVisibility TailVisibility
    {
        get => GetValue(TailVisibilityProperty);
        set => SetValue(TailVisibilityProperty, value);
    }

    public event EventHandler<TeachingTipOpenedEventArgs>? Opened;
    public event EventHandler<TeachingTipClosingEventArgs>? Closing;
    public event EventHandler<TeachingTipClosedEventArgs>? Closed;
    public event EventHandler? ActionButtonClick;
    public event EventHandler? CloseButtonClick;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_popup is not null)
        {
            if (_popup.Child is { } child) child.LayoutUpdated -= OnPopupLayoutUpdated;
            _popup.Opened -= OnPopupOpened;
            _popup.Closed -= OnPopupClosed;
            _popup.CustomPopupPlacementCallback = null;
            _popup.Close();
        }
        if (_closeButton is not null) _closeButton.Click -= OnCloseClick;
        if (_dismissButton is not null) _dismissButton.Click -= OnCloseClick;
        if (_actionButton is not null) _actionButton.Click -= OnActionClick;

        base.OnApplyTemplate(e);
        _popup = e.NameScope.Find<Popup>("PART_Popup");
        _beak = e.NameScope.Find<Border>("PART_Beak");
        _hero = e.NameScope.Find<ContentPresenter>("PART_Hero");
        _closeButton = e.NameScope.Find<Button>("PART_CloseButton");
        _dismissButton = e.NameScope.Find<Button>("PART_DismissButton");
        _actionButton = e.NameScope.Find<Button>("PART_ActionButton");
        if (_closeButton is not null) _closeButton.Click += OnCloseClick;
        if (_dismissButton is not null) _dismissButton.Click += OnCloseClick;
        if (_actionButton is not null) _actionButton.Click += OnActionClick;
        UpdateButtons();
        if (_popup is null) return;
        _popup.Opened += OnPopupOpened;
        _popup.Closed += OnPopupClosed;
        ApplyPlacement();
        if (_pending != null) _popup.Open();
        else UpdateOpenState();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IconSourceProperty)
            TemplateSettings.IconElement = IconSource?.CreateIconElement();
        else if (change.Property == CloseButtonContentProperty || change.Property == ActionButtonContentProperty ||
                 change.Property == IsLightDismissEnabledProperty)
            UpdateButtons();
        else if (change.Property == IsOpenProperty)
            UpdateOpenState();
        else if (change.Property == PreferredPlacementProperty || change.Property == TargetProperty ||
                 change.Property == TailVisibilityProperty || change.Property == PlacementMarginProperty ||
                 change.Property == HeroContentPlacementProperty || change.Property == ShouldConstrainToRootBoundsProperty)
            ApplyPlacement();
    }

    private void UpdateButtons()
    {
        if (_dismissButton != null)
            _dismissButton.IsVisible = CloseButtonContent == null && !IsLightDismissEnabled;
        if (_actionButton != null)
            Grid.SetColumnSpan(_actionButton, CloseButtonContent == null ? 2 : 1);
        if (_closeButton != null)
        {
            Grid.SetColumn(_closeButton, ActionButtonContent == null ? 0 : 1);
            Grid.SetColumnSpan(_closeButton, ActionButtonContent == null ? 2 : 1);
        }
    }

    private TeachingTipClosingEventArgs? _pending;
    private TeachingTipCloseReason _reason;
    private bool _presented;
    private bool _allowClose;
    private bool _syncing;
    private bool _detached;

    private void UpdateOpenState()
    {
        if (_syncing || _popup == null || _detached) return;
        if (IsOpen)
        {
            _pending = null;
            if (_popup.IsOpen) return;
            ApplyPlacement();
            _popup.Open();
        }
        else if (_presented && _pending == null)
            RequestClose(TeachingTipCloseReason.Programmatic);
    }

    private void SyncOpen(bool value)
    {
        _syncing = true;
        try { SetCurrentValue(IsOpenProperty, value); }
        finally { _syncing = false; }
    }

    private void RequestClose(TeachingTipCloseReason reason)
    {
        if (!_presented || _pending != null || _allowClose) return;
        var args = new TeachingTipClosingEventArgs(this, reason);
        _pending = args;
        SyncOpen(false);
        try { Closing?.Invoke(this, args); }
        catch
        {
            args.Cancel = true;
            throw;
        }
        finally { args.Seal(); }
    }

    internal void CompleteClose(TeachingTipClosingEventArgs args)
    {
        // An old deferral cannot close a newly opened tip.
        if (!ReferenceEquals(args, _pending)) return;
        _pending = null;
        if (args.Cancel)
        {
            SyncOpen(true);
            return;
        }

        _reason = args.Reason;
        _allowClose = true;
        if (_popup?.IsOpen == true) _popup.Close();
        else FinishClose();
    }

    private TopLevel? _inputRoot;

    private void ListenForDismissal(TopLevel? root)
    {
        if (_inputRoot == root) return;
        if (_inputRoot != null)
        {
            _inputRoot.RemoveHandler(PointerPressedEvent, OnOutsidePress);
            _inputRoot.RemoveHandler(KeyDownEvent, OnDismissKey);
            if (_inputRoot is Window window) window.Deactivated -= OnDeactivated;
        }
        _inputRoot = root;
        if (root != null)
        {
            root.AddHandler(PointerPressedEvent, OnOutsidePress, RoutingStrategies.Tunnel);
            root.AddHandler(KeyDownEvent, OnDismissKey, RoutingStrategies.Tunnel);
            if (root is Window window) window.Deactivated += OnDeactivated;
        }
    }

    private void OnOutsidePress(object? sender, PointerPressedEventArgs e)
    {
        if (!IsLightDismissEnabled || e.Source is not Visual source || _popup?.IsInsidePopup(source) == true) return;
        e.Handled = true;
        RequestClose(TeachingTipCloseReason.LightDismiss);
    }

    private void OnDismissKey(object? sender, KeyEventArgs e)
    {
        if (!IsLightDismissEnabled || e.Key != Key.Escape) return;
        e.Handled = true;
        RequestClose(TeachingTipCloseReason.LightDismiss);
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        if (IsLightDismissEnabled) RequestClose(TeachingTipCloseReason.LightDismiss);
    }

    private void OnPopupOpened(object? sender, EventArgs e)
    {
        if (_popup?.Child is { } child)
        {
            child.LayoutUpdated -= OnPopupLayoutUpdated;
            child.LayoutUpdated += OnPopupLayoutUpdated;
            OnPopupLayoutUpdated(child, e);
        }
        if (_presented) return;
        ListenForDismissal(TopLevel.GetTopLevel(this));
        _presented = true;
        _allowClose = false;
        Opened?.Invoke(this, new TeachingTipOpenedEventArgs());
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        if (_popup?.Child is { } child) child.LayoutUpdated -= OnPopupLayoutUpdated;
        FinishClose();
    }

    private void FinishClose()
    {
        if (!_presented) return;
        var reason = _allowClose ? _reason : TeachingTipCloseReason.Programmatic;
        ListenForDismissal(null);
        _presented = false;
        _allowClose = false;
        _pending = null;
        SyncOpen(false);
        Closed?.Invoke(this, new TeachingTipClosedEventArgs(reason));
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _detached = true;
        _pending = null;
        if (_presented)
        {
            _reason = TeachingTipCloseReason.Programmatic;
            _allowClose = true;
            _popup?.Close();
            FinishClose();
        }
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _detached = false;
        UpdateOpenState();
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        if (_pending != null) return;
        CloseButtonClick?.Invoke(this, EventArgs.Empty);
        if (CloseButtonCommand?.CanExecute(CloseButtonCommandParameter) == true)
            CloseButtonCommand.Execute(CloseButtonCommandParameter);
        RequestClose(TeachingTipCloseReason.CloseButton);
    }

    private void OnActionClick(object? sender, RoutedEventArgs e)
    {
        if (_pending != null) return;
        ActionButtonClick?.Invoke(this, EventArgs.Empty);
        if (ActionButtonCommand?.CanExecute(ActionButtonCommandParameter) == true)
            ActionButtonCommand.Execute(ActionButtonCommandParameter);
    }
}
