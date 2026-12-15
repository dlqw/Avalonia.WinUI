using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class TextEntryTests : IDisposable
{
    private readonly Window _window = new() { Width = 440, Height = 300 };
    private readonly W.TextBox _box = new() { Width = 312, VerticalAlignment = VerticalAlignment.Top };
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

    private T Part<T>(string name) where T : Control =>
        _box.GetVisualDescendants().OfType<T>().Single(t => t.Name == "PART_" + name);

    [AvaloniaFact]
    public void DescriptionWithoutHeadingWrapsBelowTheEditor()
    {
        _box.Description = "A longer detail that must wrap onto several lines in a narrow form.";
        _box.Width = 128;
        Show();
        var help = Part<TextBlock>("DescriptionPresenter");
        var border = Part<Border>("BorderElement");
        Assert.True(help.IsEffectivelyVisible);
        Assert.True(help.Bounds.Height > 32);
        Assert.True(help.TranslatePoint(default, _box)!.Value.Y >= border.Bounds.Height);
        var height = _box.Bounds.Height;
        _box.Header = "Title";
        Layout();
        Assert.True(_box.Bounds.Height > height + 20);
        Assert.InRange(border.TranslatePoint(default, _box)!.Value.Y, 25, 30);
        _box.Description = null;
        Layout();
        Assert.False(help.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void CancelledEditPreservesTextAndSelectionAndCasingAppliesOnlyToTyping()
    {
        _box.CharacterCasing = W.CharacterCasing.Upper;
        _box.Text = "abcd";
        Show();
        Assert.Equal("abcd", _box.Text);
        var proposed = new List<string>();
        _box.BeforeTextChanging += (_, args) =>
        {
            proposed.Add(args.NewText);
            args.Cancel = args.NewText.Contains('X');
        };
        _box.Select(1, 2);
        Assert.Equal("bc", _box.SelectedText);
        _box.Text = "X";
        Assert.Equal("abcd", _box.Text);
        Assert.Equal("bc", _box.SelectedText);
        _window.KeyTextInput("x");
        Assert.Equal("abcd", _box.Text);
        Assert.Equal("bc", _box.SelectedText);
        _window.KeyTextInput("ef");
        Assert.Equal("aEFd", _box.Text);
        Assert.Equal(["X", "aXd", "aEFd"], proposed);
        Assert.Equal(0, _box.SelectionLength);
    }

    [AvaloniaFact]
    public void SelectingPreservesLengthRaisesOnePairAndCanBeCancelled()
    {
        _box.Text = "Avalonia";
        Show();
        var changes = new List<string>();
        _box.SelectionChanging += (_, e) =>
        {
            changes.Add($"changing {e.SelectionStart} {e.SelectionLength}");
            e.Cancel = e.SelectionStart == 7;
        };
        _box.SelectionChanged += (_, _) => changes.Add($"changed {_box.SelectedText}");
        _box.Select(1, 3);
        _box.SelectionStart = 4;
        _box.SelectionLength = 99;
        _box.Select(7, 9);
        Assert.Equal("onia", _box.SelectedText);
        Assert.Equal(["changing 1 3", "changed val", "changing 4 3", "changed oni",
            "changing 4 4", "changed onia", "changing 7 1"], changes);
        var a = _box.GetRectFromCharacterIndex(1,false);
        var b = _box.GetRectFromCharacterIndex(1,true);
        Assert.True(b.X > a.X);
        Assert.True(a.Height > 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => _box.GetRectFromCharacterIndex(8,false));
    }

    [AvaloniaFact]
    public void PreeditAndBidirectionalTextTrackTheLivePresenter()
    {
        _box.PlaceholderForeground = Brushes.Orange;
        _box.PlaceholderText = "Name";
        _box.TextReadingOrder = W.TextReadingOrder.DetectFromContent;
        Show();
        Assert.Equal(Brushes.Orange, Part<TextBlock>("Watermark").Foreground);
        var presenter = Part<TextPresenter>("TextPresenter");
        var events = new List<string>();
        _box.TextCompositionStarted += (_, e) => events.Add($"start {e.StartIndex} {e.Length}");
        _box.TextCompositionChanged += (_, e) => events.Add($"change {e.Length}");
        _box.TextCompositionEnded += (_, e) => events.Add($"end {e.Length}");
        presenter.PreeditText = "n";
        presenter.PreeditText = "ni";
        presenter.PreeditText = "";
        Assert.Equal(["start 0 1", "change 2", "end 2"], events);
        _box.Text = "123 مرحباً";
        Assert.Equal(FlowDirection.RightToLeft, presenter.FlowDirection);
        _box.Text = "Avalonia";
        Assert.Equal(FlowDirection.LeftToRight, presenter.FlowDirection);
        _box.SelectionHighlightColor = Brushes.Orange;
        Assert.Equal(Brushes.Orange, presenter.SelectionBrush);
    }

    [AvaloniaFact]
    public void ClearingHistoryKeepsEditingEnabled()
    {
        Show();
        _window.KeyTextInput("one ");
        _window.KeyTextInput("two");
        Assert.True(_box.CanUndo);
        _box.ClearUndoRedoHistory();
        Assert.False(_box.CanUndo);
        Assert.False(_box.CanRedo);
        Assert.True(_box.IsUndoEnabled);
        _box.Undo();
        Assert.Equal("one two", _box.Text);
    }

    private sealed class LocalDictionary : W.ITextProofreader
    {
        public readonly List<string> Checked = [];
        public readonly TaskCompletionSource<IReadOnlyList<W.SpellingIssue>> First = new();
        public Task<IReadOnlyList<W.SpellingIssue>> CheckAsync(string text, string language, CancellationToken token)
        {
            Checked.Add(text);
            return text == "first" ? First.Task :
                Task.FromResult<IReadOnlyList<W.SpellingIssue>>([new(4, 7), new(800, 2)]);
        }

        public Task<IReadOnlyList<string>> SuggestAsync(string word, string language, CancellationToken token) =>
            Task.FromResult<IReadOnlyList<string>>(word == "speling" ? ["spelling"] : []);
    }

    [AvaloniaFact]
    public async Task ProofreadingDropsStaleResultsAndNeverSubmitsSensitiveText()
    {
        var provider = new LocalDictionary();
        _box.Proofreader = provider;
        _box.Text = "first";
        Show();
        await Task.Delay(330);
        _box.Text = "bad speling";
        await Task.Delay(330);
        provider.First.SetResult([new(0, 5)]);
        Layout();
        Assert.Equal(new W.SpellingIssue(4, 7), Assert.Single(_box.SpellingIssues));
        _box.Select(4, 7);
        Assert.Equal("spelling", Assert.Single(await _box.GetLinguisticAlternativesAsync()));
        _box.InputScope = global::Avalonia.Input.TextInput.TextInputContentType.Password;
        _box.Text = "never send";
        await Task.Delay(330);
        Assert.Empty(_box.SpellingIssues);
        Assert.Empty(await _box.GetLinguisticAlternativesAsync());
        Assert.Equal(["first", "bad speling"], provider.Checked);
    }

    [AvaloniaFact]
    public async Task RightClickMisspellingPresentsAlternativesAndAppliesCorrection()
    {
        _box.Proofreader = new LocalDictionary();
        _box.Text = "bad speling";
        Show();
        await Task.Delay(350);
        var presenter = Part<TextPresenter>("TextPresenter");
        var text = presenter.TextLayout.HitTestTextPosition(6);
        var target = presenter.TranslatePoint(text.Center, _window)!.Value;
        _window.MouseMove(target);
        _window.MouseDown(target, global::Avalonia.Input.MouseButton.Right);
        _window.MouseUp(target, global::Avalonia.Input.MouseButton.Right);
        Layout();
        Assert.Equal("speling", _box.SelectedText);
        var correction = _window.GetVisualDescendants().OfType<W.MenuFlyoutItem>()
            .Single(item => item.Text == "spelling");
        correction.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        Layout();
        Assert.Equal("bad spelling", _box.Text);
    }

    public void Dispose() => _window.Close();
}
