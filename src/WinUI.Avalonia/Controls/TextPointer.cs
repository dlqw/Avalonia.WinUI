using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;

namespace WinUI.Avalonia.Controls;

public enum LogicalDirection { Backward, Forward }

/// <summary>A logical insertion point. Offsets include the opening and closing edges of text elements.</summary>
public sealed class TextPointer
{
    internal TextPointer(TextBlock owner, int offset, LogicalDirection direction)
    {
        Owner = owner;
        Offset = offset;
        LogicalDirection = direction;
    }

    internal TextBlock Owner { get; }
    public int Offset { get; }
    public LogicalDirection LogicalDirection { get; }
    public AvaloniaObject Parent => Owner.Document.ParentAt(Offset);
    public Control VisualParent => Owner.ViewAt(Offset, LogicalDirection);

    public TextPointer? GetPositionAtOffset(int offset, LogicalDirection direction)
    {
        long target = (long)Offset + offset;
        return target < 0 || target > Owner.Document.End ? null : new TextPointer(Owner, (int)target, direction);
    }

    public Rect GetCharacterRect(LogicalDirection direction) =>
        Owner.ViewAt(Offset, direction).CaretRect(Owner.Document.IndexAt(Offset), direction);
}

/// <summary>
/// A sparse map between document symbols and UTF-16 positions. Only edges and runs need entries,
/// even when a single run contains a book. Paragraph breaks consume the closing paragraph edge.
/// </summary>
internal sealed class TextBlockDocument
{
    private readonly record struct Segment(int Offset, int Index, int Length, AvaloniaObject Parent);
    private readonly List<Segment> _segments = new();
    private readonly List<int> _paragraphStarts = new();
    private readonly StringBuilder _buffer = new();
    private readonly TextBlock _owner;

    public string Text { get; }
    public int End { get; private set; }
    public IReadOnlyList<int> ParagraphStarts => _paragraphStarts;
    public bool HasParagraphTerminator { get; }

    public TextBlockDocument(TextBlock owner)
    {
        _owner = owner;
        HasParagraphTerminator = owner is RichTextBlock && owner.Inlines is { Count: > 0 };
        if (owner is RichTextBlock { Blocks.Count: > 0 } rich)
        {
            foreach (var paragraph in rich.Blocks)
            {
                if (_paragraphStarts.Count > 0)
                    _buffer.Append('\n');
                AddParagraph(paragraph, paragraph.Inlines);
            }
        }
        else
        {
            AddParagraph(owner, owner.Inlines);
        }
        Mark(owner);
        Text = _buffer.ToString();
        _buffer.Clear();
        _buffer.Capacity = 0;
    }

    private void AddParagraph(AvaloniaObject container, InlineCollection? inlines)
    {
        _paragraphStarts.Add(_buffer.Length);
        Edge(_owner);
        if (inlines is { Count: > 0 })
        {
            foreach (var inline in inlines)
                Visit(inline, container);
        }
        else if (container == _owner)
        {
            Edge(container);
            Append(_owner.Text ?? string.Empty, container);
            End++;
        }
        Edge(container);
    }

    private void Visit(Inline inline, AvaloniaObject container)
    {
        Edge(container);
        switch (inline)
        {
            case Span span:
                foreach (var child in span.Inlines)
                    Visit(child, span);
                Mark(span);
                break;
            case Run run:
                Append(run.Text ?? string.Empty, run);
                break;
            case LineBreak:
                Append(Environment.NewLine, inline);
                break;
            default:
                Append("\uFFFC", inline);
                break;
        }
        End++;
    }

    private void Append(string text, AvaloniaObject parent)
    {
        _segments.Add(new Segment(End, _buffer.Length, text.Length, parent));
        _buffer.Append(text);
        End += text.Length;
    }

    private void Mark(AvaloniaObject parent) => _segments.Add(new Segment(End, _buffer.Length, 0, parent));

    private void Edge(AvaloniaObject parent)
    {
        Mark(parent);
        End++;
    }

    private Segment Find(int position, bool logical)
    {
        int lo = 0, hi = _segments.Count;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) / 2;
            var part = _segments[mid];
            if ((logical ? part.Offset : part.Index) <= position)
                lo = mid;
            else
                hi = mid;
        }
        return _segments[lo];
    }

    public int OffsetAt(int index)
    {
        if (index >= Text.Length) return End;
        var segment = Find(index, false);
        return segment.Offset + Math.Clamp(index - segment.Index, 0, segment.Length);
    }

    public int IndexAt(int offset)
    {
        var segment = Find(offset, true);
        return segment.Index + Math.Clamp(offset - segment.Offset, 0, segment.Length);
    }

    public AvaloniaObject ParentAt(int offset) => Find(offset, true).Parent;

    public string Extract(int begin, int end)
    {
        int from = IndexAt(begin), to = IndexAt(end);
        var slice = Text[from..to];
        if (!HasParagraphTerminator) return slice;
        return slice.ReplaceLineEndings("\r\n") + (begin < End && end == End ? "\r\n" : "");
    }
}
