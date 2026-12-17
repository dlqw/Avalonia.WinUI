using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Markup.Xaml.MarkupExtensions;

namespace WinUI.Avalonia.Gallery;

internal static partial class GallerySupplementalPages
{
    public static Control Create(string id) => id switch
    {
        "listbox" => CreateListBoxPage(),
        "animatedvisualplayer" => CreateAnimatedVisualPlayerPage(),
        "xamlresources" => CreateResourcesPage(),
        "xamlstyles" => CreateStylesPage(),
        "geometry" => CreateGeometryPage(),
        "iconography" => CreateIconographyPage(),
        "typography" => CreateTypographyPage(),
        "colors" => CreateColorsPage(),
        "search" => CreateSearchPage(),
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "No supplemental gallery page is registered."),
    };

    internal static Control GuidePage(string title, string description, params Control[] content)
    {
        var stack = new StackPanel { Margin = new Thickness(36, 24, 36, 36), Spacing = 16 };
        stack.Children.Add(new GalleryPageHeader { Title = title, Description = description });
        foreach (var child in content)
            stack.Children.Add(child);
        var scroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden,
            AllowAutoHide = true,
            Content = stack,
        };
        scroll.Bind(ScrollViewer.BackgroundProperty,
            new DynamicResourceExtension("GalleryContentBackgroundBrush"));
        return scroll;
    }

    internal static TextBlock Text(string text, double size = 14, bool secondary = false, bool wrap = true)
    {
        var block = new TextBlock
        {
            Text = text,
            FontSize = size,
            TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
        };
        block.Bind(TextBlock.ForegroundProperty,
            new DynamicResourceExtension(secondary ? "GalleryTextSecondaryBrush" : "GalleryTextPrimaryBrush"));
        return block;
    }

    internal static TextBlock RichText(params Inline[] inlines)
    {
        var block = new TextBlock
        {
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap,
        };
        block.Bind(TextBlock.ForegroundProperty,
            new DynamicResourceExtension("GalleryTextPrimaryBrush"));
        block.Inlines!.AddRange(inlines);
        return block;
    }

    internal static global::Avalonia.Controls.Documents.Run Run(string text, bool bold = false, bool secondary = false)
    {
        var run = new global::Avalonia.Controls.Documents.Run(text);
        if (bold)
            run.FontWeight = FontWeight.SemiBold;
        if (secondary)
            run.Bind(global::Avalonia.Controls.Documents.Run.ForegroundProperty, new DynamicResourceExtension("GalleryTextSecondaryBrush"));
        return run;
    }

    internal static Border CodeBlock(string code)
    {
        var text = new TextBlock
        {
            Text = code,
            FontFamily = new FontFamily("Cascadia Mono,Consolas,monospace"),
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
        };
        text.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("GalleryTextPrimaryBrush"));
        var border = new Border
        {
            Padding = new Thickness(16, 12),
            CornerRadius = new CornerRadius(4),
            Child = text,
        };
        border.Bind(Border.BackgroundProperty,
            new DynamicResourceExtension("GalleryExampleBackgroundBrush"));
        border.Bind(Border.BorderBrushProperty,
            new DynamicResourceExtension("GalleryCardBorderBrush"));
        border.BorderThickness = new Thickness(1);
        return border;
    }

    internal static StackPanel Bullets(params string[] items)
    {
        var panel = new StackPanel { Spacing = 6, Margin = new Thickness(24, 0, 0, 0) };
        foreach (var item in items)
            panel.Children.Add(RichText(Run("\u2022  "), Run(item)));
        return panel;
    }

    internal static TextBlock SectionTitle(string title) => new()
    {
        Text = title,
        FontSize = 20,
        FontWeight = FontWeight.SemiBold,
        Margin = new Thickness(0, 24, 0, 8),
    };

    internal static Control CreateSearchResultsPage()
    {
        var text = new TextBlock
        {
            Text = "No results match your search.",
            FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI Variable Text"),
            FontSize = 28,
            FontWeight = FontWeight.SemiBold,
            Margin = new Thickness(24, 24, 24, 0),
            TextWrapping = TextWrapping.Wrap,
        };
        text.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("GalleryTextPrimaryBrush"));
        var scroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden,
            Content = text,
        };
        scroll.Bind(ScrollViewer.BackgroundProperty,
            new DynamicResourceExtension("GalleryContentBackgroundBrush"));
        return scroll;
    }


    internal static Control CreateSearchPage()
    {
        var title = Text("No results match your search.", 28, wrap: true);
        title.FontWeight = FontWeight.SemiBold;
        title.LineHeight = 36;
        var content = new StackPanel { Margin = new Thickness(24, 24, 24, 0), Children = { title } };
        var scroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden,
            Content = content,
        };
        scroll.Bind(ScrollViewer.BackgroundProperty, new DynamicResourceExtension("GalleryContentBackgroundBrush"));
        return scroll;
    }

    internal static Control CreateListBoxPage()
    {
        var list = new global::Avalonia.Controls.ListBox
        {
            Width = 200,
            SelectedIndex = 0,
        };
        foreach (var color in new[] { "Blue", "Green", "Red", "Yellow" })
            list.Items.Add(color);
        var output = Text("Selected color: Blue");
        list.SelectionChanged += (_, _) =>
            output.Text = $"Selected color: {(list.SelectedItem as string) ?? "None"}";
        var example = new GalleryControlExample
        {
            Header = "A simple ListBox",
            Sample = list,
            Output = output,
            Source = "<ListBox Width=\"200\" SelectedIndex=\"0\">\n  <x:String>Blue</x:String>\n  <x:String>Green</x:String>\n  <x:String>Red</x:String>\n  <x:String>Yellow</x:String>\n</ListBox>",
        };
        return GuidePage(
            "ListBox",
            "A control that presents an inline list of items.",
            example);
    }

    internal static Control CreateAnimatedVisualPlayerPage()
    {
        var player = new WinUI.Avalonia.Controls.AnimatedVisualPlayer
        {
            Width = 400,
            Height = 400,
            AutoPlay = true,
            IsLooping = true,
            Source = new WinUI.Avalonia.Controls.LottieVisualSource
            {
                Source = new Uri("avares://WinUI.Avalonia.Gallery/Assets/winui-loader.json"),
            },
        };
        var frame = new Border
        {
            Width = 400,
            Height = 400,
            Margin = new Thickness(0, 20),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Child = player,
        };
        frame.Bind(Border.BackgroundProperty, new DynamicResourceExtension("GalleryExampleBackgroundBrush"));
        frame.Bind(Border.BorderBrushProperty, new DynamicResourceExtension("GalleryCardBorderBrush"));

        var play = PlayerButton("\uE768", "Play");
        play.Click += (_, _) =>
        {
            player.PlaybackRate = 1;
            _ = player.PlayAsync(TimeSpan.Zero, player.Duration, false);
        };
        var pause = new ToggleButton
        {
            Height = 32,
            MinHeight = 0,
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            Content = new WinUI.Avalonia.Controls.FontIcon { Glyph = "\uE769", FontSize = 16 },
        };
        ToolTip.SetTip(pause, "Pause");
        pause.IsCheckedChanged += (_, _) =>
        {
            if (pause.IsChecked == true)
                player.Pause();
            else
                player.Resume();
        };
        var stop = PlayerButton("\uE71A", "Stop");
        stop.Click += (_, _) =>
        {
            pause.IsChecked = false;
            player.Stop();
        };
        var reverse = PlayerButton("\uE892", "Reverse");
        reverse.Click += (_, _) =>
        {
            pause.IsChecked = false;
            player.PlaybackRate = -1;
            _ = player.PlayAsync(player.Duration, TimeSpan.Zero, false);
        };
        var buttons = new Grid
        {
            Width = 400,
            ColumnDefinitions = new ColumnDefinitions("*,*,*,*"),
            ColumnSpacing = 8,
            Margin = new Thickness(0, 12, 0, 12),
        };
        buttons.Children.Add(play);
        Grid.SetColumn(pause, 1);
        buttons.Children.Add(pause);
        Grid.SetColumn(stop, 2);
        buttons.Children.Add(stop);
        Grid.SetColumn(reverse, 3);
        buttons.Children.Add(reverse);

        var copy = Text(
            "This AnimatedVisualPlayer plays a bundled Lottie animation using Skottie. Use the controls below to play, pause, stop or reverse it.",
            14,
            true);
        copy.MaxWidth = 720;
        copy.TextAlignment = TextAlignment.Center;
        copy.HorizontalAlignment = HorizontalAlignment.Center;
        var sample = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Children = { copy, frame, buttons },
        };
        var example = new GalleryControlExample
        {
            Header = "Playback of a Lottie animation.",
            Sample = sample,
            Source = """
                <winui:AnimatedVisualPlayer AutoPlay="True" IsLooping="True">
                  <winui:AnimatedVisualPlayer.Source>
                    <winui:LottieVisualSource Source="avares://WinUI.Avalonia.Gallery/Assets/winui-loader.json" />
                  </winui:AnimatedVisualPlayer.Source>
                </winui:AnimatedVisualPlayer>
                """,
        };
        return GuidePage(
            "AnimatedVisualPlayer",
            "An element to render and control playback of motion graphics.",
            example);
    }

    private static Button PlayerButton(string glyph, string tooltip)
    {
        var button = new Button
        {
            Height = 32,
            MinHeight = 0,
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            Content = new WinUI.Avalonia.Controls.FontIcon { Glyph = glyph, FontSize = 16 },
        };
        ToolTip.SetTip(button, tooltip);
        return button;
    }
}
