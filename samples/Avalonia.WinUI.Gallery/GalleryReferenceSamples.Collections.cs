using TreeViewItem = Avalonia.Controls.TreeViewItem;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Platform;
using Avalonia.WinUI.Controls;
using WinNumberBox = Avalonia.WinUI.Controls.NumberBox;
using WinComboBox = Avalonia.WinUI.Controls.ComboBox;
using WinListView = Avalonia.WinUI.Controls.ListView;
using WinListViewItem = Avalonia.WinUI.Controls.ListViewItem;
using WinGridView = Avalonia.WinUI.Controls.GridView;
using WinFlipView = Avalonia.WinUI.Controls.FlipView;
using WinItemsRepeater = Avalonia.WinUI.Controls.ItemsRepeater;
using WinItemsView = Avalonia.WinUI.Controls.ItemsView;
using WinTreeView = Avalonia.WinUI.Controls.TreeView;
using WinCheckBox = global::Avalonia.Controls.CheckBox;
using WinRadioButtons = Avalonia.WinUI.Controls.RadioButtons;

namespace Avalonia.WinUI.Gallery;

using ScrollViewer = global::Avalonia.Controls.ScrollViewer;

internal static partial class GalleryReferenceSamples
{
    private const string AssetRoot = "avares://Avalonia.WinUI.Gallery/Assets/";
    private static readonly string[] People =
    {
        "Kendall Collins", "Henry Ross", "Vance DeLeon", "Victoria Burke", "Amber Rodriguez",
        "Amari Rivera", "Jessie Irwin", "Quinn Campbell", "Olivia Wilson", "Ana Bowman",
    };

    private static IReadOnlyList<GalleryExampleSpec>? Collections(string id) => id switch
    {
        "flipview" => FlipViewPage(),
        "gridview" => GridViewPage(),
        "itemsrepeater" => ItemsRepeaterPage(),
        "itemsview" => ItemsViewPage(),
        "listview" => ListViewPage(),
        "treeview" => TreeViewPage(),
        _ => null,
    };

    private sealed class SampleImage
    {
        public required string Title { get; init; }
        public required string File { get; init; }
        public Bitmap? Bitmap { get; init; }
    }

    private static SampleImage Image(string title, int index) => new()
    {
        Title = title,
        File = $"Landscape/LandscapeImage{index}.jpg",
        Bitmap = LoadBitmap($"Landscape/LandscapeImage{index}.jpg"),
    };

    private static Bitmap LoadBitmap(string relativePath) =>
        new(AssetLoader.Open(new Uri(AssetRoot + relativePath)));

    private static Bitmap Cliff => LoadBitmap("cliff.jpg");

    private static Image ImageControl(Bitmap bitmap, double width, double height, Stretch stretch = Stretch.UniformToFill) =>
        new()
        {
            Source = bitmap,
            Width = width,
            Height = height,
            Stretch = stretch,
        };

    private static IReadOnlyList<GalleryExampleSpec> FlipViewPage()
    {
        var simple = new WinFlipView
        {
            Width = 400,
            Height = 266,
            ShowNavigationButtons = true,
            SelectedIndex = 0,
        };
        simple.Items.Add(ImageControl(Cliff, 400, 266, Stretch.UniformToFill));
        simple.Items.Add(ImageControl(LoadBitmap("Landscape/LandscapeImage1.jpg"), 400, 266));
        simple.Items.Add(ImageControl(LoadBitmap("Landscape/LandscapeImage2.jpg"), 400, 266));

        var bound = new WinFlipView
        {
            Width = 400,
            Height = 266,
            ShowNavigationButtons = true,
            ItemsSource = new[] { "Item 1", "Item 2", "Item 3" },
            ItemTemplate = new FuncDataTemplate<string>((item, _) => new Border
            {
                Width = 400,
                Height = 266,
                Background = Brushes.Transparent,
                Child = new TextBlock
                {
                    Text = item, Foreground = Brushes.White,
                    FontSize = 32,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            }),
        };

        var vertical = new WinFlipView
        {
            Width = 260,
            Height = 220,
            Orientation = Orientation.Vertical,
            ShowNavigationButtons = true,
        };
        vertical.Items.Add(new Border
        {
            Background = new SolidColorBrush(Color.Parse("#00B7C3")),
            Child = new TextBlock { Text = "Item 1", Foreground = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        });
        vertical.Items.Add(new Border
        {
            Background = new SolidColorBrush(Color.Parse("#8764B8")),
            Child = new TextBlock { Text = "Item 2", Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        });
        vertical.Items.Add(new Border
        {
            Background = new SolidColorBrush(Color.Parse("#E3008C")),
            Child = new TextBlock { Text = "Item 3", Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        });

        return new[]
        {
            new GalleryExampleSpec("A simple FlipView with items declared inline.", simple, Source: "<FlipView Width=\"400\" Height=\"266\">\n  <Image Source=\"cliff.jpg\" />\n  ...\n</FlipView>"),
            new GalleryExampleSpec("A FlipView showing bound data with a data template.", bound, Source: "<FlipView ItemsSource=\"{x:Bind Items}\">\n  <FlipView.ItemTemplate>\n    <DataTemplate>...</DataTemplate>\n  </FlipView.ItemTemplate>\n</FlipView>"),
            new GalleryExampleSpec("Vertical FlipView", vertical, Source: "<FlipView Orientation=\"Vertical\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> GridViewPage()
    {
        var images = new[]
        {
            new SampleImage { Title = "Cliff", File = "cliff.jpg", Bitmap = LoadBitmap("cliff.jpg") },
            new SampleImage { Title = "Grapes", File = "grapes.jpg", Bitmap = LoadBitmap("grapes.jpg") },
            new SampleImage { Title = "Rainier", File = "rainier.jpg", Bitmap = LoadBitmap("rainier.jpg") },
            new SampleImage { Title = "Sunset", File = "sunset.jpg", Bitmap = LoadBitmap("sunset.jpg") },
            new SampleImage { Title = "Valley", File = "valley.jpg", Bitmap = LoadBitmap("valley.jpg") },
        };
        var basic = new WinGridView
        {
            Width = 657,
            Height = 280,
            HorizontalAlignment = HorizontalAlignment.Left,
            ItemsSource = images,
            ItemsPanel = new FuncTemplate<Panel?>(() => new ItemsWrapGrid
            {
                Orientation = Orientation.Horizontal,
            }),
            ItemTemplate = new FuncDataTemplate<SampleImage>((item, _) => item.Bitmap is null
                ? new Border()
                : ImageControl(item.Bitmap, 190, 130)),
        };
        var output = OutputText("You have selected 0 item(s).");
        basic.SelectionChanged += (_, _) => output.Text = $"You have selected {basic.SelectedItems?.Count ?? 0} item(s).";

        var layoutGrid = new WinGridView
        {
            Width = 640,
            Height = 380,
            ItemsSource = images,
            ItemTemplate = basic.ItemTemplate,
        };
        var columnCount = new WinNumberBox { Minimum = 2, Maximum = 6, Value = 3, Header = "MaximumRowsOrColumns", Width = 250 };
        var itemWidth = new WinNumberBox { Minimum = 80, Maximum = 240, Value = 150, Header = "MinItemWidth", Width = 250 };
        var itemHeight = new WinNumberBox { Minimum = 60, Maximum = 180, Value = 100, Header = "MinItemHeight", Width = 250 };
        var apply = new Button { Content = "Apply layout", HorizontalAlignment = HorizontalAlignment.Stretch };
        void ApplyGridLayout()
        {
            layoutGrid.ItemTemplate = new FuncDataTemplate<SampleImage>((item, _) =>
                ImageControl(item.Bitmap!, Math.Max(1, itemWidth.Value - 4), Math.Max(1, itemHeight.Value - 4)));
            layoutGrid.ItemsPanel = new FuncTemplate<Panel?>(() => new ItemsWrapGrid
            {
                Orientation = Orientation.Horizontal,
                MaximumRowsOrColumns = (int)columnCount.Value,
                ItemWidth = itemWidth.Value,
                ItemHeight = itemHeight.Value,
            });
        }
        ApplyGridLayout();
        apply.Click += (_, _) => ApplyGridLayout();

        var contentGrid = new WinGridView
        {
            Width = 500, Height = 356, CanDragItems = true, AllowDrop = true, IsItemClickEnabled = true,
            ItemsSource = new ObservableCollection<SampleImage>(images)
        };
        var contentOutput = OutputText("Select a photo or change its template.");
        contentGrid.ItemClick += (_, args) => contentOutput.Text = $"Clicked {((SampleImage)args.ClickedItem!).Title}.";
        contentGrid.DragItemsStarting += (_, args) => contentOutput.Text = $"Dragging {args.Items.Count} item(s).";
        contentGrid.DragItemsCompleted += (_, args) => contentOutput.Text = args.Reordered
            ? "New order: " + string.Join(", ", contentGrid.Items.OfType<SampleImage>().Select(x => x.Title))
            : "Drag ended without moving the photos.";
        contentGrid.SelectionChanged += (_, _) => contentOutput.Text = $"Selected {contentGrid.SelectedItems?.Count ?? 0} photo(s).";
        var templateOptions = new WinRadioButtons { Header = "Item Template", SelectedIndex = 0, Width = 161 };
        foreach (var option in new[] { "Image", "Image and Text", "Icon and Text", "Text", "Image Overlay" })
            templateOptions.Items.Add(option);
        var itemClick = new CheckBox { Content = "Is Item Click Enabled", IsChecked = true };
        var canDrag = new CheckBox { Content = "Can Drag Items", IsChecked = true };
        var canReorder = new CheckBox { Content = "Can Reorder Items", IsChecked = false };
        var allowDrop = new CheckBox { Content = "Allow Drop", IsChecked = true };
        var selectionMode = new WinComboBox { Header = "Selection Mode" };
        selectionMode.Items.Add("Single");
        selectionMode.Items.Add("Multiple");
        selectionMode.Items.Add("Extended");
        selectionMode.Items.Add("None");
        selectionMode.SelectedIndex = 0;
        void ApplyPhotoTemplate()
        {
            int index = templateOptions.SelectedIndex;
            contentGrid.ItemTemplate = new FuncDataTemplate<SampleImage>((item, _) =>
            {
                var label = new TextBlock
                {
                    Text = item.Title, VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                var icon = new FontIcon { Glyph = "\uE91B", FontSize = 28, HorizontalAlignment = HorizontalAlignment.Center };
                var image = ImageControl(item.Bitmap!, 164, index == 1 ? 76 : 108);
                return new Border
                {
                    Width = 164, Height = 108, ClipToBounds = true, CornerRadius = new CornerRadius(4),
                    Child = index switch
                    {
                        1 => new StackPanel { Spacing = 6, Children = { image, label } },
                        2 => new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 10, Children = { icon, label } },
                        3 => label,
                        4 => new Panel
                        {
                            Children =
                            {
                                image,
                                new Border
                                {
                                    Background = Brush.Parse("#B3000000"), VerticalAlignment = VerticalAlignment.Bottom,
                                    Padding = new Thickness(8, 5),
                                    Child = new TextBlock { Text = item.Title, Foreground = Brushes.White }
                                }
                            }
                        },
                        _ => image
                    }
                };
            });
        }
        ApplyPhotoTemplate();
        templateOptions.SelectionChanged += (_, _) => ApplyPhotoTemplate();
        itemClick.IsCheckedChanged += (_, _) => contentGrid.IsItemClickEnabled = itemClick.IsChecked == true;
        canDrag.IsCheckedChanged += (_, _) => contentGrid.CanDragItems = canDrag.IsChecked == true;
        canReorder.IsCheckedChanged += (_, _) => contentGrid.CanReorderItems = canReorder.IsChecked == true;
        allowDrop.IsCheckedChanged += (_, _) => contentGrid.AllowDrop = allowDrop.IsChecked == true;
        selectionMode.SelectionChanged += (_, _) => contentGrid.SelectionMode = selectionMode.SelectedIndex switch
        {
            1 => ListViewSelectionMode.Multiple,
            2 => ListViewSelectionMode.Extended,
            3 => ListViewSelectionMode.None,
            _ => ListViewSelectionMode.Single
        };
        var contentOptions = new StackPanel
        {
            Spacing = 6,
            Width = 161,
            Children =
            {
                templateOptions,
                new TextBlock { Text = "Properties", FontSize = 14, Margin = new Thickness(0, 8, 0, 0) },
                new TextBlock { Text = "Enable both Allow Drop and Can Reorder Items to move photos.", FontSize = 13, TextWrapping = TextWrapping.Wrap, MaxWidth = 150 },
                new TextBlock { Text = "Enable Can Drag Items to report drag events.", FontSize = 13, TextWrapping = TextWrapping.Wrap, MaxWidth = 150 },
                itemClick,
                canDrag,
                canReorder,
                allowDrop,
                selectionMode,
            },
        };

        return new[]
        {
            new GalleryExampleSpec(
                "Basic GridView with Simple DataTemplate",
                new StackPanel { Children = { T("This is a basic GridView that has the full source code below. Other samples on this page display only the additional markup needed to customize the specific GridView."), basic } },
                Output: output, OutputBelow: true,
                Source: "<GridView x:Name=\"BasicGridView\" ItemsSource=\"{x:Bind Items}\">\n  <GridView.ItemTemplate>\n    <DataTemplate><Image Source=\"{x:Bind Image}\" /></DataTemplate>\n  </GridView.ItemTemplate>\n</GridView>"),
            new GalleryExampleSpec(
                "GridView with Layout Customization",
                layoutGrid,
                Options: new StackPanel { Spacing = 8, Width = 250, Children = { columnCount, itemWidth, itemHeight, apply } },
                Source: "<GridView ItemsPanel=\"{StaticResource GridViewItemsPanel}\" />"),
            new GalleryExampleSpec(
                "Content inside of a GridView.",
                contentGrid,
                Options: contentOptions, OptionsWidth: 216, Output: contentOutput, OutputBelow: true,
                Source: "<GridView.ItemTemplate>\n  <DataTemplate>\n    <StackPanel>...</StackPanel>\n  </DataTemplate>\n</GridView.ItemTemplate>"),
            VirtualizedCollection(true),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> ItemsRepeaterPage()
    {
        var items = new ObservableCollection<int> { 0, 1, 2 };
        var basic = new WinItemsRepeater
        {
            Layout = new StackLayout { Spacing = 8 },
            MinWidth = 356,
            ItemTemplate = new FuncDataTemplate<int>((index, _) =>
            {
                var fill = new Border
                {
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Width = index switch { 0 => 99, 1 => 25, _ => 70 },
                };
                fill.Bind(Border.BackgroundProperty, new DynamicResourceExtension("AccentFillColorDefaultBrush"));
                var track = new Grid { Height = 24, MinWidth = 112, Children = { fill } };
                track.Bind(Grid.BackgroundProperty, new DynamicResourceExtension("ControlStrongFillColorDefaultBrush"));
                return track;
            }),
        };
        basic.ItemsSource = items;
        var output = OutputText("3 items, StackLayout - Vertical");
        var layout = new WinRadioButtons { Header = "Layout", SelectedIndex = 0 };
        layout.Items.Add("StackLayout - Vertical");
        layout.Items.Add("StackLayout - Horizontal");
        layout.Items.Add("Uniform grid");
        layout.SelectionChanged += (_, _) =>
        {
            var name = layout.SelectedIndex switch
            {
                1 => "StackLayout - Horizontal",
                2 => "Uniform grid",
                _ => "StackLayout - Vertical",
            };
            basic.Layout = layout.SelectedIndex switch
            {
                1 => new StackLayout { Orientation = Orientation.Horizontal, Spacing = 8 },
                2 => new UniformGridLayout { MinItemWidth = 120, MinItemHeight = 28, ItemsStretch = UniformGridLayoutItemsStretch.Fill, HorizontalSpacing = 8, VerticalSpacing = 8 },
                _ => new StackLayout { Spacing = 8 },
            };
            output.Text = $"{basic.ItemCount} items, {name}";
        };
        var add = new Button { Content = "Add Item", Width = 154, HorizontalAlignment = HorizontalAlignment.Left };
        add.Click += (_, _) =>
        {
            items.Add(items.Count);
            output.Text = $"{items.Count} items, {LayoutName(basic.Layout)}";
        };
        var remove = new Button { Content = "Remove Item", Width = 154, HorizontalAlignment = HorizontalAlignment.Left };
        remove.Click += (_, _) =>
        {
            if (items.Count > 0)
                items.RemoveAt(items.Count - 1);
            output.Text = $"{items.Count} items, {LayoutName(basic.Layout)}";
        };
        var basicOptions = new StackPanel { Spacing = 8, Children = { add, remove, layout } };

        var virtualItems = Enumerable.Range(0, 100).ToArray();
        var virtualizing = new WinItemsRepeater
        {
            Layout = new UniformGridLayout { MinItemWidth = 120, MinItemHeight = 120, HorizontalSpacing = 8, VerticalSpacing = 8, ItemsStretch = UniformGridLayoutItemsStretch.Fill },
            ItemsSource = virtualItems,
            ItemTemplate = new FuncDataTemplate<int>((index, _) =>
            {
                var accent = index % 2 == 1;
                var border = new Border
                {
                    CornerRadius = new CornerRadius(4),
                    Child = new TextBlock
                    {
                        Text = index.ToString(),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                    },
                };
                border.Bind(Border.BackgroundProperty, new DynamicResourceExtension(accent
                    ? "AccentFillColorDefaultBrush" : "ControlFillColorDefaultBrush"));
                if (accent)
                    border.Child.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("TextOnAccentFillColorPrimaryBrush"));
                return border;
            }),
        };
        var virtualLayout = new WinRadioButtons { Header = "Layout" };
        virtualLayout.Items.Add("Uniform grid");
        virtualLayout.Items.Add("Square tiles");
        virtualLayout.SelectedIndex = 1;
        virtualLayout.SelectionChanged += (_, _) =>
        {
            virtualizing.Layout = virtualLayout.SelectedIndex == 0
                ? new UniformGridLayout { MinItemWidth = 260, MinItemHeight = 48, HorizontalSpacing = 4, VerticalSpacing = 4, ItemsStretch = UniformGridLayoutItemsStretch.Fill }
                : new UniformGridLayout { MinItemWidth = 120, MinItemHeight = 120, HorizontalSpacing = 8, VerticalSpacing = 8, ItemsStretch = UniformGridLayoutItemsStretch.Fill };
        };
        var host = new ItemsRepeaterScrollHost { MaxWidth = 640, Height = 240, Content = virtualizing };
        var anchorChoice = new WinComboBox
        {
            Header = "Scroll anchor", HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = new[] { "Top left", "Center", "Bottom right" }, SelectedIndex = 0
        };
        anchorChoice.SelectionChanged += (_, _) =>
        {
            if (anchorChoice.SelectedIndex >= 0)
                host.VerticalAnchorRatio = host.HorizontalAnchorRatio = anchorChoice.SelectedIndex * .5;
        };
        var stats = OutputText($"{virtualItems.Length} items");
        var virtualOptions = new StackPanel { Width = 188, Spacing = 12, Children = { virtualLayout, anchorChoice } };
        bool scheduled = false;
        void ReportAfterLayout()
        {
            if (scheduled) return;
            scheduled = true;
            global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                scheduled = false;
                var count = virtualizing.GetRealizedContainers().Count();
                var anchor = host.CurrentAnchor == null ? -1 : virtualizing.GetElementIndex(host.CurrentAnchor);
                var suffix = anchor < 0 ? string.Empty : $"   ·   Anchor index {anchor}";
                stats.Text = $"{virtualizing.ItemCount} items   ·   {count} realized{suffix}";
            }, global::Avalonia.Threading.DispatcherPriority.Loaded);
        }
        host.PropertyChanged += (_, e) =>
        {
            if (e.Property == ItemsRepeaterScrollHost.CurrentAnchorProperty) ReportAfterLayout();
        };
        virtualizing.ElementPrepared += (_, _) => ReportAfterLayout();
        virtualizing.ElementClearing += (_, _) => ReportAfterLayout();
        var selection = OutputText("Select a swatch to inspect its color.");
        var results = OutputText();

        var mixed = new WinItemsRepeater
        {
            MaxWidth = 600,
            Layout = new StackLayout { Spacing = 8 },
            ItemsSource = new object[]
            {
                7, 42, 101,
                "Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua.",
                "Ut enim ad minim veniam, quis nostrud exercitation ullamco laboris nisi ut aliquip ex ea commodo consequat.",
                3, "Duis aute irure dolor in reprehenderit in voluptate velit esse cillum dolore eu fugiat nulla pariatur.",
            },
            ItemTemplate = new FuncDataTemplate<object>((item, _) => item is int number
                ? new Border
                {
                    Width = 300, Height = 32, Padding = new Thickness(12, 0),
                    HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(4),
                    Background = new SolidColorBrush(Color.Parse("#4CC2FF")),
                    Child = new TextBlock { Text = number.ToString(), Foreground = Brushes.Black, VerticalAlignment = VerticalAlignment.Center },
                }
                : new TextBlock { Text = item?.ToString(), TextWrapping = TextWrapping.Wrap }),
        };

        return new[]
        {
            new GalleryExampleSpec("Basic, non-interactive items laid out by ItemsRepeater",
                new ScrollViewer { Content = basic, MaxHeight = 280, HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto }, Output: output, Options: basicOptions, OutputBelow: true, OutputBelowSpanAll: true, OptionsWidth: 310, Source: "<ItemsRepeater ItemsSource=\"{x:Bind Items}\">\n  <ItemsRepeater.Layout>\n    <StackLayout Spacing=\"8\" />\n  </ItemsRepeater.Layout>\n</ItemsRepeater>"),
            new GalleryExampleSpec("Virtualizing, scrollable list of items laid out by ItemsRepeater", host, Output: stats, Options: virtualOptions, OutputBelow: true, OutputBelowSpanAll: true, StretchSample: true,
                Source: "<winui:ItemsRepeaterScrollHost Height=\"240\" VerticalAnchorRatio=\"0.5\">\n  <winui:ScrollViewer>\n    <winui:ItemsRepeater ItemsSource=\"{Binding Items}\" />\n  </winui:ScrollViewer>\n</winui:ItemsRepeaterScrollHost>"),
            new GalleryExampleSpec("ItemsRepeater with mixed-type collection", mixed, Output: OutputText("4 integer items, 3 string items"), OutputBelow: true, OutputBelowSpanAll: true, Source: "<ItemsRepeater ItemsSource=\"{x:Bind MixedItems}\">\n  <ItemsRepeater.ItemTemplate>\n    <DataTemplateSelector>...</DataTemplateSelector>\n  </ItemsRepeater.ItemTemplate>\n</ItemsRepeater>"),
            NestedRepeaterSample(),
            new GalleryExampleSpec("Animated Scrolling and Content Display", AnimatedRepeaterSample(selection), Output: selection, OutputBelow: true, OutputBelowSpanAll: true, Source: "<winui:ScrollView Height=\"208\">\n  <winui:ItemsRepeater ItemsSource=\"{Binding Swatches}\" ItemTemplate=\"{StaticResource ColorButton}\" />\n</winui:ScrollView>"),
            new GalleryExampleSpec("Virtualized, Content-Heavy Layout with Filtering and Sorting", FilteringRepeaterSample(results), Output: results, OutputBelow: true, OutputBelowSpanAll: true, Source: "<winui:ItemsRepeaterScrollHost Height=\"272\">\n  <winui:ItemsRepeater ItemsSource=\"{Binding FilteredPhotos}\" ItemTemplate=\"{StaticResource PhotoTile}\">\n    <winui:ItemsRepeater.ItemTransitionProvider>\n      <winui:LinedFlowLayoutItemCollectionTransitionProvider />\n    </winui:ItemsRepeater.ItemTransitionProvider>\n    <winui:ItemsRepeater.Layout>\n      <winui:UniformGridLayout MinItemWidth=\"144\" MinItemHeight=\"126\" />\n    </winui:ItemsRepeater.Layout>\n  </winui:ItemsRepeater>\n</winui:ItemsRepeaterScrollHost>"),
        };
    }

    private static string LayoutName(Controls.Layout? layout) => layout switch
    {
        StackLayout { Orientation: Orientation.Horizontal } => "StackLayout - Horizontal",
        UniformGridLayout => "Uniform grid",
        _ => "StackLayout - Vertical",
    };

    private static IReadOnlyList<GalleryExampleSpec> ItemsViewPage()
    {
        var images = Enumerable.Range(1, 5).Select(i => Image($"Item {i}", i)).ToArray();
        var basic = new WinItemsView
        {
            Width = 240,
            Height = 500,
            HorizontalAlignment = HorizontalAlignment.Left,
            ItemsSource = images,
            IsItemInvokedEnabled = true,
            ItemTemplate = new FuncDataTemplate<SampleImage>((item, _) => item.Bitmap is null
                ? new Border()
                : new Border
                {
                    Width = 200,
                    Height = 140,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    CornerRadius = new CornerRadius(4),
                    ClipToBounds = true,
                    Child = ImageControl(item.Bitmap, 200, 140),
                }),
        };
        var basicOutput = OutputText("No item invoked");
        basic.ItemInvoked += (_, e) => basicOutput.Text = $"Invoked {((SampleImage)e.InvokedItem!).Title}";

        var layouts = new WinItemsView
        {
            Width = 620,
            Height = 300,
            HorizontalAlignment = HorizontalAlignment.Left,
            ItemsSource = images,
            ItemTemplate = basic.ItemTemplate,
            Layout = new StackLayout(),
        };
        var layoutOptions = new WinRadioButtons { Header = "Layout", SelectedIndex = 0 };
        layoutOptions.Items.Add("StackLayout");
        layoutOptions.Items.Add("UniformGridLayout");
        layoutOptions.Items.Add("LinedFlowLayout");
        layoutOptions.SelectionChanged += (_, _) =>
        {
            layouts.Layout = layoutOptions.SelectedIndex switch
            {
                1 => new UniformGridLayout { MinItemWidth = 160, MinItemHeight = 110, ItemsStretch = UniformGridLayoutItemsStretch.Fill, HorizontalSpacing = 8, VerticalSpacing = 8 },
                2 => new LinedFlowLayout { MinItemWidth = 160, MinItemHeight = 110 },
                _ => new StackLayout(),
            };
        };

        var selection = new WinItemsView
        {
            Width = 500,
            Height = 300,
            HorizontalAlignment = HorizontalAlignment.Left,
            IsItemInvokedEnabled = true,
            ItemsSource = Enumerable.Range(1, 6).Select(i => $"Item {i}").ToArray(),
            ItemTemplate = new FuncDataTemplate<string>((name, _) => new Border
            {
                Width = 150,
                Height = 60,
                Background = Brushes.Transparent,
                Child = new TextBlock { Text = name, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            }),
            SelectionMode = ListViewSelectionMode.Single,
        };
        var selectionOutput = OutputText("You have selected 0 item(s).");
        selection.ItemInvoked += (_, e) => selectionOutput.Text = $"Invoked {e.InvokedItem}.  Selected {selection.SelectedItems?.Count ?? 0}.";
        selection.SelectionChanged += (_, _) => selectionOutput.Text = $"You have selected {selection.SelectedItems?.Count ?? 0} item(s).";
        var selectionOptions = new WinRadioButtons { Header = "Selection mode", SelectedIndex = 1 };
        foreach (var mode in new[] { "None", "Single", "Multiple", "Extended" })
            selectionOptions.Items.Add(mode);
        selectionOptions.SelectionChanged += (_, _) =>
            selection.SelectionMode = selectionOptions.SelectedIndex switch
            {
                0 => ListViewSelectionMode.None,
                2 => ListViewSelectionMode.Multiple,
                3 => ListViewSelectionMode.Extended,
                _ => ListViewSelectionMode.Single,
            };

        return new[]
        {
            new GalleryExampleSpec("Basic ItemsView", new StackPanel { Spacing = 8, Children = { T("This is a basic ItemsView which uses its default StackLayout layout and a simple ItemTemplate. Hit the Enter key, double-click or double-tap an item to invoke it.", secondary: true), basic, basicOutput } }, Source: "<ItemsView ItemsSource=\"{x:Bind Items}\" />"),
            new GalleryExampleSpec("ItemsView with swappable layouts", layouts, Options: new StackPanel { Children = { layoutOptions } }, Source: "<ItemsView Layout=\"{x:Bind Layout}\" />"),
            new GalleryExampleSpec("ItemsView item invocation and selection", selection, Output: selectionOutput, Options: new StackPanel { Children = { selectionOptions } }, Source: "<ItemsView SelectionMode=\"Single\" IsItemInvokedEnabled=\"True\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> ListViewPage()
    {
        var basicList = CreatePeopleList();
        var basicBorder = new Border
        {
            Width = 350,
            Height = 400,
            HorizontalAlignment = HorizontalAlignment.Left,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Child = basicList,
        };
        basicBorder.Bind(Border.BorderBrushProperty, new DynamicResourceExtension("ControlStrokeColorDefaultBrush"));

        var selection = CreatePeopleList();
        selection.SelectionMode = ListViewSelectionMode.Multiple;
        selection.Width = 350;
        selection.Height = 300;
        selection.HorizontalAlignment = HorizontalAlignment.Left;
        var selectionOutput = OutputText("No items selected");
        selection.SelectionChanged += (_, _) => selectionOutput.Text = selection.SelectedItems is { Count: > 0 } selected
            ? $"{selected.Count} item(s) selected"
            : "No items selected";
        var selectionOptions = new WinRadioButtons { Header = "Selection mode", SelectedIndex = 2 };
        foreach (var mode in new[] { "None", "Single", "Multiple", "Extended" })
            selectionOptions.Items.Add(mode);
        selectionOptions.SelectionChanged += (_, _) =>
            selection.SelectionMode = selectionOptions.SelectedIndex switch
            {
                0 => ListViewSelectionMode.None,
                1 => ListViewSelectionMode.Single,
                2 => ListViewSelectionMode.Multiple,
                _ => ListViewSelectionMode.Extended,
            };

        var images = new WinListView
        {
            Width = 400,
            Height = 300,
            ItemsSource = Enumerable.Range(1, 6).Select(i => Image($"Item {i}", i)).ToArray(),
            ItemTemplate = new FuncDataTemplate<SampleImage>((item, _) => new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*"),
                ColumnSpacing = 12,
                Children =
                {
                    ImageControl(item.Bitmap!, 64, 48),
                    new TextBlock { Text = item.Title, VerticalAlignment = VerticalAlignment.Center },
                },
            }),
        };
        var source = new CollectionViewSource
        {
            IsSourceGrouped = true,
            Source = People.GroupBy(name => name[0]).OrderBy(group => group.Key)
                .Select(group => new { Key = group.Key.ToString(), Items = group.Order().ToArray() }).ToArray()
        };
        var grouped = CreatePeopleList();
        grouped.GroupStyle = new GroupStyle();
        grouped.ItemsSource = source.View;

        return new[]
        {
            new GalleryExampleSpec(
                "Basic ListView with Simple DataTemplate",
                new StackPanel { Spacing = 8, Children = { T("This is a basic ListView that has the full source code below. Other samples on this page display only the additional markup needed to customize a simple ListView like this one.", secondary: true), basicBorder } },
                Source: "<ListView x:Name=\"BasicListView\" Width=\"350\" Height=\"400\">\n  <ListView.ItemTemplate>\n    <DataTemplate><TextBlock Text=\"{x:Bind Name}\" /></DataTemplate>\n  </ListView.ItemTemplate>\n</ListView>"),
            new GalleryExampleSpec(
                "ListView with Selection Support",
                selection,
                Output: selectionOutput,
                Options: new StackPanel { Children = { selectionOptions } },
                Source: "<ListView SelectionMode=\"Multiple\" />"),
            ReorderLists(),
            new GalleryExampleSpec(
                "ListView with Grouped Headers",
                grouped,
                Output: OutputText($"{source.CollectionGroups.Count} groups"),
                Source: "<ListView ItemsSource=\"{x:Bind GroupedItems}\" />"),
            FilterPeople(),
            LogMessages(),
            new GalleryExampleSpec(
                "ListView with Images",
                images,
                Output: OutputText("6 items"),
                Source: "<ListView.ItemTemplate>\n  <DataTemplate>\n    <Grid ColumnDefinitions=\"Auto,*\" ColumnSpacing=\"12\">\n      <Image Width=\"64\" Height=\"48\" />\n      <TextBlock Grid.Column=\"1\" Text=\"{x:Bind Title}\" />\n    </Grid>\n  </DataTemplate>\n</ListView.ItemTemplate>"),
            ContextList(),
            VirtualizedCollection(false),
        };
    }

    private static WinListView CreatePeopleList()
    {
        var list = new WinListView
        {
            Width = 350,
            Height = 400,
            ItemsSource = People,
            ItemTemplate = new FuncDataTemplate<string>((name, _) => new TextBlock
            {
                Text = name,
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 14,
            }),
        };
        return list;
    }

    private static IReadOnlyList<GalleryExampleSpec> TreeViewPage()
    {
        var simple = CreateTree();
        var simpleBorder = new Border
        {
            Width = 350,
            Height = 300,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Child = simple,
        };
        simpleBorder.Bind(Border.BorderBrushProperty, new DynamicResourceExtension("ControlStrokeColorDefaultBrush"));

        var multi = CreateTree(checkBoxes: true);
        var multiBorder = new Border
        {
            Width = 350,
            Height = 300,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Child = multi,
        };
        multiBorder.Bind(Border.BorderBrushProperty, new DynamicResourceExtension("ControlStrokeColorDefaultBrush"));

        var binding = CreateBoundTree(false);
        var bindingBorder = new Border
        {
            Width = 350,
            Height = 300,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Child = binding,
        };
        bindingBorder.Bind(Border.BorderBrushProperty, new DynamicResourceExtension("ControlStrokeColorDefaultBrush"));
        var selector = CreateBoundTree(true);
        var selectorBorder = new Border
        {
            Width = 350,
            Height = 300,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Child = selector,
        };
        selectorBorder.Bind(Border.BorderBrushProperty, new DynamicResourceExtension("ControlStrokeColorDefaultBrush"));

        return new[]
        {
            new GalleryExampleSpec("A simple TreeView with drag and drop support", simpleBorder, Source: "<TreeView CanDragItems=\"True\" AllowDrop=\"True\">\n  <TreeViewItem Header=\"Work Documents\" IsExpanded=\"True\">...</TreeViewItem>\n</TreeView>"),
            new GalleryExampleSpec("A TreeView with multiple selection and mixed parent states", multiBorder, Source: "<TreeView SelectionMode=\"Multiple\">...</TreeView>"),
            new GalleryExampleSpec("A TreeView bound to nested file collections", bindingBorder, Source: "<TreeView ItemsSource=\"{x:Bind DataSource}\">\n  <TreeView.ItemTemplate>\n    <DataTemplate x:DataType=\"local:Item\">...</DataTemplate>\n  </TreeView.ItemTemplate>\n</TreeView>"),
            new GalleryExampleSpec("A TreeView with ItemTemplateSelector", selectorBorder, Source: "<TreeView ItemsSource=\"{x:Bind DataSource}\" ItemTemplateSelector=\"{StaticResource TemplateSelector}\" />"),
        };
    }

    private static WinTreeView CreateTree(bool checkBoxes = false)
    {
        var tree = new WinTreeView { CanDragItems = true, AllowDrop = true,
            SelectionMode = checkBoxes ? TreeViewSelectionMode.Multiple : TreeViewSelectionMode.Single };
        static TreeViewNode Node(string header, params TreeViewNode[] children)
        {
            var node = new TreeViewNode { Content = header };
            foreach (var child in children) node.Children.Add(child);
            return node;
        }
        var work = Node("Work Documents", Node("XYZ Functional Spec"), Node("Feature Schedule"));
        var remodel = new TreeViewNode { Content = "Home Remodel", HasUnrealizedChildren = true };
        var personal = Node("Personal Documents", remodel, Node("Paint Color Scheme"));
        tree.Expanding += (_, args) =>
        {
            if (args.Node != remodel || !remodel.HasUnrealizedChildren) return;
            remodel.Children.Add(Node("Contractor Contact Info"));
            remodel.Children.Add(Node("Floor plan"));
            remodel.HasUnrealizedChildren = false;
        };
        tree.RootNodes.Add(work);
        tree.RootNodes.Add(personal);
        tree.Expand(work);
        tree.Expand(personal);
        return tree;
    }

    private sealed record FileEntry(string Name, params FileEntry[] Entries)
    {
        public ObservableCollection<FileEntry> Children { get; } = new(Entries);
    }

    private sealed class FileTemplateSelector : IDataTemplateSelector
    {
        private static IDataTemplate Template(Symbol symbol) => new FuncDataTemplate<FileEntry>((entry, _) =>
            new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 8,
                Children =
                {
                    new SymbolIcon { Symbol = symbol, FontSize = 16, VerticalAlignment = VerticalAlignment.Center },
                    new TextBlock { Text = entry.Name, VerticalAlignment = VerticalAlignment.Center }
                }
            });

        private readonly IDataTemplate _folder = Template(Symbol.Folder);
        private readonly IDataTemplate _document = Template(Symbol.Document);
        public IDataTemplate SelectTemplate(object? item, Control? container) =>
            item is FileEntry { Children.Count: > 0 } ? _folder : _document;
    }

    private static WinTreeView CreateBoundTree(bool useSelector)
    {
        var files = new ObservableCollection<FileEntry>
        {
            new("Work Documents", new FileEntry("Feature Schedule.xlsx"), new FileEntry("Team Notes.docx")),
            new("Personal Documents", new FileEntry("Home Remodel", new FileEntry("Floor Plan.pdf")),
                new FileEntry("Paint Color Scheme.png")),
            new("Readme.txt")
        };
        var tree = new WinTreeView
        {
            ItemsSource = files, CanDragItems = false,
            ItemTemplate = new FuncTreeDataTemplate<FileEntry>((entry, _) => new TextBlock { Text = entry.Name },
                entry => entry.Children),
            ItemTemplateSelector = useSelector ? new FileTemplateSelector() : null
        };
        tree.ContainerPrepared += (_, e) =>
        {
            if (e.Container is TreeViewItem row) row.SetCurrentValue(TreeViewItem.IsExpandedProperty, row.ItemCount > 0);
        };
        return tree;
    }
}
