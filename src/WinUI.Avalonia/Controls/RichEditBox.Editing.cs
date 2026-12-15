using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Media;
using Avalonia.Media.TextFormatting.Unicode;

namespace WinUI.Avalonia.Controls;

[Flags]
public enum DisabledFormattingAccelerators : uint
{
    None = 0, Bold = 1, Italic = 2, Underline = 4, All = uint.MaxValue
}

public enum RichEditClipboardFormat { AllFormats, PlainText }
public enum CandidateWindowAlignment { Default, BottomEdge }

public sealed class RichEditBoxSelectionChangingEventArgs(int start, int length) : EventArgs
{
    public int SelectionStart { get; } = start;
    public int SelectionLength { get; } = length;
    public bool Cancel { get; set; }
}

public sealed class RichEditBoxTextChangingEventArgs(bool changed) : EventArgs
{
    public bool IsContentChanging { get; } = changed;
}

public sealed class CandidateWindowBoundsChangedEventArgs(Rect bounds) : EventArgs
{
    public Rect Bounds { get; } = bounds;
}

public sealed class TextControlCopyingToClipboardEventArgs : EventArgs { public bool Handled { get; set; } }
public sealed class TextControlCuttingToClipboardEventArgs : EventArgs { public bool Handled { get; set; } }
public sealed class TextControlPasteEventArgs : EventArgs { public bool Handled { get; set; } }

public partial class RichEditBox
{
    public static readonly DirectProperty<RichEditBox, RichEditDocument> TextDocumentProperty =
        AvaloniaProperty.RegisterDirect<RichEditBox, RichEditDocument>(nameof(TextDocument), c => c.Document);

    public RichEditDocument TextDocument => Document;

    public event EventHandler<RichEditBoxSelectionChangingEventArgs>? SelectionChanging;
    public event EventHandler<RichEditBoxTextChangingEventArgs>? TextChanging;
    public event EventHandler<TextCompositionStartedEventArgs>? TextCompositionStarted;
    public event EventHandler<TextCompositionChangedEventArgs>? TextCompositionChanged;
    public event EventHandler<TextCompositionEndedEventArgs>? TextCompositionEnded;
    public event EventHandler<TextControlCopyingToClipboardEventArgs>? CopyingToClipboard;
    public event EventHandler<TextControlCuttingToClipboardEventArgs>? CuttingToClipboard;
    public event EventHandler<TextControlPasteEventArgs>? Paste;
    public event EventHandler<ContextMenuOpeningEventArgs>? ContextMenuOpening;
    public event EventHandler<ProofreadingFailedEventArgs>? ProofreadingFailed;
    public event EventHandler<CandidateWindowBoundsChangedEventArgs>? CandidateWindowBoundsChanged;

    public static readonly StyledProperty<CharacterCasing> CharacterCasingProperty =
        AvaloniaProperty.Register<RichEditBox, CharacterCasing>(nameof(CharacterCasing));

    public CharacterCasing CharacterCasing
    {
        get => GetValue(CharacterCasingProperty);
        set => SetValue(CharacterCasingProperty, value);
    }

    public static readonly StyledProperty<int> MaxLengthProperty =
        AvaloniaProperty.Register<RichEditBox, int>(nameof(MaxLength), validate: n => n >= 0);

    public int MaxLength
    {
        get => GetValue(MaxLengthProperty);
        set => SetValue(MaxLengthProperty, value);
    }

    public static readonly StyledProperty<TextReadingOrder> TextReadingOrderProperty =
        AvaloniaProperty.Register<RichEditBox, TextReadingOrder>(nameof(TextReadingOrder), TextReadingOrder.DetectFromContent);

    public TextReadingOrder TextReadingOrder
    {
        get => GetValue(TextReadingOrderProperty);
        set => SetValue(TextReadingOrderProperty, value);
    }

    public static readonly StyledProperty<TextAlignment> TextAlignmentProperty =
        AvaloniaProperty.Register<RichEditBox, TextAlignment>(nameof(TextAlignment), TextAlignment.Start);

    public TextAlignment TextAlignment
    {
        get => GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    public static readonly StyledProperty<RichEditClipboardFormat> ClipboardCopyFormatProperty =
        AvaloniaProperty.Register<RichEditBox, RichEditClipboardFormat>(nameof(ClipboardCopyFormat));

    public RichEditClipboardFormat ClipboardCopyFormat
    {
        get => GetValue(ClipboardCopyFormatProperty);
        set => SetValue(ClipboardCopyFormatProperty, value);
    }

    public static readonly StyledProperty<DisabledFormattingAccelerators> DisabledFormattingAcceleratorsProperty =
        AvaloniaProperty.Register<RichEditBox, DisabledFormattingAccelerators>(nameof(DisabledFormattingAccelerators));

    public DisabledFormattingAccelerators DisabledFormattingAccelerators
    {
        get => GetValue(DisabledFormattingAcceleratorsProperty);
        set => SetValue(DisabledFormattingAcceleratorsProperty, value);
    }

    public static readonly StyledProperty<IBrush?> SelectionHighlightColorWhenNotFocusedProperty =
        AvaloniaProperty.Register<RichEditBox, IBrush?>(nameof(SelectionHighlightColorWhenNotFocused));

    public IBrush? SelectionHighlightColorWhenNotFocused
    {
        get => GetValue(SelectionHighlightColorWhenNotFocusedProperty);
        set => SetValue(SelectionHighlightColorWhenNotFocusedProperty, value);
    }

    public static readonly StyledProperty<TextInputContentType> InputScopeProperty =
        AvaloniaProperty.Register<RichEditBox, TextInputContentType>(nameof(InputScope));

    public TextInputContentType InputScope
    {
        get => GetValue(InputScopeProperty);
        set => SetValue(InputScopeProperty, value);
    }

    public static readonly StyledProperty<bool> IsTextPredictionEnabledProperty =
        AvaloniaProperty.Register<RichEditBox, bool>(nameof(IsTextPredictionEnabled), true);

    public bool IsTextPredictionEnabled
    {
        get => GetValue(IsTextPredictionEnabledProperty);
        set => SetValue(IsTextPredictionEnabledProperty, value);
    }

    public static readonly StyledProperty<bool> IsColorFontEnabledProperty =
        AvaloniaProperty.Register<RichEditBox, bool>(nameof(IsColorFontEnabled), true);

    public bool IsColorFontEnabled
    {
        get => GetValue(IsColorFontEnabledProperty);
        set => SetValue(IsColorFontEnabledProperty, value);
    }

    public static readonly StyledProperty<bool> IsSpellCheckEnabledProperty =
        AvaloniaProperty.Register<RichEditBox, bool>(nameof(IsSpellCheckEnabled), true);

    public bool IsSpellCheckEnabled
    {
        get => GetValue(IsSpellCheckEnabledProperty);
        set => SetValue(IsSpellCheckEnabledProperty, value);
    }

    public static readonly StyledProperty<bool> PreventKeyboardDisplayOnProgrammaticFocusProperty =
        AvaloniaProperty.Register<RichEditBox, bool>(nameof(PreventKeyboardDisplayOnProgrammaticFocus));

    public bool PreventKeyboardDisplayOnProgrammaticFocus
    {
        get => GetValue(PreventKeyboardDisplayOnProgrammaticFocusProperty);
        set => SetValue(PreventKeyboardDisplayOnProgrammaticFocusProperty, value);
    }

    public static readonly StyledProperty<CandidateWindowAlignment> DesiredCandidateWindowAlignmentProperty =
        AvaloniaProperty.Register<RichEditBox, CandidateWindowAlignment>(nameof(DesiredCandidateWindowAlignment));

    public CandidateWindowAlignment DesiredCandidateWindowAlignment
    {
        get => GetValue(DesiredCandidateWindowAlignmentProperty);
        set => SetValue(DesiredCandidateWindowAlignmentProperty, value);
    }

    public static readonly StyledProperty<ITextProofreader?> ProofreaderProperty =
        AvaloniaProperty.Register<RichEditBox, ITextProofreader?>(nameof(Proofreader),
            OperatingSystem.IsWindows() ? new WindowsProofreader() : null);

    public ITextProofreader? Proofreader
    {
        get => GetValue(ProofreaderProperty);
        set => SetValue(ProofreaderProperty, value);
    }

    public static readonly StyledProperty<string?> ProofreadingLanguageProperty =
        AvaloniaProperty.Register<RichEditBox, string?>(nameof(ProofreadingLanguage));

    public string? ProofreadingLanguage
    {
        get => GetValue(ProofreadingLanguageProperty);
        set => SetValue(ProofreadingLanguageProperty, value);
    }

    public static readonly StyledProperty<FlyoutBase?> ProofingMenuFlyoutProperty =
        AvaloniaProperty.Register<RichEditBox, FlyoutBase?>(nameof(ProofingMenuFlyout));

    public FlyoutBase? ProofingMenuFlyout
    {
        get => GetValue(ProofingMenuFlyoutProperty);
        set => SetValue(ProofingMenuFlyoutProperty, value);
    }

    public static readonly StyledProperty<TextAlignment> HorizontalTextAlignmentProperty = TextAlignmentProperty;

    public TextAlignment HorizontalTextAlignment
    {
        get => TextAlignment;
        set => TextAlignment = value;
    }

    private Rect _candidateBounds;
    private int _compositionStart;
    private string _previousText = "";
    private int _revision;
    private bool _suppressKeyboard;

    /// <summary>Platform IME adapters report the real candidate popup in control coordinates.</summary>
    public void ReportCandidateWindowBounds(Rect bounds)
    {
        if (_candidateBounds == bounds) return;
        _candidateBounds = bounds;
        CandidateWindowBoundsChanged?.Invoke(this, new(bounds));
    }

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

    internal static string LimitText(string value, int available)
    {
        if (available <= 0) return "";
        if (value.Length <= available) return value;
        int length = 0;
        while (length < available)
        {
            var next = length + StringInfo.GetNextTextElementLength(value.AsSpan(length));
            if (next > available) break;
            length = next;
        }
        return value[..length];
    }

    private string InputText(string text)
    {
        if (!AcceptsReturn) text = text.Replace("\n", "").Replace("\r", "");
        text = CharacterCasing switch
        {
            CharacterCasing.Upper => text.ToUpper(CultureInfo.CurrentCulture),
            CharacterCasing.Lower => text.ToLower(CultureInfo.CurrentCulture),
            _ => text
        };
        return MaxLength == 0 ? text : LimitText(text, MaxLength - (Document.TextLength - Document.Selection.Length));
    }

    private void EditingPropertyChanged(AvaloniaProperty property)
    {
        if (property == MaxLengthProperty) Document.MaxLength = MaxLength;
        if (property == InputScopeProperty) TextInputOptions.SetContentType(this, InputScope);
        if (property == AcceptsReturnProperty) TextInputOptions.SetMultiline(this, AcceptsReturn);
        if (property == IsTextPredictionEnabledProperty) TextInputOptions.SetShowSuggestions(this, IsTextPredictionEnabled);
        if (property == CharacterCasingProperty)
        {
            TextInputOptions.SetUppercase(this, CharacterCasing == CharacterCasing.Upper);
            TextInputOptions.SetLowercase(this, CharacterCasing == CharacterCasing.Lower);
        }
        if (property == IsReadOnlyProperty || property == IsSpellCheckEnabledProperty ||
            property == ProofreaderProperty || property == ProofreadingLanguageProperty ||
            property == TextInputOptions.IsSensitiveProperty || property == TextInputOptions.ContentTypeProperty)
            ScheduleCheck();
        if (property == DesiredCandidateWindowAlignmentProperty)
            _imeClient?.NotifyCursorRectangleChanged();
    }
}
