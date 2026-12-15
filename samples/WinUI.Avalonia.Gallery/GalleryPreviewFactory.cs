using Expander = WinUI.Avalonia.Controls.Expander;
using Flyout = WinUI.Avalonia.Controls.Flyout;
using TreeViewItem = Avalonia.Controls.TreeViewItem;
using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Layout;
using Avalonia.Media;
using WinUI.Avalonia.Controls;
using SplitView = WinUI.Avalonia.Controls.SplitView;
using SplitViewPanePlacement = WinUI.Avalonia.Controls.SplitViewPanePlacement;
using WinButton = Avalonia.Controls.Button;
using WinDropDownButton = WinUI.Avalonia.Controls.DropDownButton;
using WinSplitButton = WinUI.Avalonia.Controls.SplitButton;
using WinToggleSplitButton = WinUI.Avalonia.Controls.ToggleSplitButton;
using WinToggleSwitch = WinUI.Avalonia.Controls.ToggleSwitch;
using WinCalendarDatePicker = WinUI.Avalonia.Controls.CalendarDatePicker;
using WinDatePicker = WinUI.Avalonia.Controls.DatePicker;
using WinTimePicker = WinUI.Avalonia.Controls.TimePicker;
using WinPathIcon = WinUI.Avalonia.Controls.PathIcon;
using WinMenuFlyout = WinUI.Avalonia.Controls.MenuFlyout;
using WinMenuFlyoutItem = WinUI.Avalonia.Controls.MenuFlyoutItem;
using WinMenuItem = Avalonia.Controls.MenuItem;
using WinTextBox = WinUI.Avalonia.Controls.TextBox;
using WinComboBox = WinUI.Avalonia.Controls.ComboBox;
using WinColorPicker = WinUI.Avalonia.Controls.ColorPicker;
using WinProgressBar = WinUI.Avalonia.Controls.ProgressBar;
using WinProgressRing = WinUI.Avalonia.Controls.ProgressRing;
using WinListView = WinUI.Avalonia.Controls.ListView;
using WinGridView = WinUI.Avalonia.Controls.GridView;
using WinTreeView = WinUI.Avalonia.Controls.TreeView;
using WinInfoBar = WinUI.Avalonia.Controls.InfoBar;
using WinInfoBadge = WinUI.Avalonia.Controls.InfoBadge;
using WinSlider = WinUI.Avalonia.Controls.Slider;

namespace WinUI.Avalonia.Gallery;

using ScrollViewer = global::Avalonia.Controls.ScrollViewer;

public static class GalleryPreviewFactory
{
    public static GalleryPreview Create(GalleryItemInfo item) => item.Id switch
    {
        "button" => Buttons(),
        "checkbox" => CheckBoxSample(),
        "colorpicker" => ColorPickerSample(),
        "combobox" => ComboBoxSample(),
        "dropdownbutton" => DropDownButtonSample(),
        "hyperlinkbutton" => HyperlinkButtonSample(),
        "radiobutton" => RadioButtonSample(),
        "rating" => RatingSample(),
        "repeatbutton" => RepeatButtonSample(),
        "slider" => SliderSample(),
        "splitbutton" => SplitButtonSample(),
        "togglebutton" => ToggleButtonSample(),
        "togglesplitbutton" => ToggleSplitButtonSample(),
        "toggleswitch" => ToggleSwitchSample(),
        "flipview" => FlipViewSample(),
        "gridview" => GridViewSample(),
        "itemsrepeater" => ItemsRepeaterSample(),
        "itemsview" => ItemsViewSample(),
        "listview" => ListViewSample(),
        "pulltorefresh" => PullToRefreshSample(),
        "treeview" => TreeViewSample(),
        "calendardatepicker" => CalendarDatePickerSample(),
        "calendarview" => CalendarViewSample(),
        "datepicker" => DatePickerSample(),
        "timepicker" => TimePickerSample(),
        "contentdialog" => ContentDialogSample(),
        "flyout" => FlyoutSample(),
        "popup" => PopupSample(),
        "teachingtip" => TeachingTipSample(),
        "border" => BorderSample(),
        "canvas" => CanvasSample(),
        "expander" => ExpanderSample(),
        "grid" => GridSample(),
        "relativepanel" => RelativePanelSample(),
        "splitview" => SplitViewSample(),
        "stackpanel" => StackPanelSample(),
        "variablesizedwrapgrid" => VariableSizedWrapGridSample(),
        "viewbox" => ViewboxSample(),
        "captureelement" => CaptureElementSample(),
        "image" => ImageSample(),
        "mediaplayerelement" => MediaPlayerElementSample(),
        "personpicture" => PersonPictureSample(),
        "appbarbutton" => AppBarButtonSample(),
        "appbarseparator" => AppBarSeparatorSample(),
        "toggleappbarbutton" => AppBarToggleButtonSample(),
        "commandbar" => CommandBarSample(),
        "commandbarflyout" => CommandBarFlyoutSample(),
        "menubar" => MenuBarSample(),
        "menuflyout" => MenuFlyoutSample(),
        "standarduicommand" => StandardUICommandSample(),
        "swipecontrol" => SwipeControlSample(),
        "xamluicommand" => XamlUICommandSample(),
        "pagetransition" => PageTransitionSample(),
        "parallaxview" => ParallaxSample(),
        "breadcrumbbar" => BreadcrumbBarSample(),
        "navigationview" => NavigationViewSample(),
        "pivot" => PivotSample(),
        "selectorbar" => SelectorBarSample(),
        "tabview" => TabViewSample(),
        "pipspager" => PipsPagerSample(),
        "scrollview" => ScrollViewSample(),
        "scrollviewer" => ScrollViewerSample(),
        "semanticzoom" => SemanticZoomSample(),
        "infobadge" => InfoBadgeSample(),
        "infobar" => InfoBarSample(),
        "progressbar" => ProgressBarSample(),
        "progressring" => ProgressRingSample(),
        "tooltip" => ToolTipSample(),
        "acrylic" => AcrylicSample(),
        "animatedicon" => AnimatedIconSample(),
        "compactsizing" => CompactSizingSample(),
        "iconelement" => IconElementSample(),
        "line" => LineSample(),
        "radialgradientbrush" => RadialGradientSample(),
        "systembackdrops" => SystemBackdropSample(),
        "systembackdropelement" => SystemBackdropElementSample(),
        "themeshadow" => ThemeShadowSample(),
        "autosuggestbox" => AutoSuggestBoxSample(),
        "numberbox" => NumberBoxSample(),
        "passwordbox" => PasswordBoxSample(),
        "richeditbox" => RichEditBoxSample(),
        "richtextblock" => RichTextBlockSample(),
        "textblock" => TextBlockSample(),
        "textbox" => TextBoxSample(),
        "createmultiplewindows" => MultipleWindowsSample(),
        "titlebar" => TitleBarSample(),
        _ when ExtendedSamples.Create(item.Id) is [var example] =>
            new GalleryPreview(example.Sample, example.Source, example.Header, example.Output, example.Options),
        _ => throw new ArgumentOutOfRangeException(nameof(item), item.Id, "No gallery preview is registered for this item."),
    };

    private static GalleryPreview P(Control content, string header, string source, Control? output = null, Control? options = null) =>
        new(content, source, header, output, options);

    private static TextBlock T(string text, double size = 14, bool secondary = false) => new()
    {
        Text = text,
        FontSize = size,
        TextWrapping = TextWrapping.Wrap,
        Foreground = secondary ? Res("TextFillColorSecondaryBrush") : null,
    };

    private static IBrush Res(string key)
    {
        if (Application.Current?.TryFindResource(key, out var value) == true && value is IBrush brush)
            return brush;
        return Brushes.Transparent;
    }

    private static StackPanel V(params Control[] children)
    {
        var panel = new StackPanel { Spacing = 12 };
        foreach (var child in children)
            panel.Children.Add(child);
        return panel;
    }

    private static StackPanel H(params Control[] children)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        foreach (var child in children)
            panel.Children.Add(child);
        return panel;
    }

    private static WinButton B(string text, Action? click = null)
    {
        var button = new WinButton { Content = text };
        if (click is not null)
            button.Click += (_, _) => click();
        return button;
    }

    private static GalleryPreview Buttons() => P(
        H(
            B("Standard"),
            new WinButton { Content = "Accent", Classes = { "accent" } },
            new WinButton { Content = "Subtle", Classes = { "subtle" } }),
        "Buttons",
        "<Button Content=\"Standard\" />\n<Button Classes=\"accent\" Content=\"Accent\" />\n<Button Classes=\"subtle\" Content=\"Subtle\" />");

    private static GalleryPreview CheckBoxSample()
    {
        var check = new CheckBox { Content = "Two-state CheckBox", IsChecked = true };
        return P(check, "A 2-state CheckBox.", "<CheckBox Content=\"Two-state CheckBox\" IsChecked=\"True\" />");
    }

    private static GalleryPreview ColorPickerSample() => P(
        new WinColorPicker { IsAlphaEnabled = true, Color = Colors.DodgerBlue, Width = 320 },
        "A ColorPicker with alpha enabled.",
        "<winui:ColorPicker IsAlphaEnabled=\"True\" Color=\"DodgerBlue\" />");

    private static GalleryPreview ComboBoxSample()
    {
        var combo = new WinComboBox { Width = 240 };
        combo.Items.Add("Blue");
        combo.Items.Add("Green");
        combo.Items.Add("Yellow");
        combo.SelectedIndex = 0;
        return P(combo, "A ComboBox with inline items.", "<winui:ComboBox SelectedIndex=\"0\">\n  <x:String>Blue</x:String>\n  <x:String>Green</x:String>\n</winui:ComboBox>");
    }

    private static GalleryPreview DropDownButtonSample()
    {
        var button = new WinDropDownButton { Content = "Open menu" };
        var flyout = new Flyout
        {
            Content = V(B("Cut"), B("Copy"), B("Paste")),
        };
        button.Flyout = flyout;
        return P(button, "A DropDownButton with a flyout.", "<winui:DropDownButton Content=\"Open menu\">\n  <winui:DropDownButton.Flyout>\n    <Flyout>...</Flyout>\n  </winui:DropDownButton.Flyout>\n</winui:DropDownButton>");
    }

    private static GalleryPreview HyperlinkButtonSample() => P(
        new HyperlinkButton { Content = "HyperlinkButton", NavigateUri = new Uri("https://learn.microsoft.com/windows/apps/winui/") },
        "A HyperlinkButton that navigates to the WinUI documentation.",
        "<HyperlinkButton Content=\"HyperlinkButton\" NavigateUri=\"https://learn.microsoft.com/windows/apps/winui/\" />");

    private static GalleryPreview RadioButtonSample()
    {
        var group = new StackPanel { Spacing = 4 };
        group.Children.Add(new RadioButton { Content = "Option A", IsChecked = true, GroupName = "sample" });
        group.Children.Add(new RadioButton { Content = "Option B", GroupName = "sample" });
        return P(group, "A group of mutually exclusive RadioButtons.", "<RadioButton Content=\"Option A\" GroupName=\"sample\" IsChecked=\"True\" />\n<RadioButton Content=\"Option B\" GroupName=\"sample\" />");
    }

    private static GalleryPreview RatingSample() => P(
        new RatingControl { Value = 3, MaxRating = 5, Caption = "Rate this sample" },
        "A RatingControl with a caption.",
        "<winui:RatingControl Value=\"3\" MaxRating=\"5\" Caption=\"Rate this sample\" />");

    private static GalleryPreview RepeatButtonSample() => P(
        new RepeatButton { Content = "Hold to repeat" },
        "A RepeatButton that raises Click repeatedly while held.",
        "<RepeatButton Content=\"Hold to repeat\" />");

    private static GalleryPreview SliderSample()
    {
        var slider = new WinSlider { Minimum = 0, Maximum = 100, Value = 45, Width = 280 };
        return P(slider, "A Slider with a value between 0 and 100.", "<winui:Slider Minimum=\"0\" Maximum=\"100\" Value=\"45\" />");
    }

    private static GalleryPreview SplitButtonSample()
    {
        var button = new WinSplitButton { Content = "Primary action" };
        button.Flyout = new Flyout { Content = V(B("Option one"), B("Option two")) };
        return P(button, "A SplitButton with a primary action and a flyout.", "<winui:SplitButton Content=\"Primary action\">\n  <winui:SplitButton.Flyout>...</winui:SplitButton.Flyout>\n</winui:SplitButton>");
    }

    private static GalleryPreview ToggleButtonSample() => P(
        new ToggleButton { Content = "ToggleButton", IsChecked = true },
        "A ToggleButton in the checked state.",
        "<ToggleButton Content=\"ToggleButton\" IsChecked=\"True\" />");

    private static GalleryPreview ToggleSplitButtonSample() => P(
        new WinToggleSplitButton { Content = "Toggle split", IsChecked = true },
        "A ToggleSplitButton in the checked state.",
        "<winui:ToggleSplitButton Content=\"Toggle split\" IsChecked=\"True\" />");

    private static GalleryPreview ToggleSwitchSample() => P(
        new WinToggleSwitch { OnContent = "On", OffContent = "Off", IsChecked = true },
        "A ToggleSwitch with On and Off content.",
        "<winui:ToggleSwitch OnContent=\"On\" OffContent=\"Off\" IsChecked=\"True\" />");

    private static GalleryPreview FlipViewSample()
    {
        var flip = new FlipView { Width = 420, Height = 180 };
        flip.Items.Add(new Border { Background = new SolidColorBrush(Color.Parse("#0F6CBD")), Child = T("Page 1", 24) });
        flip.Items.Add(new Border { Background = new SolidColorBrush(Color.Parse("#3A3A3A")), Child = T("Page 2", 24) });
        flip.Items.Add(new Border { Background = new SolidColorBrush(Color.Parse("#7A3E9D")), Child = T("Page 3", 24) });
        return P(flip, "A FlipView with three pages.", "<winui:FlipView>\n  <Border Background=\"#0F6CBD\" />\n  <Border Background=\"#3A3A3A\" />\n</winui:FlipView>");
    }

    private static GalleryPreview GridViewSample()
    {
        var view = new WinGridView { Width = 420, Height = 220 };
        for (var i = 1; i <= 8; i++)
            view.Items.Add($"Item {i}");
        return P(view, "A GridView with a collection of items.", "<winui:GridView ItemsSource=\"{Binding Items}\" />");
    }

    private static GalleryPreview ItemsRepeaterSample()
    {
        var repeater = new ItemsRepeater
        {
            ItemsSource = Enumerable.Range(1, 6).Select(i => $"Item {i}").ToArray(),
            Layout = new StackLayout { Spacing = 4 },
            ItemTemplate = new FuncDataTemplate<object>((_, _) => new Border
            {
                Background = Res("ControlFillColorDefaultBrush"),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(12),
                Child = new TextBlock { Text = "\uE8FD" },
            }),
        };
        return P(repeater, "An ItemsRepeater with a StackLayout.", "<winui:ItemsRepeater ItemsSource=\"{Binding Items}\">\n  <winui:ItemsRepeater.Layout><winui:StackLayout /></winui:ItemsRepeater.Layout>\n</winui:ItemsRepeater>");
    }

    private static GalleryPreview ItemsViewSample()
    {
        var view = new ItemsView { Height = 240, Layout = new UniformGridLayout { ItemsStretch = UniformGridLayoutItemsStretch.Fill, HorizontalSpacing = 8, VerticalSpacing = 8, MinItemWidth = 160, MinItemHeight = 80 } };
        for (var i = 1; i <= 8; i++)
            view.Items.Add($"Item {i}");
        return P(view, "An ItemsView using a uniform grid layout.", "<winui:ItemsView ItemsSource=\"{Binding Items}\">\n  <winui:ItemsView.Layout><winui:UniformGridLayout /></winui:ItemsView.Layout>\n</winui:ItemsView>");
    }

    private static GalleryPreview ListViewSample()
    {
        var view = new WinListView { Width = 420, Height = 260, SelectionMode = ListViewSelectionMode.Single };
        for (var i = 1; i <= 6; i++)
            view.Items.Add($"List item {i}");
        view.SelectedIndex = 0;
        return P(view, "A ListView with selection support.", "<winui:ListView ItemsSource=\"{Binding Items}\" SelectionMode=\"Single\" />");
    }

    private static GalleryPreview PullToRefreshSample() => P(
        new PullToRefresh { Height = 240, Content = V(T("Pull down to refresh."), T("Only supported on touch input.", 12, true)) },
        "A pull to refresh container.",
        "<winui:PullToRefresh>\n  <TextBlock Text=\"Pull down to refresh.\" />\n</winui:PullToRefresh>");

    private static GalleryPreview TreeViewSample()
    {
        var root = new TreeViewItem { Header = "Documents", IsExpanded = true };
        root.Items.Add(new TreeViewItem { Header = "Report.docx" });
        root.Items.Add(new TreeViewItem { Header = "Budget.xlsx" });
        var view = new WinTreeView { Width = 360, Height = 240 };
        view.Items.Add(root);
        return P(view, "A TreeView with nested nodes.", "<winui:TreeView>\n  <winui:TreeViewItem Header=\"Documents\" IsExpanded=\"True\">...</winui:TreeViewItem>\n</winui:TreeView>");
    }

    private static GalleryPreview CalendarDatePickerSample() => P(
        new WinCalendarDatePicker { PlaceholderText = "Select a date", Width = 260 },
        "A CalendarDatePicker.",
        "<winui:CalendarDatePicker PlaceholderText=\"Select a date\" />");

    private static GalleryPreview CalendarViewSample() => P(
        new CalendarView { SelectionMode = CalendarViewSelectionMode.Single, Width = 420 },
        "A CalendarView with single selection.",
        "<winui:CalendarView SelectionMode=\"Single\" />");

    private static GalleryPreview DatePickerSample() => P(
        new WinDatePicker { Width = 260 },
        "A DatePicker.",
        "<winui:DatePicker />");

    private static GalleryPreview TimePickerSample() => P(
        new WinTimePicker { Width = 260, ClockIdentifier = "24HourClock" },
        "A TimePicker using a 24 hour clock.",
        "<winui:TimePicker ClockIdentifier=\"24HourClock\" />");

    private static GalleryPreview ContentDialogSample()
    {
        var output = T("No dialog has been shown yet.", 12, true);
        var button = B("Show dialog", () => _ = ShowDialog(button: output));
        return P(button, "A ContentDialog hosted in the window overlay.", "<winui:ContentDialog Title=\"Delete this file?\" PrimaryButtonText=\"Delete\" CloseButtonText=\"Cancel\" />", output);
    }

    private static async System.Threading.Tasks.Task ShowDialog(TextBlock button)
    {
        if (TopLevel.GetTopLevel(button) is not { } owner)
            return;
        var dialog = new ContentDialog
        {
            Title = "Delete this file?",
            Content = T("This action cannot be undone."),
            PrimaryButtonText = "Delete",
            CloseButtonText = "Cancel",
        };
        var result = await dialog.ShowAsync(owner);
        button.Text = $"Dialog result: {result}.";
    }

    private static GalleryPreview FlyoutSample()
    {
        var button = B("Open flyout");
        button.Flyout = new Flyout
        {
            Content = V(
                T("Flyout content", 16),
                T("Flyouts host arbitrary content with a Fluent overlay surface.", 12, true),
                B("Close")),
        };
        return P(button, "A Flyout attached to a button.", "<Button Content=\"Open flyout\">\n  <Button.Flyout>\n    <Flyout>...</Flyout>\n  </Button.Flyout>\n</Button>");
    }

    private static GalleryPreview PopupSample()
    {
        var button = B("Show popup");
        var popup = new Popup
        {
            PlacementTarget = button,
            Placement = PlacementMode.Bottom,
            Child = new Border
            {
                Background = Res("CardBackgroundFillColorDefaultBrush"),
                BorderBrush = Res("ControlStrokeColorDefaultBrush"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16),
                Child = T("Popup content"),
            },
        };
        button.Click += (_, _) => popup.IsOpen = !popup.IsOpen;
        return P(H(button, popup), "A Popup positioned below its target.", "<Popup PlacementTarget=\"{Binding #Target}\" Placement=\"Bottom\">\n  <Border>Popup content</Border>\n</Popup>");
    }

    private static GalleryPreview TeachingTipSample()
    {
        var button = B("Show teaching tip");
        var tip = new TeachingTip
        {
            Title = "Teaching tip",
            Subtitle = "Point out a feature with an anchored, light-dismissible callout.",
            Target = button,
            PreferredPlacement = TeachingTipPlacementMode.Bottom,
            ActionButtonContent = "Got it",
            CloseButtonContent = "Close",
        };
        button.Click += (_, _) => tip.IsOpen = true;
        return P(H(button, tip), "A TeachingTip anchored to a button.", "<winui:TeachingTip Title=\"Teaching tip\" Target=\"{Binding #Target}\" IsOpen=\"True\" />");
    }

    private static GalleryPreview BorderSample()
    {
        var border = new Border
        {
            Width = 280,
            Height = 120,
            Background = Res("ControlFillColorDefaultBrush"),
            BorderBrush = Res("ControlStrokeColorDefaultBrush"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16),
            Child = T("Content inside a Border."),
        };
        return P(border, "A Border with a background, stroke and corner radius.", "<Border Background=\"{ThemeResource ControlFillColorDefaultBrush}\"\n        BorderThickness=\"1\" CornerRadius=\"8\" Padding=\"16\">\n  <TextBlock Text=\"Content inside a Border.\" />\n</Border>");
    }

    private static GalleryPreview CanvasSample()
    {
        var canvas = new Canvas { Width = 300, Height = 160 };
        canvas.Children.Add(new Rectangle { Width = 90, Height = 54, Fill = new SolidColorBrush(Color.Parse("#0F6CBD")),  });
        Canvas.SetLeft(canvas.Children[0], 16);
        Canvas.SetTop(canvas.Children[0], 20);
        canvas.Children.Add(new Ellipse { Width = 62, Height = 62, Fill = new SolidColorBrush(Color.Parse("#60CDFF")) });
        Canvas.SetLeft(canvas.Children[1], 160);
        Canvas.SetTop(canvas.Children[1], 62);
        return P(canvas, "A Canvas with absolute positioned children.", "<Canvas Width=\"300\" Height=\"160\">\n  <Rectangle Canvas.Left=\"16\" Canvas.Top=\"20\" Width=\"90\" Height=\"54\" />\n</Canvas>");
    }

    private static GalleryPreview ExpanderSample() => P(
        new Expander { Header = "Expander header", Content = T("Expander content is shown when the header is expanded."), IsExpanded = true, Width = 420 },
        "An Expander showing its content.",
        "<winui:Expander Header=\"Expander header\" IsExpanded=\"True\">\n  <TextBlock Text=\"Expander content\" />\n</winui:Expander>");

    private static GalleryPreview GridSample()
    {
        var grid = new Grid { Width = 320, Height = 160, ColumnDefinitions = new ColumnDefinitions("*,*"), RowDefinitions = new RowDefinitions("*,*") };
        var colors = new[] { "#0F6CBD", "#60CDFF", "#3A3A3A", "#7A3E9D" };
        for (var i = 0; i < 4; i++)
        {
            var cell = new Border { Background = new SolidColorBrush(Color.Parse(colors[i])), Margin = new Thickness(2) };
            Grid.SetColumn(cell, i % 2);
            Grid.SetRow(cell, i / 2);
            grid.Children.Add(cell);
        }
        return P(grid, "A Grid with two rows and two columns.", "<Grid ColumnDefinitions=\"*,*\" RowDefinitions=\"*,*\">\n  <Border Grid.Row=\"0\" Grid.Column=\"0\" />\n</Grid>");
    }

    private static GalleryPreview RelativePanelSample()
    {
        var panel = new RelativePanel { Width = 360, Height = 180 };
        var first = new Border { Width = 120, Height = 60, Background = new SolidColorBrush(Color.Parse("#0F6CBD")), Child = T("Target") };
        var second = new Border { Width = 120, Height = 60, Background = new SolidColorBrush(Color.Parse("#3A3A3A")), Child = T("Aligned") };
        RelativePanel.SetAlignRightWithPanel(second, true);
        RelativePanel.SetBelow(second, first);
        panel.Children.Add(first);
        panel.Children.Add(second);
        return P(panel, "A RelativePanel aligning children to each other.", "<RelativePanel>\n  <Border x:Name=\"Target\" />\n  <Border RelativePanel.Below=\"Target\" RelativePanel.AlignRightWithPanel=\"True\" />\n</RelativePanel>");
    }

    private static GalleryPreview SplitViewSample()
    {
        var view = new SplitView { Width = 520, Height = 260, IsPaneOpen = true, OpenPaneLength = 180, PanePlacement = SplitViewPanePlacement.Left };
        view.Pane = new Border { Background = Res("LayerFillColorDefaultBrush"), Child = V(T("Pane"), T("Navigation content", 12, true)) };
        view.Content = new Border { Background = Res("ControlFillColorDefaultBrush"), Child = T("SplitView content") };
        return P(view, "A SplitView with its pane open.", "<winui:SplitView IsPaneOpen=\"True\" OpenPaneLength=\"180\">\n  <winui:SplitView.Pane>...</winui:SplitView.Pane>\n  <TextBlock Text=\"Content\" />\n</winui:SplitView>");
    }

    private static GalleryPreview StackPanelSample()
    {
        var stack = new StackPanel { Spacing = 8 };
        for (var i = 1; i <= 3; i++)
            stack.Children.Add(new Border { Width = 240, Height = 40, Background = Res("ControlFillColorDefaultBrush"), Child = T($"Item {i}") });
        return P(stack, "A vertical StackPanel with three children.", "<StackPanel Spacing=\"8\">\n  <Border Height=\"40\" />\n</StackPanel>");
    }

    private static GalleryPreview VariableSizedWrapGridSample()
    {
        var grid = new VariableSizedWrapGrid { Width = 360, Height = 200, ItemWidth = 96, ItemHeight = 64 };
        for (var i = 1; i <= 5; i++)
            grid.Children.Add(new Border { Background = Res("ControlFillColorDefaultBrush"), Margin = new Thickness(4), Child = T($"Item {i}") });
        return P(grid, "A VariableSizedWrapGrid with wrapping items.", "<winui:VariableSizedWrapGrid ItemWidth=\"96\" ItemHeight=\"64\">...</winui:VariableSizedWrapGrid>");
    }

    private static GalleryPreview ViewboxSample() => P(
        new Viewbox { Width = 240, Height = 120, Child = new TextBlock { Text = "Scaled text", FontSize = 28 } },
        "A Viewbox scaling its content.",
        "<Viewbox Width=\"240\" Height=\"120\">\n  <TextBlock Text=\"Scaled text\" FontSize=\"28\" />\n</Viewbox>");

    private static GalleryPreview CaptureElementSample() => P(
        new CaptureElement { Width = 420, Height = 260, IsMirroring = true },
        "A live camera preview with mirroring enabled.",
        "<winui:CaptureElement IsMirroring=\"True\" Width=\"420\" Height=\"260\" />");

    private static GalleryPreview ImageSample() => P(
        new Image { Width = 320, Height = 180, Stretch = Stretch.UniformToFill, Source = GalleryAssets.Load("avares://WinUI.Avalonia.Gallery/Assets/Home/Slices.png") },
        "An Image displaying a sample asset.",
        "<Image Source=\"Slices.png\" Width=\"320\" Height=\"180\" Stretch=\"UniformToFill\" />");

    private static GalleryPreview MediaPlayerElementSample() => P(
        new MediaPlayerElement
        {
            Width = 520,
            Height = 300,
            Source = "avares://WinUI.Avalonia.Gallery/Assets/sample.mp4",
            AreTransportControlsEnabled = true,
            AutoPlay = false,
        },
        "A MediaPlayerElement with transport controls.",
        "<winui:MediaPlayerElement Source=\"ms-appx:///Assets/sample.mp4\"\n                          AreTransportControlsEnabled=\"True\" />");

    private static GalleryPreview PersonPictureSample() => P(
        new PersonPicture { DisplayName = "Ava Larsen", Initials = "AL", Width = 120, Height = 120 },
        "A PersonPicture with initials.",
        "<winui:PersonPicture DisplayName=\"Ava Larsen\" Initials=\"AL\" />");

    private static GalleryPreview AppBarButtonSample() => P(
        new AppBarButton { Label = "Add", Icon = new SymbolIcon { Symbol = Symbol.Add } },
        "An AppBarButton with an icon and label.",
        "<winui:AppBarButton Label=\"Add\">\n  <winui:AppBarButton.Icon><winui:SymbolIcon Symbol=\"Add\" /></winui:AppBarButton.Icon>\n</winui:AppBarButton>");

    private static GalleryPreview AppBarSeparatorSample() => P(
        H(new AppBarButton { Label = "Add", Icon = new SymbolIcon { Symbol = Symbol.Add } }, new AppBarSeparator(), new AppBarButton { Label = "Delete", Icon = new SymbolIcon { Symbol = Symbol.Delete } }),
        "An AppBarSeparator between two commands.",
        "<winui:AppBarSeparator />");

    private static GalleryPreview AppBarToggleButtonSample() => P(
        new AppBarToggleButton { Label = "Favorite", Icon = new SymbolIcon { Symbol = Symbol.Favorite }, IsChecked = true },
        "An AppBarToggleButton in the checked state.",
        "<winui:AppBarToggleButton Label=\"Favorite\" IsChecked=\"True\" />");

    private static GalleryPreview CommandBarSample()
    {
        var bar = new CommandBar { DefaultLabelPosition = CommandBarDefaultLabelPosition.Bottom };
        bar.PrimaryCommands.Add(new AppBarButton { Label = "Add", Icon = new SymbolIcon { Symbol = Symbol.Add } });
        bar.PrimaryCommands.Add(new AppBarButton { Label = "Edit", Icon = new SymbolIcon { Symbol = Symbol.Edit } });
        bar.SecondaryCommands.Add(new AppBarButton { Label = "Settings", Icon = new SymbolIcon { Symbol = Symbol.Settings } });
        return P(bar, "A CommandBar with primary and overflow commands.", "<winui:CommandBar DefaultLabelPosition=\"Bottom\">\n  <winui:AppBarButton Label=\"Add\" />\n</winui:CommandBar>");
    }

    private static GalleryPreview CommandBarFlyoutSample()
    {
        var button = B("Open command bar flyout");
        var flyout = new CommandBarFlyout();
        flyout.PrimaryCommands.Add(new AppBarButton { Label = "Cut", Icon = new SymbolIcon { Symbol = Symbol.Cut } });
        flyout.PrimaryCommands.Add(new AppBarButton { Label = "Copy", Icon = new SymbolIcon { Symbol = Symbol.Copy } });
        flyout.SecondaryCommands.Add(new AppBarButton { Label = "Delete", Icon = new SymbolIcon { Symbol = Symbol.Delete } });
        button.Flyout = flyout;
        return P(button, "A CommandBarFlyout with primary commands and a menu.", "<winui:CommandBarFlyout AlwaysExpanded=\"False\">\n  <winui:AppBarButton Label=\"Copy\" />\n</winui:CommandBarFlyout>");
    }

    private static GalleryPreview MenuBarSample()
    {
        var bar = new MenuBar();
        var file = new MenuBarItem { Title = "File" };
        file.Items.Add(new WinMenuItem { Header = "New" });
        file.Items.Add(new WinMenuItem { Header = "Open" });
        var edit = new MenuBarItem { Title = "Edit" };
        edit.Items.Add(new WinMenuItem { Header = "Undo" });
        bar.Items.Add(file);
        bar.Items.Add(edit);
        return P(bar, "A MenuBar with two menus.", "<winui:MenuBar>\n  <winui:MenuBarItem Title=\"File\">...</winui:MenuBarItem>\n</winui:MenuBar>");
    }

    private static GalleryPreview MenuFlyoutSample()
    {
        var button = B("Open menu flyout");
        var flyout = new WinMenuFlyout();
        flyout.Items.Add(new WinMenuFlyoutItem { Text = "Cut" });
        flyout.Items.Add(new WinMenuFlyoutItem { Text = "Copy" });
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(new WinMenuFlyoutItem { Text = "Delete" });
        button.Flyout = flyout;
        return P(button, "A MenuFlyout with simple commands.", "<winui:MenuFlyout>\n  <winui:MenuFlyoutItem Text=\"Cut\" />\n  <winui:MenuFlyoutItem Text=\"Copy\" />\n</winui:MenuFlyout>");
    }

    private static GalleryPreview StandardUICommandSample()
    {
        var command = new StandardUICommand(StandardUICommandKind.Copy);
        return P(
            new WinButton { Content = "Copy", Command = command },
            "A Button using a StandardUICommand.",
            "<Button Content=\"Copy\" Command=\"{x:Bind CopyCommand}\" />");
    }

    private static GalleryPreview SwipeControlSample()
    {
        var actions = new SwipeItems { Mode = SwipeMode.Execute };
        actions.Add(new SwipeItem { Text = "Delete", IconSource = new SymbolIconSource { Symbol = Symbol.Delete } });
        var swipe = new SwipeControl
        {
            Width = 420,
            Height = 64,
            LeftItems = actions,
            Content = new Border
            {
                Background = Res("ControlFillColorDefaultBrush"),
                Padding = new Thickness(16),
                Child = T("Swipe this row to reveal commands."),
            },
        };
        return P(swipe, "A SwipeControl with a delete action.", "<winui:SwipeControl>\n  <winui:SwipeControl.LeftItems>\n    <winui:SwipeItems>\n      <winui:SwipeItem Text=\"Delete\" />\n    </winui:SwipeItems>\n  </winui:SwipeControl.LeftItems>\n</winui:SwipeControl>");
    }

    private static GalleryPreview XamlUICommandSample()
    {
        var command = new XamlUICommand { Label = "Custom command" };
        return P(
            new WinButton { Content = "Run custom command", Command = command },
            "A Button bound to a XamlUICommand.",
            "<Button Content=\"Run custom command\" Command=\"{x:Bind CustomCommand}\" />");
    }

    private static GalleryPreview PageTransitionSample()
    {
        var frame = new Frame { Width = 520, Height = 260 };
        frame.Navigate(new Border { Background = new SolidColorBrush(Color.Parse("#0F6CBD")), Child = T("Page one", 24) }, new EntranceNavigationTransitionInfo());
        var next = B("Navigate with slide", () => frame.Navigate(new Border { Background = new SolidColorBrush(Color.Parse("#7A3E9D")), Child = T("Page two", 24) }, new SlideNavigationTransitionInfo()));
        return P(V(frame, next), "A Frame using entrance and slide navigation transitions.", "<winui:Frame>\n  <winui:EntranceNavigationTransitionInfo />\n</winui:Frame>");
    }

    private static GalleryPreview ParallaxSample() => P(
        new ParallaxView
        {
            Height = 220,
            Child = new Border { Background = new SolidColorBrush(Color.Parse("#0F6CBD")), Child = T("Parallax content") },
            VerticalShift = 60,
        },
        "A ParallaxView shifting its child against scroll.",
        "<winui:ParallaxView VerticalShift=\"60\">\n  <Border Background=\"#0F6CBD\" />\n</winui:ParallaxView>");

    private static GalleryPreview BreadcrumbBarSample()
    {
        var bar = new BreadcrumbBar { ItemsSource = new[] { "Home", "Documents", "Project" } };
        return P(bar, "A BreadcrumbBar showing the navigation trail.", "<winui:BreadcrumbBar ItemsSource=\"{Binding Trail}\" />");
    }

    private static GalleryPreview NavigationViewSample()
    {
        var view = new NavigationView
        {
            Width = 560,
            Height = 340,
            PaneDisplayMode = NavigationViewPaneDisplayMode.Left,
            IsPaneOpen = true,
            OpenPaneLength = 200,
            IsSettingsVisible = true,
            PaneTitle = "Navigation",
        };
        view.MenuItems.Add(new NavigationViewItem { Content = "Home", Icon = new SymbolIcon { Symbol = Symbol.Home }, IsSelected = true });
        view.MenuItems.Add(new NavigationViewItem { Content = "Documents", Icon = new SymbolIcon { Symbol = Symbol.Document } });
        view.MenuItems.Add(new NavigationViewItem { Content = "Library", Icon = new SymbolIcon { Symbol = Symbol.Library } });
        view.FooterMenuItems.Add(new NavigationViewItem { Content = "Account", Icon = new SymbolIcon { Symbol = Symbol.Contact } });
        view.Content = T("NavigationView content", 16);
        return P(view, "A NavigationView in expanded mode.", "<winui:NavigationView IsPaneOpen=\"True\" OpenPaneLength=\"200\">\n  <winui:NavigationViewItem Content=\"Home\" />\n</winui:NavigationView>");
    }

    private static GalleryPreview PivotSample()
    {
        var pivot = new Pivot { Width = 480, Height = 220, Title = "Mail", SelectedIndex = 0 };
        pivot.Items.Add(new PivotItem { Header = "Recent", Content = T("Recent documents appear in this pivot page.") });
        pivot.Items.Add(new PivotItem { Header = "Shared", Content = T("Shared documents appear in this pivot page.") });
        pivot.Items.Add(new PivotItem { Header = "Favorites", Content = T("Favorite documents appear in this pivot page.") });
        return P(pivot, "A Pivot with three tabbed pages.", "<winui:Pivot Title=\"Mail\">\n  <winui:PivotItem Header=\"Recent\">...</winui:PivotItem>\n</winui:Pivot>");
    }

    private static GalleryPreview SelectorBarSample()
    {
        var selector = new SelectorBar { SelectedIndex = 0 };
        selector.Items.Add(new SelectorBarItem { Text = "Recent", Icon = Symbol.Clock });
        selector.Items.Add(new SelectorBarItem { Text = "Shared", Icon = Symbol.Share });
        selector.Items.Add(new SelectorBarItem { Text = "Favorites", Icon = Symbol.Favorite });
        return P(selector, "A basic SelectorBar.", "<winui:SelectorBar SelectedIndex=\"0\">\n  <winui:SelectorBarItem Text=\"Recent\" Icon=\"Clock\" />\n  <winui:SelectorBarItem Text=\"Shared\" Icon=\"Share\" />\n  <winui:SelectorBarItem Text=\"Favorites\" Icon=\"Favorite\" />\n</winui:SelectorBar>");
    }

    private static GalleryPreview TabViewSample()
    {
        var tabs = new TabView { Width = 560, Height = 260, IsAddTabButtonVisible = true };
        tabs.Items.Add(new TabViewItem { Header = "Home", Content = T("Home tab content."), IsClosable = false });
        tabs.Items.Add(new TabViewItem { Header = "Documents", Content = T("Documents tab content.") });
        tabs.Items.Add(new TabViewItem { Header = "Settings", Content = T("Settings tab content.") });
        GalleryReferenceSamples.ConfigureTabActions(tabs);
        return P(tabs, "A TabView with a fixed Home tab and two closable tabs.", "<winui:TabView IsAddTabButtonVisible=\"True\">\n  <winui:TabViewItem Header=\"Home\" IsClosable=\"False\" />\n</winui:TabView>");
    }

    private static GalleryPreview PipsPagerSample() => P(
        new PipsPager { NumberOfPages = 8, SelectedPageIndex = 2, MaxVisiblePips = 5 },
        "A PipsPager showing the current page.",
        "<winui:PipsPager NumberOfPages=\"8\" SelectedPageIndex=\"2\" />");

    private static GalleryPreview ScrollViewSample()
    {
        var content = new StackPanel { Spacing = 8 };
        for (var i = 1; i <= 8; i++)
            content.Children.Add(new Border { Height = 52, Background = Res("ControlFillColorDefaultBrush"), Child = T($"Smooth scroll item {i}") });
        return P(new ScrollView { Width = 420, Height = 240, Content = content }, "A ScrollView containing a scrollable stack.", "<winui:ScrollView Width=\"420\" Height=\"240\">\n  <StackPanel>...</StackPanel>\n</winui:ScrollView>");
    }

    private static GalleryPreview ScrollViewerSample()
    {
        var content = new StackPanel { Spacing = 8 };
        for (var i = 1; i <= 8; i++)
            content.Children.Add(T($"ScrollViewer item {i}"));
        return P(new global::WinUI.Avalonia.Controls.ScrollViewer { Width = 420, Height = 220, Content = content }, "A ScrollViewer with vertical scrolling.", "<winui:ScrollViewer Width=\"420\" Height=\"220\">\n  <StackPanel>...</StackPanel>\n</winui:ScrollViewer>");
    }

    private static GalleryPreview SemanticZoomSample()
    {
        var zoom = new SemanticZoom
        {
            Width = 460,
            Height = 260,
            ZoomedInView = new Border { Background = new SolidColorBrush(Color.Parse("#0F6CBD")), Child = T("Zoomed in content", 20) },
            ZoomedOutView = new Border { Background = new SolidColorBrush(Color.Parse("#3A3A3A")), Child = T("Zoomed out content", 20) },
            IsZoomedInViewActive = true,
        };
        return P(zoom, "A SemanticZoom switching between two views.", "<winui:SemanticZoom IsZoomedInViewActive=\"True\">\n  <winui:SemanticZoom.ZoomedInView>...</winui:SemanticZoom.ZoomedInView>\n</winui:SemanticZoom>");
    }

    private static GalleryPreview InfoBadgeSample() => P(
        H(
            new WinInfoBadge { Value = 5 },
            new WinInfoBadge { Value = 12, Background = new SolidColorBrush(Color.Parse("#C42B1C")) },
            new WinInfoBadge { Value = 0, Background = new SolidColorBrush(Color.Parse("#0F7B0F")) }),
        "InfoBadges with attention, critical and success colors.",
        "<winui:InfoBadge Value=\"5\" />");

    private static GalleryPreview InfoBarSample() => P(
        new WinInfoBar
        {
            Title = "Informational message",
            Message = "This is an informational InfoBar.",
            Severity = InfoBarSeverity.Informational,
            IsOpen = true,
            IsClosable = true,
            Width = 480,
        },
        "An informational InfoBar.",
        "<winui:InfoBar Title=\"Informational message\" Severity=\"Informational\" IsOpen=\"True\" />");

    private static GalleryPreview ProgressBarSample() => P(
        V(
            new WinProgressBar { Value = 60, Maximum = 100, Width = 360 },
            new WinProgressBar { IsIndeterminate = true, Width = 360 }),
        "Determinate and indeterminate ProgressBars.",
        "<winui:ProgressBar Value=\"60\" Maximum=\"100\" />\n<winui:ProgressBar IsIndeterminate=\"True\" />");

    private static GalleryPreview ProgressRingSample() => P(
        new WinProgressRing { IsActive = true, Width = 64, Height = 64 },
        "An active ProgressRing.",
        "<winui:ProgressRing IsActive=\"True\" Width=\"64\" Height=\"64\" />");

    private static GalleryPreview ToolTipSample()
    {
        var button = B("Hover for tooltip");
        global::Avalonia.Controls.ToolTip.SetTip(button, "A WinUI tooltip");
        return P(button, "A Button with a tooltip.", "<Button Content=\"Hover for tooltip\" ToolTip.Tip=\"A WinUI tooltip\" />");
    }

    private static GalleryPreview AcrylicSample() => P(
        new AcrylicSurface
        {
            Width = 360,
            Height = 160,
            TintColor = Color.Parse("#2C2C2C"),
            TintOpacity = 0.8,
            FallbackColor = Color.Parse("#2C2C2C"),
            AlwaysUseFallback = true,
            Content = T("Acrylic surface with an explicit fallback."),
        },
        "An AcrylicSurface using its explicit fallback.",
        "<winui:AcrylicSurface TintColor=\"#2C2C2C\" TintOpacity=\"0.8\"\n                     FallbackColor=\"#2C2C2C\" AlwaysUseFallback=\"True\" />");

    private static GalleryPreview AnimatedIconSample()
    {
        var icon = new AnimatedIcon
        {
            Width = 32,
            Height = 32,
            Source = new AnimatedGlobalNavigationButtonVisualSource(),
            FallbackIconSource = new SymbolIconSource { Symbol = Symbol.GlobalNavButton },
            State = "Normal",
        };
        var button = B("Animate icon", () => icon.State = icon.State == "Normal" ? "PointerOver" : "Normal");
        return P(H(button, icon), "An AnimatedIcon driven by the pointer states.", "<winui:AnimatedIcon Source=\"{StaticResource NavigationSource}\">\n  <winui:AnimatedIcon.FallbackIconSource>\n    <winui:SymbolIconSource Symbol=\"GlobalNavButton\" />\n  </winui:AnimatedIcon.FallbackIconSource>\n</winui:AnimatedIcon>");
    }

    private static GalleryPreview CompactSizingSample() => P(
        V(
            new WinButton { Content = "Standard density", MinHeight = 32 },
            new WinButton { Content = "Compact density", MinHeight = 24, FontSize = 12 }),
        "Standard and compact control heights.",
        "<Button Content=\"Standard density\" />\n<Button Content=\"Compact density\" MinHeight=\"24\" FontSize=\"12\" />");

    private static GalleryPreview IconElementSample() => P(
        H(
            new SymbolIcon { Symbol = Symbol.Home, Width = 24, Height = 24 },
            new FontIcon { Glyph = "\uE8A5", FontSize = 24 },
            new WinPathIcon { Data = Geometry.Parse("M 2 12 L 12 2 L 22 12 L 12 22 Z") },
            new BitmapIcon { UriSource = new Uri("avares://WinUI.Avalonia.Gallery/Assets/Home/AppIcon.png"), Width = 24, Height = 24 }),
        "SymbolIcon, FontIcon, PathIcon and BitmapIcon.",
        "<winui:SymbolIcon Symbol=\"Home\" />\n<winui:FontIcon Glyph=\"&#xE8A5;\" />\n<winui:PathIcon Data=\"M 2 12 L 12 2 L 22 12 L 12 22 Z\" />");

    private static GalleryPreview LineSample() => P(
        new Canvas { Width = 300, Height = 120, Children = { new Line { StartPoint = new Point(16, 24), EndPoint = new Point(280, 96), Stroke = new SolidColorBrush(Color.Parse("#60CDFF")), StrokeThickness = 2 } } },
        "A Line drawn on a Canvas.",
        "<Line StartPoint=\"16,24\" EndPoint=\"280,96\" Stroke=\"#60CDFF\" StrokeThickness=\"2\" />");

    private static GalleryPreview RadialGradientSample() => P(
        new Border
        {
            Width = 320,
            Height = 180,
            CornerRadius = new CornerRadius(8),
            Background = new RadialGradientBrush
            {
                GradientStops =
                {
                    new GradientStop(Color.Parse("#60CDFF"), 0),
                    new GradientStop(Color.Parse("#0F6CBD"), 1),
                },
            },
            Child = T("Radial gradient", 20),
        },
        "A Border using a RadialGradientBrush.",
        "<Border Width=\"320\" Height=\"180\">\n  <Border.Background>\n    <RadialGradientBrush>...</RadialGradientBrush>\n  </Border.Background>\n</Border>");

    private static GalleryPreview SystemBackdropSample() => P(
        new SystemBackdropElement
        {
            Kind = SystemBackdropKind.Mica,
            Width = 420,
            Height = 180,
            Content = T("Mica backdrop material hosted in a surface."),
        },
        "A SystemBackdropElement using Mica.",
        "<winui:SystemBackdropElement Kind=\"Mica\">\n  <TextBlock Text=\"Mica backdrop\" />\n</winui:SystemBackdropElement>");

    private static GalleryPreview SystemBackdropElementSample() => P(
        new SystemBackdropElement
        {
            Kind = SystemBackdropKind.Acrylic,
            TintColor = Color.Parse("#202020"),
            TintOpacity = 0.8,
            Width = 420,
            Height = 180,
            Content = T("Acrylic backdrop material hosted in a surface."),
        },
        "A SystemBackdropElement using Acrylic.",
        "<winui:SystemBackdropElement Kind=\"Acrylic\" TintColor=\"#202020\" TintOpacity=\"0.8\" />");

    private static GalleryPreview ThemeShadowSample()
    {
        var border = new Border
        {
            Width = 280,
            Height = 120,
            Background = Res("ControlFillColorDefaultBrush"),
            CornerRadius = new CornerRadius(8),
            Child = T("Elevated surface"),
        };
        ThemeShadow.SetShadow(border, new ThemeShadow { Depth = 32 });
        return P(border, "A Border elevated with ThemeShadow.", "<Border winui:ThemeShadow.Shadow=\"{StaticResource Shadow}\" />");
    }

    private static GalleryPreview AutoSuggestBoxSample()
    {
        var box = new AutoSuggestBox { Width = 340, PlaceholderText = "Type a component name" };
        box.ItemsSource = new[] { "Button", "CheckBox", "ComboBox", "ColorPicker" };
        return P(box, "An AutoSuggestBox with basic suggestions.", "<winui:AutoSuggestBox PlaceholderText=\"Type a component name\">\n  <x:String>Button</x:String>\n</winui:AutoSuggestBox>");
    }

    private static GalleryPreview NumberBoxSample() => P(
        new NumberBox { Width = 220, Value = 42, Minimum = 0, Maximum = 100, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline },
        "A NumberBox with inline spin buttons.",
        "<winui:NumberBox Value=\"42\" Minimum=\"0\" Maximum=\"100\"\n                 SpinButtonPlacementMode=\"Inline\" />");

    private static GalleryPreview PasswordBoxSample() => P(
        new PasswordBox { Width = 320, Password = "hunter2", PlaceholderText = "Password" },
        "A PasswordBox with concealed text.",
        "<winui:PasswordBox PlaceholderText=\"Password\" Password=\"hunter2\" />");

    private static GalleryPreview RichEditBoxSample() => P(
        new RichEditBox { Width = 420, Height = 180, PlaceholderText = "Type rich text here" },
        "A RichEditBox for formatted text.",
        "<winui:RichEditBox Width=\"420\" Height=\"180\" PlaceholderText=\"Type rich text here\" />");

    private static GalleryPreview RichTextBlockSample()
    {
        var text = new RichTextBlock { Width = 480 };
        text.Blocks.Add(new Paragraph { Inlines = { new Run { Text = "RichTextBlock", FontWeight = FontWeight.Bold }, new Run { Text = " supports formatted text and inline content." } } });
        return P(text, "A RichTextBlock with bold text.", "<winui:RichTextBlock>\n  <winui:Paragraph>\n    <Bold>RichTextBlock</Bold> supports formatted text.\n  </winui:Paragraph>\n</winui:RichTextBlock>");
    }

    private static GalleryPreview TextBlockSample() => P(
        V(
            new TextBlock { Text = "Title 28", FontSize = 28, FontWeight = FontWeight.SemiBold },
            new TextBlock { Text = "Body 14. The quick brown fox jumps over the lazy dog.", FontSize = 14 },
            new TextBlock { Text = "Caption 12. Secondary text.", FontSize = 12, Foreground = Res("TextFillColorSecondaryBrush") }),
        "TextBlock typography styles.",
        "<TextBlock Text=\"Title 28\" FontSize=\"28\" FontWeight=\"SemiBold\" />\n<TextBlock Text=\"Body 14\" FontSize=\"14\" />");

    private static GalleryPreview TextBoxSample() => P(
        new WinTextBox { Width = 360, PlaceholderText = "Enter text", Text = "A single-line text box" },
        "A TextBox for simple text input.",
        "<winui:TextBox PlaceholderText=\"Enter text\" Text=\"A single-line text box\" />");

    private static GalleryPreview MultipleWindowsSample()
    {
        var output = T("No additional window has been opened.", 12, true);
        var button = B("Open a new window", () =>
        {
            var window = new GalleryWindow
            {
                Width = 980,
                Height = 680,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
            };
            window.Show();
        });
        return P(button, "Open another gallery window.", "<Window><local:GalleryWindow /></Window>", output);
    }

    private static GalleryPreview TitleBarSample() => P(
        new TitleBar
        {
            Title = "Avalonia WinUI Gallery",
            Subtitle = "TitleBar sample",
            IsBackButtonVisible = true,
            IsPaneToggleButtonVisible = true,
            IsSystemCaptionButtonsVisible = true,
            Width = 560,
            Height = 48,
        },
        "A TitleBar with back, pane and system caption buttons.",
        "<winui:TitleBar Title=\"Avalonia WinUI Gallery\"\n                Subtitle=\"TitleBar sample\"\n                IsBackButtonVisible=\"True\"\n                IsPaneToggleButtonVisible=\"True\" />");
}
