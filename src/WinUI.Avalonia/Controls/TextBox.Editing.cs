using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.TextFormatting.Unicode;
using System.Text;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

public enum TextReadingOrder
{
    Default = 0,
    UseFlowDirection = 0,
    DetectFromContent = 1
}

public partial class TextBox
{
    public static readonly StyledProperty<IBrush?> PlaceholderForegroundProperty =
        AvaloniaProperty.Register<TextBox, IBrush?>(nameof(PlaceholderForeground));
    public static readonly StyledProperty<IBrush?> SelectionHighlightColorWhenNotFocusedProperty =
        AvaloniaProperty.Register<TextBox, IBrush?>(nameof(SelectionHighlightColorWhenNotFocused));
    public static readonly StyledProperty<TextReadingOrder> TextReadingOrderProperty =
        AvaloniaProperty.Register<TextBox, TextReadingOrder>(nameof(TextReadingOrder));
    public static readonly DirectProperty<TextBox, int> SelectionLengthProperty =
        AvaloniaProperty.RegisterDirect<TextBox, int>(nameof(SelectionLength), box => box.SelectionLength,
            (box, value) => box.SelectionLength = value, defaultBindingMode: BindingMode.TwoWay);
    public static readonly DirectProperty<TextBox, TextAlignment> HorizontalTextAlignmentProperty =
        AvaloniaProperty.RegisterDirect<TextBox, TextAlignment>(nameof(HorizontalTextAlignment), box => box.TextAlignment,
            (box, value) => box.HorizontalTextAlignment = value);
    public static readonly DirectProperty<TextBox, bool> CanPasteClipboardContentProperty =
        AvaloniaProperty.RegisterDirect<TextBox, bool>(nameof(CanPasteClipboardContent), box => box.CanPasteClipboardContent);

    public IBrush? PlaceholderForeground
    {
        get => GetValue(PlaceholderForegroundProperty);
        set => SetValue(PlaceholderForegroundProperty, value);
    }

    public IBrush? SelectionHighlightColorWhenNotFocused
    {
        get => GetValue(SelectionHighlightColorWhenNotFocusedProperty);
        set => SetValue(SelectionHighlightColorWhenNotFocusedProperty, value);
    }

    public TextReadingOrder TextReadingOrder
    {
        get => GetValue(TextReadingOrderProperty);
        set => SetValue(TextReadingOrderProperty, value);
    }

    public TextAlignment HorizontalTextAlignment
    {
        get => TextAlignment;
        set => SetCurrentValue(TextAlignmentProperty, value);
    }

    public bool CanPasteClipboardContent => CanPaste;
    public void CopySelectionToClipboard() => Copy();
    public void CutSelectionToClipboard() => Cut();
    public void PasteFromClipboard() => Paste();

    public void ClearUndoRedoHistory()
    {
        if (!IsUndoEnabled) return;
        SetCurrentValue(IsUndoEnabledProperty, false);
        SetCurrentValue(IsUndoEnabledProperty, true);
    }

    public event EventHandler<TextBoxBeforeTextChangingEventArgs>? BeforeTextChanging;
    public event EventHandler<TextBoxSelectionChangingEventArgs>? SelectionChanging;
    public event EventHandler<RoutedEventArgs>? SelectionChanged;
    public event EventHandler<TextCompositionStartedEventArgs>? TextCompositionStarted;
    public event EventHandler<TextCompositionChangedEventArgs>? TextCompositionChanged;
    public event EventHandler<TextCompositionEndedEventArgs>? TextCompositionEnded;

    private TextPresenter? _presenter;
    private AvTextBlock? _placeholder;
    private IDisposable? _watermarkBrush;
    private IDisposable? _selectionBrush;
    private IDisposable? _inactiveHighlight;
    private IDisposable? _readingOrder;
    private bool _handlingInput;
    private bool _checkingText;
    private bool _cancelled;
    private int _compositionStart;
    private int _compositionLength;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_presenter != null) _presenter.PropertyChanged -= OnPresenterChanged;
        _readingOrder?.Dispose();
        _watermarkBrush?.Dispose();
        _selectionBrush?.Dispose();
        base.OnApplyTemplate(e);
        _placeholder = e.NameScope.Find<AvTextBlock>("PART_Watermark");
        _presenter = e.NameScope.Find<TextPresenter>("PART_TextPresenter");
        if (_presenter != null) _presenter.PropertyChanged += OnPresenterChanged;
        _spellingLayer = e.NameScope.Find<SpellingLayer>("PART_SpellingLayer");
        if (_spellingLayer != null) _spellingLayer.Presenter = _presenter;
        ShowIssues(SpellingIssues);
        UpdateBrushes();
        UpdateDirection();
    }

    private void UpdateBrushes()
    {
        _watermarkBrush?.Dispose();
        _selectionBrush?.Dispose();
        _watermarkBrush = PlaceholderForeground != null ?
            _placeholder?.SetValue(AvTextBlock.ForegroundProperty, PlaceholderForeground, BindingPriority.StyleTrigger) : null;
        _inactiveHighlight?.Dispose();
        _inactiveHighlight = SelectionHighlightColorWhenNotFocused == null ? null :
            SetValue(IsInactiveSelectionHighlightEnabledProperty, true, BindingPriority.Style);
        var brush = !IsFocused && SelectionHighlightColorWhenNotFocused != null
            ? SelectionHighlightColorWhenNotFocused : SelectionHighlightColor;
        _selectionBrush = brush != null ?
            _presenter?.SetValue(TextPresenter.SelectionBrushProperty, brush, BindingPriority.StyleTrigger) : null;
    }

    private void UpdateDirection()
    {
        _readingOrder?.Dispose();
        _readingOrder = ApplyReadingOrder(_presenter, Text, TextReadingOrder);
    }

    internal static IDisposable? ApplyReadingOrder(TextPresenter? presenter, string? text, TextReadingOrder order)
    {
        if (order != TextReadingOrder.DetectFromContent || presenter == null || text == null) return null;
        foreach (var rune in text.EnumerateRunes())
        {
            var bidi = new Codepoint((uint)rune.Value).BiDiClass;
            if (bidi is not (BidiClass.LeftToRight or BidiClass.RightToLeft or BidiClass.ArabicLetter)) continue;
            var direction = bidi == BidiClass.LeftToRight ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            return presenter.SetValue(FlowDirectionProperty, direction, BindingPriority.StyleTrigger);
        }
        return null;
    }

    private void OnPresenterChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != TextPresenter.PreeditTextProperty || _presenter == null) return;
        var length = _presenter.PreeditText?.Length ?? 0;
        if (length == 0)
        {
            if (_compositionLength != 0) TextCompositionEnded?.Invoke(this, new(_compositionStart, _compositionLength));
        }
        else if (_compositionLength == 0)
        {
            _compositionStart = CaretIndex;
            TextCompositionStarted?.Invoke(this, new(_compositionStart, length));
        }
        else TextCompositionChanged?.Invoke(this, new(_compositionStart, length));
        _compositionLength = length;
    }

    protected override string? CoerceText(string? value)
    {
        if (_handlingInput && _cancelled) return Text;
        var text = base.CoerceText(value);
        if (_checkingText || BeforeTextChanging == null || text == Text) return text;
        _checkingText = true;
        try
        {
            var args = new TextBoxBeforeTextChangingEventArgs(text ?? string.Empty);
            BeforeTextChanging(this, args);
            if (!args.Cancel) return text;
            if (_handlingInput) _cancelled = true;
            return Text;
        }
        finally { _checkingText = false; }
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        var oldText = e.Text;
        var selection = (Start: base.SelectionStart, End: SelectionEnd, Caret: CaretIndex);
        _handlingInput = true;
        _cancelled = false;
        try
        {
            e.Text = CharacterCasing switch
            {
                CharacterCasing.Upper => oldText?.ToUpperInvariant(),
                CharacterCasing.Lower => oldText?.ToLowerInvariant(),
                _ => oldText
            };
            base.OnTextInput(e);
            if (_cancelled) SetSelection(selection.Start, selection.End, selection.Caret);
        }
        finally
        {
            e.Text = oldText;
            _handlingInput = false;
        }
    }

    public Rect GetRectFromCharacterIndex(int charIndex, bool trailingEdge)
    {
        if (Text == null || charIndex < 0 || charIndex >= Text.Length)
            throw new ArgumentOutOfRangeException(nameof(charIndex));
        ApplyTemplate();
        if (_presenter == null) return default;
        var bounds = _presenter.TextLayout.HitTestTextPosition(charIndex);
        return new Rect(trailingEdge ? bounds.Right : bounds.Left, bounds.Top, 0, bounds.Height);
    }

    private bool _changingSelection;
    private int _lastStart;
    private int _lastEnd;
    private int _lastCaret;

    public new int SelectionStart
    {
        get => Math.Min(base.SelectionStart, SelectionEnd);
        set => Select(value, SelectionLength);
    }

    public int SelectionLength
    {
        get => Math.Abs(SelectionEnd - base.SelectionStart);
        set => Select(SelectionStart, value);
    }

    public void Select(int start, int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        int size = Text?.Length ?? 0;
        start = Math.Min(start, size);
        length = Math.Min(length, size - start);
        if (SelectionStart == start && length == SelectionLength) return;
        var args = new TextBoxSelectionChangingEventArgs(start, length);
        SelectionChanging?.Invoke(this, args);
        if (args.Cancel) return;
        SetSelection(start, start + length, start + length);
        NotifySelection();
    }

    private void SetSelection(int start, int end, int caret)
    {
        _changingSelection = true;
        try
        {
            SetCurrentValue(CaretIndexProperty, caret);
            SetCurrentValue(SelectionStartProperty, start);
            SetCurrentValue(SelectionEndProperty, end);
        }
        finally { _changingSelection = false; }
    }

    private void OnSelectionChanged()
    {
        if (_changingSelection || (_lastStart == base.SelectionStart && _lastEnd == SelectionEnd)) return;
        var args = new TextBoxSelectionChangingEventArgs(SelectionStart, SelectionLength);
        SelectionChanging?.Invoke(this, args);
        if (args.Cancel)
        {
            SetSelection(_lastStart, _lastEnd, _lastCaret);
            return;
        }
        NotifySelection();
    }

    private void NotifySelection()
    {
        var old = Math.Abs(_lastEnd - _lastStart);
        _lastStart = base.SelectionStart;
        _lastEnd = SelectionEnd;
        _lastCaret = CaretIndex;
        if (old != SelectionLength) RaisePropertyChanged(SelectionLengthProperty, old, SelectionLength);
        SelectionChanged?.Invoke(this, new RoutedEventArgs { Source = this });
    }
}
