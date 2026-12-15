using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input.Platform;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Threading;
using Avalonia.Utilities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace WinUI.Avalonia.Controls;

/// <summary>
/// WinUI RichEditBox equivalent built on a run based document model and the
/// Avalonia text layout engine. Formatting is applied through
/// Document.Selection.CharacterFormat and survives editing.
/// </summary>
public partial class RichEditBox : TemplatedControl
{
    public static readonly StyledProperty<string> TextProperty =
        AvaloniaProperty.Register<RichEditBox, string>(nameof(Text), string.Empty,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<RichEditBox, object?>(nameof(Header));

    public static readonly StyledProperty<global::Avalonia.Controls.Templates.IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<RichEditBox, global::Avalonia.Controls.Templates.IDataTemplate?>(nameof(HeaderTemplate));

    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<RichEditBox, string?>(nameof(Description));

    public static readonly StyledProperty<string?> PlaceholderTextProperty =
        AvaloniaProperty.Register<RichEditBox, string?>(nameof(PlaceholderText));

    public static readonly StyledProperty<bool> IsReadOnlyProperty =
        AvaloniaProperty.Register<RichEditBox, bool>(nameof(IsReadOnly));

    public static readonly StyledProperty<bool> AcceptsReturnProperty =
        AvaloniaProperty.Register<RichEditBox, bool>(nameof(AcceptsReturn), true);

    public static readonly StyledProperty<TextWrapping> TextWrappingProperty =
        AvaloniaProperty.Register<RichEditBox, TextWrapping>(nameof(TextWrapping), TextWrapping.Wrap);

    public static readonly StyledProperty<bool> IsMathModeEnabledProperty =
        AvaloniaProperty.Register<RichEditBox, bool>(nameof(IsMathModeEnabled));

    public static readonly StyledProperty<IBrush?> SelectionHighlightColorProperty =
        AvaloniaProperty.Register<RichEditBox, IBrush?>(nameof(SelectionHighlightColor));

    public static readonly StyledProperty<IBrush?> CaretBrushProperty =
        AvaloniaProperty.Register<RichEditBox, IBrush?>(nameof(CaretBrush));

    public static readonly StyledProperty<IBrush?> PlaceholderForegroundProperty =
        AvaloniaProperty.Register<RichEditBox, IBrush?>(nameof(PlaceholderForeground));

    public static readonly StyledProperty<FlyoutBase?> SelectionFlyoutProperty =
        AvaloniaProperty.Register<RichEditBox, FlyoutBase?>(nameof(SelectionFlyout));

    public static readonly RoutedEvent<RoutedEventArgs> TextChangedEvent =
        RoutedEvent.Register<RichEditBox, RoutedEventArgs>(nameof(TextChanged), RoutingStrategies.Bubble);

    private readonly DispatcherTimer _caretTimer;
    private readonly Stack<RichEditDocumentSnapshot> _undo = new();
    private readonly Stack<RichEditDocumentSnapshot> _redo = new();
    private TextLayout? _layout;
    private int _selectionAnchor;
    private bool _isSelecting;
    private bool _caretVisible = true;
    private bool _updatingText;
    private double _scrollOffset;
    private double _lastClickTime;
    private int _lastClickIndex = -1;
    private string? _preeditText;
    private string? _mathMl;
    private RichEditTextInputMethodClient? _imeClient;

    public RichEditBox()
    {
        Focusable = true;
        ClipToBounds = true;
        Cursor = new Cursor(StandardCursorType.Ibeam);
        AddHandler(InputElement.TextInputMethodClientRequestedEvent, OnTextInputMethodClientRequested);
        Document = new RichEditDocument();
        TextInputOptions.SetMultiline(this, true);
        TextInputOptions.SetShowSuggestions(this, true);
        Document.SelectionChanging += (_, args) => SelectionChanging?.Invoke(this, args);
        ContextRequested += OpenEditingMenu;
        Document.Changed += OnDocumentChanged;
        Document.Changing += (_, _) => PushUndo();
        Document.SelectionChanged += OnDocumentSelectionChanged;
        _caretTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(530), DispatcherPriority.Background, (_, _) =>
        {
            _caretVisible = !_caretVisible;
            InvalidateVisual();
        });
    }

    public RichEditDocument Document { get; }

    public FlyoutBase? SelectionFlyout
    {
        get => GetValue(SelectionFlyoutProperty);
        set => SetValue(SelectionFlyoutProperty, value);
    }

    private void OnTextInputMethodClientRequested(object? sender, TextInputMethodClientRequestedEventArgs e)
    {
        if (IsReadOnly || _suppressKeyboard) return;
        _imeClient ??= new RichEditTextInputMethodClient(this);
        e.Client = _imeClient;
    }

    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public global::Avalonia.Controls.Templates.IDataTemplate? HeaderTemplate
    {
        get => GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public string? PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public bool IsReadOnly
    {
        get => GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    public bool AcceptsReturn
    {
        get => GetValue(AcceptsReturnProperty);
        set => SetValue(AcceptsReturnProperty, value);
    }

    public bool IsMathModeEnabled
    {
        get => GetValue(IsMathModeEnabledProperty);
        set => SetValue(IsMathModeEnabledProperty, value);
    }

    public TextWrapping TextWrapping
    {
        get => GetValue(TextWrappingProperty);
        set => SetValue(TextWrappingProperty, value);
    }

    public IBrush? SelectionHighlightColor
    {
        get => GetValue(SelectionHighlightColorProperty);
        set => SetValue(SelectionHighlightColorProperty, value);
    }

    public IBrush? CaretBrush
    {
        get => GetValue(CaretBrushProperty);
        set => SetValue(CaretBrushProperty, value);
    }

    public IBrush? PlaceholderForeground
    {
        get => GetValue(PlaceholderForegroundProperty);
        set => SetValue(PlaceholderForegroundProperty, value);
    }

    public event EventHandler<RoutedEventArgs>? TextChanged
    {
        add => AddHandler(TextChangedEvent, value);
        remove => RemoveHandler(TextChangedEvent, value);
    }

    public event EventHandler? SelectionChanged;

    public void Undo()
    {
        if (_undo.Count == 0)
            return;
        _redo.Push(Document.CreateSnapshot());
        Document.RestoreSnapshot(_undo.Pop());
        _caretVisible = true;
    }

    public void Redo()
    {
        if (_redo.Count == 0)
            return;
        _undo.Push(Document.CreateSnapshot());
        Document.RestoreSnapshot(_redo.Pop());
        _caretVisible = true;
    }

    private Border? _editor;

    private Rect EditorBounds => _editor?.Bounds ?? new Rect(Bounds.Size);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _editor = e.NameScope.Find<Border>("PART_Editor");
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? 320 : availableSize.Width;
        var layoutWidth = Math.Max(1, width - Padding.Left - Padding.Right - BorderThickness.Left - BorderThickness.Right);
        EnsureLayout(layoutWidth);
        var height = (_layout?.Height ?? FontSize + 8) + Padding.Top + Padding.Bottom + BorderThickness.Top + BorderThickness.Bottom;
        if (_editor == null) return new Size(width, height);
        // Let the star row shrink independently of the text. A content-sized
        // minimum pushes the last lines and the description outside the clip.
        _editor.MinHeight = 32;
        var size = base.MeasureOverride(availableSize);
        return new Size(width, Math.Min(availableSize.Height, size.Height + Math.Max(0, Math.Ceiling(height) - 32)));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        if (IsFocused) EnsureCaretVisible();
        else ClampScroll();
        _imeClient?.NotifyCursorRectangleChanged();
        return size;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        EditingPropertyChanged(change.Property);
        if (change.Property == TextProperty)
        {
            if (!_updatingText && change.NewValue is string text && Document.Text != text)
                Document.SetText(TextSetOptions.None, text);
            InvalidateVisual();
        }
        else if (change.Property == IsReadOnlyProperty)
        {
            Cursor = IsReadOnly ? Cursor.Default : new Cursor(StandardCursorType.Ibeam);
        }
        else if (change.Property == IsMathModeEnabledProperty)
        {
            PseudoClasses.Set(":math-mode", IsMathModeEnabled);
        }
        else if (change.Property == FontSizeProperty
                 || change.Property == FontFamilyProperty
                 || change.Property == FontWeightProperty
                 || change.Property == FontStyleProperty
                 || change.Property == ForegroundProperty
                 || change.Property == TextAlignmentProperty
                 || change.Property == TextReadingOrderProperty
                 || change.Property == IsColorFontEnabledProperty
                 || change.Property == FlowDirectionProperty
                 || change.Property == TextWrappingProperty
                 || change.Property == PaddingProperty
                 || change.Property == BorderThicknessProperty)
        {
            _layout?.Dispose();
            _layout = null;
            InvalidateMeasure();
            InvalidateVisual();
        }
        else if (change.Property == SelectionHighlightColorWhenNotFocusedProperty || change.Property == SelectionHighlightColorProperty || change.Property == CaretBrushProperty)
        {
            InvalidateVisual();
        }
        if (change.Property == HeaderProperty)
            FluentHeader.SetHeader(this, Header);
        else if (change.Property == HeaderTemplateProperty)
            FluentHeader.SetHeaderTemplate(this, HeaderTemplate);
        else if (change.Property == DescriptionProperty)
            FluentHeader.SetDescription(this, Description);
    }

    protected override void OnGotFocus(GotFocusEventArgs e)
    {
        _suppressKeyboard = PreventKeyboardDisplayOnProgrammaticFocus && e.NavigationMethod == NavigationMethod.Unspecified;
        base.OnGotFocus(e);
        _caretVisible = true;
        _caretTimer.Start();
        EnsureCaretVisible();
        InvalidateVisual();
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        _caretTimer.Stop();
        _isSelecting = false;
        UpdatePreedit(null);
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.GetCurrentPoint(this).Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed)
            return;

        var point = e.GetPosition(this);
        if (!EditorBounds.Contains(point)) return;
        _suppressKeyboard = false;
        Focus(NavigationMethod.Pointer);
        var index = GetIndexAt(point);
        var now = e.Timestamp / 1000.0;
        if (e.ClickCount == 2 || _lastClickTime > 0 && now - _lastClickTime < 0.45 && Math.Abs(index - _lastClickIndex) <= 1)
        {
            SelectWord(index);
            _lastClickTime = 0;
        }
        else
        {
            _lastClickTime = now;
            _lastClickIndex = index;
            if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
                Document.Selection.SetRange(_selectionAnchor, index);
            else
            {
                Document.Selection.SetRange(index, index);
                _selectionAnchor = index;
            }
        }

        _isSelecting = true;
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_isSelecting || e.GetCurrentPoint(this).Properties.IsLeftButtonPressed == false)
            return;

        var index = GetIndexAt(e.GetPosition(this));
        Document.Selection.SetRange(_selectionAnchor, index);
        EnsureCaretVisible();
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.InitialPressMouseButton != MouseButton.Left)
            return;
        _isSelecting = false;
        e.Pointer.Capture(null);
        if (!Document.Selection.IsEmpty) SelectionFlyout?.ShowAt(this);
        e.Handled = true;
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (_layout is null)
            return;
        var viewport = GetViewportHeight();
        var max = Math.Max(0, _layout.Height - viewport);
        var offset = Math.Clamp(_scrollOffset - e.Delta.Y * 48, 0, max);
        if (_scrollOffset == offset) return;
        _scrollOffset = offset;
        _imeClient?.NotifyCursorRectangleChanged();
        InvalidateVisual();
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        var selection = Document.Selection;

        if (ctrl)
        {
            switch (e.Key)
            {
                case Key.A:
                    selection.SelectAll();
                    _selectionAnchor = 0;
                    e.Handled = true;
                    return;
                case Key.C:
                    CopySelection();
                    e.Handled = true;
                    return;
                case Key.X:
                    CutSelection();
                    e.Handled = true;
                    return;
                case Key.V:
                    PasteClipboard();
                    e.Handled = true;
                    return;
                case Key.Z when !IsReadOnly:
                    Undo();
                    e.Handled = true;
                    return;
                case Key.Y when !IsReadOnly:
                    Redo();
                    e.Handled = true;
                    return;
                case Key.B when !IsReadOnly && !DisabledFormattingAccelerators.HasFlag(DisabledFormattingAccelerators.Bold):
                    selection.CharacterFormat.Bold = FormatEffect.Toggle;
                    e.Handled = true;
                    return;
                case Key.I when !IsReadOnly && !DisabledFormattingAccelerators.HasFlag(DisabledFormattingAccelerators.Italic):
                    selection.CharacterFormat.Italic = FormatEffect.Toggle;
                    e.Handled = true;
                    return;
                case Key.U when !IsReadOnly && !DisabledFormattingAccelerators.HasFlag(DisabledFormattingAccelerators.Underline):
                    selection.CharacterFormat.Underline = FormatEffect.Toggle;
                    e.Handled = true;
                    return;
                case Key.Home:
                    MoveCaret(0, shift);
                    e.Handled = true;
                    return;
                case Key.End:
                    MoveCaret(Document.TextLength, shift);
                    e.Handled = true;
                    return;
            }
        }

        switch (e.Key)
        {
            case Key.Back when !IsReadOnly:
                e.Handled = true;
                if (!selection.IsEmpty)
                    Document.DeleteSelection();
                else if (selection.StartPosition > 0)
                {
                    var start = PreviousTextPosition(selection.StartPosition);
                    Document.DeleteRange(start, selection.StartPosition);
                }
                _selectionAnchor = selection.StartPosition;
                break;
            case Key.Delete when !IsReadOnly:
                e.Handled = true;
                if (!selection.IsEmpty)
                    Document.DeleteSelection();
                else if (selection.StartPosition < Document.TextLength)
                    Document.DeleteRange(selection.StartPosition, NextTextPosition(selection.StartPosition));
                _selectionAnchor = selection.StartPosition;
                break;
            case Key.Left:
                e.Handled = true;
                MoveHorizontal(-1, shift, ctrl);
                break;
            case Key.Right:
                e.Handled = true;
                MoveHorizontal(1, shift, ctrl);
                break;
            case Key.Up:
                e.Handled = true;
                MoveVertical(-1, shift);
                break;
            case Key.Down:
                e.Handled = true;
                MoveVertical(1, shift);
                break;
            case Key.Home:
                e.Handled = true;
                MoveCaret(GetCurrentLineStart(), shift);
                break;
            case Key.End:
                e.Handled = true;
                MoveCaret(GetCurrentLineEnd(), shift);
                break;
            case Key.Enter when !IsReadOnly:
                if (AcceptsReturn)
                {
                    e.Handled = true;
                    ReplaceSelection("\n");
                }
                break;
            case Key.Tab when !IsReadOnly:
                e.Handled = true;
                ReplaceSelection("\t");
                break;
        }
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        if (IsReadOnly || string.IsNullOrEmpty(e.Text))
            return;

        UpdatePreedit(null);
        if (IsMathModeEnabled) InsertMath(e.Text);
        else ReplaceSelection(e.Text);
        e.Handled = true;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var width = Math.Max(0, Bounds.Width);
        var editor = EditorBounds;
        var height = Math.Max(0, editor.Height);
        using var translation = context.PushTransform(Matrix.CreateTranslation(0, editor.Top));
        if (width <= 0 || height <= 0)
            return;

        if (Background is not null || BorderBrush is not null)
        {
            var rounded = new RoundedRect(new Rect(0, 0, width, height), CornerRadius);
            if (Background is not null)
                context.DrawRectangle(Background, null, rounded);
            if (BorderBrush is not null && BorderThickness.Left > 0)
                context.DrawRectangle(null, new Pen(BorderBrush, BorderThickness.Left), rounded);
        }

        var layoutWidth = Math.Max(1, width - Padding.Left - Padding.Right - BorderThickness.Left - BorderThickness.Right);
        EnsureLayout(layoutWidth);
        if (_layout is null)
            return;

        var viewport = new Rect(
            Padding.Left,
            Padding.Top,
            Math.Max(0, width - Padding.Left - Padding.Right),
            Math.Max(0, height - Padding.Top - Padding.Bottom));
        if (viewport.Width <= 0 || viewport.Height <= 0)
            return;

        using (context.PushClip(viewport))
        {
            var selectionBrush = IsFocused ? SelectionHighlightColor : SelectionHighlightColorWhenNotFocused ?? SelectionHighlightColor;
            if (!Document.Selection.IsEmpty && selectionBrush is not null)
                DrawSelection(context, viewport, selectionBrush);

            var origin = new Point(Padding.Left, Padding.Top - _scrollOffset);
            _layout.Draw(context, origin);
            SpellingLayer.Draw(context, _layout, SpellingIssues, origin);

            if (Document.TextLength == 0 && !string.IsNullOrEmpty(PlaceholderText))
            {
                var placeholder = new TextLayout(
                    PlaceholderText,
                    new Typeface(FontFamily),
                    FontSize,
                    PlaceholderForeground ?? Foreground,
                    TextAlignment,
                    TextWrapping.NoWrap, flowDirection: ReadingDirection(), maxWidth: layoutWidth);
                placeholder.Draw(context, new Point(Padding.Left, Padding.Top));
            }

            if (IsFocused && !IsReadOnly && Document.Selection.IsEmpty && _caretVisible && CaretBrush is not null && viewport.Width >= 1)
            {
                var caret = _layout.HitTestTextPosition(Document.Selection.ActivePosition);
                var x = Math.Clamp(caret.X + Padding.Left, viewport.Left, viewport.Right - 1);
                var y = caret.Y + Padding.Top - _scrollOffset;
                if (y + caret.Height >= viewport.Top && y <= viewport.Bottom)
                    context.FillRectangle(CaretBrush, new Rect(x, y, 1, Math.Max(1, caret.Height)));
            }

            if (!string.IsNullOrEmpty(_preeditText))
            {
                var caret = _layout.HitTestTextPosition(Document.Selection.ActivePosition);
                var composition = new TextLayout(
                    _preeditText,
                    new Typeface(FontFamily),
                    FontSize,
                    Foreground ?? Brushes.Black,
                    TextAlignment.Left,
                    TextWrapping.NoWrap);
                var x = caret.X + Padding.Left;
                var y = caret.Y + Padding.Top - _scrollOffset;
                composition.Draw(context, new Point(x, y));
                context.FillRectangle(Foreground ?? Brushes.Black,
                    new Rect(x, y + composition.Height - 1, composition.Width, 1));
            }
        }
    }

    private void DrawSelection(DrawingContext context, Rect viewport, IBrush brush)
    {
        var selection = Document.Selection;
        foreach (var rect in _layout!.HitTestTextRange(selection.StartPosition, selection.Length))
        {
            var bounds = rect.Translate(new Vector(Padding.Left, Padding.Top - _scrollOffset)).Intersect(viewport);
            if (bounds.Width > 0 && bounds.Height > 0) context.FillRectangle(brush, bounds);
        }
    }

    private void UpdatePreedit(string? text)
    {
        var before = _preeditText?.Length ?? 0;
        var after = text?.Length ?? 0;
        _preeditText = text;
        if (after == 0)
        {
            if (before != 0) TextCompositionEnded?.Invoke(this, new(_compositionStart, before));
            ReportCandidateWindowBounds(default);
        }
        else if (before == 0)
        {
            _compositionStart = Document.Selection.StartPosition;
            TextCompositionStarted?.Invoke(this, new(_compositionStart, after));
        }
        else TextCompositionChanged?.Invoke(this, new(_compositionStart, after));
        InvalidateVisual();
        _imeClient?.NotifyCursorRectangleChanged();
    }

    private sealed class RichEditTextInputMethodClient : TextInputMethodClient
    {
        private readonly RichEditBox _owner;

        public RichEditTextInputMethodClient(RichEditBox owner)
        {
            _owner = owner;
            owner.Document.Changed += OnDocumentChanged;
            owner.Document.SelectionChanged += OnSelectionChanged;
        }

        public override Visual TextViewVisual => _owner;

        public override bool SupportsPreedit => true;

        public override bool SupportsSurroundingText => true;

        public override string SurroundingText => _owner.Document.Text;

        public override Rect CursorRectangle
        {
            get
            {
                var width = Math.Max(1, _owner.Bounds.Width - _owner.Padding.Left - _owner.Padding.Right
                    - _owner.BorderThickness.Left - _owner.BorderThickness.Right);
                _owner.EnsureLayout(width);
                if (_owner._layout is null)
                    return default;
                var caret = _owner._layout.HitTestTextPosition(_owner.Document.Selection.ActivePosition);
                return new Rect(
                    caret.X + _owner.Padding.Left,
                    _owner.DesiredCandidateWindowAlignment == CandidateWindowAlignment.BottomEdge
                        ? _owner.EditorBounds.Bottom - caret.Height
                        : caret.Y + _owner.EditorBounds.Top + _owner.Padding.Top - _owner._scrollOffset,
                    1,
                    Math.Max(1, caret.Height));
            }
        }

        public override TextSelection Selection
        {
            get => new(_owner.Document.Selection.StartPosition, _owner.Document.Selection.EndPosition);
            set => _owner.Document.Selection.SetRange(value.Start, value.End);
        }

        public override void SetPreeditText(string? preeditText)
        {
            _owner.UpdatePreedit(preeditText);
            RaiseCursorRectangleChanged();
        }

        public override void SetPreeditText(string? preeditText, int? cursorPos)
            => SetPreeditText(preeditText);

        public override void ExecuteContextMenuAction(ContextMenuAction action)
        {
            switch (action)
            {
                case ContextMenuAction.Copy:
                    _owner.CopySelection();
                    break;
                case ContextMenuAction.Cut:
                    _owner.CutSelection();
                    break;
                case ContextMenuAction.Paste:
                    _owner.PasteClipboard();
                    break;
                case ContextMenuAction.SelectAll:
                    _owner.Document.Selection.SelectAll();
                    break;
            }
        }

        public void NotifyCursorRectangleChanged() => RaiseCursorRectangleChanged();

        private void OnDocumentChanged(object? sender, EventArgs e)
        {
            RaiseSurroundingTextChanged();
            RaiseCursorRectangleChanged();
        }

        private void OnSelectionChanged(object? sender, EventArgs e)
        {
            RaiseSelectionChanged();
            RaiseCursorRectangleChanged();
        }
    }

    private void EnsureLayout(double width)
    {
        if (_layout is not null && Math.Abs(_layout.MaxWidth - width) < 0.01)
            return;

        var text = Document.Text;
        var runs = Document.Runs;
        var spans = new List<ValueSpan<TextRunProperties>>();
        var offset = 0;
        foreach (var run in runs)
        {
            if (run.Text.Length == 0)
                continue;
            spans.Add(new ValueSpan<TextRunProperties>(
                offset,
                run.Text.Length,
                CreateRunProperties(run.Format)));
            offset += run.Text.Length;
        }

        _layout?.Dispose();
        _layout = new TextLayout(
            text,
            new Typeface(FontFamily, FontStyle, FontWeight),
            FontSize,
            Foreground ?? Brushes.Black,
            TextAlignment,
            TextWrapping,
            TextTrimming.None,
            null,
            ReadingDirection(),
            Math.Max(1, width),
            double.PositiveInfinity,
            double.NaN,
            0,
            0,
            spans);
        ClampScroll();
    }

    private TextRunProperties CreateRunProperties(RichEditCharacterFormat format)
    {
        var family = format.FontFamily ?? FontFamily;
        if (!IsColorFontEnabled)
            family = new FontFamily($"{family.Name}, Segoe UI Symbol, Noto Sans Symbols 2");
        var typeface = new Typeface(
            family,
            format.FontStyle,
            format.FontWeight);
        return new RichTextRunProperties(
            typeface,
            format.FontSize ?? FontSize,
            format.Foreground ?? Foreground ?? Brushes.Black,
            format.Background,
            format.TextDecorations);
    }

    private void OnDocumentChanged(object? sender, EventArgs e)
    {
        ++_revision;
        var contentChanged = Document.Text != _previousText;
        _previousText = Document.Text;
        _layout?.Dispose();
        _layout = null;
        _updatingText = true;
        try
        {
            SetCurrentValue(TextProperty, Document.Text);
        }
        finally
        {
            _updatingText = false;
        }
        InvalidateMeasure();
        InvalidateVisual();
        TextChanging?.Invoke(this, new(contentChanged));
        if (contentChanged)
        {
            _mathMl = null;
            ScheduleCheck();
        }
        RaiseEvent(new RoutedEventArgs(TextChangedEvent));
    }

    private void OnDocumentSelectionChanged(object? sender, EventArgs e)
    {
        _caretVisible = true;
        EnsureCaretVisible();
        InvalidateVisual();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ReplaceSelection(string text)
    {
        text = InputText(text);
        if (text.Length == 0) return;
        Document.InsertText(text);
        _selectionAnchor = Document.Selection.StartPosition;
        EnsureCaretVisible();
    }

    private void MoveCaret(int index, bool extend)
    {
        if (extend)
            Document.Selection.SetRange(_selectionAnchor, index);
        else
        {
            Document.Selection.SetRange(index, index);
            _selectionAnchor = index;
        }
        EnsureCaretVisible();
    }

    private void MoveHorizontal(int direction, bool extend, bool word)
    {
        var selection = Document.Selection;
        if (!extend && !selection.IsEmpty)
        {
            MoveCaret(direction < 0 ? selection.StartPosition : selection.EndPosition, false);
            return;
        }

        var index = direction < 0 ? PreviousTextPosition(selection.ActivePosition) : NextTextPosition(selection.ActivePosition);
        if (word)
            index = direction < 0 ? PreviousWordPosition(index) : NextWordPosition(index);
        MoveCaret(index, extend);
    }

    private void MoveVertical(int direction, bool extend)
    {
        if (_layout is null) return;
        var caret = _layout.HitTestTextPosition(Document.Selection.ActivePosition);
        var y = direction < 0 ? caret.Top - 0.5 : caret.Bottom + 0.5;
        var index = y < 0 ? 0 : y >= _layout.Height ? Document.TextLength :
            _layout.HitTestPoint(new Point(caret.Left, y)).TextPosition;
        MoveCaret(index, extend);
    }

    private TextLine? CurrentLine() => _layout?.TextLines
        .LastOrDefault(line => line.FirstTextSourceIndex <= Document.Selection.ActivePosition);

    private int GetCurrentLineStart() => CurrentLine()?.FirstTextSourceIndex ?? 0;

    private int GetCurrentLineEnd() => CurrentLine() is { } line
        ? line.FirstTextSourceIndex + line.Length - line.NewLineLength
        : Document.TextLength;

    private int GetIndexAt(Point point)
    {
        var local = new Point(point.X - Padding.Left, point.Y - EditorBounds.Top - Padding.Top + _scrollOffset);
        return _layout?.HitTestPoint(local).TextPosition ?? 0;
    }

    private void SelectWord(int index)
    {
        var text = Document.Text;
        var start = Math.Clamp(index, 0, text.Length);
        var end = start;
        while (start > 0 && char.IsLetterOrDigit(text[start - 1]))
            start--;
        while (end < text.Length && char.IsLetterOrDigit(text[end]))
            end++;
        Document.Selection.SetRange(start, end);
        _selectionAnchor = start;
    }

    private void EnsureCaretVisible()
    {
        if (_layout is null)
            return;
        var caret = _layout.HitTestTextPosition(Document.Selection.ActivePosition);
        var viewport = GetViewportHeight();
        if (caret.Y < _scrollOffset)
            _scrollOffset = Math.Max(0, caret.Y);
        else if (caret.Y + caret.Height > _scrollOffset + viewport)
            _scrollOffset = caret.Y + caret.Height - viewport;
        ClampScroll();
    }

    private void ClampScroll()
    {
        if (_layout is null)
        {
            _scrollOffset = 0;
            return;
        }
        _scrollOffset = Math.Clamp(_scrollOffset, 0, Math.Max(0, _layout.Height - GetViewportHeight()));
    }

    private double GetViewportHeight()
    {
        var height = EditorBounds.Height > 0 ? EditorBounds.Height : DesiredSize.Height;
        return Math.Max(1, height - Padding.Top - Padding.Bottom);
    }

    private void PushUndo()
    {
        _undo.Push(Document.CreateSnapshot());
        _redo.Clear();
    }

    private int PreviousTextPosition(int index)
    {
        if (index <= 0) return 0;
        var positions = StringInfo.ParseCombiningCharacters(Document.Text);
        var current = Array.BinarySearch(positions, index);
        return positions[Math.Max(0, (current < 0 ? ~current : current) - 1)];
    }

    private int NextTextPosition(int index)
    {
        var text = Document.Text;
        return index >= text.Length ? text.Length : index + StringInfo.GetNextTextElementLength(text.AsSpan(index));
    }

    private int PreviousWordPosition(int index)
    {
        var text = Document.Text;
        while (index > 0 && !char.IsLetterOrDigit(text[index - 1]))
            index--;
        while (index > 0 && char.IsLetterOrDigit(text[index - 1]))
            index--;
        return index;
    }

    private int NextWordPosition(int index)
    {
        var text = Document.Text;
        while (index < text.Length && !char.IsLetterOrDigit(text[index]))
            index++;
        while (index < text.Length && char.IsLetterOrDigit(text[index]))
            index++;
        return index;
    }

    private sealed class RichTextRunProperties : TextRunProperties
    {
        public RichTextRunProperties(
            Typeface typeface,
            double fontSize,
            IBrush foreground,
            IBrush? background,
            TextDecorationCollection? decorations)
        {
            Typeface = typeface;
            FontRenderingEmSize = fontSize;
            ForegroundBrush = foreground;
            BackgroundBrush = background;
            TextDecorations = decorations;
        }

        public override Typeface Typeface { get; }

        public override double FontRenderingEmSize { get; }

        public override TextDecorationCollection? TextDecorations { get; }

        public override IBrush? ForegroundBrush { get; }

        public override IBrush? BackgroundBrush { get; }

        public override CultureInfo? CultureInfo => CultureInfo.CurrentUICulture;

        public override FontFeatureCollection? FontFeatures => null;

        public override BaselineAlignment BaselineAlignment => BaselineAlignment.Baseline;
    }
}
