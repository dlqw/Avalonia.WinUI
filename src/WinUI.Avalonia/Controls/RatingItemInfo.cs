using Avalonia;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public abstract class RatingItemInfo : AvaloniaObject { }

public sealed class RatingItemFontInfo : RatingItemInfo
{
    public static readonly StyledProperty<string?> GlyphProperty =
        AvaloniaProperty.Register<RatingItemFontInfo, string?>(nameof(Glyph));
    public string? Glyph
    {
        get => GetValue(GlyphProperty);
        set => SetValue(GlyphProperty, value);
    }

    public static readonly StyledProperty<string?> UnsetGlyphProperty =
        AvaloniaProperty.Register<RatingItemFontInfo, string?>(nameof(UnsetGlyph));
    public string? UnsetGlyph
    {
        get => GetValue(UnsetGlyphProperty);
        set => SetValue(UnsetGlyphProperty, value);
    }

    public static readonly StyledProperty<string?> PlaceholderGlyphProperty =
        AvaloniaProperty.Register<RatingItemFontInfo, string?>(nameof(PlaceholderGlyph));
    public string? PlaceholderGlyph
    {
        get => GetValue(PlaceholderGlyphProperty);
        set => SetValue(PlaceholderGlyphProperty, value);
    }

    public static readonly StyledProperty<string?> PointerOverGlyphProperty =
        AvaloniaProperty.Register<RatingItemFontInfo, string?>(nameof(PointerOverGlyph));
    public string? PointerOverGlyph
    {
        get => GetValue(PointerOverGlyphProperty);
        set => SetValue(PointerOverGlyphProperty, value);
    }

    public static readonly StyledProperty<string?> PointerOverPlaceholderGlyphProperty =
        AvaloniaProperty.Register<RatingItemFontInfo, string?>(nameof(PointerOverPlaceholderGlyph));
    public string? PointerOverPlaceholderGlyph
    {
        get => GetValue(PointerOverPlaceholderGlyphProperty);
        set => SetValue(PointerOverPlaceholderGlyphProperty, value);
    }

    public static readonly StyledProperty<string?> DisabledGlyphProperty =
        AvaloniaProperty.Register<RatingItemFontInfo, string?>(nameof(DisabledGlyph));
    public string? DisabledGlyph
    {
        get => GetValue(DisabledGlyphProperty);
        set => SetValue(DisabledGlyphProperty, value);
    }
}

public sealed class RatingItemImageInfo : RatingItemInfo
{
    public static readonly StyledProperty<IImage?> ImageProperty =
        AvaloniaProperty.Register<RatingItemImageInfo, IImage?>(nameof(Image));
    public IImage? Image
    {
        get => GetValue(ImageProperty);
        set => SetValue(ImageProperty, value);
    }

    public static readonly StyledProperty<IImage?> UnsetImageProperty =
        AvaloniaProperty.Register<RatingItemImageInfo, IImage?>(nameof(UnsetImage));
    public IImage? UnsetImage
    {
        get => GetValue(UnsetImageProperty);
        set => SetValue(UnsetImageProperty, value);
    }

    public static readonly StyledProperty<IImage?> PlaceholderImageProperty =
        AvaloniaProperty.Register<RatingItemImageInfo, IImage?>(nameof(PlaceholderImage));
    public IImage? PlaceholderImage
    {
        get => GetValue(PlaceholderImageProperty);
        set => SetValue(PlaceholderImageProperty, value);
    }

    public static readonly StyledProperty<IImage?> PointerOverImageProperty =
        AvaloniaProperty.Register<RatingItemImageInfo, IImage?>(nameof(PointerOverImage));
    public IImage? PointerOverImage
    {
        get => GetValue(PointerOverImageProperty);
        set => SetValue(PointerOverImageProperty, value);
    }

    public static readonly StyledProperty<IImage?> PointerOverPlaceholderImageProperty =
        AvaloniaProperty.Register<RatingItemImageInfo, IImage?>(nameof(PointerOverPlaceholderImage));
    public IImage? PointerOverPlaceholderImage
    {
        get => GetValue(PointerOverPlaceholderImageProperty);
        set => SetValue(PointerOverPlaceholderImageProperty, value);
    }

    public static readonly StyledProperty<IImage?> DisabledImageProperty =
        AvaloniaProperty.Register<RatingItemImageInfo, IImage?>(nameof(DisabledImage));
    public IImage? DisabledImage
    {
        get => GetValue(DisabledImageProperty);
        set => SetValue(DisabledImageProperty, value);
    }
}
