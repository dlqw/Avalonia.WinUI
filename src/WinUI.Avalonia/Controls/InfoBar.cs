using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Controls.Templates;
using Avalonia.Styling;
using System.Windows.Input;

namespace WinUI.Avalonia.Controls;

public enum InfoBarSeverity
{
    Informational,
    Success,
    Warning,
    Error,
}

public sealed class InfoBarClosingEventArgs(InfoBarCloseReason reason) : EventArgs
{
    public InfoBarCloseReason Reason { get; } = reason;
    public bool Cancel { get; set; }
}

public class InfoBarClosedEventArgs : RoutedEventArgs
{
    public InfoBarClosedEventArgs(InfoBarCloseReason reason)
    {
        Reason = reason;
    }

    public InfoBarCloseReason Reason { get; }
}

public enum InfoBarCloseReason
{
    CloseButton,
    Programmatic,
}

public class InfoBar : TemplatedControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<InfoBar, string?>(nameof(Title));
    public static readonly StyledProperty<string?> MessageProperty =
        AvaloniaProperty.Register<InfoBar, string?>(nameof(Message));
    public static readonly StyledProperty<InfoBarSeverity> SeverityProperty =
        AvaloniaProperty.Register<InfoBar, InfoBarSeverity>(nameof(Severity), InfoBarSeverity.Informational);
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<InfoBar, bool>(nameof(IsOpen), false);
    public static readonly StyledProperty<bool> IsClosableProperty =
        AvaloniaProperty.Register<InfoBar, bool>(nameof(IsClosable), true);
    public static readonly StyledProperty<object?> ActionButtonProperty =
        AvaloniaProperty.Register<InfoBar, object?>(nameof(ActionButton));
    public static readonly StyledProperty<ICommand?> CloseButtonCommandProperty =
        AvaloniaProperty.Register<InfoBar, ICommand?>(nameof(CloseButtonCommand));
    public static readonly StyledProperty<object?> CloseButtonCommandParameterProperty =
        AvaloniaProperty.Register<InfoBar, object?>(nameof(CloseButtonCommandParameter));
    public static readonly StyledProperty<IconSource?> IconSourceProperty =
        AvaloniaProperty.Register<InfoBar, IconSource?>(nameof(IconSource));

    public static readonly StyledProperty<bool> IsIconVisibleProperty =
        AvaloniaProperty.Register<InfoBar, bool>(nameof(IsIconVisible), true);

    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<InfoBar, object?>(nameof(Content));

    public static readonly StyledProperty<IDataTemplate?> ContentTemplateProperty =
        AvaloniaProperty.Register<InfoBar, IDataTemplate?>(nameof(ContentTemplate));

    private FontIcon? _icon;
    private FontIcon? _iconBackground;
    public static readonly StyledProperty<ControlTheme?> CloseButtonStyleProperty =
        AvaloniaProperty.Register<InfoBar, ControlTheme?>(nameof(CloseButtonStyle));
    public static readonly DirectProperty<InfoBar, InfoBarTemplateSettings> TemplateSettingsProperty =
        AvaloniaProperty.RegisterDirect<InfoBar, InfoBarTemplateSettings>(nameof(TemplateSettings), bar => bar.TemplateSettings);
    public InfoBarTemplateSettings TemplateSettings { get; } = new();
    public ControlTheme? CloseButtonStyle
    {
        get => GetValue(CloseButtonStyleProperty);
        set => SetValue(CloseButtonStyleProperty, value);
    }

    public event EventHandler<InfoBarOpenedEventArgs>? Opened;
    private Grid? _iconArea;
    private Viewbox? _iconSource;
    private Button? _closeButton;
    private Border? _root;
    public event EventHandler<InfoBarClosingEventArgs>? Closing;
    private bool _restoring;
    private int _changeId;
    private InfoBarCloseReason _closeReason = InfoBarCloseReason.Programmatic;

    public static readonly RoutedEvent<InfoBarClosedEventArgs> ClosedEvent =
        RoutedEvent.Register<InfoBar, InfoBarClosedEventArgs>(nameof(Closed), RoutingStrategies.Bubble);

    static InfoBar()
    {
        AffectsRender<InfoBar>(SeverityProperty);
    }

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Message
    {
        get => GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public InfoBarSeverity Severity
    {
        get => GetValue(SeverityProperty);
        set => SetValue(SeverityProperty, value);
    }

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public bool IsClosable
    {
        get => GetValue(IsClosableProperty);
        set => SetValue(IsClosableProperty, value);
    }

    public object? ActionButton
    {
        get => GetValue(ActionButtonProperty);
        set => SetValue(ActionButtonProperty, value);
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

    public IconSource? IconSource
    {
        get => GetValue(IconSourceProperty);
        set => SetValue(IconSourceProperty, value);
    }

    public bool IsIconVisible
    {
        get => GetValue(IsIconVisibleProperty);
        set => SetValue(IsIconVisibleProperty, value);
    }

    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    public IDataTemplate? ContentTemplate
    {
        get => GetValue(ContentTemplateProperty);
        set => SetValue(ContentTemplateProperty, value);
    }

    public event EventHandler<InfoBarClosedEventArgs>? Closed
    {
        add => AddHandler(ClosedEvent, value);
        remove => RemoveHandler(ClosedEvent, value);
    }

    public event EventHandler<RoutedEventArgs>? CloseButtonClick;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_closeButton is not null)
            _closeButton.Click -= OnCloseButtonClick;

        base.OnApplyTemplate(e);
        _icon = e.NameScope.Find<FontIcon>("PART_Icon");
        _iconBackground = e.NameScope.Find<FontIcon>("PART_IconBackground");
        _iconArea = e.NameScope.Find<Grid>("PART_IconArea");
        _iconSource = e.NameScope.Find<Viewbox>("PART_IconSource");
        _closeButton = e.NameScope.Find<Button>("PART_CloseButton");
        _root = e.NameScope.Find<Border>("PART_Root");
        if (_root is not null)
        {
            _root.IsVisible = IsOpen;
            _root.Opacity = IsOpen ? 1 : 0;
        }
        if (_closeButton is not null)
            _closeButton.Click += OnCloseButtonClick;
        UpdateVisuals();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IconSourceProperty) TemplateSettings.IconElement = IconSource?.CreateIconElement();
        if (change.Property == SeverityProperty || change.Property == IconSourceProperty ||
            change.Property == IsIconVisibleProperty || change.Property == IsClosableProperty ||
            change.Property == CloseButtonCommandProperty || change.Property == CloseButtonCommandParameterProperty)
            UpdateVisuals();
        if (change.Property == IsOpenProperty)
            UpdateOpenState(change.GetNewValue<bool>());
    }

    private async void UpdateOpenState(bool isOpen)
    {
        var id = ++_changeId;
        if (isOpen)
        {
            if (_root != null)
            {
                _root.IsVisible = true;
                _root.IsHitTestVisible = true;
                _root.Opacity = 1;
            }
            if (!_restoring) Opened?.Invoke(this, new());
            return;
        }

        var reason = _closeReason;
        _closeReason = InfoBarCloseReason.Programmatic;
        var closing = new InfoBarClosingEventArgs(reason);
        Closing?.Invoke(this, closing);
        if (id != _changeId) return;
        if (closing.Cancel)
        {
            _restoring = true;
            try { SetCurrentValue(IsOpenProperty, true); }
            finally { _restoring = false; }
            return;
        }
        if (_root is not null)
        {
            _root.IsHitTestVisible = false;
            _root.Opacity = 0;
        }
        RaiseEvent(new InfoBarClosedEventArgs(reason) { RoutedEvent = ClosedEvent });
        await Task.Delay(167);
        if (id == _changeId && !IsOpen && _root is not null)
            _root.IsVisible = false;
    }

    private void UpdateVisuals()
    {
        if (_closeButton is not null)
        {
            _closeButton.IsVisible = IsClosable;
            _closeButton.IsEnabled = CloseButtonCommand is null
                || CloseButtonCommand.CanExecute(CloseButtonCommandParameter);
        }

        if (_iconArea != null) _iconArea.IsVisible = IsIconVisible;
        if (_iconSource is not null)
            _iconSource.IsVisible = IsIconVisible && IconSource is not null;

        var showStandardIcon = IsIconVisible && IconSource is null;
        if (_iconBackground is not null)
            _iconBackground.IsVisible = showStandardIcon;
        if (_icon is null)
            return;

        _icon.IsVisible = showStandardIcon;
        _icon.Glyph = Severity switch
        {
            InfoBarSeverity.Success => "\uF13E",
            InfoBarSeverity.Warning => "\uF13C",
            InfoBarSeverity.Error => "\uF13D",
            _ => "\uF13F",
        };
        PseudoClasses.Set(":informational", Severity == InfoBarSeverity.Informational);
        PseudoClasses.Set(":success", Severity == InfoBarSeverity.Success);
        PseudoClasses.Set(":warning", Severity == InfoBarSeverity.Warning);
        PseudoClasses.Set(":error", Severity == InfoBarSeverity.Error);
    }

    private void OnCloseButtonClick(object? sender, RoutedEventArgs e)
    {
        _closeReason = InfoBarCloseReason.CloseButton;
        CloseButtonClick?.Invoke(this, e);
        if (CloseButtonCommand is { } command && command.CanExecute(CloseButtonCommandParameter))
            command.Execute(CloseButtonCommandParameter);
        if (_closeReason == InfoBarCloseReason.CloseButton) SetCurrentValue(IsOpenProperty, false);
        e.Handled = true;
    }
}
