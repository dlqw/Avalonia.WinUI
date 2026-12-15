using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Input.TextInput;
using Avalonia.Media;
using Avalonia.Threading;
using W = WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class RichEditTests : IDisposable
{
    private readonly W.RichEditBox _box = new() { Width = 360, Height = 140, IsSpellCheckEnabled = false };
    private readonly Window _window = new() { Width = 500, Height = 260 };
    private W.RichEditSelection Selection => _box.Document.Selection;

    private void Show()
    {
        _window.Content = _box;
        _window.Show();
        _box.Focus();
        Layout();
    }

    private void Layout()
    {
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    }

    private void Press(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.Control)
    {
        _window.KeyPressQwerty(key, modifiers);
        _window.KeyReleaseQwerty(key, modifiers);
        Layout();
    }

    [AvaloniaFact]
    public void RemovingAFormattedSpanKeepsAllFollowingRunsAndSupportsUndo()
    {
        _box.Text = "a中文🙂xyz";
        var document = _box.TextDocument;
        document.GetRange(1, 3).CharacterFormat.Bold = W.FormatEffect.On;
        document.GetRange(3, 5).CharacterFormat.Italic = W.FormatEffect.On;
        document.GetRange(5, 6).CharacterFormat.ForegroundColor = Colors.Orange;
        Assert.Equal("中文🙂", document.GetTextRange(5, 1));
        document.DeleteRange(5, 1);
        Assert.Equal("axyz", _box.Text);
        Assert.Equal(Colors.Orange, document.GetRange(1, 2).CharacterFormat.ForegroundColor);
        _box.Undo();
        Assert.Equal("a中文🙂xyz", _box.Text);
        Assert.Equal(W.FormatEffect.On, document.GetRange(3, 5).CharacterFormat.Italic);
        _box.Redo();
        Assert.Equal("axyz", _box.Text);
    }

    [AvaloniaFact]
    public void LengthUsesWholeTextElementsAndAppliesOnlyToUserInputOrExplicitLimit()
    {
        Show();
        _box.CharacterCasing = W.CharacterCasing.Upper;
        _box.MaxLength = 5;
        _box.Text = "unlimited";
        Assert.Equal("unlimited", _box.Text);
        Selection.SelectAll();
        _window.KeyTextInput("a🙂x👩‍💻");
        Assert.Equal("A🙂X", _box.Text);
        Press(PhysicalKey.Backspace, RawInputModifiers.None);
        Press(PhysicalKey.Backspace, RawInputModifiers.None);
        Assert.Equal("A", _box.Text);
        _box.Document.SetText(W.TextSetOptions.CheckTextLimit, "a👩‍💻");
        Assert.Equal("a", _box.Text);
        Assert.Throws<ArgumentException>(() => _box.MaxLength = -1);
    }

    [AvaloniaFact]
    public void SelectionCancellationAndReadOnlyModeProtectFormattingAndUndo()
    {
        _box.Text = "one\ntwo\nthree";
        Show();
        _box.SelectionChanging += (_, e) => e.Cancel = e.SelectionLength == 3;
        Selection.SetRange(0, 3);
        Assert.True(Selection.IsEmpty);
        Selection.SetRange(0, 2);
        var changing = new List<bool>();
        _box.TextChanging += (_, e) => changing.Add(e.IsContentChanging);
        _box.DisabledFormattingAccelerators = W.DisabledFormattingAccelerators.Bold;
        Press(PhysicalKey.B);
        Assert.Equal(W.FormatEffect.Off, Selection.CharacterFormat.Bold);
        Press(PhysicalKey.I);
        Assert.Equal(W.FormatEffect.On, Selection.CharacterFormat.Italic);
        _box.IsReadOnly = true;
        Press(PhysicalKey.Z);
        Press(PhysicalKey.U);
        Press(PhysicalKey.Delete, RawInputModifiers.None);
        Assert.Equal(new[] { false }, changing);
        Assert.Equal(W.FormatEffect.On, Selection.CharacterFormat.Italic);
        Assert.Equal("one\ntwo\nthree", _box.Text);
        Press(PhysicalKey.ArrowRight, RawInputModifiers.None);
        Assert.True(Selection.IsEmpty);
    }

    [AvaloniaFact]
    public void LinesUseDocumentCoordinatesWithHeaderAlignmentAndReverseSelection()
    {
        _box.Header = "Subject";
        // Use matching advances to check the index while preserving the visual X coordinate.
        _box.Text = "abcd\nefgh\nefgh";
        _box.HorizontalTextAlignment = TextAlignment.Right;
        Show();
        Selection.SetRange(7, 7);
        Press(PhysicalKey.ArrowDown, RawInputModifiers.None);
        Assert.Equal(12, Selection.StartPosition);
        Press(PhysicalKey.ArrowUp, RawInputModifiers.None);
        Assert.Equal(7, Selection.StartPosition);
        Press(PhysicalKey.Home, RawInputModifiers.None);
        Assert.Equal(5, Selection.StartPosition);
        Press(PhysicalKey.End, RawInputModifiers.None);
        Assert.Equal(9, Selection.StartPosition);
        Press(PhysicalKey.ArrowLeft, RawInputModifiers.Shift);
        Press(PhysicalKey.ArrowLeft, RawInputModifiers.Shift);
        Assert.Equal("gh", Selection.Text);
        Selection.SetRange(7, 7);
        var rect = RequestClient().CursorRectangle;
        var point = _box.TranslatePoint(new Point(rect.X, rect.Center.Y), _window)!.Value;
        _window.MouseMove(point);
        _window.MouseDown(point, MouseButton.Left);
        _window.MouseUp(point, MouseButton.Left);
        Assert.Equal(7, Selection.StartPosition);
    }

    private TextInputMethodClient RequestClient()
    {
        var args = new TextInputMethodClientRequestedEventArgs { RoutedEvent = InputElement.TextInputMethodClientRequestedEvent };
        _box.RaiseEvent(args);
        return Assert.IsAssignableFrom<TextInputMethodClient>(args.Client);
    }

    [AvaloniaFact]
    public void PreeditTracksItsOriginalPositionAndBottomEdgeAlignment()
    {
        _box.Text = "Avalonia";
        _box.InputScope = TextInputContentType.Email;
        _box.IsTextPredictionEnabled = false;
        Show();
        Selection.SetRange(3, 3);
        Assert.Equal(TextInputContentType.Email, TextInputOptions.GetContentType(_box));
        Assert.False(TextInputOptions.GetShowSuggestions(_box));
        var events = new List<(string Name, int Start, int Length)>();
        _box.TextCompositionStarted += (_, e) => events.Add(("start", e.StartIndex, e.Length));
        _box.TextCompositionChanged += (_, e) => events.Add(("change", e.StartIndex, e.Length));
        _box.TextCompositionEnded += (_, e) => events.Add(("end", e.StartIndex, e.Length));
        var ime = RequestClient();
        ime.SetPreeditText("n");
        ime.SetPreeditText("ni");
        var standard = ime.CursorRectangle;
        _box.DesiredCandidateWindowAlignment = W.CandidateWindowAlignment.BottomEdge;
        Assert.True(ime.CursorRectangle.Y > standard.Y);
        _window.KeyTextInput("你");
        Assert.Equal("Ava你lonia", _box.Text);
        Assert.Equal(new[] { ("start", 3, 1), ("change", 3, 2), ("end", 3, 2) }, events);
    }

    [AvaloniaFact]
    public async Task ClipboardRoundTripPreservesSelectedFormatsAndSupportsInterception()
    {
        _box.Text = "left中🙂xright";
        _box.Document.GetRange(4, 7).CharacterFormat.Bold = W.FormatEffect.On;
        _box.Document.GetRange(4, 7).CharacterFormat.ForegroundColor = Colors.Red;
        Show();
        Selection.SetRange(4, 8);
        Press(PhysicalKey.C);
        Assert.Equal("中🙂x", await _window.Clipboard!.TryGetTextAsync());
        _box.Text = "aa";
        Selection.SetRange(1, 1);
        Press(PhysicalKey.V);
        Assert.Equal("a中🙂xa", _box.Text);
        Assert.Equal(W.FormatEffect.On, _box.Document.GetRange(1, 2).CharacterFormat.Bold);
        Assert.Equal(Colors.Red, _box.Document.GetRange(3, 4).CharacterFormat.ForegroundColor);
        Assert.Null(_box.Document.GetRange(4, 5).CharacterFormat.ForegroundColor);
        Press(PhysicalKey.Z);
        Assert.Equal("aa", _box.Text);
        int called = 0;
        _box.CuttingToClipboard += (_, e) => { e.Handled = true; called++; };
        _box.CopyingToClipboard += (_, e) => { e.Handled = true; called++; };
        _box.Paste += (_, e) => { e.Handled = true; called++; };
        Selection.SelectAll();
        Press(PhysicalKey.X);
        Press(PhysicalKey.C);
        Press(PhysicalKey.V);
        Assert.Equal(3, called);
        Assert.Equal("aa", _box.Text);
    }

    [AvaloniaFact]
    public async Task ProofreadingStopsForSensitiveInputAndIgnoresStaleWork()
    {
        var proofreader = new DictionaryProbe();
        _box.Proofreader = proofreader;
        _box.IsSpellCheckEnabled = true;
        _box.Text = "helo";
        Show();
        await proofreader.Started.Task.WaitAsync(TimeSpan.FromSeconds(3));
        _box.Text = "hello";
        proofreader.Finish.SetResult([new(0, 4)]);
        await Task.Delay(40);
        Assert.Empty(_box.SpellingIssues);
        Selection.SelectAll();
        Assert.Equal(new[] { "hello" }, await _box.GetLinguisticAlternativesAsync());
        TextInputOptions.SetIsSensitive(_box, true);
        Assert.Empty(await _box.GetLinguisticAlternativesAsync());
    }

    private sealed class DictionaryProbe : W.ITextProofreader
    {
        internal readonly TaskCompletionSource Started = new();
        internal readonly TaskCompletionSource<IReadOnlyList<W.SpellingIssue>> Finish = new();
        public Task<IReadOnlyList<W.SpellingIssue>> CheckAsync(string text, string language, CancellationToken token)
        {
            Started.TrySetResult();
            return Finish.Task;
        }
        public Task<IReadOnlyList<string>> SuggestAsync(string word, string language, CancellationToken token) =>
            Task.FromResult<IReadOnlyList<string>>([word]);
    }

    [AvaloniaFact]
    public void MathInputConvertsTypedSymbolsAndDoesNotReturnOutdatedMarkup()
    {
        _box.IsMathModeEnabled = true;
        Show();
        foreach (char key in @"4^2 + \pi") _window.KeyTextInput(key.ToString());
        Assert.Equal("4² + π", _box.Text);
        Assert.Contains("<msup>", _box.GetMathML());
        const string sample = "<math><msup><mi>x</mi><mn>2</mn></msup><mo>+</mo><mi>y</mi></math>";
        _box.SetMathML(sample);
        Assert.Equal("x² + y", _box.Text);
        Assert.Equal(sample, _box.GetMathML());
        Selection.SelectAll();
        _window.KeyTextInput("z");
        Assert.Contains("<mi>z</mi>", _box.GetMathML());
    }

    [AvaloniaFact]
    public void GrowingDocumentScrollsTheLastLineAboveTheDescription()
    {
        _box.Header = "Notes";
        _box.Description = "Remaining space";
        Show();
        _window.KeyTextInput(string.Join("\n", Enumerable.Repeat("Avalonia", 20)));
        Layout();
        var client = RequestClient();
        Assert.InRange(client.CursorRectangle.Bottom, 70, 119);
        Press(PhysicalKey.Home);
        Assert.InRange(client.CursorRectangle.Top, 24, 48);
        Press(PhysicalKey.End);
        Assert.InRange(client.CursorRectangle.Bottom, 70, 119);
    }

    public void Dispose() => _window.Close();
}
