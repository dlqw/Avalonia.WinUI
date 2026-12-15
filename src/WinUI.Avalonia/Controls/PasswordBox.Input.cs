using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Input.TextInput;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public partial class PasswordBox
{
    public static readonly StyledProperty<TextInputContentType> InputScopeProperty =
        AvaloniaProperty.Register<PasswordBox, TextInputContentType>(nameof(InputScope), TextInputContentType.Password);

    public static readonly StyledProperty<TextReadingOrder> TextReadingOrderProperty =
        AvaloniaProperty.Register<PasswordBox, TextReadingOrder>(nameof(TextReadingOrder), TextReadingOrder.DetectFromContent);

    public static readonly StyledProperty<IBrush?> SelectionHighlightColorProperty =
        TextBox.SelectionHighlightColorProperty.AddOwner<PasswordBox>();

    public static readonly StyledProperty<FlyoutBase?> SelectionFlyoutProperty =
        TextBox.SelectionFlyoutProperty.AddOwner<PasswordBox>();

    public static readonly StyledProperty<bool> PreventKeyboardDisplayOnProgrammaticFocusProperty =
        AvaloniaProperty.Register<PasswordBox, bool>(nameof(PreventKeyboardDisplayOnProgrammaticFocus));

    public static readonly DirectProperty<PasswordBox, bool> CanPasteClipboardContentProperty =
        AvaloniaProperty.RegisterDirect<PasswordBox, bool>(nameof(CanPasteClipboardContent), box => box.CanPasteClipboardContent);

    private readonly TextCommandBarFlyout _defaultCommands = new();
    private bool _canPaste;
    private bool _deferKeyboard;
    private SensitiveClient? _client;
    private int _editVersion;
    private int _clipboardRequest;
    private IDisposable? _selectionBrush;
    private IDisposable? _readingOrder;
    private TextPresenter? _presenter;

    public TextInputContentType InputScope
    {
        get => GetValue(InputScopeProperty);
        set => SetValue(InputScopeProperty, value);
    }

    public TextReadingOrder TextReadingOrder
    {
        get => GetValue(TextReadingOrderProperty);
        set => SetValue(TextReadingOrderProperty, value);
    }

    public IBrush? SelectionHighlightColor
    {
        get => GetValue(SelectionHighlightColorProperty);
        set => SetValue(SelectionHighlightColorProperty, value);
    }

    public FlyoutBase? SelectionFlyout
    {
        get => GetValue(SelectionFlyoutProperty);
        set => SetValue(SelectionFlyoutProperty, value);
    }

    public bool PreventKeyboardDisplayOnProgrammaticFocus
    {
        get => GetValue(PreventKeyboardDisplayOnProgrammaticFocusProperty);
        set => SetValue(PreventKeyboardDisplayOnProgrammaticFocusProperty, value);
    }

    public bool CanPasteClipboardContent => _canPaste;
    public event EventHandler<ContextMenuOpeningEventArgs>? ContextMenuOpening;
    public new event EventHandler<TextControlPasteEventArgs>? Paste;
    public event EventHandler<Exception>? ClipboardOperationFailed;

    public void PasteFromClipboard() => base.Paste();

    private void InitializeInput()
    {
        TextInputOptions.SetIsSensitive(this, true);
        TextInputOptions.SetShowSuggestions(this, false);
        TextInputOptions.SetContentType(this, InputScope);
        SetCurrentValue(SelectionFlyoutProperty, _defaultCommands);
        CopyingToClipboard += BlockExport;
        CuttingToClipboard += BlockExport;
        PastingFromClipboard += OnPasting;
        ContextRequested += OnContextRequest;
        AddHandler(TextInputMethodClientRequestedEvent, OnClientRequested);
    }

    private static void BlockExport(object? sender, RoutedEventArgs e) => e.Handled = true;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _presenter = e.NameScope.Find<TextPresenter>("PART_TextPresenter");
        UpdateInputProperty(SelectionHighlightColorProperty);
        UpdateInputProperty(TextReadingOrderProperty);
    }

    private void UpdateInputProperty(AvaloniaProperty property)
    {
        if (property == SelectionHighlightColorProperty)
        {
            _selectionBrush?.Dispose();
            _selectionBrush = SelectionHighlightColor is { } brush
                ? _presenter?.SetValue(TextPresenter.SelectionBrushProperty, brush, BindingPriority.StyleTrigger)
                : null;
        }
        if (property == TextReadingOrderProperty || property == TextProperty)
        {
            _readingOrder?.Dispose();
            _readingOrder = TextBox.ApplyReadingOrder(_presenter, Text, TextReadingOrder);
        }
        if (property == InputScopeProperty) TextInputOptions.SetContentType(this, InputScope);
        if (property == PreventKeyboardDisplayOnProgrammaticFocusProperty && !PreventKeyboardDisplayOnProgrammaticFocus)
            ResumeInput();
        if (property == TextProperty || property == IsReadOnlyProperty || property == IsEffectivelyEnabledProperty)
            _editVersion++;
        if (IsFocused && (property == IsReadOnlyProperty || property == IsEffectivelyEnabledProperty))
            RefreshClipboard();
    }

    private void StartInputSession(GotFocusEventArgs e)
    {
        _deferKeyboard = PreventKeyboardDisplayOnProgrammaticFocus && e.NavigationMethod == NavigationMethod.Unspecified;
        if (_deferKeyboard) RequeryInput();
        RefreshClipboard();
    }

    private void EndInputSession()
    {
        _editVersion++;
        _clipboardRequest++;
        _deferKeyboard = false;
        SetAndRaise(CanPasteClipboardContentProperty, ref _canPaste, false);
        if (_defaultCommands.IsOpen) _defaultCommands.Hide();
    }

    private void ResumeInput()
    {
        if (!_deferKeyboard) return;
        _deferKeyboard = false;
        RequeryInput();
    }

    private void RequeryInput() => RaiseEvent(new RoutedEventArgs(InputMethod.TextInputMethodClientRequeryRequestedEvent));

    private void OnClientRequested(object? sender, TextInputMethodClientRequestedEventArgs e)
    {
        if (_deferKeyboard || IsReadOnly) e.Client = null;
        else if (e.Client is { } inner) e.Client = _client ??= new SensitiveClient(inner);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        ResumeInput();
        base.OnPointerPressed(e);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (SelectionStart != SelectionEnd && e.InitialPressMouseButton == MouseButton.Left &&
            (e.Pointer.Type != PointerType.Mouse || SelectionFlyout != _defaultCommands))
            SelectionFlyout?.ShowAt(this);
    }

    private async void OnContextRequest(object? sender, ContextRequestedEventArgs e)
    {
        e.TryGetPosition(this, out var point);
        var args = new ContextMenuOpeningEventArgs(point);
        ContextMenuOpening?.Invoke(this, args);
        if (args.Handled) { e.Handled = true; return; }
        if (e.Handled || ContextMenu != null || ContextFlyout != null || !IsEffectivelyEnabled) return;
        e.Handled = true;
        if (!IsFocused) Focus();
        if (await QueryClipboardAsync() && IsFocused) _defaultCommands.ShowAt(this);
    }

    private async void RefreshClipboard() => await QueryClipboardAsync();

    private async Task<bool> QueryClipboardAsync()
    {
        var request = ++_clipboardRequest;
        var available = false;
        if (!IsReadOnly && IsEffectivelyEnabled && TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
        {
            try { available = (await clipboard.GetDataFormatsAsync()).Contains(DataFormat.Text); }
            catch (Exception ex) when (IsClipboardFailure(ex)) { ClipboardOperationFailed?.Invoke(this, ex); }
        }
        if (request != _clipboardRequest) return false;
        SetAndRaise(CanPasteClipboardContentProperty, ref _canPaste, available);
        return true;
    }

    private async void OnPasting(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (IsReadOnly || !IsEffectivelyEnabled) return;
        var args = new TextControlPasteEventArgs();
        Paste?.Invoke(this, args);
        if (args.Handled || IsReadOnly || !IsEffectivelyEnabled ||
            TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard) return;

        var range = (_editVersion, SelectionStart, SelectionEnd);
        string? value;
        try { value = await clipboard.TryGetTextAsync(); }
        catch (Exception ex) when (IsClipboardFailure(ex))
        {
            ClipboardOperationFailed?.Invoke(this, ex);
            return;
        }
        if (string.IsNullOrEmpty(value) || range != (_editVersion, SelectionStart, SelectionEnd)) return;
        OnTextInput(new TextInputEventArgs { RoutedEvent = TextInputEvent, Text = value });
    }

    private static bool IsClipboardFailure(Exception error) =>
        error is TimeoutException or ExternalException or InvalidOperationException or NotSupportedException or IOException;

    protected override AutomationPeer OnCreateAutomationPeer() => new PasswordPeer(this);

    // The framework's TextBoxAutomationPeer publishes the old and new text on every edit.
    private sealed class PasswordPeer(PasswordBox owner) : ControlAutomationPeer(owner), IValueProvider
    {
        public bool IsReadOnly => owner.IsReadOnly;
        public string? Value => null;

        public void SetValue(string? value)
        {
            if (IsReadOnly || !owner.IsEffectivelyEnabled) throw new InvalidOperationException();
            owner.SetCurrentValue(PasswordProperty, value ?? "");
        }

        protected override string GetClassNameCore() => nameof(PasswordBox);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Edit;
        protected override string? GetNameCore() => base.GetNameCore() ?? owner.Header as string;
        protected override string? GetPlaceholderTextCore() => owner.PlaceholderText;
        protected override IReadOnlyList<AutomationPeer>? GetChildrenCore() => Array.Empty<AutomationPeer>();
    }

    // Keep composition and caret tracking, but never give the IME surrounding text, even during Peek.
    private sealed class SensitiveClient : TextInputMethodClient
    {
        private readonly TextInputMethodClient _inner;

        public SensitiveClient(TextInputMethodClient inner)
        {
            _inner = inner;
            inner.TextViewVisualChanged += (_, _) => RaiseTextViewVisualChanged();
            inner.CursorRectangleChanged += (_, _) => RaiseCursorRectangleChanged();
            inner.SelectionChanged += (_, _) => RaiseSelectionChanged();
            inner.ResetRequested += (_, _) => RequestReset();
            inner.InputPaneActivationRequested += (_, _) => RaiseInputPaneActivationRequested();
        }

        public override Visual TextViewVisual => _inner.TextViewVisual;
        public override bool SupportsPreedit => _inner.SupportsPreedit;
        public override bool SupportsSurroundingText => false;
        public override string SurroundingText => string.Empty;
        public override Rect CursorRectangle => _inner.CursorRectangle;
        public override TextSelection Selection { get => _inner.Selection; set => _inner.Selection = value; }
        public override void SetPreeditText(string? text) => _inner.SetPreeditText(text);
        public override void SetPreeditText(string? text, int? cursorPos) => _inner.SetPreeditText(text, cursorPos);

        public override void ExecuteContextMenuAction(ContextMenuAction action)
        {
            if (action is ContextMenuAction.Paste or ContextMenuAction.SelectAll) _inner.ExecuteContextMenuAction(action);
        }
    }
}
