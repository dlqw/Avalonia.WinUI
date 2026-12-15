using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Media.TextFormatting.Unicode;

namespace WinUI.Avalonia.Controls;

public partial class TextBlock
{
    private ColumnSource? _formatted;
    private Point _offset;
    private bool _emptyColumn;
    private double _bottomTrim;

    private FlowDirection ReadingDirection()
    {
        if (TextReadingOrder == TextReadingOrder.DetectFromContent)
        {
            foreach (var rune in Document.Text.EnumerateRunes())
            {
                var bidi = new Codepoint((uint)rune.Value).BiDiClass;
                if (bidi == BidiClass.LeftToRight) return FlowDirection.LeftToRight;
                if (bidi is BidiClass.ArabicLetter or BidiClass.RightToLeft) return FlowDirection.RightToLeft;
            }
        }
        return FlowDirection;
    }

    protected override TextLayout CreateTextLayout(string? text)
    {
        var owner = Root;
        var size = GetMaxSizeFromConstraint();
        int length = Document.Text.Length;
        int start = Math.Min((this as RichTextBlockOverflow)?.Previous?.LastIndex ?? 0, length);
        double scale = owner.IsTextScaleFactorEnabled ? FontIcon.GetTextScaleFactor(owner) : 1;
        var face = owner.ResolveFont(new Typeface(owner.FontFamily, owner.FontStyle, owner.FontWeight, owner.FontStretch));
        var glyphs = face.GlyphTypeface;
        double em = owner.FontSize * scale;
        double unit = em / glyphs.Metrics.DesignEmHeight;
        double natural = glyphs.Metrics.LineSpacing * unit;
        double lineHeight = owner.LineHeight;
        if (owner.LineStackingStrategy == LineStackingStrategy.MaxHeight && lineHeight < natural)
            lineHeight = double.NaN;
        double spacing = owner.LineSpacing;
        if (owner.LineStackingStrategy == LineStackingStrategy.BaselineToBaseline && double.IsFinite(lineHeight))
        {
            spacing += lineHeight - natural;
            lineHeight = double.NaN;
        }

        if (spacing != 0) lineHeight = Math.Max(1, (double.IsNaN(lineHeight) ? natural : lineHeight) + spacing);
        var defaults = new GenericTextRunProperties(face, owner.FontFeatures, owner.FontSize,
            owner.TextDecorations, owner.Foreground);
        var scaled = new GenericTextRunProperties(face, owner.FontFeatures, em, owner.TextDecorations, owner.Foreground);
        var paragraph = new GenericTextParagraphProperties(owner.ReadingDirection(),
            IsMeasureValid ? owner.TextAlignment : TextAlignment.Left, true, false, scaled, owner.TextWrapping,
            lineHeight, 0, owner.LetterSpacing + em * owner.CharacterSpacing / 1000);

        bool cap = owner.TextLineBounds is TextLineBounds.TrimToCapHeight or TextLineBounds.Tight;
        bool baseline = owner.TextLineBounds is TextLineBounds.TrimToBaseline or TextLineBounds.Tight;
        double top = cap && glyphs.TryGetGlyphMetrics(glyphs.GetGlyph('H'), out var metrics)
            ? Math.Max(0, -glyphs.Metrics.Ascent - Math.Abs(metrics.YBearing)) * unit : 0;
        _bottomTrim = baseline ? Math.Max(0, glyphs.Metrics.Descent * unit) : 0;
        var maxHeight = size.Height + top + _bottomTrim;
        _formatted = owner.CreateColumnSource(defaults, scale, start);
        // Ellipsis is applied only to the final column. Intermediate columns must pass every
        // character to the next view, including trailing whitespace and explicit line breaks.
        var trimming = Next == null ? owner.TextTrimming : TextTrimming.None;
        var layout = new TextLayout(_formatted, paragraph, trimming, size.Width, maxHeight, MaxLines);
        var first = layout.TextLines[0];
        var last = layout.TextLines[^1];
        _emptyColumn = size.Width <= 0 || size.Height <= 0 || this is RichTextView &&
            (start == length || first.Height > maxHeight + 0.001);
        int stop = _emptyColumn ? start :
            Math.Clamp(_formatted.ToDocument(last.FirstTextSourceIndex + last.Length), start, length);
        double bearing = owner.OpticalMarginAlignment == OpticalMarginAlignment.TrimSideBearings
            ? SideBearing(first) : 0;
        _offset = new Point(-bearing, -top);
        FirstIndex = start;
        LastIndex = stop;
        bool more = stop < length;
        if (this is RichTextView rich) rich.HasOverflowContent = more;
        bool collapsed = layout.TextLines.Any(line => line.HasCollapsed ||
            line.HasOverflowed && trimming != TextTrimming.None);
        SetTrimmed(collapsed || more && (this is not RichTextBlockOverflow || Next != null || MaxLines > 0));
        if (Next is { } next && (next.FirstIndex != stop || next._formatted == null))
            next.InvalidateMeasure();
        return layout;
    }

    private static double SideBearing(TextLine first)
    {
        if (first.TextRuns.FirstOrDefault() is not ShapedTextRun run ||
            run.GlyphRun.GlyphInfos.Count == 0) return 0;
        var face = run.GlyphRun.GlyphTypeface;
        return face.TryGetGlyphMetrics(run.GlyphRun.GlyphInfos[0].GlyphIndex, out var metrics)
            ? metrics.XBearing * run.Properties.FontRenderingEmSize / face.Metrics.DesignEmHeight : 0;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var measured = base.MeasureOverride(availableSize);
        if (_emptyColumn && this is RichTextBlockOverflow)
            return default(Size).Inflate(Padding);
        return new Size(Math.Max(0, measured.Width + _offset.X),
            Math.Max(0, measured.Height + _offset.Y - _bottomTrim));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        SetCurrentValue(BaselineOffsetProperty, _emptyColumn ? 0 : Padding.Top + TextLayout.Baseline + _offset.Y);
        return size;
    }

    protected override void OnMeasureInvalidated()
    {
        base.OnMeasureInvalidated();
        _formatted = null;
        Next?.InvalidateMeasure();
    }

    protected override void RenderTextLayout(DrawingContext context, Point origin)
    {
        if (_emptyColumn) return;
        using (context.PushClip(new Rect(Bounds.Size).Deflate(Padding)))
            TextLayout.Draw(context, origin + _offset);
    }

    public IBrush GetAlphaMask()
    {
        var drawing = new DrawingGroup();
        using (var context = drawing.Open())
            RenderTextLayout(context, new Point(Padding.Left, Padding.Top));
        return new DrawingBrush { Drawing = drawing, Stretch = Stretch.Fill };
    }

    private Point Origin => new Point(Padding.Left, Padding.Top) + _offset;

    public TextPointer GetPositionFromPoint(Point point)
    {
        var layout = TextLayout;
        if (_emptyColumn || _formatted == null) return ContentStart;
        var hit = layout.HitTestPoint(point - Origin);
        var position = Math.Clamp(_formatted.ToDocument(hit.TextPosition), FirstIndex, LastIndex);
        int offset = position == Document.Text.Length ? Math.Max(0, Document.End - 2) : Document.OffsetAt(position);
        return new TextPointer(Root, offset, hit.IsTrailing ? LogicalDirection.Backward : LogicalDirection.Forward);
    }

    internal Rect CaretRect(int index, LogicalDirection direction)
    {
        var layout = TextLayout;
        if (_emptyColumn || _formatted == null) return default;
        int local = _formatted.ToLayout(Math.Clamp(index, FirstIndex, LastIndex));
        bool previous = direction == LogicalDirection.Backward && local > 0;
        var rect = layout.HitTestTextPosition(previous ? local - 1 : local);
        return new Rect(Origin.X + (previous ? rect.Right : rect.X), Origin.Y + rect.Y, 0, rect.Height);
    }
}
