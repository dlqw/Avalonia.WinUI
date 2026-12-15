using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Styling;

namespace WinUI.Avalonia.Gallery;

internal static partial class GallerySupplementalPages
{
    private const string TypographyXaml =
        "<TextBlock Text=\"Caption\" Style=\"{StaticResource CaptionTextBlockStyle}\"/>\n" +
        "<TextBlock Text=\"Body\" Style=\"{StaticResource BodyTextBlockStyle}\"/>\n" +
        "<TextBlock Text=\"Body Strong\" Style=\"{StaticResource BodyStrongTextBlockStyle}\"/>\n" +
        "<TextBlock Text=\"Body Large\" Style=\"{StaticResource BodyLargeTextBlockStyle}\"/>\n" +
        "<TextBlock Text=\"Body Large Strong\" Style=\"{StaticResource BodyLargeStrongTextBlockStyle}\"/>\n" +
        "<TextBlock Text=\"Subtitle\" Style=\"{StaticResource SubtitleTextBlockStyle}\"/>\n" +
        "<TextBlock Text=\"Title\" Style=\"{StaticResource TitleTextBlockStyle}\"/>\n" +
        "<TextBlock Text=\"Title Large\" Style=\"{StaticResource TitleLargeTextBlockStyle}\"/>\n" +
        "<TextBlock Text=\"Display\" Style=\"{StaticResource DisplayTextBlockStyle}\"/>";

    private sealed record TypographyRampRow(
        string Example,
        string VariableFont,
        string SizeLineHeight,
        string ResourceName,
        double FontSize,
        double LineHeight,
        FontWeight Weight,
        bool UsesDisplayFont,
        bool Shaded,
        double NarrowFontSize,
        double NarrowLineHeight);

    private static readonly TypographyRampRow[] TypographyRampRows =
    {
        new("Caption", "Small, Regular", "12/16 epx", "CaptionTextBlockStyle", 12, 16, FontWeight.Normal, false, true, 12, 16),
        new("Body", "Text, Regular", "14/20 epx", "BodyTextBlockStyle", 14, 20, FontWeight.Normal, false, false, 14, 20),
        new("Body Strong", "Text, SemiBold", "14/20 epx", "BodyStrongTextBlockStyle", 14, 20, FontWeight.SemiBold, false, true, 14, 20),
        new("Body Large", "Text, Regular", "18/24 epx", "BodyLargeTextBlockStyle", 18, 24, FontWeight.Normal, false, false, 18, 24),
        new("Body Large Strong", "Text, SemiBold", "18/24 epx", "BodyLargeStrongTextBlockStyle", 18, 24, FontWeight.SemiBold, false, true, 18, 24),
        new("Subtitle", "Display, SemiBold", "20/28 epx", "SubtitleTextBlockStyle", 20, 28, FontWeight.SemiBold, false, false, 20, 28),
        new("Title", "Display, SemiBold", "28/36 epx", "TitleTextBlockStyle", 28, 36, FontWeight.SemiBold, false, true, 24, 32),
        new("Title Large", "Display, SemiBold", "40/52 epx", "TitleLargeTextBlockStyle", 40, 52, FontWeight.SemiBold, true, false, 32, 42),
        new("Display", "Display, SemiBold", "68/92 epx", "DisplayTextBlockStyle", 68, 92, FontWeight.SemiBold, true, true, 48, 64),
    };

    internal static Control CreateTypographyPage()
    {
        var demo = CreateTypographyDemo(out var applyNarrow);
        var example = new GalleryControlExample
        {
            Header = "Type ramp",
            Sample = demo,
            Source = TypographyXaml,
        };
        example.SizeChanged += (_, args) =>
        {
            if (args.NewSize.Width <= 0)
                return;
            demo.Width = Math.Max(0, args.NewSize.Width - 26);
            applyNarrow(args.NewSize.Width < 794);
        };

        return GuidePage(
            "Typography",
            string.Empty,
            CreateTypographyDescription(),
            example);
    }

    private static Control CreateTypographyDescription()
    {
        var link = new HyperlinkButton
        {
            Content = "Segoe UI Variable",
            NavigateUri = new Uri("https://learn.microsoft.com/windows/apps/design/downloads/#fonts"),
            FontSize = 14,
            Height = 20,
            MinHeight = 0,
            Padding = new Thickness(0),
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            VerticalAlignment = VerticalAlignment.Center,
        };
        link.Bind(Button.ForegroundProperty, new DynamicResourceExtension("GalleryAccentBrush"));

        var description = new TextBlock
        {
            FontSize = 14,
            LineHeight = 20,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 24),
        };
        description.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("GalleryTextSecondaryBrush"));
        description.Inlines!.AddRange(new Inline[]
        {
            Run("Typography helps provide structure and hierarchy to UI. The default font for Windows is "),
            new InlineUIContainer { Child = link, BaselineAlignment = BaselineAlignment.Baseline },
            Run(". Best practice is to use Regular weight for most text, use Semibold for titles. The minimum values should be 12px Regular, 14px Semibold."),
        });
        return description;
    }

    private static Control CreateTypographyDemo(out Action<bool> applyNarrow)
    {
        var hero = CreateTypographyHero();
        var table = CreateTypographyRampTable(out applyNarrow);

        return new StackPanel
        {
            Spacing = 48,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Children =
            {
                hero,
                table,
            },
        };
    }

    private static Control CreateTypographyHero()
    {
        var showcase = new Canvas();

        var title = CreateTypographyHeroItem(
            "Title", 28, FontWeight.SemiBold, 36, false,
            "Display, SemiBold", "28/36 epx", "TitleTextBlockStyle",
            "Page and dialog titles.");
        Canvas.SetLeft(title, 180);
        Canvas.SetTop(title, 20);
        showcase.Children.Add(title);

        var display = CreateTypographyHeroItem(
            "Display", 68, FontWeight.SemiBold, 92, true,
            "Display, SemiBold", "68/92 epx", "DisplayTextBlockStyle",
            "The largest text, reserved for hero content and short strings.");
        Canvas.SetLeft(display, 80);
        Canvas.SetTop(display, 110);
        showcase.Children.Add(display);

        var bodyStrong = CreateTypographyHeroItem(
            "Body Strong", 14, FontWeight.SemiBold, 20, false,
            "Text, SemiBold", "14/20 epx", "BodyStrongTextBlockStyle",
            "Emphasized body text for inline emphasis and labels.");
        Canvas.SetLeft(bodyStrong, 20);
        Canvas.SetTop(bodyStrong, 245);
        showcase.Children.Add(bodyStrong);

        var body = CreateTypographyHeroItem(
            "Body", 14, FontWeight.Normal, 20, false,
            "Text, Regular", "14/20 epx", "BodyTextBlockStyle",
            "Default text for most UI content.");
        Canvas.SetLeft(body, 100);
        Canvas.SetTop(body, 280);
        showcase.Children.Add(body);

        var caption = CreateTypographyHeroItem(
            "Caption", 12, FontWeight.Normal, 16, false,
            "Small, Regular", "12/16 epx", "CaptionTextBlockStyle",
            "Small supporting text for labels and metadata.");
        caption.HorizontalAlignment = HorizontalAlignment.Right;
        caption.VerticalAlignment = VerticalAlignment.Top;
        caption.Margin = new Thickness(0, 60, 80, 0);

        var hero = new Border
        {
            Height = 450,
            CornerRadius = new CornerRadius(8),
            ClipToBounds = true,
        };
        UpdateTypographyHeroBackground(hero);
        hero.ActualThemeVariantChanged += (_, _) => UpdateTypographyHeroBackground(hero);

        hero.Child = new Grid
        {
            Children =
            {
                showcase,
                caption,
            },
        };

        return new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = new Grid
            {
                MinWidth = 750,
                Height = 450,
                Children = { hero },
            },
        };
    }

    private static void UpdateTypographyHeroBackground(Border hero)
    {
        var dark = hero.ActualThemeVariant == ThemeVariant.Dark;
        var brush = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
        };
        brush.GradientStops.Add(new GradientStop(Color.Parse(dark ? "#2C3E50" : "#667EEA"), 0));
        brush.GradientStops.Add(new GradientStop(Color.Parse(dark ? "#34495E" : "#764BA2"), 1));
        hero.Background = brush;
    }

    private static StackPanel CreateTypographyHeroItem(
        string text,
        double fontSize,
        FontWeight weight,
        double lineHeight,
        bool usesDisplayFont,
        string variableFont,
        string sizeLineHeight,
        string resourceName,
        string description)
    {
        var sample = new TextBlock
        {
            Text = text,
            FontSize = fontSize,
            FontWeight = weight,
            LineHeight = lineHeight,
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center,
        };
        sample.Bind(TextBlock.FontFamilyProperty,
            new DynamicResourceExtension(usesDisplayFont ? "DisplayControlThemeFontFamily" : "ContentControlThemeFontFamily"));

        return new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                sample,
                CreateTypographyInfoButton(text, variableFont, sizeLineHeight, resourceName, description),
            },
        };
    }

    private static Button CreateTypographyInfoButton(
        string name,
        string variableFont,
        string sizeLineHeight,
        string resourceName,
        string description)
    {
        var button = new Button
        {
            Width = 24,
            Height = 24,
            MinHeight = 0,
            Padding = new Thickness(0),
            Background = new SolidColorBrush(Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF)),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(4),
            Foreground = Brushes.White,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Content = new WinUI.Avalonia.Controls.FontIcon
            {
                Glyph = "\uE946",
                FontSize = 16,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
        };
        ToolTip.SetTip(button, $"Show {name} info");

        var info = new StackPanel { Spacing = 4, MaxWidth = 260, MinWidth = 220 };
        var title = Text(name, 14);
        title.FontWeight = FontWeight.SemiBold;
        info.Children.Add(title);
        info.Children.Add(Text($"Variable font: {variableFont}", 12, secondary: true));
        info.Children.Add(Text($"Size/Line height: {sizeLineHeight}", 12, secondary: true));
        info.Children.Add(Text($"Resource: {resourceName}", 12, secondary: true));
        info.Children.Add(Text(description, 12, secondary: true));

        button.Flyout = new Flyout { Content = info };
        return button;
    }

    private static Control CreateTypographyRampTable(out Action<bool> applyNarrow)
    {
        var header = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("272,136,112,194"),
            Children =
            {
                new Border
                {
                    Padding = new Thickness(16, 0, 0, 0),
                    Child = Text("Example", 12, secondary: true),
                },
                PlaceTypographyCell(Text("Variable Font", 12, secondary: true), 1),
                PlaceTypographyCell(Text("Size/Line height", 12, secondary: true), 2),
                PlaceTypographyCell(Text("Style", 12, secondary: true), 3),
            },
        };

        var table = new StackPanel
        {
            MinWidth = 714,
            Children =
            {
                new Border
                {
                    Padding = new Thickness(0, 0, 0, 12),
                    Margin = new Thickness(0, 0, 0, 8),
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Child = header,
                },
            },
        };
        table.Children[0].Bind(Border.BorderBrushProperty, new DynamicResourceExtension("GallerySeparatorBrush"));

        var samples = new List<(TextBlock Block, TypographyRampRow Row)>();
        foreach (var row in TypographyRampRows)
        {
            var rowControl = CreateTypographyRampRow(row, out var sample);
            samples.Add((sample, row));
            table.Children.Add(rowControl);
        }

        applyNarrow = narrow =>
        {
            foreach (var (block, row) in samples)
            {
                block.FontSize = narrow ? row.NarrowFontSize : row.FontSize;
                block.LineHeight = narrow ? row.NarrowLineHeight : row.LineHeight;
            }
        };
        applyNarrow(false);

        return new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = table,
        };
    }

    private static Control CreateTypographyRampRow(TypographyRampRow row, out TextBlock sample)
    {
        sample = new TextBlock
        {
            Text = row.Example,
            FontSize = row.FontSize,
            LineHeight = row.LineHeight,
            FontWeight = row.Weight,
            VerticalAlignment = VerticalAlignment.Center,
        };
        sample.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("GalleryTextPrimaryBrush"));
        sample.Bind(TextBlock.FontFamilyProperty,
            new DynamicResourceExtension(row.UsesDisplayFont ? "DisplayControlThemeFontFamily" : "ContentControlThemeFontFamily"));

        var font = Text(row.VariableFont, 12);
        font.VerticalAlignment = VerticalAlignment.Center;
        var size = Text(row.SizeLineHeight, 12);
        size.VerticalAlignment = VerticalAlignment.Center;

        var resource = new TextBlock
        {
            Text = row.ResourceName,
            FontFamily = new FontFamily("Cascadia Mono,Consolas,monospace"),
            FontSize = 12,
            LineHeight = 16,
            TextWrapping = TextWrapping.NoWrap,
            VerticalAlignment = VerticalAlignment.Center,
        };
        resource.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("GalleryTextPrimaryBrush"));
        ToolTip.SetTip(resource, row.ResourceName);

        var copy = CreateTypographyCopyButton(row.ResourceName);
        copy.VerticalAlignment = VerticalAlignment.Center;

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("272,136,112,Auto,Auto"),
            Children =
            {
                new Border
                {
                    Padding = new Thickness(16, 0, 0, 0),
                    Child = sample,
                },
                PlaceTypographyCell(font, 1),
                PlaceTypographyCell(size, 2),
                PlaceTypographyCell(resource, 3),
                PlaceTypographyCell(copy, 4),
            },
        };

        var border = new Border
        {
            MinHeight = 68,
            Padding = new Thickness(0, 12),
            CornerRadius = new CornerRadius(4),
            Child = grid,
        };
        if (row.Shaded)
            border.Bind(Border.BackgroundProperty, new DynamicResourceExtension("GalleryCardBackgroundBrush"));
        return border;
    }

    private static Button CreateTypographyCopyButton(string resourceName)
    {
        var button = new Button
        {
            Width = 32,
            Height = 32,
            MinHeight = 0,
            Padding = new Thickness(0),
            Margin = new Thickness(4, 0, 0, 0),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(4),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Content = new WinUI.Avalonia.Controls.FontIcon
            {
                Glyph = "\uE8C8",
                FontSize = 14,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
        };
        button.Bind(Button.ForegroundProperty, new DynamicResourceExtension("GalleryTextSecondaryBrush"));
        ToolTip.SetTip(button, $"Copy {resourceName}");
        button.Click += (_, _) =>
        {
            var clipboard = TopLevel.GetTopLevel(button)?.Clipboard;
            if (clipboard is not null)
                _ = clipboard.SetTextAsync(resourceName);
        };
        return button;
    }

    private static Control PlaceTypographyCell(Control control, int column)
    {
        Grid.SetColumn(control, column);
        return control;
    }
}
