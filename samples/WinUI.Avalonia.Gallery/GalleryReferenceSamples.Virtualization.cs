using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using W = WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.Gallery;

internal static partial class GalleryReferenceSamples
{
    private static GalleryExampleSpec VirtualizedCollection(bool useGrid)
    {
        const int count = 100_000;
        W.ListView list = useGrid ? new W.GridView() : new W.ListView();
        list.ItemsSource = Enumerable.Range(0, count).ToArray();
        list.Height = useGrid ? 216 : 240;
        list.HorizontalAlignment = HorizontalAlignment.Stretch;
        list.SelectionMode = W.ListViewSelectionMode.Single;
        list.ItemTemplate = new FuncDataTemplate<int>((index, _) =>
        {
            var label = new TextBlock
            {
                Text = useGrid ? index.ToString("D5") : $"Record {index:D5}",
                HorizontalAlignment = useGrid ? HorizontalAlignment.Center : HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (!useGrid) return label;
            var color = new HslColor(1, (index * 7.0 + 193) % 360, .69, .67).ToRgb();
            return new StackPanel
            {
                Width = 68, Spacing = 5, VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    new Border { Height = 24, CornerRadius = new CornerRadius(4), Background = new SolidColorBrush(color) },
                    label
                }
            };
        });
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 13 };
        var cache = new CheckBox { Content = "Cache nearby items", IsChecked = true };
        void Refresh()
        {
            if (list.ItemsPanelRoot is not W.VirtualizingItemsPanel panel) return;
            var range = panel.FirstVisibleIndex < 0 ? "None" : $"{panel.FirstVisibleIndex:N0} to {panel.LastVisibleIndex:N0}";
            status.Text = $"Visible indexes   {range}     •     Active containers   {list.GetRealizedContainers().Count():N0} of {count:N0}";
        }
        list.ItemsPanel = new FuncTemplate<Panel?>(() =>
        {
            W.VirtualizingItemsPanel panel = useGrid
                ? new W.ItemsWrapGrid { Orientation = Orientation.Horizontal, ItemWidth = 88, ItemHeight = 72 }
                : new W.ItemsStackPanel();
            panel.CacheLength = cache.IsChecked == true ? 4 : 0;
            panel.PropertyChanged += (_, e) =>
            {
                if (e.Property == W.VirtualizingItemsPanel.FirstVisibleIndexProperty ||
                    e.Property == W.VirtualizingItemsPanel.LastVisibleIndexProperty ||
                    e.Property == W.VirtualizingItemsPanel.FirstCacheIndexProperty ||
                    e.Property == W.VirtualizingItemsPanel.LastCacheIndexProperty) Refresh();
            };
            return panel;
        });
        cache.IsCheckedChanged += (_, _) =>
        {
            if (list.ItemsPanelRoot is W.VirtualizingItemsPanel panel) panel.CacheLength = cache.IsChecked == true ? 4 : 0;
        };
        Button Jump(string name, int index)
        {
            var button = new Button { Content = name };
            button.Click += (_, _) =>
            {
                list.SelectedIndex = index;
                list.ScrollIntoView(index);
                Refresh();
            };
            return button;
        }
        var example = new StackPanel
        {
            Spacing = 12, MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Stretch,
            Children =
            {
                new WrapPanel
                {
                    ItemSpacing = 8, LineSpacing = 8,
                    Children = { Jump("First", 0), Jump("50,000", 50_000), Jump("Last", count - 1), cache }
                },
                list,
                status
            }
        };
        var control = useGrid ? "GridView" : "ListView";
        var definition = useGrid
            ? """<winui:ItemsWrapGrid Orientation="Horizontal" ItemWidth="88" ItemHeight="72" CacheLength="4" />"""
            : """<winui:ItemsStackPanel CacheLength="4" />""";
        return new GalleryExampleSpec($"Virtualization with 100,000 items in a {control}", example, Source: $$"""
            <winui:{{control}} Height="{{list.Height}}" ItemsSource="{Binding Records}">
              <winui:{{control}}.ItemsPanel>
                <ItemsPanelTemplate>
                  {{definition}}
                </ItemsPanelTemplate>
              </winui:{{control}}.ItemsPanel>
            </winui:{{control}}>
            """);
    }
}
