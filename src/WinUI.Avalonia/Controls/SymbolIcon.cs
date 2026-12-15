using Avalonia;

namespace WinUI.Avalonia.Controls;

public class SymbolIcon : FontIcon
{
    public static readonly StyledProperty<Symbol> SymbolProperty =
        AvaloniaProperty.Register<SymbolIcon, Symbol>(nameof(Symbol), Symbol.Emoji);

    static SymbolIcon()
    {
        GlyphProperty.OverrideDefaultValue<SymbolIcon>(Symbol.Emoji.ToGlyph());
    }

    public SymbolIcon() { }

    public SymbolIcon(Symbol symbol) => Symbol = symbol;

    public Symbol Symbol
    {
        get => GetValue(SymbolProperty);
        set => SetValue(SymbolProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SymbolProperty)
            SetCurrentValue(GlyphProperty, change.GetNewValue<Symbol>().ToGlyph());
    }
}
