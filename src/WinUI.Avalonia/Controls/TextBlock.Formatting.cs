using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace WinUI.Avalonia.Controls;

public partial class TextBlock
{
    // The formatter treats each indent as an object. A position in a highlighter or selection
    // never includes those objects, even when a paragraph starts in a subsequent column.
    private sealed class IndentRun(double width, TextRunProperties style) : DrawableTextRun
    {
        public override TextRunProperties Properties => style;
        public override int Length => 1;
        public override Size Size => new(width, 0);
        public override double Baseline => 0;
        public override void Draw(DrawingContext drawingContext, Point origin) { }
    }

    private sealed class ColumnSource : ITextSource
    {
        private readonly InlinesTextSource _source;
        private readonly int[] _indents;
        private readonly int _start;
        private readonly string _columnText;

        public ColumnSource(List<TextRun> runs, List<int> indents, int start, string text)
        {
            _source = new InlinesTextSource(runs);
            _indents = indents.ToArray();
            _start = start + CountBefore(start);
            // Glyph clusters used for justification are relative to this column's character buffer.
            // An offset into a preceding column would send every word adjustment to glyph zero.
            _columnText = text[start..];
        }

        private int CountBefore(int index)
        {
            int result = Array.BinarySearch(_indents, index);
            return result < 0 ? ~result : result;
        }

        public int ToLayout(int index) => index + CountBefore(index + 1) - _start;

        public int ToDocument(int local)
        {
            int index = _start + local;
            foreach (int indent in _indents)
            {
                if (indent >= index) break;
                index--;
            }
            return index;
        }

        public TextRun? GetTextRun(int textSourceIndex)
        {
            var run = _source.GetTextRun(_start + textSourceIndex);
            if (run is not TextCharacters text || _indents.Length != 0 ||
                textSourceIndex + text.Length > _columnText.Length) return run;
            return new TextCharacters(_columnText.AsMemory(textSourceIndex, text.Length), text.Properties);
        }
    }

    private readonly record struct PaintRange(int From, int To, IBrush? Foreground, IBrush? Background);

    private List<PaintRange> GetPaintRanges()
    {
        var ranges = new List<PaintRange>();
        int length = Document.Text.Length;
        foreach (var highlighter in TextHighlighters)
        {
            foreach (var range in highlighter.Ranges)
            {
                int from = Math.Max(0, range.StartIndex);
                int to = (int)Math.Clamp((long)range.StartIndex + range.Length, 0, length);
                if (to > from)
                    ranges.Add(new(from, to, highlighter.Foreground, highlighter.Background));
            }
        }
        if (IsTextSelectionEnabled && _anchor != _active)
        {
            var fill = SelectionHighlightColor ?? (this.TryFindResource("SystemControlHighlightAccentBrush", out var brush)
                ? brush as IBrush : null) ?? Brushes.DodgerBlue;
            ranges.Add(new(Document.IndexAt(Math.Min(_anchor, _active)), Document.IndexAt(Math.Max(_anchor, _active)),
                SelectionForegroundBrush ?? (fill is ISolidColorBrush solid && solid.Color.G > 160 ? Brushes.Black : Brushes.White), fill));
        }
        return ranges;
    }

    private ColumnSource CreateColumnSource(TextRunProperties defaults, double scale, int start)
    {
        var runs = new List<TextRun>();
        var indents = new List<int>();
        var ranges = GetPaintRanges();
        var indent = (this as RichTextBlock)?.TextIndent ?? 0;
        var paragraphStarts = Document.ParagraphStarts;
        int paragraph = 0;
        int pos = 0;
        IReadOnlyList<TextRun> input = _textRuns ?? (Document.Text.Length == 0
            ? Array.Empty<TextRun>() : new TextRun[] { new TextCharacters(Document.Text, defaults) });

        foreach (var run in input)
        {
            if (run.Length == 0) continue;
            if (indent > 0 && paragraph < paragraphStarts.Count && paragraphStarts[paragraph] == pos)
            {
                indents.Add(pos);
                runs.Add(new IndentRun(indent, defaults));
                paragraph++;
            }
            if (run is not TextCharacters characters)
            {
                runs.Add(run);
                pos += run.Length;
                continue;
            }

            var style = characters.Properties;
            int end = pos + characters.Length;
            int runStart = pos;
            while (pos < end)
            {
                int boundary = end;
                var foreground = style.ForegroundBrush;
                var background = style.BackgroundBrush;
                foreach (var range in ranges)
                {
                    if (range.To <= pos) continue;
                    if (range.From > pos)
                    {
                        boundary = Math.Min(boundary, range.From);
                        continue;
                    }
                    boundary = Math.Min(boundary, range.To);
                    foreground = range.Foreground ?? foreground;
                    background = range.Background ?? background;
                }
                var properties = new GenericTextRunProperties(ResolveFont(style.Typeface), style.FontFeatures,
                    style.FontRenderingEmSize * scale, style.TextDecorations, foreground, background,
                    style.BaselineAlignment, style.CultureInfo);
                runs.Add(new TextCharacters(characters.Text.Slice(pos - runStart, boundary - pos), properties));
                pos = boundary;
            }
        }
        return new ColumnSource(runs, indents, start, Document.Text);
    }

    private Typeface ResolveFont(Typeface face)
    {
        if (IsColorFontEnabled) return face;
        var family = face.FontFamily.Name.Contains("Emoji", StringComparison.OrdinalIgnoreCase)
            ? "Segoe UI Symbol, Noto Sans Symbols 2"
            : $"{face.FontFamily.Name}, Segoe UI Symbol, Noto Sans Symbols 2";
        return new Typeface(new FontFamily(family), face.Style, face.Weight, face.Stretch);
    }
}
