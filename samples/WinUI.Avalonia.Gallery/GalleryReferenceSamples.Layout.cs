using Expander = WinUI.Avalonia.Controls.Expander;
using Slider = Avalonia.Controls.Slider;
using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using WinUI.Avalonia.Controls;
using WinRadioButtons = WinUI.Avalonia.Controls.RadioButtons;
using WinComboBox = WinUI.Avalonia.Controls.ComboBox;
using WinToggleSwitch = WinUI.Avalonia.Controls.ToggleSwitch;
using WinNumberBox = WinUI.Avalonia.Controls.NumberBox;

namespace WinUI.Avalonia.Gallery;

internal static partial class GalleryReferenceSamples
{
    private static IReadOnlyList<GalleryExampleSpec>? Layout(string id) => id switch
    {
        "border" => BorderPage(),
        "canvas" => CanvasPage(),
        "expander" => ExpanderPage(),
        "grid" => GridPage(),
        "relativepanel" => RelativePanelPage(),
        "splitview" => SplitViewPage(),
        "stackpanel" => StackPanelPage(),
        "variablesizedwrapgrid" => VariableSizedWrapGridPage(),
        "viewbox" => ViewboxPage(),
        _ => null,
    };

    private static Border Square(string color, double size = 60) => new()
    {
        Width = size,
        Height = size,
        Background = new SolidColorBrush(Color.Parse(color)),
    };

    private static IReadOnlyList<GalleryExampleSpec> BorderPage()
    {
        var border = new Border
        {
            Width = 760,
            Height = 32,
            Background = new SolidColorBrush(Colors.White),
            BorderBrush = new SolidColorBrush(Colors.Yellow),
            BorderThickness = new Thickness(1),
            Child = new TextBlock
            {
                Text = "Text inside a border",
                Foreground = Brushes.Black,
                Margin = new Thickness(8, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
            },
        };
        var sample = new Grid { Height = 300, Children = { border } };
        border.HorizontalAlignment = HorizontalAlignment.Left;
        border.VerticalAlignment = VerticalAlignment.Top;
        var colors = new[] { "Green", "Yellow", "Blue", "White" };
        var background = new WinRadioButtons { Header = "Background", MaxColumns = 1, Width = 76 };
        foreach (var color in colors)
            background.Items.Add(color);
        background.SelectedIndex = 3;
        var borderBrush = new WinRadioButtons { Header = "BorderBrush", MaxColumns = 1, Width = 76 };
        foreach (var color in colors)
            borderBrush.Items.Add(color);
        borderBrush.SelectedIndex = 1;
        var backgroundColors = new[] { Colors.Green, Colors.Yellow, Colors.Blue, Colors.White };
        background.SelectionChanged += (_, _) => border.Background = new SolidColorBrush(backgroundColors[background.SelectedIndex]);
        borderBrush.SelectionChanged += (_, _) => border.BorderBrush = new SolidColorBrush(backgroundColors[borderBrush.SelectedIndex]);

        var thickness = new Slider
        {
            Minimum = 0,
            Maximum = 10,
            Value = 1,
            TickFrequency = 1,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        thickness.PropertyChanged += (_, args) =>
        {
            if (args.Property == global::Avalonia.Controls.Primitives.RangeBase.ValueProperty)
                border.BorderThickness = new Thickness(thickness.Value);
        };
        var columns = new Grid { ColumnDefinitions = new ColumnDefinitions("80,80"), ColumnSpacing = 4, Children = { background, borderBrush } };
        Grid.SetColumn(borderBrush, 1);
        var options = new StackPanel
        {
            Spacing = 8,
            Children =
            {
                new TextBlock { Text = "BorderThickness", FontSize = 14 },
                thickness,
                columns,
            },
        };
        return new[]
        {
            new GalleryExampleSpec("A Border around a TextBlock.", sample, Options: options, Source: "<Border Background=\"Yellow\" BorderBrush=\"White\" BorderThickness=\"2\"><TextBlock Text=\"Text inside a border\" /></Border>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> CanvasPage()
    {
        var canvas = new Canvas { Width = 140, Height = 140, Background = new SolidColorBrush(Color.Parse("#333333")), HorizontalAlignment = HorizontalAlignment.Left };
        var red = Square("#E81123"); Canvas.SetLeft(red, 10); Canvas.SetTop(red, 10); red.ZIndex = 0;
        var blue = Square("#0078D4"); Canvas.SetLeft(blue, 40); Canvas.SetTop(blue, 40); blue.ZIndex = 2;
        var green = Square("#107C10"); Canvas.SetLeft(green, 70); Canvas.SetTop(green, 70); green.ZIndex = 1;
        var yellow = new Border { Width = 40, Height = 40, Background = new SolidColorBrush(Colors.Yellow), CornerRadius = new CornerRadius(20) };
        Canvas.SetLeft(yellow, 90);
        Canvas.SetTop(yellow, 20);
        yellow.ZIndex = 3;
        canvas.Children.Add(red);
        canvas.Children.Add(blue);
        canvas.Children.Add(green);
        canvas.Children.Add(yellow);

        var top = new Slider { Minimum = 0, Maximum = 140, Width = 160 };
        var left = new Slider { Minimum = 0, Maximum = 140, Width = 160, Value = 20 };
        var z = new Slider { Minimum = 0, Maximum = 3, Width = 160, Value = 3 };
        top.PropertyChanged += (_, args) => { if (args.Property == global::Avalonia.Controls.Primitives.RangeBase.ValueProperty) Canvas.SetTop(yellow, top.Value); };
        left.PropertyChanged += (_, args) => { if (args.Property == global::Avalonia.Controls.Primitives.RangeBase.ValueProperty) Canvas.SetLeft(yellow, left.Value); };
        z.PropertyChanged += (_, args) => { if (args.Property == global::Avalonia.Controls.Primitives.RangeBase.ValueProperty) yellow.ZIndex = (int)z.Value; };
        var options = new StackPanel
        {
            Spacing = 4,
            Children =
            {
                new TextBlock { Text = "Canvas.Top", FontSize = 14 }, top,
                new TextBlock { Text = "Canvas.Left", FontSize = 14 }, left,
                new TextBlock { Text = "Canvas.ZIndex", FontSize = 14 }, z,
            },
        };

        return new[]
        {
            new GalleryExampleSpec("A Canvas control.", canvas, Options: options, Source: "<Canvas Width=\"140\" Height=\"140\"><Border Canvas.Left=\"10\" Canvas.Top=\"10\" Width=\"60\" Height=\"60\" Background=\"Red\" /></Canvas>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> ExpanderPage()
    {
        var expander = new Expander
        {
            Name = "DirectionExpander", Width = 360,
            Header = "This text is in the header",
            Content = new TextBlock { Text = "This is in the content", TextWrapping = TextWrapping.Wrap },
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        var direction = new WinComboBox { Width = 160 };
        foreach (var value in new[] { "Down", "Up", "Left", "Right" })
            direction.Items.Add(value);
        direction.SelectedIndex = 0;
        direction.SelectionChanged += (_, _) =>
        {
            expander.ExpandDirection = direction.SelectedIndex switch
            {
                1 => ExpandDirection.Up,
                2 => ExpandDirection.Left,
                3 => ExpandDirection.Right,
                _ => ExpandDirection.Down,
            };
        };

        var aligned = new Expander
        {
            Name = "AlignedExpander", Width = 500, IsExpanded = true,
            Header = "This text is left aligned",
            Content = new TextBlock { Text = "This text is centered", TextWrapping = TextWrapping.Wrap },
            HorizontalContentAlignment = HorizontalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left,
        };

        return new[]
        {
            new GalleryExampleSpec("An Expander with text in the header and content.", expander, Options: new StackPanel { Spacing = 4, Children = { new TextBlock { Text = "ExpandDirection", FontSize = 14 }, direction } }, Source: "<winui:Expander Header=\"This text is in the header\"><TextBlock Text=\"This is in the content\" /></winui:Expander>"),
            new GalleryExampleSpec("Set the horizontal alignment of the content.", aligned, Source: "<winui:Expander IsExpanded=\"True\" HorizontalContentAlignment=\"Center\" Header=\"This text is left aligned\"><TextBlock Text=\"This text is centered\" /></winui:Expander>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> GridPage()
    {
        var grid = new Grid
        {
            Width = 240,
            Height = 180,
            Background = new SolidColorBrush(Color.Parse("#B4B4B4")),
            RowDefinitions = new RowDefinitions("30,30,*"),
            ColumnDefinitions = new ColumnDefinitions("60,60,*"),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        var red = new Border { Background = new SolidColorBrush(Color.Parse("#E81123")), Margin = new Thickness(1) };
        var green = new Border { Background = new SolidColorBrush(Color.Parse("#107C10")), Margin = new Thickness(1) };
        var blue = new Border { Background = new SolidColorBrush(Color.Parse("#0078D4")), Margin = new Thickness(1) };
        var yellow = new Border { Background = new SolidColorBrush(Color.Parse("#FFB900")), Margin = new Thickness(1) };
        Grid.SetRow(red, 0); Grid.SetColumn(red, 0);
        Grid.SetRow(green, 0); Grid.SetColumn(green, 1);
        Grid.SetRow(blue, 1); Grid.SetColumn(blue, 0);
        Grid.SetRow(yellow, 1); Grid.SetColumn(yellow, 1);
        grid.Children.Add(red);
        grid.Children.Add(green);
        grid.Children.Add(blue);
        grid.Children.Add(yellow);
        var sample = new Grid { Children = { grid } };
        grid.VerticalAlignment = VerticalAlignment.Top;

        var rowSpacing = new Slider { Minimum = 0, Maximum = 30, HorizontalAlignment = HorizontalAlignment.Stretch };
        var columnSpacing = new Slider { Minimum = 0, Maximum = 30, HorizontalAlignment = HorizontalAlignment.Stretch };
        rowSpacing.PropertyChanged += (_, args) => { if (args.Property == global::Avalonia.Controls.Primitives.RangeBase.ValueProperty) grid.RowSpacing = rowSpacing.Value; };
        columnSpacing.PropertyChanged += (_, args) => { if (args.Property == global::Avalonia.Controls.Primitives.RangeBase.ValueProperty) grid.ColumnSpacing = columnSpacing.Value; };
        var redColumn = new Slider { Minimum = 0, Maximum = 2, HorizontalAlignment = HorizontalAlignment.Stretch, TickFrequency = 1 };
        var redRow = new Slider { Minimum = 0, Maximum = 2, HorizontalAlignment = HorizontalAlignment.Stretch, TickFrequency = 1 };
        redColumn.PropertyChanged += (_, args) => { if (args.Property == global::Avalonia.Controls.Primitives.RangeBase.ValueProperty) Grid.SetColumn(red, (int)redColumn.Value); };
        redRow.PropertyChanged += (_, args) => { if (args.Property == global::Avalonia.Controls.Primitives.RangeBase.ValueProperty) Grid.SetRow(red, (int)redRow.Value); };
        static Grid SliderPair(string leftLabel, Slider left, string rightLabel, Slider right)
        {
            var panel = new Grid
            {
                Width = 208,
                ColumnDefinitions = new ColumnDefinitions("*,*"),
                RowDefinitions = new RowDefinitions("Auto,Auto"),
                ColumnSpacing = 16,
                RowSpacing = 4
            };
            var leftTitle = new TextBlock { Text = leftLabel, FontSize = 12 };
            var rightTitle = new TextBlock { Text = rightLabel, FontSize = 12 };
            Grid.SetColumn(rightTitle, 1);
            Grid.SetColumn(right, 1);
            Grid.SetRow(left, 1);
            Grid.SetRow(right, 1);
            panel.Children.AddRange(new Control[] { leftTitle, rightTitle, left, right });
            return panel;
        }

        var options = new StackPanel
        {
            Spacing = 8,
            Children =
            {
                new TextBlock { Text = "Grid" },
                SliderPair("ColumnSpacing", columnSpacing, "RowSpacing", rowSpacing),
                new TextBlock { Text = "Red block", Margin = new Thickness(0, 8, 0, 0) },
                SliderPair("GridColumn", redColumn, "GridRow", redRow)
            }
        };
        return new[]
        {
            new GalleryExampleSpec("A 3x3 Grid control.", sample, Options: options, Source: "<Grid RowDefinitions=\"30,30,*\" ColumnDefinitions=\"60,60,*\">...</Grid>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> RelativePanelPage()
    {
        var panel = new RelativePanel
        {
            Width = 400,
            Height = 300,
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = new SolidColorBrush(Color.Parse("#272727")),
        };
        var red = Square("#E81123", 40);
        var blue = Square("#0078D4", 80);
        var green = Square("#107C10", 60);
        var yellow = new Border { Width = 140, Height = 50, Background = new SolidColorBrush(Colors.Yellow), Child = new TextBlock { Text = "RelativePanel", Foreground = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        RelativePanel.SetAlignLeftWithPanel(red, true);
        RelativePanel.SetAlignTopWithPanel(red, true);
        RelativePanel.SetAlignRightWithPanel(blue, true);
        RelativePanel.SetAlignTopWithPanel(blue, true);
        RelativePanel.SetAlignLeftWithPanel(green, true);
        RelativePanel.SetAlignBottomWithPanel(green, true);
        RelativePanel.SetAlignRightWithPanel(yellow, true);
        RelativePanel.SetAlignBottomWithPanel(yellow, true);
        RelativePanel.SetRightOf(blue, red);
        panel.Children.Add(red);
        panel.Children.Add(blue);
        panel.Children.Add(green);
        panel.Children.Add(yellow);

        return new[]
        {
            new GalleryExampleSpec("", panel, Source: "<RelativePanel><Border RelativePanel.AlignLeftWithPanel=\"True\" /></RelativePanel>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> StackPanelPage()
    {
        var panel = new StackPanel { Spacing = 8, Width = 100, Height = 260, VerticalAlignment = VerticalAlignment.Center };
        foreach (var color in new[] { "#E81123", "#0078D4", "#107C10", "#FFB900" })
            panel.Children.Add(new Border { Width = 30, Height = 30, Background = new SolidColorBrush(Color.Parse(color)) });
        var orientation = new WinRadioButtons { Header = "Orientation", SelectedIndex = 1 };
        orientation.Items.Add("Horizontal");
        orientation.Items.Add("Vertical");
        orientation.SelectionChanged += (_, _) => { panel.Orientation = orientation.SelectedIndex == 0 ? Orientation.Horizontal : Orientation.Vertical; panel.Width = orientation.SelectedIndex == 0 ? 200 : 100; panel.Height = orientation.SelectedIndex == 0 ? 40 : 260; };
        var spacing = new Slider { Minimum = 0, Maximum = 40, Value = 8, Width = 160 };
        spacing.PropertyChanged += (_, args) => { if (args.Property == global::Avalonia.Controls.Primitives.RangeBase.ValueProperty) panel.Spacing = spacing.Value; };
        var options = new StackPanel { Spacing = 4, Children = { orientation, new TextBlock { Text = "Spacing", FontSize = 14 }, spacing } };
        return new[]
        {
            new GalleryExampleSpec("A StackPanel control.", new Grid { Children = { panel } }, Options: options, Source: "<StackPanel Orientation=\"Vertical\" Spacing=\"8\">...</StackPanel>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> VariableSizedWrapGridPage()
    {
        var grid = new VariableSizedWrapGrid
        {
            ItemWidth = 70,
            ItemHeight = 70,
            MaximumRowsOrColumns = 2,
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        static Border Tile(string color, int columns = 1)
        {
            var tile = new Border { Margin = new Thickness(5), Background = Brush.Parse(color) };
            VariableSizedWrapGrid.SetColumnSpan(tile, columns);
            return tile;
        }

        grid.Children.Add(Tile("#E81123"));
        grid.Children.Add(Tile("#107C10", 2));
        grid.Children.Add(Tile("#0078D4"));
        grid.Children.Add(Tile("#FFB900", 2));
        var orientation = new WinRadioButtons { Header = "Orientation", SelectedIndex = 1 };
        orientation.Items.Add("Horizontal");
        orientation.Items.Add("Vertical");
        orientation.SelectionChanged += (_, _) => grid.Orientation = orientation.SelectedIndex == 0 ? Orientation.Horizontal : Orientation.Vertical;
        return new[]
        {
            new GalleryExampleSpec("VariableSizedWrapGrid", grid, Options: new StackPanel { Children = { orientation } }, Source: "<VariableSizedWrapGrid ItemWidth=\"70\" ItemHeight=\"70\" MaximumRowsOrColumns=\"2\">\n  <Border Margin=\"5\" Background=\"#E81123\" />\n  <Border Margin=\"5\" Background=\"#107C10\" VariableSizedWrapGrid.ColumnSpan=\"2\" />\n  <Border Margin=\"5\" Background=\"#0078D4\" />\n  <Border Margin=\"5\" Background=\"#FFB900\" VariableSizedWrapGrid.ColumnSpan=\"2\" />\n</VariableSizedWrapGrid>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> ViewboxPage()
    {
        var content = new Grid
        {
            Width = 300,
            Height = 200,
            Background = new SolidColorBrush(Color.Parse("#C0C0C0")),
        };
        var topStrip = new StackPanel { Orientation = Orientation.Horizontal, Height = 20, VerticalAlignment = VerticalAlignment.Top };
        var stripColors = new[] { "#0078D4", "#107C10", "#E81123", "#FFB900" };
        foreach (var color in stripColors)
            topStrip.Children.Add(new Border { Width = 60, Height = 20, Background = new SolidColorBrush(Color.Parse(color)) });
        var circle = new Ellipse
        {
            Width = 100,
            Height = 100,
            Stroke = new SolidColorBrush(Color.Parse("#0078D4")),
            StrokeThickness = 6,
            Fill = Brushes.Transparent,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var lines = new Canvas { Width = 100, Height = 100, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        for (var i = 0; i < 8; i++)
        {
            var line = new Line
            {
                StartPoint = new Point(50, 50),
                EndPoint = new Point(50 + 50 * Math.Cos(i * Math.PI / 4), 50 + 50 * Math.Sin(i * Math.PI / 4)),
                Stroke = new SolidColorBrush(Color.Parse("#0078D4")),
                StrokeThickness = 2,
            };
            lines.Children.Add(line);
        }
        content.Children.Add(topStrip);
        content.Children.Add(circle);
        content.Children.Add(lines);
        content.Children.Add(new TextBlock
        {
            Text = "This is text.",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 12),
            Foreground = Brushes.Black,
        });
        var viewbox = new Viewbox
        {
            Width = 200,
            Height = 134,
            Stretch = Stretch.Uniform,
            Child = content,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        var size = new Slider { Minimum = 100, Maximum = 300, Value = 200, Width = 160 };
        var stretch = new WinRadioButtons { Header = "Stretch", SelectedIndex = 2 };
        foreach (var value in new[] { "None", "Fill", "Uniform", "UniformToFill" })
            stretch.Items.Add(value);
        stretch.SelectionChanged += (_, _) => viewbox.Stretch = stretch.SelectedIndex switch
        {
            0 => Stretch.None,
            1 => Stretch.Fill,
            2 => Stretch.Uniform,
            _ => Stretch.UniformToFill,
        };
        size.PropertyChanged += (_, args) => { if (args.Property == global::Avalonia.Controls.Primitives.RangeBase.ValueProperty) { viewbox.Width = size.Value; viewbox.Height = size.Value * 0.67; } };
        var options = new StackPanel { Spacing = 4, Children = { new TextBlock { Text = "Width/Height", FontSize = 14 }, size, stretch } };
        return new[]
        {
            new GalleryExampleSpec("Content inside of a Viewbox.", viewbox, Options: options, Source: "<Viewbox Width=\"200\" Height=\"134\" Stretch=\"Uniform\">...</Viewbox>"),
        };
    }
}
