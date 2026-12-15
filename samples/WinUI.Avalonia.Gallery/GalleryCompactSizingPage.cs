using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using WinUI.Avalonia.Controls;
using WinTextBox = WinUI.Avalonia.Controls.TextBox;
using WinRadioButtons = WinUI.Avalonia.Controls.RadioButtons;

namespace WinUI.Avalonia.Gallery;

using ScrollViewer = global::Avalonia.Controls.ScrollViewer;

public sealed class GalleryCompactSizingPage : UserControl
{
    public GalleryCompactSizingPage()
    {
        var item = GalleryCatalog.Find("compactsizing")!;
        var content = new StackPanel
        {
            Margin = new Thickness(36, 24, 36, 36),
        };
        content.Children.Add(new GalleryPageHeader
        {
            Title = item.Title,
            Description = GalleryPageDescriptions.Get(item),
        });
        content.Children.Add(Intro());
        content.Children.Add(CreateExample());
        var scroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            AllowAutoHide = true,
            Content = content,
        };
        scroll.Bind(ScrollViewer.BackgroundProperty, new DynamicResourceExtension("GalleryContentBackgroundBrush"));
        Content = scroll;
    }

    private static Control Intro()
    {
        var panel = new StackPanel
        {
            Spacing = 4,
            Margin = new Thickness(0, 0, 0, 48),
        };
        panel.Children.Add(new TextBlock
        {
            Text = "Controls that support compact styling:",
            FontSize = 14,
            FontWeight = global::Avalonia.Media.FontWeight.SemiBold,
            Margin = new Thickness(0, 0, 0, 2),
        });
        panel.Children.Add(new TextBlock
        {
            Text = "\u2022 ListView\n\u2022 TextBox\n\u2022 PasswordBox\n\u2022 AutoSuggestBox\n\u2022 ComboBox\n\u2022 DatePicker\n\u2022 TimePicker\n\u2022 TreeView\n\u2022 NavigationView\n\u2022 MenuBar",
            FontSize = 14,
            LineHeight = 20,
        });
        return panel;
    }

    private static Control CreateExample()
    {
        var samplePanel = new StackPanel
        {
            Spacing = 10,
            Width = 480,
        };
        samplePanel.Children.Add(new TextBlock { Text = "Standard Size", FontSize = 14, FontWeight = global::Avalonia.Media.FontWeight.SemiBold, Margin = new Thickness(0, 0, 0, 6) });
        samplePanel.Children.Add(new WinTextBox { Header = "First Name", Width = 480 });
        samplePanel.Children.Add(new WinTextBox { Header = "Last Name", Width = 480 });
        samplePanel.Children.Add(new WinTextBox { Header = "Password", PasswordChar = '\u25CF', Width = 480 });
        samplePanel.Children.Add(new WinTextBox { Header = "Confirm Password", PasswordChar = '\u25CF', Width = 480 });

        var mode = new WinRadioButtons
        {
            SelectedIndex = 0,
            Width = 220,
        };
        mode.Items.Add("Standard");
        mode.Items.Add("Compact");
        mode.SelectionChanged += (_, _) => CompactSizing.SetIsCompact(samplePanel, mode.SelectedIndex == 1);

        var example = new GalleryControlExample
        {
            Header = "Compact Sizing for controls",
            Sample = samplePanel,
            Options = new StackPanel
            {
                Spacing = 8,
                Children =
                {
                    new TextBlock { Text = "Fluent Standard and Compact Sizing", FontSize = 14, TextWrapping = global::Avalonia.Media.TextWrapping.Wrap },
                    mode,
                },
            },
            OptionsWidth = 255,
            Source = "<StackPanel winui:CompactSizing.IsCompact=\"True\">\n  <TextBox Header=\"First Name\" />\n</StackPanel>",
        };
        return example;
    }
}
