using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Styling;
using WinUI.Avalonia;
using WinUI.Avalonia.Controls;
using ToolTip = Avalonia.Controls.ToolTip;

namespace WinUI.Avalonia.Gallery;

internal static partial class GallerySupplementalPages
{
    private static readonly ColorToken[] TextColorTokens =
    [
        new("TextFillColorPrimaryBrush", ["#E4000000"], ["#FFFFFF"], ["#FFFFFF"]),
        new("TextFillColorSecondaryBrush", ["#9E000000"], ["#C5FFFFFF"], ["#FFFFFF"]),
        new("TextFillColorDisabledBrush", ["#5C000000"], ["#5DFFFFFF"], ["#808080"]),
        new("TextFillColorInverseBrush", ["#FFFFFF"], ["#E4000000"], ["#000000"]),
        new("TextOnAccentFillColorPrimaryBrush", ["#FFFFFF"], ["#000000"], ["#000000"]),
        new("TextOnAccentFillColorSecondaryBrush", ["#B3FFFFFF"], ["#80000000"], ["#000000"]),
        new("TextOnAccentFillColorDisabledBrush", ["#FFFFFF"], ["#87FFFFFF"], ["#000000"]),
    ];

    private static readonly ColorToken[] FillColorTokens =
    [
        new("AccentFillColorDefaultBrush", ["#0067C0"], ["#4CC2FF"], ["#FFFF00"]),
        new("AccentFillColorSecondaryBrush", ["#0067C0"], ["#4CC2FF"], ["#FFFF00"], 90),
        new("AccentFillColorTertiaryBrush", ["#0067C0"], ["#4CC2FF"], ["#FFFF00"], 80),
        new("AccentFillColorDisabledBrush", ["#37000000"], ["#28FFFFFF"], ["#808080"]),
        new("ControlFillColorTransparentBrush", ["#00FFFFFF"], ["#00FFFFFF"], ["#00FFFFFF"]),
        new("ControlStrongFillColorDefaultBrush", ["#72000000"], ["#8BFFFFFF"], ["#FFFFFF"]),
        new("ControlStrongFillColorDisabledBrush", ["#51000000"], ["#3FFFFFFF"], ["#808080"]),
        new("SubtleFillColorSecondaryBrush", ["#09000000"], ["#0FFFFFFF"], ["#000000"]),
        new("SubtleFillColorTransparentBrush", ["#00FFFFFF"], ["#00FFFFFF"], ["#00FFFFFF"]),
        new("AcrylicInAppFillColorDefaultBrush", ["#FCFCFC"], ["#0F0F0F"], ["#000000"]),
    ];

    private static readonly ColorToken[] StrokeColorTokens =
    [
        new("ControlStrokeColorDefaultBrush", ["#0F000000"], ["#12FFFFFF"], ["#FFFFFF"]),
        new("DividerStrokeColorDefaultBrush", ["#0F000000"], ["#15FFFFFF"], ["#FFFFFF"]),
        new("CardStrokeColorDefaultBrush", ["#0F000000"], ["#19000000"], ["#FFFFFF"]),
        new("SurfaceStrokeColorFlyoutBrush", ["#0F000000"], ["#33000000"], ["#FFFFFF"]),
        new("ControlElevationBorderBrush", ["#29000000", "#0F000000"], ["#18FFFFFF", "#12FFFFFF"], ["#FFFFFF"]),
        new("AccentControlElevationBorderBrush", ["#66000000", "#14FFFFFF"], ["#23000000", "#14FFFFFF"], ["#FFFF00"]),
        new("ButtonBorderBrush", ["#29000000", "#0F000000"], ["#18FFFFFF", "#12FFFFFF"], ["#00FFFFFF"]),
        new("ToolTipBorderBrush", ["#E5E5E5"], ["#3A3A3A"], ["#3A3A3A"]),
    ];

    private static readonly ColorToken[] BackgroundColorTokens =
    [
        new("SolidBackgroundFillColorBaseBrush", ["#F3F3F3"], ["#202020"], ["#000000"]),
        new("CardBackgroundFillColorDefaultBrush", ["#B3FFFFFF"], ["#0DFFFFFF"], ["#000000"]),
        new("CardBackgroundFillColorSecondaryBrush", ["#80F6F6F6"], ["#08FFFFFF"], ["#000000"]),
        new("AcrylicInAppFillColorDefaultBrush", ["#FCFCFC"], ["#0F0F0F"], ["#000000"]),
        new("ToolTipBackgroundBrush", ["#FCFCFC"], ["#0F0F0F"], ["#000000"]),
        new("TeachingTipBackgroundBrush", ["#F9F9F9"], ["#282828"], ["#282828"]),
    ];

    private static readonly ColorToken[] SignalColorTokens =
    [
        new("SystemFillColorAttentionBrush", ["#0078D4"], ["#4CC2FF"], ["#000000"]),
        new("SystemFillColorSuccessBrush", ["#0F7B0F"], ["#6CCB5F"], ["#00FF00"]),
        new("SystemFillColorCautionBrush", ["#9D5D00"], ["#FCE100"], ["#FFFF00"]),
        new("SystemFillColorCriticalBrush", ["#C42B1C"], ["#FF99A4"], ["#FF0000"]),
        new("SystemFillColorSolidNeutralBrush", ["#8A8A8A"], ["#9D9D9D"], ["#FFFFFF"]),
        new("SystemFillColorAttentionBackgroundBrush", ["#80F6F6F6"], ["#08FFFFFF"], ["#000000"]),
        new("SystemFillColorSuccessBackgroundBrush", ["#DFF6DD"], ["#393D1B"], ["#00FF00"]),
        new("SystemFillColorCautionBackgroundBrush", ["#FFF4CE"], ["#433519"], ["#FFFF00"]),
        new("SystemFillColorCriticalBackgroundBrush", ["#FDE7E9"], ["#442726"], ["#FF0000"]),
        new("SystemFillColorSolidNeutralBackgroundBrush", ["#F3F3F3"], ["#2E2E2E"], ["#FFFFFF"]),
    ];

    internal static Control CreateColorsPage()
    {
        var intro = Text(
            "The brushes below are part of WinUI 3 and you can reference them in your app. For example:",
            14,
            true);
        intro.Margin = new Thickness(0, 0, 0, 12);

        var sample = CodeBlock(
            "<TextBlock Text=\"...\" Foreground=\"{ThemeResource TextFillColorPrimaryBrush}\" />");
        sample.Margin = new Thickness(0, 0, 0, 24);

        var selector = new SelectorBar();
        foreach (var title in new[] { "Text", "Fill", "Stroke", "Background", "Signal", "High Contrast" })
            selector.Items.Add(new SelectorBarItem { Text = title });

        var host = new ContentControl
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(0, 16, 0, 0),
        };

        var sections = new Control[]
        {
            BuildColorTokenSection(TextColorTokens),
            BuildColorTokenSection(FillColorTokens),
            BuildColorTokenSection(StrokeColorTokens),
            BuildColorTokenSection(BackgroundColorTokens),
            BuildColorTokenSection(SignalColorTokens),
            CreateHighContrastSection(),
        };

        selector.SelectionChanged += (_, _) =>
        {
            var index = selector.SelectedIndex;
            if (index >= 0 && index < sections.Length)
                host.Content = sections[index];
        };
        selector.SelectedIndex = 0;
        host.Content = sections[0];

        return GuidePage(
            "Colors",
            string.Empty,
            intro,
            sample,
            selector,
            host);
    }

    private static Control BuildColorTokenSection(IReadOnlyList<ColorToken> tokens)
    {
        var panel = new WrapPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        foreach (var token in tokens)
            panel.Children.Add(new ColorTokenCard(token));
        return panel;
    }

    private static Control CreateHighContrastSection()
    {
        var note = Text(
            "High contrast brushes follow the system high-contrast theme and are resolved by the controls automatically, so this gallery does not list them as a separate collection.",
            14,
            true);
        note.MaxWidth = 720;
        note.Margin = new Thickness(0, 0, 0, 16);
        return note;
    }

    private static int ResolveColorVariantIndex(ThemeVariant variant)
    {
        if (IsHighContrastVariant(variant))
            return 2;
        if (variant == ThemeVariant.Light)
            return 0;
        if (variant == ThemeVariant.Dark)
            return 1;

        var applicationVariant = Application.Current?.ActualThemeVariant;
        if (IsHighContrastVariant(applicationVariant))
            return 2;
        if (applicationVariant == ThemeVariant.Light)
            return 0;
        return 1;
    }

    private static bool IsHighContrastVariant(ThemeVariant? variant) =>
        variant is not null &&
        (variant == WinUIThemeVariants.HighContrast ||
         variant.Key is string key && string.Equals(key, "HighContrast", StringComparison.OrdinalIgnoreCase));

    private static IBrush CreateColorTokenBrush(IReadOnlyList<string> values, int opacityPercent)
    {
        Brush brush;
        if (values.Count == 1)
        {
            brush = new SolidColorBrush(Color.Parse(values[0]));
        }
        else
        {
            var gradient = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            };
            for (var index = 0; index < values.Count; index++)
            {
                gradient.GradientStops.Add(new GradientStop(
                    Color.Parse(values[index]),
                    index / (double)(values.Count - 1)));
            }
            brush = gradient;
        }
        brush.Opacity = opacityPercent / 100d;
        return brush;
    }

    private static string FormatColorTokenValues(IReadOnlyList<string> values, int opacityPercent)
    {
        var text = values.Count == 1 ? values[0] : string.Join(" \u2192 ", values);
        return opacityPercent == 100 ? text : $"{text} \u00B7 {opacityPercent}%";
    }

    private static IBrush CreateColorCheckerboardBrush(bool dark)
    {
        var light = new SolidColorBrush(Color.Parse(dark ? "#3A3A3A" : "#F0F0F0"));
        var shade = new SolidColorBrush(Color.Parse(dark ? "#2E2E2E" : "#D8D8D8"));
        var drawing = new DrawingGroup();
        drawing.Children.Add(new GeometryDrawing
        {
            Brush = light,
            Geometry = new RectangleGeometry(new Rect(0, 0, 8, 8)),
        });
        drawing.Children.Add(new GeometryDrawing
        {
            Brush = shade,
            Geometry = new RectangleGeometry(new Rect(8, 0, 8, 8)),
        });
        drawing.Children.Add(new GeometryDrawing
        {
            Brush = shade,
            Geometry = new RectangleGeometry(new Rect(0, 8, 8, 8)),
        });
        drawing.Children.Add(new GeometryDrawing
        {
            Brush = light,
            Geometry = new RectangleGeometry(new Rect(8, 8, 8, 8)),
        });
        return new DrawingBrush(drawing)
        {
            TileMode = TileMode.Tile,
            DestinationRect = new RelativeRect(0, 0, 16, 16, RelativeUnit.Absolute),
            Stretch = Stretch.None,
        };
    }

    private sealed record ColorToken(
        string Name,
        IReadOnlyList<string> Light,
        IReadOnlyList<string> Dark,
        IReadOnlyList<string> HighContrast,
        int OpacityPercent = 100)
    {
        public IReadOnlyList<string> ValuesFor(int variantIndex) => variantIndex switch
        {
            0 => Light,
            1 => Dark,
            _ => HighContrast,
        };

        public int OpacityFor(int variantIndex) => variantIndex == 2 ? 100 : OpacityPercent;
    }

    private sealed class ColorTokenCard : Border
    {
        private readonly ColorToken _token;
        private readonly Border _checker;
        private readonly Border _swatch;
        private readonly SelectableTextBlock _value;

        public ColorTokenCard(ColorToken token)
        {
            _token = token;
            Width = 304;
            Margin = new Thickness(0, 0, 8, 8);
            Padding = new Thickness(10);
            CornerRadius = new CornerRadius(8);
            BorderThickness = new Thickness(1);
            Bind(BackgroundProperty, new DynamicResourceExtension("GalleryCardBackgroundBrush"));
            Bind(BorderBrushProperty, new DynamicResourceExtension("GalleryCardBorderBrush"));

            _checker = new Border
            {
                Width = 36,
                Height = 36,
                CornerRadius = new CornerRadius(6),
                ClipToBounds = true,
            };

            _swatch = new Border
            {
                Width = 36,
                Height = 36,
                CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(1),
                ClipToBounds = true,
                VerticalAlignment = VerticalAlignment.Center,
            };
            _swatch.Bind(BorderBrushProperty, new DynamicResourceExtension("GalleryCardBorderBrush"));

            var swatchHost = new Grid
            {
                Width = 36,
                Height = 36,
                VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    _checker,
                    _swatch,
                },
            };

            var name = new SelectableTextBlock
            {
                Text = token.Name,
                FontSize = 13,
                FontWeight = FontWeight.SemiBold,
                LineHeight = 18,
                TextWrapping = TextWrapping.NoWrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
            name.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("GalleryTextPrimaryBrush"));
            ToolTip.SetTip(name, token.Name);

            var key = new SelectableTextBlock
            {
                Text = "--" + token.Name,
                FontFamily = new FontFamily("Cascadia Mono,Consolas,monospace"),
                FontSize = 11,
                LineHeight = 15,
                TextWrapping = TextWrapping.NoWrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
            key.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("GalleryTextSecondaryBrush"));
            ToolTip.SetTip(key, "--" + token.Name);

            _value = new SelectableTextBlock
            {
                FontFamily = new FontFamily("Cascadia Mono,Consolas,monospace"),
                FontSize = 11,
                LineHeight = 15,
                TextWrapping = TextWrapping.NoWrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
            _value.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("GalleryTextSecondaryBrush"));

            var copy = new StackPanel
            {
                Spacing = 2,
                VerticalAlignment = VerticalAlignment.Center,
                Children = { name, key, _value },
            };

            var layout = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*"),
                ColumnSpacing = 12,
                Children =
                {
                    swatchHost,
                    copy,
                },
            };
            Grid.SetColumn(copy, 1);
            Child = layout;

            ActualThemeVariantChanged += (_, _) => ApplyColorTheme();
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            ApplyColorTheme();
        }

        private void ApplyColorTheme()
        {
            var variantIndex = ResolveColorVariantIndex(ActualThemeVariant);
            var values = _token.ValuesFor(variantIndex);
            var opacityPercent = _token.OpacityFor(variantIndex);
            _checker.Background = CreateColorCheckerboardBrush(variantIndex == 1);
            _swatch.Background = CreateColorTokenBrush(values, opacityPercent);
            _value.Text = FormatColorTokenValues(values, opacityPercent);
            ToolTip.SetTip(_value, FormatColorTokenValues(values, opacityPercent));
        }
    }
}
