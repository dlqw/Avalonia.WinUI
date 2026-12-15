using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using WinUI.Avalonia.Controls;
using WinAutoSuggestBox = WinUI.Avalonia.Controls.AutoSuggestBox;
using WinFontIcon = WinUI.Avalonia.Controls.FontIcon;
using WinIconElement = WinUI.Avalonia.Controls.IconElement;
using WinItemsView = WinUI.Avalonia.Controls.ItemsView;
using WinItemsViewItem = WinUI.Avalonia.Controls.ItemsViewItem;
using WinToolTip = WinUI.Avalonia.Controls.ToolTip;

namespace WinUI.Avalonia.Gallery;

using ScrollViewer = global::Avalonia.Controls.ScrollViewer;

internal static partial class GallerySupplementalPages
{
    private const string IconLibraryUri = "avares://WinUI.Avalonia.Gallery/Assets/IconsData.json";
    private static readonly FontFamily IconographyMonoFont = new("Cascadia Mono,Consolas,monospace");
    private static readonly FontFamily IconographySymbolFont = new("Segoe Fluent Icons, Segoe MDL2 Assets");
    private static readonly JsonSerializerOptions IconographyJsonOptions = new() { PropertyNameCaseInsensitive = true };
    private static readonly Lazy<IReadOnlyList<IconographyIcon>> IconographyLibrary = new(LoadIconographyLibrary);

    // Font glyph names do not always match Symbol identifiers. Match the rendered glyph instead.
    private static readonly Dictionary<string, string[]> SymbolNamesByGlyph = Enum.GetNames<Symbol>()
        .Where(name => name != nameof(Symbol.None))
        .GroupBy(name => Enum.Parse<Symbol>(name).ToGlyph())
        .ToDictionary(group => group.Key, group => group.ToArray());

    internal static Control CreateIconographyPage()
    {
        var allIcons = IconographyLibrary.Value;
        var search = new WinAutoSuggestBox
        {
            PlaceholderText = "Search icons by name, code, or tags",
            QueryIcon = new SymbolIconSource { Symbol = Symbol.Find, FontSize = 16 },
            Width = 320,
            HorizontalAlignment = HorizontalAlignment.Left,
        };

        var detailsContent = new StackPanel
        {
            Spacing = 16,
            Margin = new Thickness(16, 0),
        };
        var detailsScroll = new ScrollViewer
        {
            Content = detailsContent,
            MaxHeight = 600,
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
        };
        var detailsBorder = new Border
        {
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(0, 16),
            Child = detailsScroll,
        };
        detailsBorder.Bind(Border.BackgroundProperty, new DynamicResourceExtension("CardBackgroundFillColorDefaultBrush"));
        detailsBorder.Bind(Border.BorderBrushProperty, new DynamicResourceExtension("CardStrokeColorDefaultBrush"));

        IconographyIcon? shownIcon = null;
        void ShowDetails(IconographyIcon? icon)
        {
            if (ReferenceEquals(shownIcon, icon) && detailsContent.Children.Count > 0) return;
            shownIcon = icon;
            detailsScroll.Offset = default;
            detailsContent.Children.Clear();
            if (icon is null)
            {
                detailsContent.Children.Add(Text("No icon selected.", 13, secondary: true));
                return;
            }

            var previewGlyph = new WinFontIcon
            {
                Glyph = icon.Character,
                FontFamily = IconographySymbolFont,
                FontSize = 48,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            previewGlyph.Bind(WinIconElement.ForegroundProperty, new DynamicResourceExtension("TextFillColorPrimaryBrush"));
            var preview = new Border
            {
                Height = 80,
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1),
                Child = previewGlyph,
            };
            preview.Bind(Border.BackgroundProperty, new DynamicResourceExtension("ControlFillColorDefaultBrush"));
            preview.Bind(Border.BorderBrushProperty, new DynamicResourceExtension("ControlStrokeColorDefaultBrush"));
            detailsContent.Children.Add(preview);

            if (icon.IsSegoeFluentOnly)
            {
                var warningGlyph = new WinFontIcon
                {
                    Glyph = "\uE7BA",
                    FontFamily = IconographySymbolFont,
                    FontSize = 12,
                    VerticalAlignment = VerticalAlignment.Center,
                };
                warningGlyph.Bind(WinIconElement.ForegroundProperty, new DynamicResourceExtension("SystemFillColorCautionBrush"));
                var warningText = Text("Only supported in Segoe Fluent Icons", 12, wrap: true);
                warningText.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("SystemFillColorCautionBrush"));
                warningText.VerticalAlignment = VerticalAlignment.Center;
                var warning = new Border
                {
                    Padding = new Thickness(8),
                    CornerRadius = new CornerRadius(4),
                    Child = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Spacing = 8,
                        Children = { warningGlyph, warningText },
                    },
                };
                warning.Bind(Border.BackgroundProperty, new DynamicResourceExtension("SystemFillColorCautionBackgroundBrush"));
                detailsContent.Children.Add(warning);
            }

            detailsContent.Children.Add(IconographyDetailSection("Icon name", icon.Name));
            detailsContent.Children.Add(IconographyDetailSection("Text glyph", icon.TextGlyph));
            detailsContent.Children.Add(IconographyDetailSection("Code glyph", icon.CodeGlyph));
            detailsContent.Children.Add(IconographyDetailSection(
                "FontIcon XAML",
                $"<FontIcon Glyph=\"{icon.TextGlyph}\" />"));
            detailsContent.Children.Add(IconographyDetailSection(
                "FontIcon C#",
                $"FontIcon icon = new FontIcon();\nicon.Glyph = \"{icon.CodeGlyph}\";"));

            if (icon.SymbolName is { } symbolName)
            {
                detailsContent.Children.Add(IconographyDetailSection(
                    "SymbolIcon XAML",
                    $"<SymbolIcon Symbol=\"{symbolName}\" />"));
                detailsContent.Children.Add(IconographyDetailSection(
                    "SymbolIcon C#",
                    $"SymbolIcon icon = new SymbolIcon();\nicon.Symbol = Symbol.{symbolName};"));
            }

            var tagsPanel = new StackPanel { Spacing = 4 };
            tagsPanel.Children.Add(Text("Tags", 12, secondary: true));
            if (icon.Tags.Length > 0)
            {
                var chips = new WrapPanel { Orientation = Orientation.Horizontal };
                foreach (var tag in icon.Tags)
                {
                    var chip = new Button
                    {
                        Content = tag,
                        FontSize = 12,
                        Padding = new Thickness(8, 4),
                        Margin = new Thickness(0, 0, 4, 4),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(12),
                        VerticalAlignment = VerticalAlignment.Center,
                    };
                    chip.Bind(TemplatedControl.BackgroundProperty, new DynamicResourceExtension("CardBackgroundFillColorDefaultBrush"));
                    chip.Bind(TemplatedControl.BorderBrushProperty, new DynamicResourceExtension("CardStrokeColorDefaultBrush"));
                    chip.Bind(TemplatedControl.ForegroundProperty, new DynamicResourceExtension("TextFillColorSecondaryBrush"));
                    var tagValue = tag;
                    chip.Click += (_, _) => Dispatcher.UIThread.Post(() => search.Text = tagValue);
                    chips.Children.Add(chip);
                }
                tagsPanel.Children.Add(chips);
            }
            else
            {
                tagsPanel.Children.Add(Text("No tags available.", 13, secondary: true));
            }
            detailsContent.Children.Add(tagsPanel);
        }

        Control CardFactory(IconographyIcon icon, INameScope? _)
        {
            var glyph = new WinFontIcon
            {
                Glyph = icon.Character,
                FontFamily = IconographySymbolFont,
                FontSize = 28,
                Margin = new Thickness(0, 6, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            glyph.Bind(WinIconElement.ForegroundProperty, new DynamicResourceExtension("TextFillColorPrimaryBrush"));

            var name = new TextBlock
            {
                Text = icon.DisplayName,
                FontSize = 12,
                Margin = new Thickness(8, 0, 8, 4),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                MaxLines = 2,
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
            name.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("TextFillColorSecondaryBrush"));

            Grid.SetRow(name, 1);
            var root = new Grid
            {
                RowDefinitions = new RowDefinitions("*,36"),
                Children = { glyph, name }
            };
            WinToolTip.SetTip(root, icon.Name);
            return root;
        }

        var itemsView = new WinItemsView
        {
            Height = 600,
            MinWidth = 100,
            Padding = new Thickness(12, 8),
            SelectionMode = ListViewSelectionMode.Single,
            IsItemInvokedEnabled = false,
            Layout = new UniformGridLayout
            {
                MinItemWidth = 118,
                MinItemHeight = 104,
                ItemsStretch = UniformGridLayoutItemsStretch.Fill,
                MinColumnSpacing = 8,
                MinRowSpacing = 8,
            },
            ItemTemplate = new FuncDataTemplate<IconographyIcon>(CardFactory),
        };
        itemsView.ContainerPrepared += (_, args) =>
        {
            if (args.Container is not WinItemsViewItem container)
                return;
            container.Bind(TemplatedControl.BackgroundProperty, new DynamicResourceExtension("CardBackgroundFillColorDefaultBrush"));
            container.Bind(TemplatedControl.BorderBrushProperty, new DynamicResourceExtension("CardStrokeColorDefaultBrush"));
            container.Padding = new Thickness(0);
            container.Margin = new Thickness(0);
            container.MinHeight = 0;
            container.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            container.VerticalContentAlignment = VerticalAlignment.Stretch;
        };

        var noResults = new TextBlock
        {
            Text = "No icons found.",
            FontSize = 14,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false,
        };
        noResults.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("TextFillColorSecondaryBrush"));

        var resultsArea = new Grid
        {
            Children = { itemsView, noResults },
        };

        void UpdateTileWidth(int count)
        {
            if (itemsView.Layout is UniformGridLayout grid)
                grid.ItemsStretch = count * (grid.MinItemWidth + grid.MinColumnSpacing) < itemsView.Bounds.Width
                    ? UniformGridLayoutItemsStretch.None : UniformGridLayoutItemsStretch.Fill;
        }
        itemsView.SizeChanged += (_, _) => UpdateTileWidth(itemsView.ItemCount);

        void ApplyFilter()
        {
            var query = search.Text ?? string.Empty;
            var tokens = query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var results = tokens.Length == 0
                ? (IReadOnlyList<IconographyIcon>)allIcons
                : allIcons.Where(icon => tokens.All(token => icon.Matches(token))).ToArray();

            UpdateTileWidth(results.Count);
            itemsView.ItemsSource = results;
            noResults.IsVisible = results.Count == 0;
            itemsView.SelectedItem = results.Count > 0 ? results[0] : null;
            if (results.Count > 0) itemsView.ScrollIntoView(0);
            ShowDetails(itemsView.SelectedItem as IconographyIcon);
        }

        itemsView.SelectionChanged += (_, _) => ShowDetails(itemsView.SelectedItem as IconographyIcon);
        search.SuggestionTextChanged += (_, _) => ApplyFilter();

        var gridColumn = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) };
        var detailsColumn = new ColumnDefinition { Width = new GridLength(304) };
        var layout = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions { gridColumn, detailsColumn },
            RowDefinitions = new RowDefinitions("Auto,Auto"),
            ColumnSpacing = 16,
        };
        layout.Children.Add(resultsArea);
        Grid.SetColumn(resultsArea, 0);
        Grid.SetRow(resultsArea, 0);
        layout.Children.Add(detailsBorder);
        Grid.SetColumn(detailsBorder, 1);
        Grid.SetRow(detailsBorder, 0);
        detailsBorder.HorizontalAlignment = HorizontalAlignment.Stretch;
        detailsBorder.VerticalAlignment = VerticalAlignment.Top;

        var isNarrow = false;
        void ApplyWidth(double width)
        {
            var narrow = width < 702;
            if (narrow == isNarrow && width > 0 && detailsColumn.Width.Value == (narrow ? 0 : 304))
                return;
            isNarrow = narrow;
            if (narrow)
            {
                detailsColumn.Width = new GridLength(0);
                layout.ColumnSpacing = 0;
                Grid.SetRow(detailsBorder, 1);
                Grid.SetColumn(detailsBorder, 0);
                Grid.SetColumnSpan(detailsBorder, 2);
                detailsBorder.Margin = new Thickness(0, 16, 0, 0);
            }
            else
            {
                detailsColumn.Width = new GridLength(304);
                layout.ColumnSpacing = 16;
                Grid.SetRow(detailsBorder, 0);
                Grid.SetColumn(detailsBorder, 1);
                Grid.SetColumnSpan(detailsBorder, 1);
                detailsBorder.Margin = new Thickness(0);
            }
        }

        var content = new StackPanel
        {
            Spacing = 16,
            Children = { search, layout },
        };

        ApplyFilter();

        var page = (ScrollViewer)GuidePage(
            "Iconography",
            "Browse and search the Fluent System Icons library. Click any icon to see usage details.",
            content);

        static double HeightOf(Thickness value) => value.Top + value.Bottom;

        void FitRows()
        {
            if (layout.Bounds.Width <= 0 || page.Bounds.Height <= 0 ||
                layout.TranslatePoint(default, page) is not { } origin ||
                itemsView.Layout is not UniformGridLayout grid) return;
            ApplyWidth(layout.Bounds.Width);
            // Include the page offset so scrolling the parent never changes the number of rows.
            var free = page.Bounds.Height - origin.Y - page.Offset.Y - 12;
            var stride = grid.MinItemHeight + grid.MinRowSpacing;
            var inset = HeightOf(itemsView.Padding) + HeightOf(itemsView.BorderThickness) - grid.MinRowSpacing;
            var rows = Math.Clamp(Math.Floor((free - inset) / stride), 2, isNarrow ? 3 : 7);
            itemsView.Height = rows * stride + inset;
            detailsScroll.MaxHeight = isNarrow ? 480 : itemsView.Height - HeightOf(detailsBorder.BorderThickness) - HeightOf(detailsBorder.Padding);
        }

        page.SizeChanged += (_, _) => FitRows();
        layout.SizeChanged += (_, _) => FitRows();
        page.Loaded += (_, _) => FitRows();
        return page;
    }

    private static Control IconographyDetailSection(string label, string value)
    {
        var header = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
        };
        var labelBlock = Text(label, 12, secondary: true);
        labelBlock.VerticalAlignment = VerticalAlignment.Center;
        header.Children.Add(labelBlock);
        var copy = IconographyCopyButton(value);
        Grid.SetColumn(copy, 1);
        header.Children.Add(copy);

        var displayText = new TextBlock
        {
            Text = value,
            FontFamily = IconographyMonoFont,
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
        };
        displayText.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("TextFillColorPrimaryBrush"));
        var display = new Border
        {
            Padding = new Thickness(8),
            CornerRadius = new CornerRadius(4),
            BorderThickness = new Thickness(1),
            Child = displayText,
        };
        display.Bind(Border.BackgroundProperty, new DynamicResourceExtension("ControlFillColorDefaultBrush"));
        display.Bind(Border.BorderBrushProperty, new DynamicResourceExtension("ControlStrokeColorDefaultBrush"));

        return new StackPanel
        {
            Spacing = 4,
            Children = { header, display },
        };
    }

    private static Button IconographyCopyButton(string value)
    {
        var glyph = new WinFontIcon
        {
            Glyph = "\uE8C8",
            FontFamily = IconographySymbolFont,
            FontSize = 12,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        glyph.Bind(WinIconElement.ForegroundProperty, new DynamicResourceExtension("TextFillColorSecondaryBrush"));

        var button = new Button
        {
            Content = glyph,
            Width = 28,
            Height = 28,
            MinWidth = 0,
            MinHeight = 0,
            Padding = new Thickness(0),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(4),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        WinToolTip.SetTip(button, "Copy");
        button.Click += async (_, _) =>
        {
            var clipboard = TopLevel.GetTopLevel(button)?.Clipboard;
            if (clipboard is null)
                return;
            await clipboard.SetTextAsync(value);
            WinToolTip.SetTip(button, "Copied");
            DispatcherTimer.RunOnce(() => WinToolTip.SetTip(button, "Copy"), TimeSpan.FromSeconds(1.5));
        };
        return button;
    }

    private static IReadOnlyList<IconographyIcon> LoadIconographyLibrary()
    {
        using var stream = AssetLoader.Open(new Uri(IconLibraryUri));
        var entries = JsonSerializer.Deserialize<List<IconographyIcon>>(stream, IconographyJsonOptions)
            ?? new List<IconographyIcon>();
        foreach (var entry in entries)
            entry.Prepare();
        return entries;
    }

    private sealed class IconographyIcon
    {
        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string[] Tags { get; set; } = Array.Empty<string>();

        public bool IsSegoeFluentOnly { get; set; }

        public string Character { get; private set; } = string.Empty;

        public string CodeGlyph => "\\u" + Code;

        public string TextGlyph => "&#x" + Code + ";";

        public string? SymbolName { get; private set; }

        public string DisplayName { get; private set; } = string.Empty;

        public void Prepare()
        {
            var valid = int.TryParse(Code, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var codePoint)
                && codePoint >= 0
                && codePoint <= 0x10FFFF
                && (codePoint < 0xD800 || codePoint > 0xDFFF);
            Character = valid ? char.ConvertFromUtf32(codePoint) : string.Empty;
            // Keep the original name for copy and search. Wrap labels between words.
            DisplayName = System.Text.RegularExpressions.Regex.Replace(Name, "(?<=[a-z0-9])(?=[A-Z])", "\u200B");
            Tags ??= Array.Empty<string>();
            if (SymbolNamesByGlyph.TryGetValue(Character, out var names))
                SymbolName = names.Contains(Name, StringComparer.Ordinal) ? Name : names[0];
        }

        public bool Matches(string token)
        {
            return Name.Contains(token, StringComparison.OrdinalIgnoreCase)
                || Code.Contains(token, StringComparison.OrdinalIgnoreCase)
                || (SymbolNamesByGlyph.TryGetValue(Character, out var aliases)
                    && aliases.Any(alias => alias.Contains(token, StringComparison.OrdinalIgnoreCase)))
                || Tags.Any(tag => tag.Contains(token, StringComparison.OrdinalIgnoreCase));
        }
    }
}
