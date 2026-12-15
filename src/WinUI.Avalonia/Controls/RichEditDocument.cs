using Avalonia;
using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace WinUI.Avalonia.Controls;

public enum TextGetOptions
{
    None = 0,
    AdjustCrlf = 1,
    UseCrlf = 2,
    IncludeNumbering = 4,
    FormatRtf = 8,
    NoHidden = 16
}

public enum TextSetOptions
{
    None = 0,
    Unhide = 1,
    Unlink = 2,
    CheckTextLimit = 4
}

public enum FormatEffect
{
    Off,
    On,
    Toggle
}

public enum UnderlineType
{
    None,
    Single,
    Heavy,
    Double,
    Dotted,
    Dash,
    DotDash,
    DotDotDash,
    Wave,
    Thick,
    Thin,
    DoubleWave
}

public enum TextRangeUnit
{
    Character,
    Word,
    Sentence,
    Paragraph,
    Line,
    Story
}

/// <summary>
/// Character formatting applied to a range of rich text. Null values inherit
/// from the owning RichEditBox so theme changes flow through unformatted runs.
/// </summary>
public sealed class RichEditCharacterFormat
{
    public FontWeight FontWeight { get; set; } = FontWeight.Normal;

    public FontStyle FontStyle { get; set; } = FontStyle.Normal;

    public IBrush? Foreground { get; set; }

    public IBrush? Background { get; set; }

    public double? FontSize { get; set; }

    public FontFamily? FontFamily { get; set; }

    public TextDecorationCollection? TextDecorations { get; set; }

    internal RichEditCharacterFormat Clone() => new()
    {
        FontWeight = FontWeight,
        FontStyle = FontStyle,
        Foreground = Foreground,
        Background = Background,
        FontSize = FontSize,
        FontFamily = FontFamily,
        TextDecorations = TextDecorations,
    };

    internal bool HasSameValues(RichEditCharacterFormat other) =>
        FontWeight == other.FontWeight
        && FontStyle == other.FontStyle
        && Equals(Foreground, other.Foreground)
        && Equals(Background, other.Background)
        && FontSize == other.FontSize
        && Equals(FontFamily, other.FontFamily)
        && Equals(TextDecorations, other.TextDecorations);
}

internal sealed class RichEditRun
{
    public RichEditRun(string text, RichEditCharacterFormat format)
    {
        Text = text;
        Format = format;
    }

    public string Text { get; set; }

    public RichEditCharacterFormat Format { get; set; }

    public RichEditRun Clone() => new(Text, Format.Clone());
}

/// <summary>
/// A mutable plain range over a RichEditDocument. Positions follow the WinUI
/// convention of UTF-16 code unit offsets and are clamped to the document.
/// </summary>
internal interface IRichEditRange
{
    int StartPosition { get; }
    int EndPosition { get; }
}

public sealed class RichEditSelection : IRichEditRange
{
    private readonly RichEditDocument _document;

    internal RichEditSelection(RichEditDocument document)
    {
        _document = document;
    }

    public int StartPosition
    {
        get => _start;
        set => SetRange(value, value);
    }

    public int EndPosition
    {
        get => _end;
        set => SetRange(_start, value);
    }

    public int Length => _end - _start;

    public bool IsEmpty => _start == _end;

    public string Text
    {
        get => _document.GetTextRange(_start, _end);
        set
        {
            _document.ReplaceRange(_start, _end, value ?? string.Empty, null);
            SetRange(_start, _start + (value?.Length ?? 0));
        }
    }

    public RichEditCharacterFormatProxy CharacterFormat => new(_document, this);

    private int _start;
    private int _end;

    public void SetRange(int start, int end)
    {
        var length = _document.TextLength;
        var first = Math.Clamp(Math.Min(start, end), 0, length);
        var last = Math.Clamp(Math.Max(start, end), 0, length);
        if (first == _start && last == _end && ActivePosition == Math.Clamp(end, 0, length)) return;
        if (!_document.AllowSelection(first, last)) return;
        _start = first;
        _end = last;
        ActivePosition = Math.Clamp(end, 0, length);
        _document.NotifySelectionChanged();
    }

    public void SelectAll() => SetRange(0, _document.TextLength);

    public void Extend(int amount)
    {
        SetRange(_start, Math.Clamp(_end + amount, 0, _document.TextLength));
    }

    internal int ActivePosition { get; private set; }

    internal void SetFromDocument(int start, int end)
    {
        _start = Math.Clamp(Math.Min(start, end), 0, _document.TextLength);
        _end = Math.Clamp(Math.Max(start, end), 0, _document.TextLength);
        ActivePosition = Math.Clamp(end, 0, _document.TextLength);
    }
}

/// <summary>
/// Applies property mutations immediately to the current selection. The proxy
/// mirrors Document.Selection.CharacterFormat in WinUI.
/// </summary>
public sealed class RichEditCharacterFormatProxy
{
    private readonly RichEditDocument _document;
    private readonly IRichEditRange _selection;

    internal RichEditCharacterFormatProxy(RichEditDocument document, IRichEditRange selection)
    {
        _document = document;
        _selection = selection;
    }

    private RichEditCharacterFormat Current => _document.GetFormatAt(_selection.StartPosition);

    public FormatEffect Bold
    {
        get => Current.FontWeight >= FontWeight.SemiBold ? FormatEffect.On : FormatEffect.Off;
        set => Apply(format => format.FontWeight = value switch
        {
            FormatEffect.On => FontWeight.Bold,
            FormatEffect.Off => FontWeight.Normal,
            _ => format.FontWeight >= FontWeight.SemiBold ? FontWeight.Normal : FontWeight.Bold,
        });
    }

    public FormatEffect Italic
    {
        get => Current.FontStyle == FontStyle.Italic ? FormatEffect.On : FormatEffect.Off;
        set => Apply(format => format.FontStyle = value switch
        {
            FormatEffect.On => FontStyle.Italic,
            FormatEffect.Off => FontStyle.Normal,
            _ => format.FontStyle == FontStyle.Italic ? FontStyle.Normal : FontStyle.Italic,
        });
    }

    public FormatEffect Underline
    {
        get => Current.TextDecorations?.Any(x => x.Location == TextDecorationLocation.Underline) == true
            ? FormatEffect.On
            : FormatEffect.Off;
        set => Apply(format =>
        {
            var decorations = format.TextDecorations?.Where(x => x.Location != TextDecorationLocation.Underline).ToList()
                ?? new List<TextDecoration>();
            if (value == FormatEffect.On || value == FormatEffect.Toggle && !UnderlineIsOn(format))
                decorations.Add(new TextDecoration { Location = TextDecorationLocation.Underline });
            format.TextDecorations = decorations.Count == 0
                ? null
                : new TextDecorationCollection(decorations);
        });
    }

    public IBrush? Foreground
    {
        get => Current.Foreground;
        set => Apply(format => format.Foreground = value);
    }

    public IBrush? Background
    {
        get => Current.Background;
        set => Apply(format => format.Background = value);
    }

    public Color? ForegroundColor
    {
        get => Current.Foreground is ISolidColorBrush brush ? brush.Color : null;
        set => Foreground = value is { } color ? new SolidColorBrush(color) : null;
    }

    public Color? BackgroundColor
    {
        get => Current.Background is ISolidColorBrush brush ? brush.Color : null;
        set => Background = value is { } color ? new SolidColorBrush(color) : null;
    }

    public double? FontSize
    {
        get => Current.FontSize;
        set => Apply(format => format.FontSize = value);
    }

    public FontFamily? FontFamily
    {
        get => Current.FontFamily;
        set => Apply(format => format.FontFamily = value);
    }

    private static bool UnderlineIsOn(RichEditCharacterFormat format) =>
        format.TextDecorations?.Any(x => x.Location == TextDecorationLocation.Underline) == true;

    private void Apply(Action<RichEditCharacterFormat> change)
    {
        _document.ApplyCharacterFormat(_selection, change);
    }
}

/// <summary>
/// Document model for RichEditBox. The model stores runs rather than a single
/// string so character formatting survives editing and selection changes.
/// </summary>
public sealed class RichEditDocument
{
    private readonly List<RichEditRun> _runs = new();
    private RichEditCharacterFormat _typingFormat = new();
    private bool _isChanging;

    public RichEditDocument()
    {
        Selection = new RichEditSelection(this);
    }

    public event EventHandler? Changed;

    public event EventHandler? SelectionChanged;

    internal event EventHandler? Changing;
    internal event EventHandler<RichEditBoxSelectionChangingEventArgs>? SelectionChanging;
    internal int MaxLength { get; set; }
    private bool _checkingSelection;
    private (int Start, int End) _reportedSelection;

    internal bool AllowSelection(int start, int end)
    {
        if (_checkingSelection || SelectionChanging is null) return true;
        var args = new RichEditBoxSelectionChangingEventArgs(start, end - start);
        _checkingSelection = true;
        try { SelectionChanging.Invoke(this, args); }
        finally { _checkingSelection = false; }
        return !args.Cancel;
    }

    public RichEditSelection Selection { get; }

    public string Text
    {
        get => string.Concat(_runs.Select(x => x.Text));
        set
        {
            SetText(TextSetOptions.None, value ?? string.Empty);
        }
    }

    public int TextLength => _runs.Sum(x => x.Text.Length);

    internal IReadOnlyList<RichEditRun> Runs => _runs;

    public void SetText(TextSetOptions options, string text)
    {
        text ??= string.Empty;
        if (options.HasFlag(TextSetOptions.CheckTextLimit) && MaxLength > 0)
            text = RichEditBox.LimitText(text, MaxLength);
        RaiseChanging();
        _runs.Clear();
        if (text.Length > 0)
            _runs.Add(new RichEditRun(text, _typingFormat.Clone()));
        Selection.SetFromDocument(0, 0);
        RaiseChanged();
    }

    public void GetText(TextGetOptions options, out string text)
    {
        text = Text;
        if ((options & TextGetOptions.UseCrlf) != 0)
            text = text.Replace("\r\n", "\n").Replace("\n", "\r\n");
    }

    public void SelectAll() => Selection.SelectAll();

    public void SaveToStream(Stream stream, TextGetOptions options = TextGetOptions.None)
    {
        ArgumentNullException.ThrowIfNull(stream);
        RtfCodec.Write(this, stream);
    }

    public void LoadFromStream(Stream stream, TextSetOptions options = TextSetOptions.None)
    {
        ArgumentNullException.ThrowIfNull(stream);
        RtfCodec.Read(this, stream);
    }

    internal void LoadRuns(IReadOnlyList<RichEditRun> runs)
    {
        RaiseChanging();
        _runs.Clear();
        foreach (var run in runs)
            _runs.Add(run.Clone());
        if (_runs.Count == 0)
            _runs.Add(new RichEditRun(string.Empty, _typingFormat.Clone()));
        Selection.SetFromDocument(0, 0);
        RaiseChanged();
    }

    public RichEditRange GetRange(int start, int end) => new(this, start, end);

    public RichEditRange? FindText(string value, int startIndex = 0, TextRangeUnit unit = TextRangeUnit.Character,
        int maxLength = int.MaxValue)
    {
        if (string.IsNullOrEmpty(value))
            return null;
        var text = Text;
        var start = Math.Clamp(startIndex, 0, text.Length);
        var index = text.IndexOf(value, start, StringComparison.Ordinal);
        if (index < 0 || index - start > maxLength)
            return null;
        return new RichEditRange(this, index, index + value.Length);
    }

    private (int Start, int End) Normalize(int start, int end)
    {
        int length = TextLength;
        return (Math.Clamp(Math.Min(start, end), 0, length), Math.Clamp(Math.Max(start, end), 0, length));
    }

    internal List<RichEditRun> Slice(int start, int end)
    {
        (start, end) = Normalize(start, end);
        var result = new List<RichEditRun>();
        int offset = 0;
        foreach (var run in _runs)
        {
            int left = Math.Max(start - offset, 0);
            int right = Math.Min(end - offset, run.Text.Length);
            if (left < right) result.Add(new(run.Text[left..right], run.Format.Clone()));
            offset += run.Text.Length;
            if (offset >= end) break;
        }
        return result;
    }

    internal void ReplaceSelection(IReadOnlyList<RichEditRun> runs)
    {
        int start = Selection.StartPosition;
        var length = runs.Sum(run => run.Text.Length);
        if (length == 0) return;
        RaiseChanging();
        if (!Selection.IsEmpty) DeleteRangeCore(start, Selection.EndPosition);
        SplitAt(start);
        int index = 0;
        for (int offset = 0; index < _runs.Count && offset < start; index++)
            offset += _runs[index].Text.Length;
        _runs.InsertRange(index, runs.Select(r => r.Clone()));
        Selection.SetFromDocument(start + length, start + length);
        RaiseChanged();
    }

    public string GetTextRange(int start, int end)
    {
        (start, end) = Normalize(start, end);
        if (start == end)
            return string.Empty;

        var builder = new System.Text.StringBuilder();
        var offset = 0;
        foreach (var run in _runs)
        {
            var runEnd = offset + run.Text.Length;
            if (runEnd > start && offset < end)
            {
                var localStart = Math.Max(0, start - offset);
                var localEnd = Math.Min(run.Text.Length, end - offset);
                if (localEnd > localStart)
                    builder.Append(run.Text, localStart, localEnd - localStart);
            }
            offset = runEnd;
        }
        return builder.ToString();
    }

    public void ReplaceRange(int start, int end, string text, RichEditCharacterFormat? format)
    {
        (start, end) = Normalize(start, end);
        text ??= string.Empty;
        if (start == end && text.Length == 0)
            return;

        RaiseChanging();
        if (start != end)
            DeleteRangeCore(start, end);
        InsertCore(start, text, format);
        RaiseChanged();
    }

    public void InsertText(string text)
    {
        text ??= string.Empty;
        if (text.Length == 0)
            return;

        RaiseChanging();
        if (!Selection.IsEmpty)
            DeleteRangeCore(Selection.StartPosition, Selection.EndPosition);

        InsertCore(Selection.StartPosition, text, null);
        Selection.SetFromDocument(Selection.StartPosition + text.Length, Selection.StartPosition + text.Length);
        RaiseChanged();
    }

    public void DeleteSelection() => DeleteRange(Selection.StartPosition, Selection.EndPosition);

    public void DeleteRange(int start, int end)
    {
        (start, end) = Normalize(start, end);
        if (start == end)
            return;
        RaiseChanging();
        DeleteRangeCore(start, end);
        Selection.SetFromDocument(start, start);
        RaiseChanged();
    }

    internal void ApplyCharacterFormat(IRichEditRange selection, Action<RichEditCharacterFormat> change)
    {
        var start = selection.StartPosition;
        var end = selection.EndPosition;
        if (start == end)
        {
            change(_typingFormat);
            return;
        }

        RaiseChanging();
        SplitAt(start);
        SplitAt(end);
        var offset = 0;
        foreach (var run in _runs)
        {
            var runEnd = offset + run.Text.Length;
            if (offset >= start && runEnd <= end)
                change(run.Format);
            offset = runEnd;
        }
        RaiseChanged();
    }

    public void SetTypingFormat(RichEditCharacterFormat format) => _typingFormat = format.Clone();

    public RichEditCharacterFormat GetFormatAt(int position)
    {
        if (_runs.Count == 0)
            return _typingFormat.Clone();

        position = Math.Clamp(position, 0, TextLength);
        var offset = 0;
        foreach (var run in _runs)
        {
            var runEnd = offset + run.Text.Length;
            if (position < runEnd || position == TextLength && runEnd == TextLength)
                return run.Format.Clone();
            offset = runEnd;
        }
        return _typingFormat.Clone();
    }

    internal RichEditDocumentSnapshot CreateSnapshot() => new(
        _runs.Select(x => x.Clone()).ToList(),
        _typingFormat.Clone(),
        Selection.StartPosition,
        Selection.EndPosition);

    internal void RestoreSnapshot(RichEditDocumentSnapshot snapshot)
    {
        _runs.Clear();
        _runs.AddRange(snapshot.Runs.Select(x => x.Clone()));
        _typingFormat = snapshot.TypingFormat.Clone();
        Selection.SetFromDocument(snapshot.SelectionStart, snapshot.SelectionEnd);
        RaiseChanged();
    }

    private void InsertCore(int position, string text, RichEditCharacterFormat? format)
    {
        SplitAt(position);
        var run = new RichEditRun(text, (format ?? _typingFormat).Clone());
        var offset = 0;
        var insertIndex = _runs.Count;
        for (var i = 0; i < _runs.Count; i++)
        {
            if (offset >= position)
            {
                insertIndex = i;
                break;
            }
            offset += _runs[i].Text.Length;
        }
        _runs.Insert(insertIndex, run);
    }

    private void DeleteRangeCore(int start, int end)
    {
        SplitAt(start);
        SplitAt(end);
        var offset = 0;
        for (var i = 0; i < _runs.Count;)
        {
            var run = _runs[i];
            var runStart = offset;
            var runEnd = offset + run.Text.Length;
            if (runStart >= start && runEnd <= end)
            {
                _runs.RemoveAt(i);
                offset = runEnd;
                continue;
            }
            offset = runEnd;
            i++;
        }
    }

    private void SplitAt(int position)
    {
        if (position <= 0 || position >= TextLength)
            return;
        var offset = 0;
        for (var i = 0; i < _runs.Count; i++)
        {
            var run = _runs[i];
            var runEnd = offset + run.Text.Length;
            if (position > offset && position < runEnd)
            {
                var local = position - offset;
                var tail = run.Text.Substring(local);
                run.Text = run.Text.Substring(0, local);
                _runs.Insert(i + 1, new RichEditRun(tail, run.Format.Clone()));
                return;
            }
            offset = runEnd;
        }
    }

    private void RaiseChanging() => Changing?.Invoke(this, EventArgs.Empty);

    private void RaiseChanged()
    {
        if (_isChanging)
            return;
        _isChanging = true;
        try
        {
            // Adjacent edits with identical attributes share a run. Keeping one
            // run per keystroke makes layout and the undo snapshots quadratic.
            for (int i = _runs.Count - 1; i > 0; i--)
            {
                if (_runs[i].Text.Length == 0) _runs.RemoveAt(i);
                else if (_runs[i - 1].Format.HasSameValues(_runs[i].Format))
                {
                    _runs[i - 1].Text += _runs[i].Text;
                    _runs.RemoveAt(i);
                }
            }
            if (Selection.EndPosition > TextLength)
                Selection.SetFromDocument(Selection.StartPosition, Selection.EndPosition);
            Changed?.Invoke(this, EventArgs.Empty);
            if (_reportedSelection != (Selection.StartPosition, Selection.EndPosition)) NotifySelectionChanged();
        }
        finally
        {
            _isChanging = false;
        }
    }

    internal void NotifySelectionChanged()
    {
        _reportedSelection = (Selection.StartPosition, Selection.EndPosition);
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }
}

internal sealed class RichEditDocumentSnapshot
{
    public RichEditDocumentSnapshot(
        List<RichEditRun> runs,
        RichEditCharacterFormat typingFormat,
        int selectionStart,
        int selectionEnd)
    {
        Runs = runs;
        TypingFormat = typingFormat;
        SelectionStart = selectionStart;
        SelectionEnd = selectionEnd;
    }

    public List<RichEditRun> Runs { get; }

    public RichEditCharacterFormat TypingFormat { get; }

    public int SelectionStart { get; }

    public int SelectionEnd { get; }
}

public sealed class RichEditRange : IRichEditRange
{
    private readonly RichEditDocument _document;
    private int _start;
    private int _end;

    internal RichEditRange(RichEditDocument document, int start, int end)
    {
        _document = document;
        _start = Math.Clamp(Math.Min(start, end), 0, document.TextLength);
        _end = Math.Clamp(Math.Max(start, end), 0, document.TextLength);
    }

    public int StartPosition
    {
        get => _start;
        set => _start = Math.Clamp(Math.Min(value, _end), 0, _document.TextLength);
    }

    public int EndPosition
    {
        get => _end;
        set => _end = Math.Clamp(Math.Max(value, _start), 0, _document.TextLength);
    }

    public string Text => _document.GetTextRange(_start, _end);

    public RichEditCharacterFormatProxy CharacterFormat => new(_document, this);
}

public static class TextConstants
{
    public const int MaxUnitCount = int.MaxValue;
}
