using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Metadata;

namespace WinUI.Avalonia.Controls;

public class Paragraph : Span { }

/// <summary>Common layout and ownership of a linked rich text column.</summary>
public abstract class RichTextView : TextBlock
{
    public static readonly StyledProperty<RichTextBlockOverflow?> OverflowContentTargetProperty =
        AvaloniaProperty.Register<RichTextView, RichTextBlockOverflow?>(nameof(OverflowContentTarget),
            coerce: (view, target) => ((RichTextView)view).ValidateTarget(target));

    public static readonly DirectProperty<RichTextView, bool> HasOverflowContentProperty =
        AvaloniaProperty.RegisterDirect<RichTextView, bool>(nameof(HasOverflowContent), view => view.HasOverflowContent);

    private bool _hasOverflowContent;

    static RichTextView()
    {
        TextWrappingProperty.OverrideDefaultValue<RichTextView>(TextWrapping.Wrap);
        IsTextSelectionEnabledProperty.OverrideDefaultValue<RichTextView>(true);
    }

    public RichTextBlockOverflow? OverflowContentTarget
    {
        get => GetValue(OverflowContentTargetProperty);
        set => SetValue(OverflowContentTargetProperty, value);
    }

    public bool HasOverflowContent
    {
        get => _hasOverflowContent;
        internal set => SetAndRaise(HasOverflowContentProperty, ref _hasOverflowContent, value);
    }

    internal override RichTextBlockOverflow? Next => OverflowContentTarget;

    private RichTextBlockOverflow? ValidateTarget(RichTextBlockOverflow? target)
    {
        if (target?.Previous is { } upstream && upstream != this)
            throw new InvalidOperationException("The target already belongs to a different column.");
        for (var column = target; column != null; column = column.Next)
            if (column == this)
                throw new InvalidOperationException("A text column cannot flow into itself.");
        return target;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != OverflowContentTargetProperty) return;
        change.GetOldValue<RichTextBlockOverflow?>()?.Connect(null);
        change.GetNewValue<RichTextBlockOverflow?>()?.Connect(this);
        InvalidateTextLayout();
    }
}

public class RichTextBlock : RichTextView
{
    public static readonly StyledProperty<double> TextIndentProperty =
        AvaloniaProperty.Register<RichTextBlock, double>(nameof(TextIndent), validate: double.IsFinite);

    public double TextIndent
    {
        get => GetValue(TextIndentProperty);
        set => SetValue(TextIndentProperty, value);
    }

    [Content]
    public AvaloniaList<Paragraph> Blocks { get; } = new();

    public RichTextBlock()
    {
        Blocks.CollectionChanged += (_, _) =>
        {
            // Keep original elements in the logical tree so dynamic resources and bindings survive reflow.
            Inlines ??= new InlineCollection();
            Inlines.Clear();
            for (int i = 0; i < Blocks.Count; i++)
            {
                if (i != 0) Inlines.Add(new Run("\n"));
                Inlines.Add(Blocks[i]);
            }
            ResetDocument();
        };
    }
}

public class RichTextBlockOverflow : RichTextView
{
    public static readonly DirectProperty<RichTextBlockOverflow, RichTextBlock?> ContentSourceProperty =
        AvaloniaProperty.RegisterDirect<RichTextBlockOverflow, RichTextBlock?>(nameof(ContentSource), view => view.ContentSource);

    private RichTextBlock? _contentSource;
    public RichTextBlock? ContentSource => _contentSource;
    internal RichTextView? Previous { get; private set; }

    internal void Connect(RichTextView? previous)
    {
        Previous = previous;
        var source = previous?.Root as RichTextBlock;
        for (var column = this; column != null; column = column.Next)
        {
            column.ResetColumn();
            column.SetAndRaise(ContentSourceProperty, ref column._contentSource, source);
            column.UpdateSelectionMode();
            column.InvalidateTextLayout();
        }
    }
}
