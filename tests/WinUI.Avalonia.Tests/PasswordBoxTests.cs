using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Input.TextInput;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class PasswordBoxTests : IDisposable
{
    private readonly W.PasswordBox _box = new() { Width = 260 };
    private readonly TextBox _other = new() { Width = 260 };
    private readonly Window _window = new() { Width = 480, Height = 180 };
    private Button Peek => Assert.IsType<Button>(_box.InnerRightContent);

    public PasswordBoxTests()
    {
        _window.Content = new StackPanel { Children = { _box, _other } };
        _window.Show();
        _box.Focus();
        Pump();
    }

    private void Pump()
    {
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    }

    private TextInputMethodClient? Request()
    {
        var e = new TextInputMethodClientRequestedEventArgs { RoutedEvent = InputElement.TextInputMethodClientRequestedEvent };
        _box.RaiseEvent(e);
        return e.Client;
    }

    [AvaloniaFact]
    public void PeekRequiresFreshInputAndStopsWhenFocusMoves()
    {
        _box.Password = "prefilled";
        Assert.False(Peek.IsVisible);
        _window.KeyPressQwerty(PhysicalKey.F8, RawInputModifiers.Alt);
        Assert.False(_box.RevealPassword);
        _window.KeyReleaseQwerty(PhysicalKey.F8, RawInputModifiers.Alt);
        _box.Password = "";
        _window.KeyTextInput("fresh");
        Pump();
        Assert.True(Peek.IsVisible);
        _window.KeyPressQwerty(PhysicalKey.F8, RawInputModifiers.Alt);
        Assert.True(_box.RevealPassword);
        _window.KeyReleaseQwerty(PhysicalKey.F8, RawInputModifiers.Alt);
        Assert.False(_box.RevealPassword);
        _window.KeyPressQwerty(PhysicalKey.F8, RawInputModifiers.Alt);
        _other.Focus();
        _window.KeyReleaseQwerty(PhysicalKey.F8, RawInputModifiers.Alt);
        Assert.False(_box.RevealPassword);
        _box.Focus();
        Assert.False(Peek.IsVisible);
        _window.KeyTextInput("x");
        Assert.False(Peek.IsVisible);
    }

    [AvaloniaFact]
    public void ModeChangesAndResizeEndAPressWithoutChangingThePassword()
    {
        _window.KeyTextInput("demo");
        Pump();
        _window.KeyPressQwerty(PhysicalKey.F8, RawInputModifiers.Alt);
        _box.Width = 60;
        Pump();
        Assert.False(_box.RevealPassword);
        Assert.False(Peek.IsVisible);
        _box.Width = 260;
        Pump();
        Assert.True(Peek.IsVisible);
        Assert.False(_box.RevealPassword);
        _box.IsPasswordRevealButtonEnabled = false;
        Assert.Equal(W.PasswordRevealMode.Hidden, _box.PasswordRevealMode);
        _box.RevealPassword = true;
        Assert.False(_box.RevealPassword);
        _box.PasswordRevealMode = W.PasswordRevealMode.Visible;
        _other.Focus();
        Assert.True(_box.RevealPassword);
        _box.IsPasswordRevealButtonEnabled = true;
        Assert.Equal(W.PasswordRevealMode.Peek, _box.PasswordRevealMode);
        Assert.False(_box.RevealPassword);
        Assert.Equal("demo", _box.Password);
    }

    [AvaloniaFact]
    public void ChangingIsSynchronousAndCancellationRollsBackBothProperties()
    {
        var changing = new List<string?>();
        var changed = 0;
        _box.PasswordChanging += (_, args) =>
        {
            Assert.True(args.IsContentChanging);
            Assert.Equal(args.NewPassword, _box.Password);
            Assert.Equal(_box.Password, _box.Text);
            args.Cancel = args.NewPassword == "reject";
            changing.Add(args.NewPassword);
        };
        _window.AddHandler(W.PasswordBox.PasswordChangedEvent, (_, _) => changed++);
        _box.Password = "one";
        _box.Password = "one";
        _box.Text = "reject";
        Assert.Equal("one", _box.Text);
        _box.Password = "reject";
        Assert.Equal("one", _box.Password);
        _box.Text = "two";
        Assert.Equal(new[] { "one", "reject", "reject", "two" }, changing);
        Assert.Equal(0, changed);
        Pump();
        Assert.Equal(2, changed);
        Assert.Equal("two", _box.Password);
    }

    [AvaloniaFact]
    public void ProgrammaticFocusDefersInputAndCompositionCannotReadTheSecret()
    {
        _other.Focus();
        _box.PreventKeyboardDisplayOnProgrammaticFocus = true;
        _box.Focus();
        Assert.Null(Request());
        _window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.None);
        _window.KeyReleaseQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.None);
        _window.KeyTextInput("example");
        _box.PasswordRevealMode = W.PasswordRevealMode.Visible;
        var client = Assert.IsAssignableFrom<TextInputMethodClient>(Request());
        Assert.False(client.SupportsSurroundingText);
        Assert.Empty(client.SurroundingText);
        Assert.True(TextInputOptions.GetIsSensitive(_box));
        Assert.False(TextInputOptions.GetShowSuggestions(_box));
        _box.InputScope = TextInputContentType.Pin;
        Assert.Equal(TextInputContentType.Pin, TextInputOptions.GetContentType(_box));
        var provider = Assert.IsAssignableFrom<IValueProvider>(ControlAutomationPeer.CreatePeerForElement(_box));
        Assert.Null(provider.Value);
        provider.SetValue("updated");
        Assert.Equal("updated", _box.Password);
        Assert.Null(provider.Value);
        _box.IsReadOnly = true;
        Assert.Throws<InvalidOperationException>(() => provider.SetValue("changed"));
    }

    [AvaloniaFact]
    public async Task ClipboardCannotExportEvenViaBaseMethodsAndPasteIsCancellable()
    {
        var clipboard = _window.Clipboard!;
        await clipboard.SetTextAsync("clipboard");
        _other.Focus();
        _box.Focus();
        Pump();
        Assert.True(_box.CanPasteClipboardContent);
        _box.Password = "example";
        _box.SelectAll();
        ((TextBox)_box).Copy();
        ((TextBox)_box).Cut();
        Assert.Equal("clipboard", await clipboard.TryGetTextAsync());
        Assert.Equal("example", _box.Text);
        var calls = 0;
        _box.Paste += (_, args) => args.Handled = ++calls == 1;
        _box.PasteFromClipboard();
        Assert.Equal("example", _box.Password);
        _box.MaxLength = 4;
        _box.PasteFromClipboard();
        Pump();
        Assert.Equal("clip", _box.Password);
        _box.IsReadOnly = true;
        _box.PasteFromClipboard();
        Assert.Equal(2, calls);
        Assert.False(_box.CanPasteClipboardContent);
        Assert.False(_box.CanUndo);
    }

    [AvaloniaFact]
    public void DirectionAndSelectionColorApplyToThePresenterOnly()
    {
        _box.Password = "12 عربي";
        _box.SelectionHighlightColor = Brushes.Coral;
        Pump();
        var presenter = _box.GetVisualDescendants().OfType<TextPresenter>().Single();
        Assert.Equal(FlowDirection.RightToLeft, presenter.FlowDirection);
        Assert.Equal(FlowDirection.LeftToRight, _box.FlowDirection);
        Assert.Equal(Brushes.Coral, presenter.SelectionBrush);
        _box.SelectionHighlightColor = null;
        _box.TextReadingOrder = W.TextReadingOrder.UseFlowDirection;
        Assert.NotEqual(Brushes.Coral, presenter.SelectionBrush);
        Assert.Equal(FlowDirection.LeftToRight, presenter.FlowDirection);
    }

    [AvaloniaFact]
    public void CommandsAreRebuiltForTheCurrentTargetAndMayBeReopened()
    {
        var flyout = Assert.IsType<W.TextCommandBarFlyout>(_box.SelectionFlyout);
        _other.Focus();
        _other.Text = "public";
        _other.SelectAll();
        flyout.ShowAt(_other);
        Pump();
        Assert.Contains(flyout.PrimaryCommands.OfType<W.AppBarButton>(), b => b.Label == "Copy");
        flyout.Hide();
        Pump();
        _box.Focus();
        _box.Password = "secret";
        for (var pass = 0; pass < 2; pass++)
        {
            _box.ClearSelection();
            flyout.ShowAt(_box);
            Pump();
            Assert.True(flyout.IsOpen);
            var buttons = flyout.PrimaryCommands.OfType<W.AppBarButton>().ToList();
            Assert.DoesNotContain(buttons, b => b.Label is "Cut" or "Copy" or "Undo");
            var select = buttons.Single(b => b.Label == "Select all");
            select.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Pump();
            Assert.False(flyout.IsOpen);
            Assert.Equal(6, Math.Abs(_box.SelectionEnd - _box.SelectionStart));
        }
    }

    [AvaloniaFact]
    public void LegacyFlagIsUnsetInitiallyAndExplicitAssignmentsChooseTheMode()
    {
        Assert.False(_box.IsPasswordRevealButtonEnabled);
        Assert.Equal(W.PasswordRevealMode.Peek, _box.PasswordRevealMode);
        _box.IsPasswordRevealButtonEnabled = false;
        Assert.Equal(W.PasswordRevealMode.Hidden, _box.PasswordRevealMode);
        _box.PasswordRevealMode = W.PasswordRevealMode.Visible;
        Assert.False(_box.IsPasswordRevealButtonEnabled);
        _box.PasswordRevealMode = W.PasswordRevealMode.Peek;
        Assert.True(_box.IsPasswordRevealButtonEnabled);
    }

    [AvaloniaFact]
    public void NestedEditsAndBackspacePreserveTheCorrectRevealSession()
    {
        _box.PasswordChanging += (_, e) =>
        {
            if (e.NewPassword == "replace") _box.Password = "safe";
        };
        _box.Password = "replace";
        Assert.Equal("safe", _box.Password);
        Assert.Equal("safe", _box.Text);
        _box.Password = "";
        _window.KeyTextInput("new");
        _window.KeyPressQwerty(PhysicalKey.Backspace, RawInputModifiers.None);
        _window.KeyReleaseQwerty(PhysicalKey.Backspace, RawInputModifiers.None);
        Assert.Equal("ne", _box.Password);
        Assert.True(Peek.IsVisible);
        _box.Text = "x";
        Assert.False(Peek.IsVisible);
    }

    public void Dispose() => _window.Close();
}
