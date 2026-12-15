using Avalonia;
using Avalonia.Input.TextInput;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public enum CharacterCasing
{
    Normal,
    Upper,
    Lower
}

public partial class TextBox : global::Avalonia.Controls.TextBox
{
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<TextBox, object?>(nameof(Header));

    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<TextBox, IDataTemplate?>(nameof(HeaderTemplate));

    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<TextBox, string?>(nameof(Description));

    public static readonly StyledProperty<string?> PlaceholderTextProperty =
        AvaloniaProperty.Register<TextBox, string?>(nameof(PlaceholderText));

    public static readonly StyledProperty<CharacterCasing> CharacterCasingProperty =
        AvaloniaProperty.Register<TextBox, CharacterCasing>(nameof(CharacterCasing));

    public static readonly StyledProperty<IBrush?> SelectionHighlightColorProperty =
        AvaloniaProperty.Register<TextBox, IBrush?>(nameof(SelectionHighlightColor));

    public static readonly StyledProperty<int> CharacterSpacingProperty =
        AvaloniaProperty.Register<TextBox, int>(nameof(CharacterSpacing));

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public IDataTemplate? HeaderTemplate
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

    public CharacterCasing CharacterCasing
    {
        get => GetValue(CharacterCasingProperty);
        set => SetValue(CharacterCasingProperty, value);
    }

    public IBrush? SelectionHighlightColor
    {
        get => GetValue(SelectionHighlightColorProperty);
        set => SetValue(SelectionHighlightColorProperty, value);
    }

    public int CharacterSpacing
    {
        get => GetValue(CharacterSpacingProperty);
        set => SetValue(CharacterSpacingProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PreventKeyboardDisplayOnProgrammaticFocusProperty && !PreventKeyboardDisplayOnProgrammaticFocus)
            ResumeInput();
        if (change.Property == InputScopeProperty) TextInputOptions.SetContentType(this, InputScope);
        if (change.Property == IsTextPredictionEnabledProperty) TextInputOptions.SetShowSuggestions(this, IsTextPredictionEnabled);
        if (change.Property == TextProperty || change.Property == IsSpellCheckEnabledProperty ||
            change.Property == ProofreaderProperty || change.Property == ProofreadingLanguageProperty ||
            change.Property == PasswordCharProperty || change.Property == TextInputOptions.IsSensitiveProperty ||
            change.Property == IsReadOnlyProperty || change.Property == TextInputOptions.ContentTypeProperty)
            ScheduleProofreading();
        if (change.Property == HeaderProperty)
            FluentHeader.SetHeader(this, Header);
        else if (change.Property == HeaderTemplateProperty)
            FluentHeader.SetHeaderTemplate(this, HeaderTemplate);
        else if (change.Property == DescriptionProperty)
            FluentHeader.SetDescription(this, Description);
        else if (change.Property == PlaceholderTextProperty)
            SetCurrentValue(WatermarkProperty, PlaceholderText);
        else if (change.Property == SelectionHighlightColorProperty || change.Property == IsFocusedProperty ||
                 change.Property == SelectionHighlightColorWhenNotFocusedProperty || change.Property == PlaceholderForegroundProperty)
            UpdateBrushes();
        else if (change.Property == CharacterSpacingProperty || change.Property == FontSizeProperty)
            LetterSpacing = CharacterSpacing * FontSize / 1000d;
        else if (change.Property == TextProperty || change.Property == TextReadingOrderProperty)
            UpdateDirection();
        else if (change.Property == SelectionStartProperty || change.Property == SelectionEndProperty)
            OnSelectionChanged();
        else if (change.Property == TextAlignmentProperty)
            RaisePropertyChanged(HorizontalTextAlignmentProperty, change.GetOldValue<TextAlignment>(), TextAlignment);
        else if (change.Property == CanPasteProperty)
            RaisePropertyChanged(CanPasteClipboardContentProperty, change.GetOldValue<bool>(), CanPaste);
    }
}
