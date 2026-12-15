using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using WinUI.Avalonia.Controls;
using ComboBox = WinUI.Avalonia.Controls.ComboBox;
using SplitView = WinUI.Avalonia.Controls.SplitView;
using SplitViewDisplayMode = WinUI.Avalonia.Controls.SplitViewDisplayMode;
using SplitViewPanePlacement = WinUI.Avalonia.Controls.SplitViewPanePlacement;
using ToggleSwitch = WinUI.Avalonia.Controls.ToggleSwitch;

namespace WinUI.Avalonia.Gallery;

internal static partial class GalleryReferenceSamples
{
    private static IReadOnlyList<GalleryExampleSpec> SplitViewPage()
    {
        var output = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 14 };
        var pageTitle = new TextBlock
        {
            Text = "People", FontSize = 22, FontWeight = FontWeight.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        var pane = new StackPanel { Spacing = 4, Margin = new Thickness(0, 12) };
        var split = new SplitView
        {
            Height = 368, DisplayMode = SplitViewDisplayMode.Inline,
            OpenPaneLength = 280, CompactPaneLength = 48, IsPaneOpen = true,
            Pane = pane,
            Content = new StackPanel
            {
                Margin = new Thickness(20), Spacing = 8,
                Children =
                {
                    pageTitle,
                    new TextBlock { Text = "Select an item in the pane to change this page.", TextWrapping = TextWrapping.Wrap }
                }
            }
        };
        var rows = new List<(Grid Row, SymbolIcon Icon, TextBlock Label)>();
        foreach (var (symbol, label) in new[] { (Symbol.People, "People"), (Symbol.Globe, "Globe"),
                                               (Symbol.Message, "Message"), (Symbol.Mail, "Mail") })
        {
            var icon = new SymbolIcon { Symbol = symbol, FontSize = 16, VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center };
            var title = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis };
            var row = new Grid { Children = { icon, title } };
            var button = new Button
            {
                Content = row, Classes = { "subtle" }, Height = 38, Padding = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch
            };
            AutomationProperties.SetName(button, label);
            global::Avalonia.Controls.ToolTip.SetTip(button, label);
            button.Click += (_, _) =>
            {
                pageTitle.Text = label;
                if (split.DisplayMode is SplitViewDisplayMode.Overlay or SplitViewDisplayMode.CompactOverlay)
                    split.IsPaneOpen = false;
                UpdateOutput();
            };
            rows.Add((row, icon, title));
            pane.Children.Add(button);
        }

        var open = new ToggleButton { Content = "IsPaneOpen", IsChecked = true, HorizontalAlignment = HorizontalAlignment.Stretch };
        open.IsCheckedChanged += (_, _) => split.IsPaneOpen = open.IsChecked == true;
        var placement = new ToggleSwitch { Header = "Placement", OffContent = "Left", OnContent = "Right" };
        placement.IsCheckedChanged += (_, _) => split.PanePlacement = placement.IsOn ? SplitViewPanePlacement.Right : SplitViewPanePlacement.Left;
        var display = new ComboBox
        {
            Header = "DisplayMode", HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = new[] { SplitViewDisplayMode.Inline, SplitViewDisplayMode.CompactInline,
                SplitViewDisplayMode.Overlay, SplitViewDisplayMode.CompactOverlay }, SelectedIndex = 0
        };
        display.SelectionChanged += (_, _) =>
        {
            if (display.SelectedItem is SplitViewDisplayMode mode) split.DisplayMode = mode;
        };
        var background = new ComboBox
        {
            Header = "PaneBackground", HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = new[] { "SystemControlBackground", "Red", "Blue", "Green" }, SelectedIndex = 0
        };
        background.SelectionChanged += (_, _) =>
        {
            if (background.SelectedIndex <= 0)
            {
                split.ClearValue(SplitView.PaneBackgroundProperty);
                pane.ClearValue(TextBlock.ForegroundProperty);
                return;
            }
            var color = new[] { "#C42B1C", "#005FB8", "#107C10" }[background.SelectedIndex - 1];
            split.PaneBackground = new SolidColorBrush(Color.Parse(color));
            pane.SetValue(TextBlock.ForegroundProperty, Brushes.White);
        };

        var dim = new CheckBox { Content = "Dim the content", IsVisible = false };
        dim.IsCheckedChanged += (_, _) => split.LightDismissOverlayMode =
            dim.IsChecked == true ? LightDismissOverlayMode.On : LightDismissOverlayMode.Auto;
        var fullWidth = new LabeledSlider("OpenPaneLength", 128, 500, 280, 8);
        var railWidth = new LabeledSlider("CompactPaneLength", 24, 128, 48, 8);
        fullWidth.ValueChanged += (_, _) => split.OpenPaneLength = fullWidth.Value;
        railWidth.ValueChanged += (_, _) => split.CompactPaneLength = railWidth.Value;

        void UpdateOutput()
        {
            bool compact = split.DisplayMode is SplitViewDisplayMode.CompactInline or SplitViewDisplayMode.CompactOverlay;
            var width = split.IsPaneOpen ? split.OpenPaneLength : compact ? split.CompactPaneLength : 0;
            var state = split.IsPaneOpen ? "Open" : "Closed";
            output.Text = $"{pageTitle.Text}   ·   {split.DisplayMode}   ·   {split.PanePlacement}   ·   {state}   ·   Pane width {width:0.#} px";
        }

        void UpdatePane()
        {
            bool right = split.PanePlacement == SplitViewPanePlacement.Right;
            bool compact = split.DisplayMode is SplitViewDisplayMode.CompactInline or SplitViewDisplayMode.CompactOverlay;
            dim.IsVisible = split.DisplayMode is SplitViewDisplayMode.Overlay or SplitViewDisplayMode.CompactOverlay;
            railWidth.IsEnabled = compact;
            open.IsChecked = split.IsPaneOpen;
            var edge = new GridLength(Math.Min(split.CompactPaneLength, 48));
            foreach (var (row, icon, label) in rows)
            {
                row.ColumnDefinitions = new ColumnDefinitions
                {
                    new() { Width = right ? GridLength.Star : edge },
                    new() { Width = right ? edge : GridLength.Star }
                };
                Grid.SetColumn(icon, right ? 1 : 0);
                Grid.SetColumn(label, right ? 0 : 1);
                label.HorizontalAlignment = right ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                label.IsVisible = !compact || split.IsPaneOpen;
            }
            UpdateOutput();
        }

        split.PropertyChanged += (_, e) =>
        {
            if (e.Property == SplitView.IsPaneOpenProperty || e.Property == SplitView.PanePlacementProperty ||
                e.Property == SplitView.DisplayModeProperty || e.Property == SplitView.CompactPaneLengthProperty)
                UpdatePane();
            if (e.Property == SplitView.OpenPaneLengthProperty) UpdateOutput();
        };
        UpdatePane();
        var options = new StackPanel { Spacing = 12, Width = 224,
            Children = { open, placement, display, dim, background, fullWidth, railWidth } };
        return
        [
            new GalleryExampleSpec("A basic SplitView", split, Output: output, Options: options,
                OutputBelow: true, StretchSample: true,
                Source: """
                    <winui:SplitView DisplayMode="Inline" IsPaneOpen="True"
                                     OpenPaneLength="280" CompactPaneLength="48">
                      <winui:SplitView.Pane>
                        <Button Content="People" />
                      </winui:SplitView.Pane>
                      <TextBlock Text="People" Margin="20" />
                    </winui:SplitView>
                    """)
        ];
    }
}
