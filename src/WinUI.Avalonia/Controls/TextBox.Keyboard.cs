using Avalonia;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Interactivity;

namespace WinUI.Avalonia.Controls;

public partial class TextBox
{
    public static readonly StyledProperty<bool> PreventKeyboardDisplayOnProgrammaticFocusProperty =
        AvaloniaProperty.Register<TextBox, bool>(nameof(PreventKeyboardDisplayOnProgrammaticFocus));

    public bool PreventKeyboardDisplayOnProgrammaticFocus
    {
        get => GetValue(PreventKeyboardDisplayOnProgrammaticFocusProperty);
        set => SetValue(PreventKeyboardDisplayOnProgrammaticFocusProperty, value);
    }

    private bool _deferKeyboard;

    protected override void OnGotFocus(GotFocusEventArgs e)
    {
        _deferKeyboard = PreventKeyboardDisplayOnProgrammaticFocus && e.NavigationMethod == NavigationMethod.Unspecified;
        base.OnGotFocus(e);
        if (_deferKeyboard) RefreshInputClient();
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        _deferKeyboard = false;
        base.OnLostFocus(e);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        ResumeInput();
        base.OnPointerPressed(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        ResumeInput();
        base.OnKeyDown(e);
    }

    private void ResumeInput()
    {
        if (!_deferKeyboard) return;
        _deferKeyboard = false;
        RefreshInputClient();
    }

    private void RefreshInputClient() =>
        RaiseEvent(new RoutedEventArgs(InputMethod.TextInputMethodClientRequeryRequestedEvent));
}
