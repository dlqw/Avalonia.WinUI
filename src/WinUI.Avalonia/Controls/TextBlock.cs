using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public enum LineStackingStrategy { MaxHeight, BlockLineHeight, BaselineToBaseline }
public enum OpticalMarginAlignment { None, TrimSideBearings }
public enum TextLineBounds { Full, TrimToCapHeight, TrimToBaseline, Tight }

/// <summary>WinUI text display, selection and inline formatting backed by Avalonia's text formatter.</summary>
public partial class TextBlock : global::Avalonia.Controls.TextBlock
{
    public static readonly StyledProperty<int> CharacterSpacingProperty =
        AvaloniaProperty.Register<TextBlock, int>(nameof(CharacterSpacing));

    public int CharacterSpacing
    {
        get => GetValue(CharacterSpacingProperty);
        set => SetValue(CharacterSpacingProperty, value);
    }

    public static readonly StyledProperty<bool> IsColorFontEnabledProperty =
        AvaloniaProperty.Register<TextBlock, bool>(nameof(IsColorFontEnabled), true);

    public bool IsColorFontEnabled
    {
        get => GetValue(IsColorFontEnabledProperty);
        set => SetValue(IsColorFontEnabledProperty, value);
    }

    public static readonly StyledProperty<bool> IsTextScaleFactorEnabledProperty =
        AvaloniaProperty.Register<TextBlock, bool>(nameof(IsTextScaleFactorEnabled), true);

    public bool IsTextScaleFactorEnabled
    {
        get => GetValue(IsTextScaleFactorEnabledProperty);
        set => SetValue(IsTextScaleFactorEnabledProperty, value);
    }

    public static readonly StyledProperty<bool> IsTextSelectionEnabledProperty =
        AvaloniaProperty.Register<TextBlock, bool>(nameof(IsTextSelectionEnabled));

    public bool IsTextSelectionEnabled
    {
        get => GetValue(IsTextSelectionEnabledProperty);
        set => SetValue(IsTextSelectionEnabledProperty, value);
    }

    public static readonly StyledProperty<LineStackingStrategy> LineStackingStrategyProperty =
        AvaloniaProperty.Register<TextBlock, LineStackingStrategy>(nameof(LineStackingStrategy));

    public LineStackingStrategy LineStackingStrategy
    {
        get => GetValue(LineStackingStrategyProperty);
        set => SetValue(LineStackingStrategyProperty, value);
    }

    public static readonly StyledProperty<OpticalMarginAlignment> OpticalMarginAlignmentProperty =
        AvaloniaProperty.Register<TextBlock, OpticalMarginAlignment>(nameof(OpticalMarginAlignment));

    public OpticalMarginAlignment OpticalMarginAlignment
    {
        get => GetValue(OpticalMarginAlignmentProperty);
        set => SetValue(OpticalMarginAlignmentProperty, value);
    }

    public static readonly StyledProperty<TextLineBounds> TextLineBoundsProperty =
        AvaloniaProperty.Register<TextBlock, TextLineBounds>(nameof(TextLineBounds));

    public TextLineBounds TextLineBounds
    {
        get => GetValue(TextLineBoundsProperty);
        set => SetValue(TextLineBoundsProperty, value);
    }

    public static readonly StyledProperty<TextReadingOrder> TextReadingOrderProperty =
        AvaloniaProperty.Register<TextBlock, TextReadingOrder>(nameof(TextReadingOrder), TextReadingOrder.DetectFromContent);

    public TextReadingOrder TextReadingOrder
    {
        get => GetValue(TextReadingOrderProperty);
        set => SetValue(TextReadingOrderProperty, value);
    }

    public static readonly StyledProperty<FlyoutBase?> SelectionFlyoutProperty =
        AvaloniaProperty.Register<TextBlock, FlyoutBase?>(nameof(SelectionFlyout));

    public FlyoutBase? SelectionFlyout
    {
        get => GetValue(SelectionFlyoutProperty);
        set => SetValue(SelectionFlyoutProperty, value);
    }

    public static readonly StyledProperty<IBrush?> SelectionHighlightColorProperty =
        AvaloniaProperty.Register<TextBlock, IBrush?>(nameof(SelectionHighlightColor));

    public IBrush? SelectionHighlightColor
    {
        get => GetValue(SelectionHighlightColorProperty);
        set => SetValue(SelectionHighlightColorProperty, value);
    }

    public static readonly StyledProperty<IBrush?> SelectionForegroundBrushProperty =
        AvaloniaProperty.Register<TextBlock, IBrush?>(nameof(SelectionForegroundBrush));

    public IBrush? SelectionForegroundBrush
    {
        get => GetValue(SelectionForegroundBrushProperty);
        set => SetValue(SelectionForegroundBrushProperty, value);
    }

    public static readonly DirectProperty<TextBlock, bool> IsTextTrimmedProperty =
        AvaloniaProperty.RegisterDirect<TextBlock, bool>(nameof(IsTextTrimmed), view => view.IsTextTrimmed);

    public static readonly DirectProperty<TextBlock, TextAlignment> HorizontalTextAlignmentProperty =
        AvaloniaProperty.RegisterDirect<TextBlock, TextAlignment>(nameof(HorizontalTextAlignment),
            view => view.TextAlignment, (view, value) => view.TextAlignment = value);

    public TextAlignment HorizontalTextAlignment
    {
        get => TextAlignment;
        set => TextAlignment = value;
    }

    public static readonly StyledProperty<IBrush?> SelectionBrushProperty = SelectionHighlightColorProperty;

    public IBrush? SelectionBrush
    {
        get => SelectionHighlightColor;
        set => SelectionHighlightColor = value;
    }

    public AvaloniaList<TextHighlighter> TextHighlighters { get; } = new();
    public bool IsTextTrimmed => _trimmed;
    public event EventHandler? IsTextTrimmedChanged;

    internal TextBlock Root => (this as RichTextBlockOverflow)?.ContentSource ?? this;
    internal virtual RichTextBlockOverflow? Next => null;
    internal TextBlockDocument Document => Root._document ??= new TextBlockDocument(Root);
    internal int FirstIndex { get; private set; }
    internal int LastIndex { get; private set; }
    public string VisibleText => Document.Text[FirstIndex..LastIndex];

    public TextPointer ContentStart => new(Root, FirstIndex == 0 ? 0 : Document.OffsetAt(FirstIndex), LogicalDirection.Forward);
    public TextPointer ContentEnd => new(Root, Next == null ? Document.End :
        LastIndex == 0 ? 0 : Document.OffsetAt(LastIndex), LogicalDirection.Backward);

    private bool _trimmed;
    private TextBlockDocument? _document;
    private readonly HashSet<TextHighlighter> _observed = new();

    static TextBlock()
    {
        BackgroundProperty.OverrideDefaultValue<TextBlock>(Brushes.Transparent);
        TextAlignmentProperty.OverrideDefaultValue<TextBlock>(TextAlignment.Left);
        AffectsMeasure<TextBlock>(CharacterSpacingProperty, IsTextScaleFactorEnabledProperty,
            FontIcon.TextScaleFactorProperty, TextLineBoundsProperty, OpticalMarginAlignmentProperty,
            LineStackingStrategyProperty, TextReadingOrderProperty, IsColorFontEnabledProperty, LineSpacingProperty);
    }

    public TextBlock()
    {
        UpdateSelectionMode();
        TextHighlighters.CollectionChanged += (_, _) =>
        {
            foreach (var old in _observed) old.Changed -= HighlightChanged;
            _observed.Clear();
            foreach (var highlighter in TextHighlighters)
                if (_observed.Add(highlighter)) highlighter.Changed += HighlightChanged;
            InvalidateTextLayout();
        };
    }

    private void HighlightChanged(object? sender, EventArgs e) => InvalidateTextLayout();

    internal TextBlock ViewAt(int offset, LogicalDirection direction)
    {
        TextBlock view = this;
        while (view.Next is { } next && view.LastIndex < Document.Text.Length &&
               (offset > view.ContentEnd.Offset || offset == view.ContentEnd.Offset && direction == LogicalDirection.Forward))
            view = next;
        return view;
    }

    internal void ResetColumn()
    {
        ReleaseDrag();
        FirstIndex = LastIndex = 0;
        _formatted = null;
        if (this is RichTextView view) view.HasOverflowContent = false;
        SetTrimmed(false);
    }

    internal void ResetDocument()
    {
        _document = null;
        for (TextBlock? column = this; column != null; column = column.Next)
        {
            column.FirstIndex = column.LastIndex = 0;
            column.InvalidateTextLayout();
        }
        if (_active != 0 || _anchor != 0)
            SetSelection(0, 0);
    }

    private void SetTrimmed(bool value)
    {
        if (SetAndRaise(IsTextTrimmedProperty, ref _trimmed, value))
            IsTextTrimmedChanged?.Invoke(this, EventArgs.Empty);
    }

    private readonly HashSet<InlineCollection> _collections = new();
    private readonly HashSet<Run> _runs = new();

    private void WatchInlines(InlineCollection collection)
    {
        if (!_collections.Add(collection)) return;
        collection.Invalidated += InlinesInvalidated;
        foreach (var inline in collection)
        {
            if (inline is Span span) WatchInlines(span.Inlines);
            if (inline is Run run && _runs.Add(run)) run.PropertyChanged += RunChanged;
        }
    }

    private void RunChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Run.TextProperty) ResetDocument();
    }

    private void InlinesInvalidated(object? sender, EventArgs e)
    {
        foreach (var collection in _collections) collection.Invalidated -= InlinesInvalidated;
        foreach (var run in _runs) run.PropertyChanged -= RunChanged;
        _collections.Clear();
        _runs.Clear();
        if (Inlines != null) WatchInlines(Inlines);
        ResetDocument();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var property = change.Property;
        if (property == InlinesProperty)
        {
            InlinesInvalidated(this, EventArgs.Empty);
        }
        else if (property == TextProperty) ResetDocument();
        else if (property == TextAlignmentProperty)
            RaisePropertyChanged(HorizontalTextAlignmentProperty, change.GetOldValue<TextAlignment>(), TextAlignment);
        else if (property == RichTextBlock.TextIndentProperty) InvalidateTextLayout();
        else if (property == IsTextSelectionEnabledProperty)
        {
            for (TextBlock? column = this; column != null; column = column.Next)
                column.UpdateSelectionMode();
            InvalidateTextLayout();
        }
        else if (property == SelectionHighlightColorProperty || property == SelectionForegroundBrushProperty)
            InvalidateTextLayout();
    }
}
