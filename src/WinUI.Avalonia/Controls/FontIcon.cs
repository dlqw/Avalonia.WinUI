using System;
using System.Globalization;
using Avalonia;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public class FontIcon : IconElement
{
    internal static readonly FontFamily DefaultIconFont = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    public static readonly StyledProperty<bool> MirroredWhenRightToLeftProperty =
        AvaloniaProperty.Register<FontIcon, bool>(nameof(MirroredWhenRightToLeft));

    public static readonly StyledProperty<bool> IsTextScaleFactorEnabledProperty =
        AvaloniaProperty.Register<FontIcon, bool>(nameof(IsTextScaleFactorEnabled), true);

    public static readonly AttachedProperty<double> TextScaleFactorProperty =
        AvaloniaProperty.RegisterAttached<FontIcon, StyledElement, double>("TextScaleFactor", SystemTextScale(),
            inherits: true, validate: factor => double.IsFinite(factor) && factor > 0);

    public static double GetTextScaleFactor(StyledElement element) => element.GetValue(TextScaleFactorProperty);
    public static void SetTextScaleFactor(StyledElement element, double value) => element.SetValue(TextScaleFactorProperty, value);

    private static double SystemTextScale()
    {
        if (!OperatingSystem.IsWindows()) return 1;
        try
        {
            if (Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Accessibility",
                "TextScaleFactor", null) is int percent and >= 100 and <= 225)
                return percent / 100d;
        }
        catch (UnauthorizedAccessException) { }
        catch (System.Security.SecurityException) { }
        catch (System.IO.IOException) { }
        return 1;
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

    private double EmSize => FontSize * (IsTextScaleFactorEnabled ? GetTextScaleFactor(this) : 1);

    public static readonly StyledProperty<string?> GlyphProperty =
        AvaloniaProperty.Register<FontIcon, string?>(nameof(Glyph));

    public static readonly StyledProperty<FontFamily> FontFamilyProperty =
        AvaloniaProperty.Register<FontIcon, FontFamily>(nameof(FontFamily), DefaultIconFont);

    public static readonly StyledProperty<double> FontSizeProperty =
        AvaloniaProperty.Register<FontIcon, double>(nameof(FontSize), 20, validate: size => size > 0 && double.IsFinite(size));

    public static readonly StyledProperty<FontWeight> FontWeightProperty =
        AvaloniaProperty.Register<FontIcon, FontWeight>(nameof(FontWeight), FontWeight.Normal);

    public static readonly StyledProperty<FontStyle> FontStyleProperty =
        AvaloniaProperty.Register<FontIcon, FontStyle>(nameof(FontStyle), FontStyle.Normal);

    private FormattedText? _formatted;

    static FontIcon()
    {
        AffectsMeasure<FontIcon>(GlyphProperty, FontFamilyProperty, FontSizeProperty, FontWeightProperty, FontStyleProperty,
            TextScaleFactorProperty, IsTextScaleFactorEnabledProperty);
        AffectsRender<FontIcon>(GlyphProperty, FontFamilyProperty, FontSizeProperty, FontWeightProperty, FontStyleProperty,
            ForegroundProperty, TextScaleFactorProperty, IsTextScaleFactorEnabledProperty, FlowDirectionProperty, MirroredWhenRightToLeftProperty);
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

    public FontStyle FontStyle
    {
        get => GetValue(FontStyleProperty);
        set => SetValue(FontStyleProperty, value);
    }

    private FormattedText CreateFormattedText(IBrush brush)
    {
        return new FormattedText(
            Glyph ?? string.Empty,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface(FontFamily, FontStyle, FontWeight),
            EmSize,
            brush);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == GlyphProperty || change.Property == FontFamilyProperty ||
            change.Property == FontWeightProperty || change.Property == FontStyleProperty ||
            change.Property == FontSizeProperty || change.Property == TextScaleFactorProperty ||
            change.Property == IsTextScaleFactorEnabledProperty || change.Property == ForegroundProperty)
            _formatted = null;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        _formatted ??= CreateFormattedText(ResolveForeground());
        var size = new Size(_formatted.Width, EmSize);
        return new Size(
            double.IsInfinity(availableSize.Width) ? size.Width : Math.Min(availableSize.Width, size.Width),
            double.IsInfinity(availableSize.Height) ? size.Height : Math.Min(availableSize.Height, size.Height));
    }

    public override void Render(DrawingContext context)
    {
        if (string.IsNullOrEmpty(Glyph))
            return;
        _formatted ??= CreateFormattedText(ResolveForeground());
        if (_formatted.Width <= 0 || _formatted.Height <= 0 || Bounds.Width <= 0 || Bounds.Height <= 0) return;
        var scale = Math.Min(1, Math.Min(Bounds.Width / _formatted.Width, Bounds.Height / _formatted.Height));
        var offset = new Point(
            (Bounds.Width - _formatted.Width * scale) / 2,
            (Bounds.Height - _formatted.Height * scale) / 2);
        var mirror = MirroredWhenRightToLeft && FlowDirection == FlowDirection.RightToLeft;
        using (context.PushTransform(Matrix.CreateScale(mirror ? -scale : scale, scale) *
            Matrix.CreateTranslation(mirror ? Bounds.Width - offset.X : offset.X, offset.Y)))
            context.DrawText(_formatted, default);
    }
}
