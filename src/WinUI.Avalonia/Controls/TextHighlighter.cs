using Avalonia.Collections;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public readonly record struct TextRange(int StartIndex, int Length)
{
    public int EndIndex => StartIndex + Length;
}

/// <summary>
/// Describes a set of character ranges that receive a highlight brush when a
/// <see cref="RichTextBlock"/> renders its document.
/// </summary>
public class TextHighlighter
{
    public TextHighlighter()
    {
        Ranges.CollectionChanged += (_, _) => Changed?.Invoke(this, System.EventArgs.Empty);
    }

    private IBrush? _background;
    private IBrush? _foreground;

    public IBrush? Background
    {
        get => _background;
        set
        {
            _background = value;
            Changed?.Invoke(this, System.EventArgs.Empty);
        }
    }

    public IBrush? Foreground
    {
        get => _foreground;
        set
        {
            _foreground = value;
            Changed?.Invoke(this, System.EventArgs.Empty);
        }
    }

    public AvaloniaList<TextRange> Ranges { get; } = new();

    internal event System.EventHandler? Changed;
}
