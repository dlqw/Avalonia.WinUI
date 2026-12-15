using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.Gallery;

using ScrollViewer = global::Avalonia.Controls.ScrollViewer;

public sealed class GallerySelectorBarPage : UserControl
{
    private readonly Frame _frame;
    private readonly SelectorBar _frameSelector;

    public GallerySelectorBarPage()
    {
        var header = new GalleryPageHeader
        {
            Title = "SelectorBar",
            Description = GalleryPageDescriptions.Get(GalleryCatalog.Find("selectorbar")!),
            DescriptionMargin = new Thickness(0, 4, 72, 16),
        };

        var basic = new SelectorBar { SelectedIndex = 0 };
        basic.Items.Add(new SelectorBarItem { Text = "Recent", Icon = Symbol.Clock });
        basic.Items.Add(new SelectorBarItem { Text = "Shared", Icon = Symbol.Share });
        basic.Items.Add(new SelectorBarItem { Text = "Favorites", Icon = Symbol.Favorite });

        var basicExample = new GalleryControlExample
        {
            Header = "A Basic SelectorBar",
            Sample = basic,
            Source = "<winui:SelectorBar SelectedIndex=\"0\">\n  <winui:SelectorBarItem Text=\"Recent\" Icon=\"Clock\" />\n  <winui:SelectorBarItem Text=\"Shared\" Icon=\"Share\" />\n  <winui:SelectorBarItem Text=\"Favorites\" Icon=\"Favorite\" />\n</winui:SelectorBar>",
        };

        _frame = new Frame
        {
            IsNavigationStackEnabled = false,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        _frameSelector = new SelectorBar();
        for (var index = 1; index <= 5; index++)
            _frameSelector.Items.Add(new SelectorBarItem { Text = $"Page{index}" });
        _frameSelector.SelectedIndex = 0;
        _frameSelector.SelectionChanged += OnFrameSelectionChanged;

        var framePanel = new StackPanel { Spacing = 12, Width = 760 };
        framePanel.Children.Add(_frameSelector);
        framePanel.Children.Add(_frame);

        var frameExample = new GalleryControlExample
        {
            Header = "SelectorBar with Frame Slide Transitions",
            Sample = framePanel,
            Source = "<winui:SelectorBar SelectionChanged=\"SelectorBar_SelectionChanged\">\n  <winui:SelectorBarItem Text=\"Page1\" IsSelected=\"True\" />\n  <winui:SelectorBarItem Text=\"Page2\" />\n</winui:SelectorBar>\n<winui:Frame x:Name=\"ContentFrame\" IsNavigationStackEnabled=\"False\" />",
        };

        var colorSelector = new SelectorBar { SelectedIndex = 0 };
        colorSelector.Items.Add(new SelectorBarItem { Text = "Pink" });
        colorSelector.Items.Add(new SelectorBarItem { Text = "Plum" });
        colorSelector.Items.Add(new SelectorBarItem { Text = "Powder Blue" });
        var colors = new ItemsControl
        {
            ItemsPanel = new global::Avalonia.Controls.Templates.FuncTemplate<Panel?>(() => new WrapPanel()),
            Margin = new Thickness(0, 12, 0, 0),
        };
        void UpdateColors()
        {
            var color = colorSelector.SelectedIndex switch
            {
                1 => Color.Parse("#8764B8"),
                2 => Color.Parse("#B8D8F0"),
                _ => Color.Parse("#E8A0BF"),
            };
            var count = colorSelector.SelectedIndex switch { 1 => 7, 2 => 4, _ => 5 };
            var items = new List<Border>();
            for (var index = 0; index < count; index++)
            {
                items.Add(new Border
                {
                    Width = 96,
                    Height = 96,
                    Margin = new Thickness(0, 0, 8, 8),
                    CornerRadius = new CornerRadius(4),
                    Background = new SolidColorBrush(color),
                });
            }
            colors.ItemsSource = items;
        }
        colorSelector.SelectionChanged += (_, _) => UpdateColors();
        UpdateColors();
        var collectionsPanel = new StackPanel
        {
            Spacing = 0,
            Children = { WrapSelector(colorSelector), colors },
        };
        var collectionsExample = new GalleryControlExample
        {
            Header = "SelectorBar Displaying Different Collections Using ItemsView",
            Sample = collectionsPanel,
            Source = "<winui:SelectorBar>\n  <winui:SelectorBarItem Text=\"Pink\" IsSelected=\"True\" />\n  <winui:SelectorBarItem Text=\"Plum\" />\n  <winui:SelectorBarItem Text=\"Powder Blue\" />\n</winui:SelectorBar>",
        };

        var content = new StackPanel
        {
            Margin = new Thickness(36, 24, 36, 36),
            Children = { header, basicExample, frameExample, collectionsExample },
        };

        var scroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            AllowAutoHide = true,
            Content = content,
        };
        scroll.Bind(ScrollViewer.BackgroundProperty,
            new DynamicResourceExtension("GalleryContentBackgroundBrush"));
        Content = scroll;

        _frame.Navigate(GalleryTilePage.Create(0), new SlideNavigationTransitionInfo
        {
            Effect = SlideNavigationTransitionEffect.FromRight,
        });
    }

    private static ScrollViewer WrapSelector(Control selector) => new()
    {
        Content = selector,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
        VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
        HorizontalAlignment = HorizontalAlignment.Stretch,
    };

    private void OnFrameSelectionChanged(object? sender, SelectorBarSelectionChangedEventArgs e)
    {
        var index = Math.Max(0, _frameSelector.SelectedIndex);
        _frame.Navigate(GalleryTilePage.Create(index), new SlideNavigationTransitionInfo
        {
            Effect = SlideNavigationTransitionEffect.FromRight,
        });
    }
}
