using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Threading;
using Xunit;
using W = WinUI.Avalonia.Controls;
using static WinUI.Avalonia.Controls.LogicalDirection;

namespace WinUI.Avalonia.Tests;

public sealed class TextFlowTests : IDisposable
{
    private readonly Window _window = new() { Width = 840, Height = 560 };

    private void Show(Control host)
    {
        _window.Content = host;
        _window.Show();
        Flush();
    }

    private void Flush()
    {
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
    }

    public void Dispose() => _window.Close();

    [AvaloniaFact]
    public void PlainSelectionUsesStructuralOffsetsAndRespectsDisabledState()
    {
        var block = new W.TextBlock { Text = "abc DEF" };
        Show(block);
        Assert.Null(block.SelectionStart);
        Assert.Equal(11, block.ContentEnd.Offset);
        block.SelectAll();
        Assert.Empty(block.SelectedText);
        block.IsTextSelectionEnabled = true;
        int events = 0;
        block.SelectionChanged += (_, _) => events++;
        block.SelectAll();
        Assert.Equal(0, block.SelectionStart!.Offset);
        Assert.Equal(10, block.SelectionEnd!.Offset);
        Assert.Equal("abc DEF", block.SelectedText);
        block.Select(block.ContentStart.GetPositionAtOffset(2, Forward)!, block.ContentStart.GetPositionAtOffset(5, Backward)!);
        Assert.Equal("abc", block.SelectedText);
        Assert.Equal(2, events);
        Assert.Null(block.ContentEnd.GetPositionAtOffset(1, Forward));
        Assert.Null(block.ContentStart.GetPositionAtOffset(-1, Backward));
        Assert.Null(block.ContentEnd.GetPositionAtOffset(int.MaxValue, Forward));
        Assert.Throws<ArgumentException>(() => block.Select(block.ContentStart, new W.TextBlock().ContentEnd));
        Assert.True(block.SelectionEnd.GetCharacterRect(Forward).X > block.SelectionStart.GetCharacterRect(Forward).X);
        Assert.True(block.BaselineOffset > 0);
        block.IsTextSelectionEnabled = false;
        Assert.Null(block.SelectionEnd);
        Assert.False(block.CanCopy);
    }

    [AvaloniaFact]
    public void ParagraphAndRunEdgesMatchWinUiIncludingLastBreak()
    {
        var left = new Run("abc ");
        var first = new W.Paragraph { Inlines = { left, new Run("DEF") } };
        var last = new W.Paragraph { Inlines = { new Run("X") } };
        var block = new W.RichTextBlock { Blocks = { first, last } };
        Show(block);
        Assert.True(block.IsTextSelectionEnabled);
        Assert.Equal(18, block.ContentEnd.Offset);
        var start = block.ContentStart;
        Assert.Same(first, start.GetPositionAtOffset(1, Forward)!.Parent);
        Assert.Same(left, start.GetPositionAtOffset(2, Forward)!.Parent);
        Assert.Same(first, start.GetPositionAtOffset(7, Forward)!.Parent);
        var cursor = start.GetPositionAtOffset(13, Forward)!;
        Assert.Same(block, cursor.Parent);
        block.Select(start, cursor);
        Assert.Equal("abc DEF\r\n", block.SelectedText);
        Assert.True(cursor.GetCharacterRect(Forward).Y > cursor.GetCharacterRect(Backward).Y);
        block.SelectAll();
        Assert.Equal("abc DEF\r\nX\r\n", block.SelectedText);
        Assert.Equal("abc DEF\nX", block.VisibleText);
        first.Inlines.Add(new Run(" changed"));
        Flush();
        Assert.Equal("abc DEF changed\nX", block.VisibleText);
        block.Blocks.Remove(first);
        Flush();
        Assert.Equal("X", block.VisibleText);
        block.Blocks.Clear();
        Flush();
        Assert.Empty(block.VisibleText);
    }

    [AvaloniaFact]
    public void ReflowDoesNotRewriteRunsOrDuplicateCharacters()
    {
        var end = new W.RichTextBlockOverflow { Width = 240 };
        var middle = new W.RichTextBlockOverflow { Width = 140, MaxLines = 2, OverflowContentTarget = end };
        var run = new Run("One two three four five six seven eight nine ten. 中文段落。 👩‍💻") { FontWeight = FontWeight.Bold };
        var block = new W.RichTextBlock { Width = 116, MaxLines = 1, OverflowContentTarget = middle };
        block.Inlines!.Add(run);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Children = { block, middle, end } };
        Show(row);
        Assert.True(block.HasOverflowContent);
        Assert.Same(block, end.ContentSource);
        Assert.Equal(block.ContentEnd.Offset, middle.ContentStart.Offset);
        Assert.Equal(middle.ContentEnd.Offset, end.ContentStart.Offset);
        Assert.Same(middle, block.ContentEnd.GetPositionAtOffset(0, Forward)!.VisualParent);
        Assert.Equal(run.Text, block.VisibleText + middle.VisibleText + end.VisibleText);
        Assert.NotEmpty(middle.VisibleText);
        Assert.All(middle.TextLayout.TextLines.SelectMany(l => l.TextRuns).OfType<ShapedTextRun>(),
            r => Assert.Equal(FontWeight.Bold, r.Properties.Typeface.Weight));
        block.SelectAll();
        foreach (int width in new[] { 190, 100, 170, 108, 180, 116 })
        {
            block.Width = width;
            Flush();
            Assert.Same(run, Assert.Single(block.Inlines));
            Assert.Equal(run.Text, block.VisibleText + middle.VisibleText + end.VisibleText);
            Assert.Equal(run.Text + "\r\n", block.SelectedText);
        }
        run.Text = "Short";
        Flush();
        Assert.Equal("Short", block.VisibleText);
        Assert.Empty(middle.VisibleText);
        Assert.Empty(end.VisibleText);
        Assert.False(block.HasOverflowContent);
        Assert.Empty(block.SelectedText);
        block.OverflowContentTarget = null;
        Flush();
        Assert.Null(middle.ContentSource);
        Assert.Null(end.ContentSource);
    }

    [AvaloniaFact]
    public void SharedAndCyclicTargetsAreRejected()
    {
        var target = new W.RichTextBlockOverflow();
        var first = new W.RichTextBlockOverflow { OverflowContentTarget = target };
        Assert.Throws<InvalidOperationException>(() => target.OverflowContentTarget = first);
        Assert.Throws<InvalidOperationException>(() => target.OverflowContentTarget = target);
        Assert.Throws<InvalidOperationException>(() => new W.RichTextBlock().OverflowContentTarget = target);
        Assert.Same(target, first.OverflowContentTarget);
    }

    [AvaloniaFact]
    public void TrimmingChangesOnlyAtLayoutBoundaries()
    {
        var block = new W.TextBlock { Text = "First second third fourth fifth sixth", Width = 72 };
        Show(block);
        Assert.False(block.IsTextTrimmed);
        int changes = 0;
        block.IsTextTrimmedChanged += (_, _) => changes++;
        block.TextTrimming = TextTrimming.CharacterEllipsis;
        Flush();
        Assert.True(block.IsTextTrimmed);
        block.Width = 80;
        Flush();
        Assert.Equal(1, changes);
        block.TextWrapping = TextWrapping.Wrap;
        block.MaxLines = 2;
        Flush();
        Assert.True(block.IsTextTrimmed);
        Assert.Equal(2, block.TextLayout.TextLines.Count);
        block.MaxLines = 0;
        Flush();
        Assert.False(block.IsTextTrimmed);
        Assert.Equal(2, changes);
        Assert.IsType<DrawingBrush>(block.GetAlphaMask());
    }

    [AvaloniaFact]
    public void SelectionAcrossColumnsTracksPointerAndKeyboard()
    {
        var next = new W.RichTextBlockOverflow { Width = 260 };
        var block = new W.RichTextBlock
        {
            Text = "Paper and ink, stone and wood. Red green blue.", Width = 95,
            MaxLines = 1, OverflowContentTarget = next
        };
        Show(new StackPanel { Orientation = Orientation.Horizontal, Children = { block, next } });
        var left = block.TranslatePoint(new Point(0, 8), _window)!.Value;
        var right = next.TranslatePoint(new Point(60, 8), _window)!.Value;
        _window.MouseMove(left);
        _window.MouseDown(left, MouseButton.Left);
        Assert.True(block.IsFocused);
        _window.MouseMove(right);
        _window.MouseUp(right, MouseButton.Left);
        Flush();
        Assert.StartsWith(block.VisibleText, block.SelectedText);
        Assert.True(block.SelectedText.Length > block.VisibleText.Length);
        Assert.Equal(block.SelectedText, next.SelectedText);
        _window.KeyPressQwerty(PhysicalKey.A, RawInputModifiers.Control);
        Assert.Equal(block.Text, block.SelectedText);
        bool copied = false;
        block.CopyingToClipboard += (_, e) => copied = e.Handled = true;
        _window.KeyPressQwerty(PhysicalKey.C, RawInputModifiers.Control);
        Assert.True(copied);
    }


    [AvaloniaFact]
    public void OverlappingHighlightsPreserveStylesAndDoNotMutateTheDocument()
    {
        var one = new Run("abc") { FontWeight = FontWeight.Bold };
        var two = new Run("def") { FontStyle = FontStyle.Italic };
        var parent = new W.Paragraph { Inlines = { one, two } };
        var tint = new W.TextHighlighter { Background = Brushes.Yellow, Ranges = { new W.TextRange(1, 4) } };
        var overlay = new W.TextHighlighter { Foreground = Brushes.Red, Ranges = { new W.TextRange(2, int.MaxValue) } };
        var block = new W.RichTextBlock { Blocks = { parent }, TextHighlighters = { tint, overlay } };
        Show(block);
        ShapedTextRun[] Runs() => block.TextLayout.TextLines.SelectMany(l => l.TextRuns).OfType<ShapedTextRun>().ToArray();
        var middle = Assert.Single(Runs(), r => r.Text.ToString() == "de");
        Assert.Same(Brushes.Yellow, middle.Properties.BackgroundBrush);
        Assert.Same(Brushes.Red, middle.Properties.ForegroundBrush);
        Assert.Equal(FontStyle.Italic, middle.Properties.Typeface.Style);
        Assert.Equal(FontWeight.Bold, Runs()[0].Properties.Typeface.Weight);
        tint.Background = Brushes.Green;
        Flush();
        Assert.Contains(Runs(), r => r.Properties.BackgroundBrush == Brushes.Green);
        block.TextHighlighters.Clear();
        Flush();
        Assert.All(Runs(), r => Assert.Null(r.Properties.BackgroundBrush));
        Assert.Same(one, parent.Inlines[0]);
        Assert.Same(two, parent.Inlines[1]);
        Assert.Equal("abcdef", block.VisibleText);
    }

    [AvaloniaFact]
    public void IndentAndScaleDoNotConsumeCharacters()
    {
        var tail = new W.RichTextBlockOverflow { Width = 240 };
        var first = new W.RichTextBlock
        {
            TextIndent = 25, Width = 144, MaxLines = 1, OverflowContentTarget = tail,
            Blocks =
            {
                new W.Paragraph { Inlines = { new Run("one two three four five six seven eight") } },
                new W.Paragraph { Inlines = { new Run("second paragraph") } }
            }
        };
        Show(new StackPanel { Orientation = Orientation.Horizontal, Children = { first, tail } });
        Assert.Equal("one two three four five six seven eight\nsecond paragraph", first.VisibleText + tail.VisibleText);
        Assert.True(first.ContentStart.GetPositionAtOffset(2, Forward)!.GetCharacterRect(Forward).X >= 24);
        var oldHeight = first.TextLayout.Height;
        W.FontIcon.SetTextScaleFactor(first, 1.75);
        Flush();
        Assert.True(first.TextLayout.Height > oldHeight);
        first.IsTextScaleFactorEnabled = false;
        Flush();
        Assert.Equal(oldHeight, first.TextLayout.Height, 2);
        Assert.Equal("one two three four five six seven eight\nsecond paragraph", first.VisibleText + tail.VisibleText);
    }

    [AvaloniaFact]
    public void LessThanOneLinePassesTheWholeParagraphToTheNextColumn()
    {
        var tail = new W.RichTextBlockOverflow { Width = 150 };
        var first = new W.RichTextBlock
        {
            Height = 9, Width = 150, Padding = new Thickness(4), Text = "No half line remains here.", OverflowContentTarget = tail
        };
        Show(new StackPanel { Orientation = Orientation.Horizontal, Children = { first, tail } });
        Assert.Empty(first.VisibleText);
        Assert.Equal(first.Text, tail.VisibleText);
        Assert.Equal(0, tail.ContentStart.Offset);
        first.Height = 220;
        Flush();
        Assert.Empty(tail.VisibleText);
        Assert.Equal(first.Text, first.VisibleText);
    }

    [AvaloniaFact]
    public void ExplicitLineBreakAndRightToLeftTextKeepLogicalOrder()
    {
        var block = new W.RichTextBlock { Width = 270 };
        block.Inlines!.Add(new Run("مرحبا عالم"));
        block.Inlines.Add(new LineBreak());
        block.Inlines.Add(new Run("A second line."));
        Show(block);
        var runs = block.TextLayout.TextLines[0].TextRuns.OfType<ShapedTextRun>();
        Assert.Contains(runs, r => r.BidiLevel % 2 == 1);
        Assert.Equal("مرحبا عالم" + Environment.NewLine + "A second line.", block.VisibleText);
        block.SelectAll();
        Assert.Equal("مرحبا عالم\r\nA second line.\r\n", block.SelectedText);
        block.HorizontalTextAlignment = TextAlignment.Right;
        Flush();
        Assert.Equal(TextAlignment.Right, block.TextAlignment);
        Assert.True(block.TextLayout.TextLines[1].Start > 0);
    }
}
