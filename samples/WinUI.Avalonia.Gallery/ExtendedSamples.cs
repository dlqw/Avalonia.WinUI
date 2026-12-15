using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.Gallery;

using ScrollViewer = global::Avalonia.Controls.ScrollViewer;

internal static partial class ExtendedSamples
{
    public static IReadOnlyList<GalleryExampleSpec>? Create(string id) => id switch
    {
        "pickerflyout" => [SchedulePicker(), ListPicker(), CustomPicker()],
        "hub" => [SectionBrowser()],
        "appbar" => [ApplicationBar()],
        "swapchainpanel" => [GraphicsSurface()],
        "mapcontrol" => [Map()],
        "webview2" => [Browser()],
        "tableview" => [Table(), Hierarchy()],
        "chart" => [Trends(), ActivityByDate(), Comparison()],
        "radiobuttons" => [Choices()],
        "pagercontrol" => [Pages(), PageInput(), OpenEndedPages()],
        "twopaneview" => [Panes()],
        "layoutpanel" => [LayoutExample()],
        "wrapgrid" => [WrapExample()],
        "inkcanvas" or "inktoolbar" => [Drawing()],
        "annotatedscrollbar" => [Document()],
        "settingscard" => [new("Change a preference", Setting(),
            Source: """<winui:SettingsCard Header="Notifications"><winui:SettingsCard.ActionContent><winui:ToggleSwitch /></winui:SettingsCard.ActionContent></winui:SettingsCard>""",
            StretchSample: true)],
        "settingsexpander" => [new("Group related settings", new SettingsExpander
            {
                Header = "Notifications", Description = "Choose which updates to receive.", IsExpanded = true,
                Content = new StackPanel { Spacing = 4, Children = { Setting("Messages"), Setting("Reminders") } }
            }, Source: """<winui:SettingsExpander Header="Notifications"><winui:SettingsCard Header="Messages" /></winui:SettingsExpander>""",
            StretchSample: true)],
        _ => null
    };

    public sealed class Release
    {
        public string Name { get; set; } = "";
        public string Channel { get; set; } = "";
        public int Build { get; set; }
        public bool Enabled { get; set; }
    }

    private static GalleryExampleSpec Table()
    {
        var source = new TableViewSource(new[]
        {
            new Release { Name = "Studio", Channel = "Stable", Build = 308, Enabled = true },
            new Release { Name = "Gallery", Channel = "Preview", Build = 416, Enabled = true },
            new Release { Name = "Canvas", Channel = "Preview", Build = 402 },
            new Release { Name = "Library", Channel = "Stable", Build = 310, Enabled = true },
            new Release { Name = "Design tools", Channel = "Preview", Build = 423 },
            new Release { Name = "Editor", Channel = "Preview", Build = 412, Enabled = true }
        });
        var grid = new TableView
        {
            ItemsSource = source, Height = 320, IsReadOnly = false,
            EmptyTemplate = new FuncDataTemplate<object>((_, _) => new TextBlock { Text = "No matching releases" }),
            Columns =
            {
                new TableViewTextColumn { Header = "Application", Binding = new Binding(nameof(Release.Name)),
                    Width = new GridLength(2, GridUnitType.Star), FrozenEdge = TableViewFrozenEdge.Leading,
                    SortCycle = TableViewSortCycle.AscendingDescendingNone },
                new TableViewTextColumn { Header = "Channel", Binding = new Binding(nameof(Release.Channel)),
                    Width = GridLength.Star },
                new TableViewTextColumn { Header = "Build", Binding = new Binding(nameof(Release.Build)),
                    Width = GridLength.Star, SortCycle = TableViewSortCycle.DescendingAscendingNone },
                new TableViewTemplateColumn { Header = "Enabled", Width = new GridLength(106),
                    SortMemberPath = nameof(Release.Enabled), IsReadOnly = true,
                    CellTemplate = new FuncDataTemplate<Release>((row, _) =>
                    {
                        var toggle = new Controls.ToggleSwitch { IsOn = row.Enabled, VerticalAlignment = VerticalAlignment.Center };
                        toggle.Toggled += (_, _) => row.Enabled = toggle.IsOn;
                        return toggle;
                    }) }
            }
        };
        var filter = new Controls.TextBox { Width = 200, PlaceholderText = "Filter by name" };
        filter.TextChanged += (_, _) =>
        {
            if (grid.IsEditing && !grid.CommitEdit()) return;
            var query = filter.Text ?? "";
            source.Filter(item => item is Release row && row.Name.Contains(query, StringComparison.OrdinalIgnoreCase));
        };
        var group = new CheckBox { Content = "Group by channel" };
        group.IsCheckedChanged += (_, _) =>
        {
            if (grid.IsEditing && !grid.CommitEdit()) return;
            if (group.IsChecked == true) source.GroupBy(item => ((Release)item).Channel);
            else source.ClearGroupBy();
        };
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 20, Children = { filter, group } };
        return new("Sort by a column header or double-click a cell to edit",
            new StackPanel { Spacing = 12, Children = { tools, grid } }, StretchSample: true,
            Source: """
                <winui:TableView ItemsSource="{Binding Releases}" IsReadOnly="False">
                  <winui:TableView.Columns>
                    <winui:TableViewTextColumn Header="Application" Binding="{Binding Name}" Width="2*" FrozenEdge="Leading" />
                    <winui:TableViewTextColumn Header="Channel" Binding="{Binding Channel}" Width="*" />
                    <winui:TableViewTextColumn Header="Build" Binding="{Binding Build}" Width="*" />
                    <winui:TableViewTemplateColumn Header="Enabled" SortMemberPath="Enabled" Width="106">
                      <winui:TableViewTemplateColumn.CellTemplate>
                        <DataTemplate><winui:ToggleSwitch IsOn="{Binding Enabled, Mode=TwoWay}" /></DataTemplate>
                      </winui:TableViewTemplateColumn.CellTemplate>
                    </winui:TableViewTemplateColumn>
                  </winui:TableView.Columns>
                </winui:TableView>
                """);
    }

    private sealed record Module(int Id, int? Parent, string Name, string Status);
    private static GalleryExampleSpec Hierarchy()
    {
        var modules = new Module[]
        {
            new(1, null, "Application", "Ready"), new(2, 1, "Controls", "Ready"),
            new(3, 2, "Navigation", "Ready"), new(4, 2, "Layout", "Ready"),
            new(5, 1, "Resources", "Ready"), new(6, null, "Tests", "Running")
        };
        var source = TableViewSource.From(modules).ParentBy(x => ((Module)x).Id, x => ((Module)x).Parent);
        var grid = new TableView
        {
            Height = 240, ItemsSource = source, Density = TableViewDensity.Compact,
            Columns =
            {
                new TableViewTextColumn { Header = "Module", Width = GridLength.Star, Binding = new Binding("Name") },
                new TableViewTextColumn { Header = "Status", Width = new GridLength(180), Binding = new Binding("Status") }
            }
        };
        var collapse = new Button { Content = "Collapse all" };
        var expand = new Button { Content = "Expand all" };
        collapse.Click += (_, _) => grid.CollapseAllRows();
        expand.Click += (_, _) => grid.ExpandAllRows();
        return new("Explore parent and child rows", grid, StretchSample: true, OptionsBelow: true,
            Options: new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { expand, collapse } },
            Source: """table.ItemsSource = TableViewSource.From(modules).ParentBy(x => ((Module)x).Id, x => ((Module)x).Parent);""");
    }

    private static GalleryExampleSpec Trends()
    {
        var days = new Samples(new[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" });
        var downloads = new Samples(new[] { 32, 58, 46, 62, 80, 68, 92 });
        var area = new AreaSeries { Title = "Downloads", XValues = days, YValues = downloads, Stroke = Brush.Parse("#328BE8") };
        var bars = new BarSeries { Title = "Downloads", XValues = days, YValues = downloads, Fill = area.Stroke };
        var chart = new Chart
        {
            Height = 320, Data = { days, downloads },
            Axes = { new CategoryAxis { GridLines = GridLines.None }, new LinearAxis { Minimum = 0, Maximum = 100, Spacing = 25 } },
            Series =
            {
                area,
                new LineSeries
                {
                    Title = "Installs", XValues = days, YValues = new Samples(new[] { 14, 36, 26, 42, 65, 48, 76 }),
                    Stroke = Brush.Parse("#AA66DF"), MarkerShape = MarkerShape.Diamond
                }
            }
        };
        var columns = new CheckBox { Content = "Show bars" };
        columns.IsCheckedChanged += (_, _) => chart.Series[0] = columns.IsChecked == true ? bars : area;
        var labels = new CheckBox { Content = "Data labels" };
        labels.IsCheckedChanged += (_, _) => chart.ShowDataLabels = labels.IsChecked == true;
        return new("Select a day with the pointer or arrow keys", chart, StretchSample: true, OptionsBelow: true,
            Options: new StackPanel { Orientation = Orientation.Horizontal, Spacing = 24, Children = { columns, labels } },
            Source: """
                <winui:Chart Height="320">
                  <winui:Chart.Axes>
                    <winui:CategoryAxis GridLines="None" />
                    <winui:LinearAxis Minimum="0" Maximum="100" Spacing="25" />
                  </winui:Chart.Axes>
                  <winui:AreaSeries Title="Downloads" Stroke="#328BE8" XValues="{Binding Days}" YValues="{Binding Downloads}" />
                  <winui:LineSeries Title="Installs" Stroke="#AA66DF" MarkerShape="Diamond"
                                    XValues="{Binding Days}" YValues="{Binding Installs}" />
                </winui:Chart>
                """);
    }

    private static GalleryExampleSpec ActivityByDate()
    {
        var start = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var dates = new Samples(new[] { 0, 1, 3, 4, 6, 9, 10 }.Select(startDay => start.AddDays(startDay)));
        var values = new System.Collections.ObjectModel.ObservableCollection<double> { 130, 172, 108, 146, 78, 114, 86 };
        var line = new LineSeries
        {
            Title = "Response time", XValues = dates, YValues = new Samples(values), Stroke = Brush.Parse("#328BE8"),
            MarkerShape = MarkerShape.Square
        };
        line.DataMarkerOverrides[1] = new DataMarkerOverride { Shape = MarkerShape.Diamond, Brush = Brush.Parse("#DA6816") };
        line.DataLabelOverrides[1] = new DataLabelOverride { Text = "Peak" };
        var chart = new Chart
        {
            Height = 300, Series = { line },
            Axes =
            {
                new DateTimeAxis { LabelFormat = "MM/dd", IntervalType = DateTimeIntervalType.Day, GridLines = GridLines.None },
                new LinearAxis { Label = "Milliseconds", Minimum = 0, Maximum = 200, Spacing = 50 }
            }
        };
        var update = new Button { Content = "Update last sample" };
        update.Click += (_, _) => values[^1] = values[^1] == 86 ? 148 : 86;
        var dashed = new CheckBox { Content = "Dashed line" };
        dashed.IsCheckedChanged += (_, _) => line.StrokeDashStyle = dashed.IsChecked == true ? StrokeDashStyle.Dash : StrokeDashStyle.Solid;
        return new("Plot measurements at irregular time intervals", chart, StretchSample: true, OptionsBelow: true,
            Options: new StackPanel { Orientation = Orientation.Horizontal, Spacing = 24, Children = { update, dashed } },
            Source: """
                var line = new LineSeries { XValues = new Samples(dates), YValues = new Samples(measurements) };
                line.DataLabelOverrides[1] = new DataLabelOverride { Text = "Peak" };
                chart.Axes.Add(new DateTimeAxis { LabelFormat = "MM/dd", IntervalType = DateTimeIntervalType.Day });
                chart.Axes.Add(new LinearAxis { Label = "Milliseconds", Minimum = 0, Maximum = 200 });
                chart.Series.Add(line);
                """);
    }

    private static GalleryExampleSpec Comparison()
    {
        var axis = new CategoryAxis { GridLines = GridLines.None, SortOrder = SortOrder.Descending };
        var bars = new BarSeries
        {
            Title = "Change from previous build", Orientation = BarOrientation.Horizontal,
            XValues = new Samples(new[] { "Startup", "Layout", "Rendering", "Input" }),
            YValues = new Samples(new[] { -16, 6, -22, 14 }), Fill = Brush.Parse("#328BE8"),
            ShowDataLabels = true
        };
        var chart = new Chart
        {
            Height = 300, Series = { bars },
            Axes = { new LinearAxis { Minimum = -30, Maximum = 30, Spacing = 10, Label = "Milliseconds" }, axis }
        };
        var reverse = new CheckBox { Content = "Reverse categories" };
        reverse.IsCheckedChanged += (_, _) => axis.SortOrder =
            reverse.IsChecked == true ? SortOrder.Ascending : SortOrder.Descending;
        return new("Compare positive and negative changes", chart, StretchSample: true, OptionsBelow: true, Options: reverse,
            Source: """
                <winui:Chart Height="300">
                  <winui:Chart.Axes>
                    <winui:LinearAxis Minimum="-30" Maximum="30" Spacing="10" Label="Milliseconds" />
                    <winui:CategoryAxis SortOrder="Descending" GridLines="None" />
                  </winui:Chart.Axes>
                  <winui:BarSeries Orientation="Horizontal" XValues="{Binding Names}" YValues="{Binding Changes}"
                                   Fill="#328BE8" ShowDataLabels="True" />
                </winui:Chart>
                """);
    }

    private static SettingsCard Setting(string name = "Notifications") => new()
    {
        Header = name, Icon = new FontIcon { Glyph = "\uEA8F" },
        ActionContent = new Controls.ToggleSwitch { IsOn = true }
    };

    private static GalleryExampleSpec Choices()
    {
        var choices = new RadioButtons
        {
            Header = "Display density", ItemsSource = new[] { "Compact", "Standard", "Comfortable" },
            MaxColumns = 3, SelectedIndex = 1
        };
        var output = new TextBlock { Text = choices.SelectedItem?.ToString() };
        choices.SelectionChanged += (_, args) => output.Text = args.AddedItem?.ToString();
        return new("Use the arrow keys to select an option", choices, output,
            Source: """<winui:RadioButtons Header="Display density" ItemsSource="{Binding Densities}" MaxColumns="3" SelectedIndex="1" />""");
    }

    private static GalleryExampleSpec Pages()
    {
        var pages = new PagerControl
        {
            NumberOfPages = 25, SelectedPageIndex = 11,
            DisplayMode = PagerControlDisplayMode.ButtonPanel,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        var edges = new CheckBox { Content = "Include first and last page numbers", IsChecked = true };
        edges.IsCheckedChanged += (_, _) => pages.ButtonPanelAlwaysShowFirstLastPageIndex = edges.IsChecked == true;
        var output = new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, Opacity = .78 };
        pages.SelectedIndexChanged += (_, args) => output.Text = $"Page {args.NewPageIndex + 1} of {pages.NumberOfPages}";
        var sample = new StackPanel { Spacing = 10, Children = { pages, output } };
        return new("Select a page or jump to either end", sample, Options: edges, OptionsBelow: true,
            Source: """<winui:PagerControl DisplayMode="ButtonPanel" NumberOfPages="25" SelectedPageIndex="11" />""",
            StretchSample: true);
    }

    private static GalleryExampleSpec PageInput()
    {
        var pages = new PagerControl { NumberOfPages = 9, SelectedPageIndex = 3 };
        var count = new WinUI.Avalonia.Controls.ComboBox
        {
            Header = "Number of pages", Width = 165,
            ItemsSource = new[] { 5, 9, 10, 200 }, SelectedIndex = 1
        };
        count.SelectionChanged += (_, _) =>
        {
            if (count.SelectedItem is int total) pages.NumberOfPages = total;
        };
        return new("Switch automatically from a list to a number field at ten pages", pages, Options: count,
            OptionsWidth: 200,
            Source: """<winui:PagerControl DisplayMode="Auto" NumberOfPages="9" SelectedPageIndex="3" />""");
    }

    private static GalleryExampleSpec OpenEndedPages()
    {
        var pages = new PagerControl
        {
            NumberOfPages = -1, PrefixText = "Page",
            FirstButtonVisibility = PagerControlButtonVisibility.HiddenOnEdge,
            PreviousButtonVisibility = PagerControlButtonVisibility.HiddenOnEdge
        };
        var output = new TextBlock { Text = "No last page", TextWrapping = TextWrapping.Wrap };
        pages.SelectedIndexChanged += (_, args) =>
        {
            output.Text = args.PreviousPageIndex < 0 ? "No last page" :
                $"Page {args.PreviousPageIndex + 1} → Page {args.NewPageIndex + 1}";
        };
        return new("Navigate a collection with an unknown page count", pages, output,
            Source: """<winui:PagerControl NumberOfPages="-1" FirstButtonVisibility="HiddenOnEdge" PreviousButtonVisibility="HiddenOnEdge" />""");
    }

    private static GalleryExampleSpec LayoutExample()
    {
        var layout = new UniformGridLayout { MinItemWidth = 118, MinItemHeight = 56, MaximumRowsOrColumns = 4, ItemsStretch = UniformGridLayoutItemsStretch.Fill, HorizontalSpacing = 8, VerticalSpacing = 8 };
        var panel = new LayoutPanel { Layout = layout, Padding = new Thickness(8), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8), BorderBrush = Brush.Parse("#708293AB") };
        for (var i = 0; i < 8; i++)
        {
            var tile = Pane((i + 1).ToString(), i % 2 == 0 ? "#2457BE" : "#6844BA");
            tile.MinHeight = 52;
            panel.Children.Add(tile);
        }
        var settings = new RadioButtons { ItemsSource = new[] { "Fill", "Center", "Stack" }, MaxColumns = 3, SelectedIndex = 0 };
        settings.SelectionChanged += (_, _) =>
        {
            layout.ItemsStretch = settings.SelectedIndex == 1 ? UniformGridLayoutItemsStretch.None : UniformGridLayoutItemsStretch.Fill;
            layout.ItemsJustification = UniformGridLayoutItemsJustification.Center;
            panel.Layout = settings.SelectedIndex == 2 ? new StackLayout { Spacing = 6 } : layout;
        };
        return new("Change the arrangement without replacing the tiles", panel, StretchSample: true, OptionsBelow: true,
            Options: settings, Source: """
                <winui:LayoutPanel Padding="8">
                  <winui:LayoutPanel.Layout>
                    <winui:UniformGridLayout MinItemWidth="118" MinItemHeight="56" MaximumRowsOrColumns="4" />
                  </winui:LayoutPanel.Layout>
                  <Button Content="First" />
                  <Button Content="Second" />
                </winui:LayoutPanel>
                """);
    }

    private static GalleryExampleSpec WrapExample()
    {
        var grid = new WrapGrid
        {
            Height = 246, ItemWidth = 92, ItemHeight = 60, MaximumRowsOrColumns = 4,
            Orientation = Orientation.Horizontal, HorizontalChildrenAlignment = HorizontalAlignment.Center
        };
        for (var i = 0; i < 14; i++) grid.Children.Add(Pane($"{i+1}", i % 2 == 0 ? "#2457BE" : "#6844BA"));
        var vertical = new CheckBox { Content = "Arrange vertically" };
        vertical.IsCheckedChanged += (_, _) => grid.Orientation = vertical.IsChecked == true ? Orientation.Vertical : Orientation.Horizontal;
        return new("Switch between row and column order", grid, StretchSample: true, OptionsBelow: true, Options: vertical,
            Source: """<winui:WrapGrid Orientation="Horizontal" ItemWidth="92" ItemHeight="60" MaximumRowsOrColumns="4" />""");
    }

    private static GalleryExampleSpec Panes()
    {
        var view = new TwoPaneView
        {
            MinWideModeWidth = 660, Pane1Length = GridLength.Star, Height = 220,
            Pane1 = Pane("01   Library", "#2457BE"), Pane2 = Pane("02   Details", "#7044C6")
        };
        var second = new CheckBox { Content = "Prefer details in single pane mode" };
        second.IsCheckedChanged += (_, _) => view.PanePriority = second.IsChecked == true
            ? TwoPaneViewPriority.Pane2 : TwoPaneViewPriority.Pane1;
        var reverse = new CheckBox { Content = "Reverse pane order" };
        reverse.IsCheckedChanged += (_, _) =>
        {
            view.WideModeConfiguration = reverse.IsChecked == true
                ? TwoPaneViewWideModeConfiguration.RightLeft : TwoPaneViewWideModeConfiguration.LeftRight;
            view.TallModeConfiguration = reverse.IsChecked == true
                ? TwoPaneViewTallModeConfiguration.BottomTop : TwoPaneViewTallModeConfiguration.TopBottom;
        };
        var vertical = new CheckBox { Content = "Stack panes when the window is narrow" };
        vertical.IsCheckedChanged += (_, _) => view.MinTallModeHeight = vertical.IsChecked == true ? 180 : 641;
        var status = new TextBlock { Text = $"Mode: {view.Mode}" };
        view.ModeChanged += (_, _) => status.Text = $"Mode: {view.Mode}";
        var options = new StackPanel { Spacing = 8, Children = { status, vertical, reverse, second } };
        return new("Resize the window to change the layout", view, Options: options, OptionsBelow: true, StretchSample: true,
            Source: """<winui:TwoPaneView MinWideModeWidth="660" Pane1Length="*" Pane1="Library" Pane2="Details" />""");
    }

    private static Border Pane(string text, string hex) => new()
    {
        Background = Brush.Parse(hex), Margin = new Thickness(2), CornerRadius = new CornerRadius(6),
        Child = new TextBlock { Text = text, FontSize = 22, Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
    };

    private static GalleryExampleSpec Drawing()
    {
        var canvas = new InkCanvas { Height = 240, Background = Brushes.White };
        var pen = new InkToolbar { TargetInkCanvas = canvas, SelectedThickness = 5 };
        var clear = new Button { Content = "Clear" };
        var undo = new Button { Content = "Undo" };
        var redo = new Button { Content = "Redo" };
        clear.Click += (_, _) => canvas.Clear();
        undo.Click += (_, _) => canvas.Undo();
        redo.Click += (_, _) => canvas.Redo();
        void UpdateHistory()
        {
            undo.IsEnabled = canvas.CanUndo;
            redo.IsEnabled = canvas.CanRedo;
            clear.IsEnabled = canvas.Strokes.Count != 0;
        }
        canvas.HistoryChanged += (_, _) => UpdateHistory();
        UpdateHistory();
        var bar = new StackPanel { Spacing = 8, Orientation = Orientation.Horizontal, Children = { undo, redo, clear } };
        var hint = new TextBlock
        {
            Text = "Drag a guide to move it. Scroll over it to rotate. Select the eraser twice to clear all ink.",
            TextWrapping = TextWrapping.Wrap
        };
        var content = new StackPanel { Spacing = 12, Children = { pen, canvas, bar, hint } };
        return new("Choose a pen and draw on the canvas", content, StretchSample: true,
            Source: """
                <StackPanel>
                    <winui:InkToolbar TargetInkCanvas="{Binding #Canvas}" />
                    <winui:InkCanvas x:Name="Canvas" Height="240" Background="White" />
                </StackPanel>
                """);
    }

    private static GalleryExampleSpec SectionBrowser()
    {
        string[] headings = ["Collections", "Albums", "Artists", "Favorites"];
        string[] colors = ["#1453B9", "#6347C4", "#046B7A", "#B2434D"];
        var hub = new Hub { Header = "Library", Height = 244 };
        var status = new TextBlock { Text = "Select a heading to focus its section.", TextWrapping = TextWrapping.Wrap };
        var navigation = new WrapPanel();
        for (var i = 0; i < headings.Length; i++)
        {
            var content = Pane($"{i + 1:00}", colors[i]);
            content.Height = 136;
            var section = new HubSection { Header = headings[i], IsHeaderInteractive = true, Width = 256, Content = content };
            hub.Sections.Add(section);
            var button = new Button { Content = headings[i], Margin = new Thickness(0, 0, 6, 6) };
            button.Click += (_, _) => hub.ScrollToSection(section);
            navigation.Children.Add(button);
        }
        hub.SizeChanged += (_, e) =>
        {
            var available = e.NewSize.Width;
            var count = Math.Max(1, (int)((available + 24) / 256));
            foreach (var item in hub.Sections) item.Width = Math.Max(1, (available + 24) / count - 24);
        };
        hub.SectionHeaderClick += (_, e) =>
        {
            hub.ScrollToSection(e.Section);
            status.Text = $"Selected {e.Section.Header}";
        };
        return new("Navigate between sections", new StackPanel { Spacing = 12, Children = { hub, navigation, status } },
            StretchSample: true, Source: """
                <winui:Hub Header="Library" Height="268">
                  <winui:HubSection Header="Collections" Width="256" IsHeaderInteractive="True">
                    <TextBlock Text="Recent collections" />
                  </winui:HubSection>
                  <winui:HubSection Header="Albums" Width="256" />
                </winui:Hub>
                """);
    }

    private static GalleryExampleSpec ApplicationBar()
    {
        var status = new TextBlock { Text = "Choose More to show the actions.", TextWrapping = TextWrapping.Wrap };
        var bar = new AppBar { ClosedDisplayMode = AppBarClosedDisplayMode.Minimal };
        var pin = new AppBarToggleButton { Icon = new SymbolIcon { Symbol = Symbol.Pin }, Label = "Pin" };
        var save = new AppBarButton { Icon = new SymbolIcon { Symbol = Symbol.Save }, Label = "Save" };
        bar.Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Children = { pin, save } };
        save.Click += (_, _) => { status.Text = "Saved"; bar.IsOpen = false; };
        pin.Click += (_, _) =>
        {
            bar.IsSticky = pin.IsChecked == true;
            status.Text = bar.IsSticky ? "Pinned. Select More to close." : "Click outside the bar to close it.";
        };
        return new("Open the bar and pin it to keep the actions visible", new StackPanel
        {
            MinHeight = 110, Spacing = 12, Children = { status, bar }
        }, StretchSample: true, Source: """
            <winui:AppBar ClosedDisplayMode="Minimal">
              <StackPanel Orientation="Horizontal" Spacing="4">
                <winui:AppBarToggleButton Label="Pin" />
                <winui:AppBarButton Label="Save" />
              </StackPanel>
            </winui:AppBar>
            """);
    }

    private static GalleryExampleSpec Document()
    {
        var stack = new StackPanel();
        string[] sections = ["Library", "Albums", "Artists", "Tracks", "Playlists"];
        var viewer = new ScrollView
        {
            Content = stack, Height = 240,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden
        };
        var scroll = new AnnotatedScrollBar { Width = 116, SmallChange = 48 };
        viewer.VerticalScrollController = scroll.ScrollController;
        scroll.DetailLabelRequested += (_, e) =>
        {
            var index = (int)Math.Round(e.ScrollOffset / 240);
            e.Content = $"{index + 1} / {sections.Length}   {sections[index]}";
        };
        for (var i = 0; i < sections.Length; i++)
        {
            var pane = Pane(sections[i], i % 2 == 0 ? "#2457BE" : "#7044C6");
            pane.Height = 236;
            stack.Children.Add(pane);
            scroll.Labels.Add(new AnnotatedScrollBarLabel(sections[i], i * 240));
        }
        Grid.SetColumn(scroll, 1);
        var layout = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { viewer, scroll } };
        return new("Drag the scrollbar to jump between sections", layout, StretchSample: true,
            Source: """
                <Grid ColumnDefinitions="*,Auto">
                  <ScrollViewer Name="DocumentViewer" Height="240" VerticalScrollBarVisibility="Hidden">
                    <StackPanel Height="1200" />
                  </ScrollViewer>
                  <winui:AnnotatedScrollBar Grid.Column="1" Target="{Binding #DocumentViewer}" SmallChange="48" />
                </Grid>
                """);
    }
}
