using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Styling;

namespace WinUI.Avalonia.Gallery;

internal static partial class GallerySupplementalPages
{
    private const string GeometryImageLight = "avares://WinUI.Avalonia.Gallery/Assets/Geometry.light.png";
    private const string GeometryImageDark = "avares://WinUI.Avalonia.Gallery/Assets/Geometry.dark.png";
    private const double GeometryCanvasWidth = 505;
    private const double GeometryCanvasHeight = 271;

    private static readonly FontFamily GeometryMonoFont = new("Cascadia Mono,Consolas,monospace");

    internal static Control CreateGeometryPage()
    {
        var sample = CreateGeometrySample();
        var example = new GalleryControlExample
        {
            Header = "Geometry",
            Sample = sample,
            Source = "<Grid CornerRadius=\"{StaticResource OverlayCornerRadius}\"/>\n<Grid CornerRadius=\"{StaticResource ControlCornerRadius}\"/>",
        };

        var page = GuidePage("Geometry", string.Empty, example);
        if (page is ScrollViewer scroll)
        {
            scroll.SizeChanged += (_, e) =>
            {
                var width = e.NewSize.Width - 112;
                if (width > 0)
                    sample.Width = Math.Max(320, width);
            };
        }

        return page;
    }

    private static StackPanel CreateGeometrySample()
    {
        return new StackPanel
        {
            Spacing = 48,
            Width = GeometryCanvasWidth,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(0, 8, 0, 8),
            Children =
            {
                CreateGeometryCanvas(),
                CreateGeometryRadiusTable(),
            },
        };
    }

    private static Control CreateGeometryCanvas()
    {
        var canvas = new Canvas
        {
            Width = GeometryCanvasWidth,
            Height = GeometryCanvasHeight,
            HorizontalAlignment = HorizontalAlignment.Center,
        };

        var image = new Image
        {
            Width = GeometryCanvasWidth,
            Height = GeometryCanvasHeight,
            Stretch = Stretch.Fill,
        };
        image.AttachedToVisualTree += (_, _) => ApplyGeometryImage(image);
        image.ActualThemeVariantChanged += (_, _) => ApplyGeometryImage(image);

        var frame = new Border
        {
            Width = GeometryCanvasWidth,
            Height = GeometryCanvasHeight,
            CornerRadius = new CornerRadius(8),
            ClipToBounds = true,
            Child = image,
        };
        canvas.Children.Add(frame);

        var tips = new List<Border>();
        AddGeometryHotspot(canvas, tips, 16, 16, 52, 16, "8px", "OverlayCornerRadius", "8px");
        AddGeometryHotspot(canvas, tips, 16, 148, 52, 148, "0px", null, "Body");
        AddGeometryHotspot(canvas, tips, 240, 168, 276, 168, "4px", "ControlCornerRadius", "4px");

        var center = new Grid { Width = GeometryCanvasWidth };
        center.Children.Add(canvas);
        var host = new ScrollViewer
        {
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Content = center,
        };
        host.SizeChanged += (_, e) =>
        {
            var width = Math.Max(GeometryCanvasWidth, e.NewSize.Width);
            if (Math.Abs(center.Width - width) > 0.5)
                center.Width = width;
        };
        return host;
    }

    private static void ApplyGeometryImage(Image image)
    {
        var uri = image.ActualThemeVariant == ThemeVariant.Light ? GeometryImageLight : GeometryImageDark;
        image.Source = GalleryAssets.Load(uri);
    }

    private static void AddGeometryHotspot(
        Canvas canvas,
        List<Border> tips,
        double buttonLeft,
        double buttonTop,
        double tipLeft,
        double tipTop,
        string title,
        string? subtitle,
        string tooltip)
    {
        var button = new Button
        {
            Width = 32,
            Height = 32,
            MinWidth = 0,
            MinHeight = 0,
            Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Content = new WinUI.Avalonia.Controls.FontIcon { Glyph = "\uE946", FontSize = 16 },
        };
        ToolTip.SetTip(button, tooltip);
        button.ZIndex = 10;
        Canvas.SetLeft(button, buttonLeft);
        Canvas.SetTop(button, buttonTop);

        var content = new StackPanel { Spacing = 4 };
        content.Children.Add(GeometryTipText(title, 16, FontWeight.SemiBold, "TextFillColorPrimaryBrush"));
        if (subtitle is not null)
            content.Children.Add(GeometryTipText(subtitle, 13, FontWeight.Normal, "TextFillColorSecondaryBrush"));

        var tip = new Border
        {
            MinWidth = 200,
            Padding = new Thickness(16, 12),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            BoxShadow = BoxShadows.Parse("0 8 16 0 #24000000"),
            IsVisible = false,
            Child = content,
        };
        tip.Bind(Border.BackgroundProperty, new DynamicResourceExtension("GalleryCardBackgroundBrush"));
        tip.Bind(Border.BorderBrushProperty, new DynamicResourceExtension("GalleryCardBorderBrush"));
        tip.ZIndex = 20;
        Canvas.SetLeft(tip, tipLeft);
        Canvas.SetTop(tip, tipTop);

        button.Click += (_, _) =>
        {
            var show = !tip.IsVisible;
            foreach (var other in tips)
                other.IsVisible = false;
            tip.IsVisible = show;
        };

        tips.Add(tip);
        canvas.Children.Add(button);
        canvas.Children.Add(tip);
    }

    private static TextBlock GeometryTipText(string text, double size, FontWeight weight, string brushKey)
    {
        var block = new TextBlock
        {
            Text = text,
            FontSize = size,
            FontWeight = weight,
            TextWrapping = TextWrapping.Wrap,
        };
        block.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension(brushKey));
        return block;
    }

    private static Control CreateGeometryRadiusTable()
    {
        var table = new StackPanel { Spacing = 4 };

        var header = new GeometryTableRow(
            null,
            new Thickness(16, 0, 16, 12),
            CreateGeometryTableHeaderCell("CORNER RADIUS"),
            CreateGeometryTableHeaderCell("USAGE"),
            CreateGeometryTableHeaderCell("STYLE"));
        table.Children.Add(header);

        var rows = new List<GeometryTableRow> { header };
        AddGeometryRadiusRow(table, rows, "8px", 8, "Top-level containers such as app windows, flyouts, cards and dialogs.", "OverlayCornerRadius", true);
        AddGeometryRadiusRow(table, rows, "4px", 4, "In-page elements such as controls and list backplates.", "ControlCornerRadius", false);
        AddGeometryRadiusRow(table, rows, "0px", 0, "Straight edges that intersect with other straight edges.", "N/a", true);

        var narrow = false;
        table.SizeChanged += (_, e) =>
        {
            var shouldNarrow = e.NewSize.Width < 620;
            if (shouldNarrow == narrow)
                return;
            narrow = shouldNarrow;
            foreach (var row in rows)
                row.SetNarrow(narrow);
        };

        return table;
    }

    private static void AddGeometryRadiusRow(
        StackPanel table,
        List<GeometryTableRow> rows,
        string label,
        double radius,
        string usage,
        string style,
        bool tinted)
    {
        var row = CreateGeometryRadiusRow(label, radius, usage, style, tinted);
        rows.Add(row);
        table.Children.Add(row);
    }

    private static GeometryTableRow CreateGeometryRadiusRow(
        string label,
        double radius,
        string usage,
        string style,
        bool tinted)
    {
        var swatch = new Border
        {
            Width = 20,
            Height = 20,
            CornerRadius = new CornerRadius(radius),
            VerticalAlignment = VerticalAlignment.Center,
        };
        swatch.Bind(Border.BackgroundProperty, new DynamicResourceExtension("AccentFillColorDefaultBrush"));

        var labelText = new TextBlock
        {
            Text = label,
            FontSize = 13,
            VerticalAlignment = VerticalAlignment.Center,
        };
        labelText.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("TextFillColorPrimaryBrush"));

        var visual = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            Children = { swatch, labelText },
        };

        var usageText = new TextBlock
        {
            Text = usage,
            FontSize = 13,
            LineHeight = 20,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        };
        usageText.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("TextFillColorPrimaryBrush"));

        var styleText = new TextBlock
        {
            Text = style,
            FontFamily = GeometryMonoFont,
            FontSize = 12,
            TextWrapping = TextWrapping.NoWrap,
            VerticalAlignment = VerticalAlignment.Center,
        };
        styleText.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("TextFillColorPrimaryBrush"));

        var cells = new List<Control> { visual, usageText, styleText };
        if (style != "N/a")
            cells.Add(CreateGeometryCopyButton(style));

        return new GeometryTableRow(
            tinted ? "SubtleFillColorSecondaryBrush" : "CardBackgroundFillColorDefaultBrush",
            new Thickness(16, 12),
            cells.ToArray());
    }

    private static Button CreateGeometryCopyButton(string text)
    {
        var button = new Button
        {
            Width = 32,
            Height = 32,
            MinWidth = 0,
            MinHeight = 0,
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Left,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Content = new WinUI.Avalonia.Controls.FontIcon { Glyph = "\uE8C8", FontSize = 14 },
        };
        ToolTip.SetTip(button, "Copy");
        button.Click += (_, _) =>
        {
            var clipboard = TopLevel.GetTopLevel(button)?.Clipboard;
            if (clipboard is not null)
                _ = clipboard.SetTextAsync(text);
        };
        return button;
    }

    private static TextBlock CreateGeometryTableHeaderCell(string text)
    {
        var block = new TextBlock
        {
            Text = text,
            FontSize = 12,
            FontWeight = FontWeight.SemiBold,
            TextWrapping = TextWrapping.NoWrap,
            VerticalAlignment = VerticalAlignment.Center,
        };
        block.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("TextFillColorTertiaryBrush"));
        return block;
    }

    private sealed class GeometryTableRow : Border
    {
        private readonly Grid _grid;
        private readonly Control[] _cells;
        private bool _narrow;

        public GeometryTableRow(string? backgroundResource, Thickness padding, params Control[] cells)
        {
            _cells = cells;
            Padding = padding;
            _grid = new Grid();
            foreach (var cell in cells)
                _grid.Children.Add(cell);
            Child = _grid;
            if (backgroundResource is not null)
            {
                CornerRadius = new CornerRadius(4);
                Bind(BackgroundProperty, new DynamicResourceExtension(backgroundResource));
            }
            ApplyWide();
        }

        public void SetNarrow(bool narrow)
        {
            if (_narrow == narrow)
                return;
            _narrow = narrow;
            if (narrow)
                ApplyNarrow();
            else
                ApplyWide();
        }

        private void ApplyWide()
        {
            _grid.ColumnDefinitions = new ColumnDefinitions("168,*,176,Auto");
            _grid.RowDefinitions = new RowDefinitions("*");
            _grid.ColumnSpacing = 0;
            _grid.RowSpacing = 0;
            for (var index = 0; index < _cells.Length; index++)
            {
                Grid.SetRow(_cells[index], 0);
                Grid.SetColumn(_cells[index], index);
            }
        }

        private void ApplyNarrow()
        {
            _grid.ColumnDefinitions = new ColumnDefinitions("*");
            _grid.RowDefinitions = new RowDefinitions(CreateAutoRows(_cells.Length));
            _grid.ColumnSpacing = 0;
            _grid.RowSpacing = 8;
            for (var index = 0; index < _cells.Length; index++)
            {
                Grid.SetColumn(_cells[index], 0);
                Grid.SetRow(_cells[index], index);
            }
        }

        private static string CreateAutoRows(int count)
        {
            var rows = new string[count];
            for (var index = 0; index < count; index++)
                rows[index] = "Auto";
            return string.Join(",", rows);
        }
    }
}
