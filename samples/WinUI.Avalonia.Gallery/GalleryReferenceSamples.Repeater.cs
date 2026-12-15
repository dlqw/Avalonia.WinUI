using System;
using System.Linq;
using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.Gallery;

internal static partial class GalleryReferenceSamples
{
    private sealed record Swatch(string Name, string Hex);

    private static Control AnimatedRepeaterSample(TextBlock output)
    {
        Swatch[] colors =
        {
            new("Cobalt", "#005FB8"), new("Violet", "#744DA9"), new("Rose", "#B5295A"),
            new("Teal", "#006A6B"), new("Pine", "#107C41"), new("Indigo", "#3946A4"),
            new("Rust", "#A63A13"), new("Slate", "#465971"), new("Plum", "#803775"),
            new("Berry", "#9B2151"), new("Sea", "#00688A"), new("Moss", "#496721")
        };
        var viewport = new ScrollView { Height = 208 };
        var preview = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(6) };
        var label = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        var swatches = new ItemsRepeater
        {
            Layout = new UniformGridLayout { MinItemWidth = 128, MinItemHeight = 76, HorizontalSpacing = 8, VerticalSpacing = 8, ItemsStretch = UniformGridLayoutItemsStretch.Fill },
            ItemsSource = colors,
            ItemTemplate = new FuncDataTemplate<Swatch>((swatch, _) =>
            {
                var brush = new SolidColorBrush(Color.Parse(swatch.Hex));
                var button = new Button
                {
                    HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch,
                    Padding = new Thickness(2), HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    VerticalContentAlignment = VerticalAlignment.Stretch,
                    Content = new Border
                    {
                        Background = brush, CornerRadius = new CornerRadius(3),
                        Child = new TextBlock { Text = swatch.Name, Foreground = Brushes.White,
                            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                    }
                };
                global::Avalonia.Automation.AutomationProperties.SetName(button, swatch.Name);
                button.Click += (_, _) =>
                {
                    preview.Background = brush;
                    label.Text = output.Text = $"{swatch.Name}   {swatch.Hex}";
                    if (button.TranslatePoint(default, viewport) is { } p)
                        viewport.ScrollTo(0, viewport.VerticalOffset + p.Y - (viewport.Viewport.Height - button.Bounds.Height) / 2,
                            new ScrollingScrollOptions(ScrollingAnimationMode.Enabled));
                };
                return button;
            })
        };
        viewport.Content = swatches;
        var details = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { preview, label } };
        var next = new Button { Content = "Next row" };
        next.Click += (_, _) => viewport.ScrollTo(0, viewport.VerticalOffset >= viewport.ScrollableHeight - 1
            ? 0 : viewport.VerticalOffset + 84, new ScrollingScrollOptions(ScrollingAnimationMode.Enabled));
        return new StackPanel
        {
            MaxWidth = 536, Spacing = 12, Children =
            {
                viewport,
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Children = { next, details } }
            }
        };
    }

    private static Control FilteringRepeaterSample(TextBlock output)
    {
        string[] names = { "Autumn", "Carnival", "Bicycles", "Lake", "Marina", "Beach", "Fort",
            "Snow peaks", "Coast", "Mount Rainier", "Palm trees", "Sunset", "Valley" };
        var photos = names.Select((name, index) => Image(name, index + 1)).ToArray();
        var visible = new ObservableCollection<SampleImage>(photos);
        var search = new AutoSuggestBox { PlaceholderText = "Filter photos", MaxWidth = 224 };
        var sort = new Controls.ComboBox { ItemsSource = new[] { "Original order", "Name A to Z", "Name Z to A" },
            MinWidth = 148, SelectedIndex = 0 };
        var repeater = new ItemsRepeater
        {
            ItemsSource = visible,
            ItemTransitionProvider = new LinedFlowLayoutItemCollectionTransitionProvider(),
            Layout = new UniformGridLayout { MinItemWidth = 144, MinItemHeight = 126, HorizontalSpacing = 12, VerticalSpacing = 12, ItemsStretch = UniformGridLayoutItemsStretch.Fill },
            ItemTemplate = new FuncDataTemplate<SampleImage>((photo, _) => new StackPanel
            {
                Spacing = 5,
                Children =
                {
                    new Border { Height = 96, ClipToBounds = true, CornerRadius = new CornerRadius(5),
                        Child = new Image { Source = photo.Bitmap, Stretch = Stretch.UniformToFill } },
                    new TextBlock { Text = photo.Title, TextTrimming = TextTrimming.CharacterEllipsis }
                }
            })
        };
        var empty = new TextBlock { Text = "No matching photos", HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center };
        void Refresh()
        {
            var filter = search.Text?.Trim() ?? "";
            var matches = photos.Where(photo => photo.Title.Contains(filter, StringComparison.OrdinalIgnoreCase));
            var results = (sort.SelectedIndex switch
            {
                1 => matches.OrderBy(photo => photo.Title, StringComparer.OrdinalIgnoreCase),
                2 => matches.OrderByDescending(photo => photo.Title, StringComparer.OrdinalIgnoreCase),
                _ => matches
            }).ToArray();
            // Keep surviving items in the collection so a sort reports moves, not a reset.
            for (int i = visible.Count - 1; i >= 0; --i)
                if (!results.Contains(visible[i])) visible.RemoveAt(i);
            for (int i = 0; i < results.Length; ++i)
            {
                int old = visible.IndexOf(results[i]);
                if (old < 0) visible.Insert(i, results[i]);
                else if (old != i) visible.Move(old, i);
            }
            if (results.Length > 0 && repeater.IsLoaded) repeater.ScrollIntoView(0);
            empty.IsVisible = results.Length == 0;
            output.Text = $"{results.Length} of {photos.Length} photos";
        }
        search.SuggestionTextChanged += (_, _) => Refresh();
        sort.SelectionChanged += (_, _) => Refresh();
        Refresh();
        var controls = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12 };
        Grid.SetColumn(sort, 1);
        controls.Children.Add(search);
        controls.Children.Add(sort);
        return new StackPanel
        {
            MaxWidth = 528, Spacing = 14, Children =
            {
                controls,
                new Grid { Children = { new ItemsRepeaterScrollHost { Height = 272, Content = repeater }, empty } }
            }
        };
    }
}
