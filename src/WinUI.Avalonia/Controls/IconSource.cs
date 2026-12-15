using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using System.ComponentModel;
using System.Globalization;

namespace WinUI.Avalonia.Controls;

[TypeConverter(typeof(IconSourceTypeConverter))]
public abstract class IconSource : AvaloniaObject
{
    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        AvaloniaProperty.Register<IconSource, IBrush?>(nameof(Foreground));

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public abstract IconElement CreateIconElement();

    protected T ApplyForeground<T>(T icon) where T : IconElement
    {
        if (Foreground is { } brush)
            icon.Foreground = brush;
        return icon;
    }
}

public class FontIconSource : IconSource
{
    public static readonly StyledProperty<string?> GlyphProperty =
        AvaloniaProperty.Register<FontIconSource, string?>(nameof(Glyph));
    public static readonly StyledProperty<FontFamily> FontFamilyProperty =
        AvaloniaProperty.Register<FontIconSource, FontFamily>(nameof(FontFamily), FontIcon.DefaultIconFont);
    public static readonly StyledProperty<double> FontSizeProperty =
        AvaloniaProperty.Register<FontIconSource, double>(nameof(FontSize), 20);
    public static readonly StyledProperty<FontWeight> FontWeightProperty =
        AvaloniaProperty.Register<FontIconSource, FontWeight>(nameof(FontWeight), FontWeight.Normal);

    public static readonly StyledProperty<FontStyle> FontStyleProperty =
        FontIcon.FontStyleProperty.AddOwner<FontIconSource>();
    public static readonly StyledProperty<bool> MirroredWhenRightToLeftProperty =
        FontIcon.MirroredWhenRightToLeftProperty.AddOwner<FontIconSource>();
    public static readonly StyledProperty<bool> IsTextScaleFactorEnabledProperty =
        FontIcon.IsTextScaleFactorEnabledProperty.AddOwner<FontIconSource>();

    public FontStyle FontStyle
    {
        get => GetValue(FontStyleProperty);
        set => SetValue(FontStyleProperty, value);
    }

    public bool MirroredWhenRightToLeft
    {
        get => GetValue(MirroredWhenRightToLeftProperty);
        set => SetValue(MirroredWhenRightToLeftProperty, value);
    }

    public bool IsTextScaleFactorEnabled
    {
        get => GetValue(IsTextScaleFactorEnabledProperty);
        set => SetValue(IsTextScaleFactorEnabledProperty, value);
    }

    public string? Glyph
    {
        get => GetValue(GlyphProperty);
        set => SetValue(GlyphProperty, value);
    }

    public FontFamily FontFamily
    {
        get => GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }

    public double FontSize
    {
        get => GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public FontWeight FontWeight
    {
        get => GetValue(FontWeightProperty);
        set => SetValue(FontWeightProperty, value);
    }

    public override IconElement CreateIconElement()
    {
        return ApplyForeground(new FontIcon
        {
            Glyph = Glyph,
            FontFamily = FontFamily,
            FontSize = FontSize,
            FontWeight = FontWeight,
            FontStyle = FontStyle,
            MirroredWhenRightToLeft = MirroredWhenRightToLeft,
            IsTextScaleFactorEnabled = IsTextScaleFactorEnabled,
        });
    }
}

public class SymbolIconSource : IconSource
{
    public static readonly StyledProperty<Symbol> SymbolProperty =
        AvaloniaProperty.Register<SymbolIconSource, Symbol>(nameof(Symbol), Symbol.Emoji);
    public static readonly StyledProperty<double> FontSizeProperty =
        AvaloniaProperty.Register<SymbolIconSource, double>(nameof(FontSize), 20);

    public Symbol Symbol
    {
        get => GetValue(SymbolProperty);
        set => SetValue(SymbolProperty, value);
    }

    public double FontSize
    {
        get => GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public override IconElement CreateIconElement()
    {
        return ApplyForeground(new SymbolIcon { Symbol = Symbol, FontSize = FontSize });
    }
}

public class PathIconSource : IconSource
{
    public static readonly StyledProperty<Geometry?> DataProperty =
        AvaloniaProperty.Register<PathIconSource, Geometry?>(nameof(Data));

    public Geometry? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    public override IconElement CreateIconElement()
    {
        return ApplyForeground(new PathIcon { Data = Data });
    }
}

public class BitmapIconSource : IconSource
{
    public static readonly StyledProperty<IImage?> SourceProperty =
        AvaloniaProperty.Register<BitmapIconSource, IImage?>(nameof(Source));
    public static readonly StyledProperty<bool> ShowAsMonochromeProperty =
        AvaloniaProperty.Register<BitmapIconSource, bool>(nameof(ShowAsMonochrome), true);

    public static readonly StyledProperty<Uri?> UriSourceProperty =
        AvaloniaProperty.Register<BitmapIconSource, Uri?>(nameof(UriSource));

    public IImage? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public Uri? UriSource
    {
        get => GetValue(UriSourceProperty);
        set => SetValue(UriSourceProperty, value);
    }

    public bool ShowAsMonochrome
    {
        get => GetValue(ShowAsMonochromeProperty);
        set => SetValue(ShowAsMonochromeProperty, value);
    }

    public override IconElement CreateIconElement()
    {
        return ApplyForeground(new BitmapIcon
        {
            Source = Source ?? ImageAssetLoader.Load(UriSource),
            ShowAsMonochrome = ShowAsMonochrome,
        });
    }
}

public class ImageIconSource : IconSource
{
    public static readonly StyledProperty<IImage?> ImageSourceProperty =
        AvaloniaProperty.Register<ImageIconSource, IImage?>(nameof(ImageSource));

    public static readonly StyledProperty<Uri?> UriSourceProperty =
        AvaloniaProperty.Register<ImageIconSource, Uri?>(nameof(UriSource));

    public IImage? ImageSource
    {
        get => GetValue(ImageSourceProperty);
        set => SetValue(ImageSourceProperty, value);
    }

    public Uri? UriSource
    {
        get => GetValue(UriSourceProperty);
        set => SetValue(UriSourceProperty, value);
    }

    public override IconElement CreateIconElement()
    {
        return ApplyForeground(new ImageIcon { Source = ImageSource ?? ImageAssetLoader.Load(UriSource) });
    }
}

public class IconSourceElement : Decorator
{
    public static readonly StyledProperty<IconSource?> SourceProperty =
        AvaloniaProperty.Register<IconSourceElement, IconSource?>(nameof(Source));

    public static readonly StyledProperty<IconSource?> IconSourceProperty = SourceProperty;

    public IconSource? IconSource
    {
        get => Source;
        set => Source = value;
    }

    public IconSource? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    private IconSource? _observed;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Observe(Source);
        Child = Source?.CreateIconElement();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Observe(null);
        base.OnDetachedFromVisualTree(e);
    }

    private void Observe(IconSource? source)
    {
        if (_observed == source) return;
        if (_observed is not null) _observed.PropertyChanged -= OnSourceChanged;
        _observed = source;
        if (_observed is not null) _observed.PropertyChanged += OnSourceChanged;
    }

    private void OnSourceChanged(object? sender, AvaloniaPropertyChangedEventArgs e) =>
        Child = Source?.CreateIconElement();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != SourceProperty) return;
        if (VisualRoot is not null) Observe(Source);
        Child = Source?.CreateIconElement();
    }
}

public sealed class IconSourceTypeConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        => sourceType == typeof(string) || sourceType == typeof(Symbol) || base.CanConvertFrom(context, sourceType);

    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        if (value is Symbol symbol)
            return new SymbolIconSource { Symbol = symbol };
        if (value is string text)
        {
            if (Enum.TryParse<Symbol>(text, ignoreCase: true, out var parsed))
                return new SymbolIconSource { Symbol = parsed };
            return new FontIconSource { Glyph = text };
        }
        return base.ConvertFrom(context, culture, value);
    }
}
