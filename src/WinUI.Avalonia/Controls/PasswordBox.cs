using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace WinUI.Avalonia.Controls;

public enum PasswordRevealMode
{
    Peek,
    Hidden,
    Visible
}

public class PasswordChangingEventArgs : RoutedEventArgs
{
    public PasswordChangingEventArgs(string? oldPassword, string? newPassword)
    {
        OldPassword = oldPassword;
        NewPassword = newPassword;
    }

    public string? OldPassword { get; }

    public string? NewPassword { get; }

    public bool Cancel { get; set; }
}

public sealed class PasswordBoxPasswordChangingEventArgs(string? oldPassword, string? newPassword)
    : PasswordChangingEventArgs(oldPassword, newPassword)
{
    public bool IsContentChanging => true;
}

public partial class PasswordBox : global::Avalonia.Controls.TextBox
{
    public static readonly StyledProperty<string?> PasswordProperty =
        AvaloniaProperty.Register<PasswordBox, string?>(nameof(Password), string.Empty,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<PasswordBox, object?>(nameof(Header));

    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<PasswordBox, IDataTemplate?>(nameof(HeaderTemplate));

    public static readonly StyledProperty<PasswordRevealMode> PasswordRevealModeProperty =
        AvaloniaProperty.Register<PasswordBox, PasswordRevealMode>(nameof(PasswordRevealMode));

    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<PasswordBox, string?>(nameof(Description));

    public static readonly StyledProperty<bool> IsPasswordRevealButtonEnabledProperty =
        AvaloniaProperty.Register<PasswordBox, bool>(nameof(IsPasswordRevealButtonEnabled));

    public static readonly StyledProperty<string?> PlaceholderTextProperty =
        AvaloniaProperty.Register<PasswordBox, string?>(nameof(PlaceholderText));

    private readonly Button _revealButton;
    private bool _syncingPassword;
    private bool _typing;
    private bool _canReveal;
    private bool _pointerPeek;
    private bool _keyboardPeek;
    private Window? _window;

    public static readonly RoutedEvent<RoutedEventArgs> PasswordChangedEvent =
        RoutedEvent.Register<PasswordBox, RoutedEventArgs>(nameof(PasswordChanged), RoutingStrategies.Bubble);

    static PasswordBox()
    {
        PasswordCharProperty.OverrideDefaultValue<PasswordBox>('\u25CF');
        IsUndoEnabledProperty.OverrideDefaultValue<PasswordBox>(false);
    }

    public PasswordBox()
    {
        InitializeInput();
        _revealButton = new Button
        {
            Classes = { "subtle" },
            Width = 32,
            Height = 28,
            MinHeight = 0,
            Padding = default,
            Focusable = false,
            IsTabStop = false,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Content = new SymbolIcon { Symbol = Symbol.View, FontSize = 16 },
        };
        AutomationProperties.SetName(_revealButton, "Show password");
        _revealButton.AddHandler(PointerPressedEvent, OnRevealPointerPressed, RoutingStrategies.Tunnel);
        _revealButton.AddHandler(PointerReleasedEvent, (_, _) => StopPointerPeek(), RoutingStrategies.Tunnel);
        _revealButton.PointerCaptureLost += (_, _) => StopPointerPeek();
        _revealButton.Click += (_, _) => StopPointerPeek();
        InnerRightContent = _revealButton;
        SizeChanged += (_, _) => UpdateReveal();
        AttachedToVisualTree += (_, _) =>
        {
            _window = TopLevel.GetTopLevel(this) as Window;
            if (_window != null) _window.Deactivated += OnDeactivated;
        };
        DetachedFromVisualTree += (_, _) =>
        {
            if (_window != null) _window.Deactivated -= OnDeactivated;
            _window = null;
            ResetSession();
        };
        UpdateReveal();
    }

    public string? Password
    {
        get => GetValue(PasswordProperty);
        set => SetValue(PasswordProperty, value);
    }

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public IDataTemplate? HeaderTemplate
    {
        get => GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    public PasswordRevealMode PasswordRevealMode
    {
        get => GetValue(PasswordRevealModeProperty);
        set
        {
            SetValue(PasswordRevealModeProperty, value);
            SetCurrentValue(IsPasswordRevealButtonEnabledProperty, value == PasswordRevealMode.Peek);
        }
    }

    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public bool IsPasswordRevealButtonEnabled
    {
        get => GetValue(IsPasswordRevealButtonEnabledProperty);
        set
        {
            SetValue(IsPasswordRevealButtonEnabledProperty, value);
            SetCurrentValue(PasswordRevealModeProperty, value ? PasswordRevealMode.Peek : PasswordRevealMode.Hidden);
        }
    }

    public string? PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public event EventHandler<RoutedEventArgs>? PasswordChanged
    {
        add => AddHandler(PasswordChangedEvent, value);
        remove => RemoveHandler(PasswordChangedEvent, value);
    }

    public event EventHandler<PasswordBoxPasswordChangingEventArgs>? PasswordChanging;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PasswordProperty || change.Property == TextProperty)
        {
            if (_syncingPassword) return;
            ChangePassword(change.GetOldValue<string?>() ?? "", change.GetNewValue<string?>() ?? "",
                change.Property == TextProperty);
            return;
        }
        else if (change.Property == HeaderProperty) FluentHeader.SetHeader(this, Header);
        else if (change.Property == HeaderTemplateProperty) FluentHeader.SetHeaderTemplate(this, HeaderTemplate);
        else if (change.Property == DescriptionProperty) FluentHeader.SetDescription(this, Description);
        else if (change.Property == PlaceholderTextProperty) SetCurrentValue(WatermarkProperty, PlaceholderText);
        else if (change.Property == PasswordCharProperty && PasswordChar == '\0')
            SetCurrentValue(PasswordCharProperty, '\u25CF');
        else if (change.Property == PasswordRevealModeProperty)
        {
            SetCurrentValue(IsPasswordRevealButtonEnabledProperty, PasswordRevealMode == PasswordRevealMode.Peek);
            StopPeek();
        }
        else if (change.Property == IsPasswordRevealButtonEnabledProperty)
        {
            if (IsPasswordRevealButtonEnabled != (PasswordRevealMode == PasswordRevealMode.Peek))
                SetCurrentValue(PasswordRevealModeProperty,
                    IsPasswordRevealButtonEnabled ? PasswordRevealMode.Peek : PasswordRevealMode.Hidden);
        }
        else if (change.Property == RevealPasswordProperty || change.Property == IsEffectivelyEnabledProperty ||
                 change.Property == FontSizeProperty || change.Property == IsVisibleProperty)
            UpdateReveal();
        UpdateInputProperty(change.Property);
    }

    private void ChangePassword(string previous, string value, bool textChanged)
    {
        Synchronize(value);
        if (previous == value) return;
        var args = new PasswordBoxPasswordChangingEventArgs(previous, value);
        var typing = textChanged && _typing;
        _typing = false;
        PasswordChanging?.Invoke(this, args);
        if ((Password ?? "") != value) return;
        if (args.Cancel)
        {
            Synchronize(previous);
            return;
        }

        // Only credentials entered from an empty field during this focus session can be peeked.
        if (value.Length == 0) _canReveal = IsFocused;
        else if (!typing) _canReveal = false;
        UpdateInputProperty(TextProperty);
        UpdateReveal();
        Dispatcher.UIThread.Post(() => RaiseEvent(new RoutedEventArgs(PasswordChangedEvent)));
    }

    private void Synchronize(string value)
    {
        _syncingPassword = true;
        try
        {
            if (Password != value) SetCurrentValue(PasswordProperty, value);
            if (Text != value) SetCurrentValue(TextProperty, value);
        }
        finally { _syncingPassword = false; }
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        _typing = true;
        try { base.OnTextInput(e); }
        finally { _typing = false; }
    }

    protected override void OnGotFocus(GotFocusEventArgs e)
    {
        base.OnGotFocus(e);
        _canReveal = string.IsNullOrEmpty(Password);
        UpdateReveal();
        StartInputSession(e);
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        ResetSession();
        base.OnLostFocus(e);
    }

    private void OnDeactivated(object? sender, EventArgs e) => ResetSession();

    private void ResetSession()
    {
        _canReveal = false;
        StopPeek();
        EndInputSession();
    }

    private static readonly Lazy<bool> RevealBlocked = new(ReadRevealPolicy);

    private static bool ReadRevealPolicy()
    {
        if (!OperatingSystem.IsWindows()) return false;
        const string path = @"SOFTWARE\Policies\Microsoft\Windows\CredUI";
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(path)
                ?? Microsoft.Win32.Registry.CurrentUser.OpenSubKey(path);
            return key?.GetValue("DisablePasswordReveal") is int value && value != 0;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            return true;
        }
    }

    private void UpdateReveal()
    {
        if (_revealButton == null) return;
        var available = !RevealBlocked.Value && PasswordRevealMode == PasswordRevealMode.Peek && _canReveal && IsFocused &&
                        IsEffectivelyEnabled && IsVisible && !string.IsNullOrEmpty(Password) &&
                        Bounds.Width > 5 * FontSize;
        if (!available) _pointerPeek = _keyboardPeek = false;
        _revealButton.IsVisible = available;
        var show = PasswordRevealMode == PasswordRevealMode.Visible || _pointerPeek || _keyboardPeek;
        if (RevealPassword != show) SetCurrentValue(RevealPasswordProperty, show);
    }

    private void StopPeek()
    {
        _pointerPeek = _keyboardPeek = false;
        UpdateReveal();
    }

    private void StopPointerPeek()
    {
        _pointerPeek = false;
        UpdateReveal();
    }

    private void OnRevealPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!_revealButton.IsVisible || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _pointerPeek = true;
        UpdateReveal();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        ResumeInput();
        if (e.Key == Key.F8 && e.KeyModifiers == KeyModifiers.Alt && _revealButton.IsVisible)
        {
            _keyboardPeek = e.Handled = true;
            UpdateReveal();
            return;
        }
        _typing = e.Key is Key.Back or Key.Delete;
        try { base.OnKeyDown(e); }
        finally { _typing = false; }
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (_keyboardPeek && e.Key is Key.F8 or Key.LeftAlt or Key.RightAlt)
        {
            _keyboardPeek = false;
            UpdateReveal();
            e.Handled = true;
        }
        base.OnKeyUp(e);
    }
}
