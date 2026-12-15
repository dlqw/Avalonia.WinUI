using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Controls.Documents;
using System.ComponentModel;
using System.Globalization;

namespace WinUI.Avalonia.Controls;

[TypeConverter(typeof(IconElementTypeConverter))]
public abstract class IconElement : Control
{
    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<IconElement>();

    static IconElement()
    {
        FocusableProperty.OverrideDefaultValue<IconElement>(false);
        IsHitTestVisibleProperty.OverrideDefaultValue<IconElement>(false);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    // Icon artwork keeps its orientation even in mirrored layouts unless the icon opts in.
    protected override bool BypassFlowDirectionPolicies => true;

    protected IBrush ResolveForeground()
    {
        if (Foreground is { } brush)
            return brush;
        if (this.TryFindResource("TextFillColorPrimaryBrush", ActualThemeVariant, out var resource) && resource is IBrush themed)
            return themed;
        return Brushes.Black;
    }

    /// <summary>
    /// Measures an icon source against the available space while preserving its aspect ratio.
    /// </summary>
    protected static Size MeasureIconSource(Size availableSize, Size sourceSize)
    {
        if (sourceSize.Width <= 0 || sourceSize.Height <= 0)
            return default;

        var width = double.IsInfinity(availableSize.Width)
            ? sourceSize.Width
            : Math.Min(availableSize.Width, sourceSize.Width);
        var height = double.IsInfinity(availableSize.Height)
            ? sourceSize.Height
            : Math.Min(availableSize.Height, sourceSize.Height);

        if (double.IsInfinity(availableSize.Width) && !double.IsInfinity(availableSize.Height))
            width = height * sourceSize.Width / sourceSize.Height;
        else if (double.IsInfinity(availableSize.Height) && !double.IsInfinity(availableSize.Width))
            height = width * sourceSize.Height / sourceSize.Width;

        return new Size(width, height);
    }
}

public sealed class IconElementTypeConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        => sourceType == typeof(string) || sourceType == typeof(Symbol) || base.CanConvertFrom(context, sourceType);

    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        if (value is Symbol symbol)
            return new SymbolIcon { Symbol = symbol };
        if (value is string text)
        {
            if (Enum.TryParse<Symbol>(text, ignoreCase: true, out var parsed))
                return new SymbolIcon { Symbol = parsed };
            return new FontIcon { Glyph = text };
        }
        return base.ConvertFrom(context, culture, value);
    }
}
