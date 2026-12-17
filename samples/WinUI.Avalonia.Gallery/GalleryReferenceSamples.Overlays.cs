using P = WinUI.Avalonia.Controls.Primitives;
using Key = Avalonia.Input.Key;
using Flyout = WinUI.Avalonia.Controls.Flyout;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Markup.Xaml.MarkupExtensions;
using WinUI.Avalonia.Controls;
using WinNumberBox = WinUI.Avalonia.Controls.NumberBox;
using WinComboBox = WinUI.Avalonia.Controls.ComboBox;
using WinToggleSwitch = WinUI.Avalonia.Controls.ToggleSwitch;
using WinTextBox = WinUI.Avalonia.Controls.TextBox;
using WinIconElement = WinUI.Avalonia.Controls.IconElement;
using WinToolTip = global::Avalonia.Controls.ToolTip;
using WinAppBarButton = WinUI.Avalonia.Controls.AppBarButton;
using WinAppBarSeparator = WinUI.Avalonia.Controls.AppBarSeparator;
using WinCommandBar = WinUI.Avalonia.Controls.CommandBar;
using WinCommandBarFlyout = WinUI.Avalonia.Controls.CommandBarFlyout;
using WinContentDialog = WinUI.Avalonia.Controls.ContentDialog;
using WinInfoBar = WinUI.Avalonia.Controls.InfoBar;
using WinInfoBadge = WinUI.Avalonia.Controls.InfoBadge;
using WinMenuBar = WinUI.Avalonia.Controls.MenuBar;
using WinMenuBarItem = WinUI.Avalonia.Controls.MenuBarItem;
using WinMenuFlyout = WinUI.Avalonia.Controls.MenuFlyout;
using WinMenuFlyoutItem = WinUI.Avalonia.Controls.MenuFlyoutItem;
using WinNavigationView = WinUI.Avalonia.Controls.NavigationView;
using WinNavigationViewItem = WinUI.Avalonia.Controls.NavigationViewItem;
using WinPersonPicture = WinUI.Avalonia.Controls.PersonPicture;
using WinProgressBar = WinUI.Avalonia.Controls.ProgressBar;
using WinProgressRing = WinUI.Avalonia.Controls.ProgressRing;
using WinRadioButtons = WinUI.Avalonia.Controls.RadioButtons;
using WinTeachingTip = WinUI.Avalonia.Controls.TeachingTip;

namespace WinUI.Avalonia.Gallery;

internal static partial class GalleryReferenceSamples
{
    private static IReadOnlyList<GalleryExampleSpec>? Overlays(string id) => id switch
    {
        "infobar" => InfoBarPage(),
        "infobadge" => InfoBadgePage(),
        "progressbar" => ProgressBarPage(),
        "progressring" => ProgressRingPage(),
        "tooltip" => ToolTipPage(),
        "personpicture" => PersonPicturePage(),
        "image" => ImagePage(),
        "mediaplayerelement" => MediaPlayerPage(),
        "contentdialog" => ContentDialogPage(),
        "teachingtip" => TeachingTipPage(),
        "popup" => PopupPage(),
        "flyout" => FlyoutPage(),
        "menubar" => MenuBarPage(),
        "commandbarflyout" => CommandBarFlyoutPage(),
        "commandbar" => CommandBarPage(),
        "appbarbutton" => AppBarButtonPage(),
        "appbarseparator" => AppBarSeparatorPage(),
        "navigationview" => NavigationViewPage(),
        _ => null,
    };

    private static IReadOnlyList<GalleryExampleSpec> InfoBarPage()
    {
        var first = new WinInfoBar
        {
            Width = 360,
            IsOpen = true,
            Title = "Title",
            Message = "Essential app message for your users to be informed of, acknowledge, or take action on.",
            Severity = InfoBarSeverity.Informational,
            IsClosable = true,
        };
        var severity = new WinComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        severity.Items.Add("Informational");
        severity.Items.Add("Success");
        severity.Items.Add("Warning");
        severity.Items.Add("Error");
        severity.SelectedIndex = 0;
        var firstOutput = OutputText("Open: True; severity: Informational");
        var firstOpen = new CheckBox { Content = "Is Open", IsChecked = true };
        severity.SelectionChanged += (_, _) =>
        {
            first.Severity = severity.SelectedIndex switch
            {
                1 => InfoBarSeverity.Success,
                2 => InfoBarSeverity.Warning,
                3 => InfoBarSeverity.Error,
                _ => InfoBarSeverity.Informational,
            };
            firstOutput.Text = $"Open: {first.IsOpen}; severity: {first.Severity}";
        };
        firstOpen.IsCheckedChanged += (_, _) =>
        {
            first.IsOpen = firstOpen.IsChecked == true;
            firstOutput.Text = $"Open: {first.IsOpen}; severity: {first.Severity}";
        };
        first.Closed += (_, _) =>
        {
            firstOpen.IsChecked = false;
            firstOutput.Text = $"Open: {first.IsOpen}; severity: {first.Severity}";
        };
        var severityLabel = new TextBlock { Text = "Severity", FontSize = 14, Margin = new Thickness(0, 4, 0, 4) };

        var action = new WinInfoBar
        {
            Width = 360,
            IsOpen = true,
            Title = "Title",
            Message = "Essential app message for your users to be informed of, acknowledge, or take action on.",
            IsClosable = true,
        };
        var actionButton = new HyperlinkButton { Content = "Informational link" };
        action.Message = "A long essential app message for your users to be informed of, acknowledge, or take action on. Lorem ipsum dolor sit amet, consectetur adipiscing elit. Proin dapibus dolor vitae justo rutrum, ut lobortis nibh mattis. Aenean id elit commodo, semper felis nec.";
        var secondOutput = OutputText("Open: True; message length: Long; action: None; action clicks: 0");
        var clicks = 0;
        var lengthOptions = new WinComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        var secondOpen = new CheckBox { Content = "Is Open", IsChecked = true };
        lengthOptions.Items.Add("Short");
        lengthOptions.Items.Add("Long");
        lengthOptions.SelectedIndex = 1;
        lengthOptions.SelectionChanged += (_, _) =>
        {
            action.Message = lengthOptions.SelectedIndex == 1
                ? "A long essential app message for your users to be informed of, acknowledge, or take action on. Lorem ipsum dolor sit amet, consectetur adipiscing elit. Proin dapibus dolor vitae justo rutrum, ut lobortis nibh mattis. Aenean id elit commodo, semper felis nec."
                : "A short essential app message.";
        };
        var actionOptions = new WinComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        actionOptions.Items.Add("None");
        actionOptions.Items.Add("Hyperlink");
        actionOptions.Items.Add("Action");
        actionOptions.SelectedIndex = 0;
        var install = new Button { Content = "Install" };
        void ReportAction() => secondOutput.Text =
            $"Open: {action.IsOpen}; message length: {lengthOptions.SelectedItem}; action: {actionOptions.SelectedItem}; action clicks: {clicks}";
        actionOptions.SelectionChanged += (_, _) =>
        {
            action.ActionButton = actionOptions.SelectedIndex switch { 1 => actionButton, 2 => install, _ => null };
            ReportAction();
        };
        lengthOptions.SelectionChanged += (_, _) => ReportAction();
        actionButton.Click += (_, _) => { clicks++; ReportAction(); };
        install.Click += (_, _) => { clicks++; ReportAction(); };
        secondOpen.IsCheckedChanged += (_, _) =>
        {
            action.IsOpen = secondOpen.IsChecked == true;
            ReportAction();
        };
        action.Closed += (_, _) => secondOpen.IsChecked = false;
        var secondOptions = new StackPanel
        {
            Spacing = 4,
            Width = 150,
            Children =
            {
                secondOpen,
                new TextBlock { Text = "Message Length", FontSize = 14, Margin = new Thickness(0, 8, 0, 2) },
                lengthOptions,
                new TextBlock { Text = "Action Button", FontSize = 14, Margin = new Thickness(0, 8, 0, 2) },
                actionOptions,
            },
        };

        var third = new WinInfoBar
        {
            Width = 360,
            IsOpen = true,
            Title = "Title",
            Message = "Essential app message for your users to be informed of, acknowledge, or take action on.",
            Severity = InfoBarSeverity.Informational,
            IsClosable = true,
            IsIconVisible = true,
        };
        var thirdOutput = OutputText("Open: True; icon visible: True; closable: True");
        var iconCheck = new CheckBox { Content = "Is icon visible", IsChecked = true };
        var closeCheck = new CheckBox { Content = "Is closable", IsChecked = true };
        var thirdOpen = new CheckBox { Content = "Is Open", IsChecked = true };
        third.Closed += (_, _) => thirdOpen.IsChecked = false;
        thirdOpen.IsCheckedChanged += (_, _) =>
        {
            third.IsOpen = thirdOpen.IsChecked == true;
            thirdOutput.Text = $"Open: {third.IsOpen}; icon visible: {third.IsIconVisible}; closable: {third.IsClosable}";
        };
        iconCheck.IsCheckedChanged += (_, _) =>
        {
            third.IsIconVisible = iconCheck.IsChecked == true;
            thirdOutput.Text = $"Open: {third.IsOpen}; icon visible: {third.IsIconVisible}; closable: {third.IsClosable}";
        };
        closeCheck.IsCheckedChanged += (_, _) =>
        {
            third.IsClosable = closeCheck.IsChecked == true;
            thirdOutput.Text = $"Open: {third.IsOpen}; icon visible: {third.IsIconVisible}; closable: {third.IsClosable}";
        };

        return new[]
        {
            new GalleryExampleSpec(
                "A closable InfoBar with options to change its Severity.",
                first,
                Output: firstOutput,
                Options: new StackPanel { Width = 150, Children = { firstOpen, severityLabel, severity } },
                Source: "<InfoBar IsOpen=\"True\" Title=\"Title\" Message=\"...\" Severity=\"Informational\" />"),
            new GalleryExampleSpec(
                "A closable InfoBar with a long or short message and various buttons",
                action,
                Output: secondOutput,
                Options: secondOptions,
                Source: "<InfoBar.Title>Title</InfoBar.Title>\n<InfoBar.ActionButton><HyperlinkButton Content=\"Informational link\" /></InfoBar.ActionButton>"),
            new GalleryExampleSpec(
                "A closable InfoBar with options to display the close button and icon",
                third,
                Output: thirdOutput,
                Options: new StackPanel { Spacing = 8, Width = 150, Children = { thirdOpen, iconCheck, closeCheck } },
                Source: "<InfoBar IsOpen=\"True\" IsIconVisible=\"True\" IsClosable=\"True\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> InfoBadgePage()
    {
        var nav = new WinNavigationView
        {
            Width = 320,
            Height = 320,
            PaneDisplayMode = NavigationViewPaneDisplayMode.Left,
            IsBackButtonVisible = NavigationViewBackButtonVisible.Visible,
            IsBackEnabled = true,
            IsSettingsVisible = true,
            IsPaneToggleButtonVisible = true,
            OpenPaneLength = 320,
            CompactPaneLength = 48,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        nav.MenuItems.Add(new WinNavigationViewItem { Content = "Home", Icon = new SymbolIcon { Symbol = Symbol.Home } });
        nav.MenuItems.Add(new WinNavigationViewItem { Content = "Account", Icon = new SymbolIcon { Symbol = Symbol.Contact } });
        nav.MenuItems.Add(new WinNavigationViewItem
        {
            Content = "Inbox",
            Icon = new SymbolIcon { Symbol = Symbol.Mail },
            InfoBadge = new WinInfoBadge { Value = 5 },
            IsSelected = true,
        });
        var navOutput = OutputText("Badge opacity: 100%; display mode: LeftExpanded; notifications: 5.");
        var opacity = new WinToggleSwitch { IsOn = true, Header = "InfoBadge Opacity" };
        var mode = new WinComboBox { Width = 156 };
        mode.Items.Add("LeftExpanded");
        mode.Items.Add("LeftCompact");
        mode.Items.Add("Top");
        mode.SelectedIndex = 0;
        opacity.IsCheckedChanged += (_, _) =>
            navOutput.Text = $"Badge opacity: {(opacity.IsOn ? 100 : 0)}%; display mode: {mode.SelectedItem}; notifications: 5.";
        mode.SelectionChanged += (_, _) =>
            navOutput.Text = $"Badge opacity: {(opacity.IsOn ? 100 : 0)}%; display mode: {mode.SelectedItem}; notifications: 5.";

        var styles = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 16,
            Children =
            {
                new WinInfoBadge { Value = 5, Background = new SolidColorBrush(Color.Parse("#0078D4")), VerticalAlignment = VerticalAlignment.Center },
                new WinInfoBadge { Value = 10, Background = new SolidColorBrush(Color.Parse("#00B294")), VerticalAlignment = VerticalAlignment.Center },
                new WinInfoBadge { IconSource = new SymbolIconSource { Symbol = Symbol.Important }, Background = new SolidColorBrush(Color.Parse("#C42B1C")), VerticalAlignment = VerticalAlignment.Center },
                new WinInfoBadge { Background = new SolidColorBrush(Color.Parse("#C42B1C")), VerticalAlignment = VerticalAlignment.Center },
            },
        };
        var styleOutput = OutputText("Style: Attention. Icon, value 10, and dot badges use this style.");
        var styleOptions = new WinComboBox { Width = 156 };
        foreach (var style in new[] { "Attention", "Informational", "Success", "Critical" })
            styleOptions.Items.Add(style);
        styleOptions.SelectedIndex = 0;
        var styleColors = new[] { "#C42B1C", "#0078D4", "#00B294", "#C42B1C" };
        styleOptions.SelectionChanged += (_, _) =>
        {
            var color = new SolidColorBrush(Color.Parse(styleColors[styleOptions.SelectedIndex]));
            foreach (var badge in styles.Children.OfType<WinInfoBadge>())
                badge.Background = color;
            styleOutput.Text = $"Style: {styleOptions.SelectedItem}. Icon, value 10, and dot badges use this style.";
        };

        var refresh = new Button
        {
            Width = 48,
            Height = 48,
            Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Content = new Panel
            {
                Width = 40,
                Height = 40,
                Children =
                {
                    new FontIcon { Glyph = "\uE72C", FontSize = 20, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
                    new WinInfoBadge
                    {
                        IconSource = new SymbolIconSource { Symbol = Symbol.Important },
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Top,
                        Margin = new Thickness(0, -4, -6, 0),
                    },
                },
            },
        };
        var insideOutput = OutputText("Refresh button clicks: 0. The icon badge stays at the top right.");
        var insideClicks = 0;
        refresh.Click += (_, _) => insideOutput.Text = $"Refresh button clicks: {++insideClicks}. The icon badge stays at the top right.";

        var value = 5;
        var dynamicBadge = new WinInfoBadge { Value = value, HorizontalAlignment = HorizontalAlignment.Left };
        var dynamicOutput = OutputText("InfoBadge value: 5.");
        var decrement = new Button { Content = "−", Width = 32, Height = 32, Padding = new Thickness(0) };
        var increment = new Button { Content = "+", Width = 32, Height = 32, Padding = new Thickness(0) };
        decrement.Click += (_, _) =>
        {
            value = Math.Max(-1, value - 1);
            dynamicBadge.Value = value;
            dynamicOutput.Text = value < 0 ? "InfoBadge value: -1. The badge displays a dot." : $"InfoBadge value: {value}.";
        };
        increment.Click += (_, _) =>
        {
            value = Math.Clamp(value + 1, -1, 99);
            dynamicBadge.Value = value;
            dynamicOutput.Text = $"InfoBadge value: {value}.";
        };

        return new[]
        {
            new GalleryExampleSpec("InfoBadge embedded in NavigationView", nav, Output: navOutput, Options: new StackPanel { Spacing = 8, Children = { opacity, new TextBlock { Text = "Display Mode", FontSize = 14 }, mode } }, Source: "<NavigationView><NavigationViewItem Content=\"Inbox\"><InfoBadge Value=\"5\" /></NavigationViewItem></NavigationView>"),
            new GalleryExampleSpec("Different InfoBadge Styles", styles, Output: styleOutput, Options: new StackPanel { Children = { new TextBlock { Text = "Styles", FontSize = 14 }, styleOptions } }, Source: "<InfoBadge Value=\"5\" /><InfoBadge Value=\"10\" /><InfoBadge><InfoBadge.IconSource>...</InfoBadge.IconSource></InfoBadge>"),
            new GalleryExampleSpec("Placing an InfoBadge Inside Another Control", refresh, Output: insideOutput, Source: "<Button><InfoBadge /></Button>"),
            new GalleryExampleSpec("InfoBadge with Dynamic Value", new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Children = { dynamicBadge, decrement, increment } }, Output: dynamicOutput, Source: "<InfoBadge Value=\"5\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> ProgressBarPage()
    {
        var bar = new WinProgressBar { IsIndeterminate = true, Width = 200 };
        var state = new WinRadioButtons { Header = "Progress state", SelectedIndex = 0 };
        state.Items.Add("Running");
        state.Items.Add("Paused");
        state.Items.Add("Error");
        state.SelectionChanged += (_, _) =>
        {
            bar.ShowPaused = state.SelectedIndex == 1;
            bar.ShowError = state.SelectedIndex == 2;
        };

        var determinate = new WinProgressBar { Width = 130, Value = 0, Minimum = 0, Maximum = 100 };
        var progress = new WinNumberBox { Value = 0, Minimum = 0, Maximum = 100, Width = 180 };
        progress.PropertyChanged += (_, args) =>
        {
            if (args.Property == WinNumberBox.ValueProperty)
                determinate.Value = progress.Value;
        };
        var determinateSample = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 16,
            Children =
            {
                determinate,
                new StackPanel
                {
                    Spacing = 4,
                    Children =
                    {
                        new TextBlock { Text = "Progress", FontSize = 14 },
                        progress,
                    },
                },
            },
        };

        return new[]
        {
            new GalleryExampleSpec("An indeterminate progress bar.", bar, Options: new StackPanel { Children = { state } }, Source: "<ProgressBar IsIndeterminate=\"True\" />"),
            new GalleryExampleSpec("A determinate progress bar.", determinateSample, Source: "<ProgressBar Value=\"0\" Maximum=\"100\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> ProgressRingPage()
    {
        var ring = new WinProgressRing { IsActive = true, Width = 48, Height = 48 };
        var options = new WinToggleSwitch { IsOn = true, Header = "Working" };
        options.IsCheckedChanged += (_, _) => ring.IsActive = options.IsOn;
        static WinComboBox BackgroundPicker(WinProgressRing target, int selectedIndex = -1)
        {
            var picker = new WinComboBox
            {
                Width = 160,
                PlaceholderText = "Pick a color",
                ItemsSource = new[] { "Transparent", "LightGray", "DodgerBlue", "OrangeRed", "SeaGreen" },
            };
            picker.SelectionChanged += (_, _) =>
            {
                if (picker.SelectedItem is string name)
                    target.Background = Brush.Parse(name);
            };
            picker.SelectedIndex = selectedIndex;
            return picker;
        }

        var determinate = new WinProgressRing
        {
            IsActive = true,
            IsIndeterminate = false,
            Value = 0,
            Width = 48,
            Height = 48,
            StrokeThickness = 4,
        };
        var progress = new WinNumberBox { Value = 0, Minimum = 0, Maximum = 100, Width = 180 };
        progress.PropertyChanged += (_, args) =>
        {
            if (args.Property == WinNumberBox.ValueProperty)
                determinate.Value = progress.Value;
        };
        var determinateSample = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 16,
            Children =
            {
                determinate,
                new StackPanel
                {
                    Spacing = 4,
                    Children =
                    {
                        new TextBlock { Text = "Progress", FontSize = 14 },
                        progress,
                    },
                },
            },
        };

        return new[]
        {
            new GalleryExampleSpec("An indeterminate progress ring.", new Grid { Width = 500, Children = { ring } }, Options: new StackPanel { Spacing = 8, Children = { new TextBlock { Text = "Progress Options", FontSize = 14 }, options, new TextBlock { Text = "Background color", FontSize = 14 }, BackgroundPicker(ring, 0) } }, Source: "<ProgressRing IsActive=\"True\" />"),
            new GalleryExampleSpec("A determinate progress ring.", determinateSample, Options: new StackPanel { Spacing = 8, Children = { new TextBlock { Text = "Background color", FontSize = 14 }, BackgroundPicker(determinate) } }, Source: "<ProgressRing IsActive=\"True\" IsIndeterminate=\"False\" Value=\"0\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> ToolTipPage()
    {
        var simpleButton = new Button { Content = "Button with a simple ToolTip", HorizontalAlignment = HorizontalAlignment.Left };
        ToolTipService.SetToolTip(simpleButton, "Simple ToolTip");

        var offsetText = new TextBlock
        {
            Text = "TextBlock with an offset ToolTip.",
            VerticalAlignment = VerticalAlignment.Center,
        };
        ToolTipService.SetToolTip(offsetText, "Offset ToolTip.");
        ToolTipService.SetPlacement(offsetText, PlacementMode.Right);

        var image = new Image
        {
            Source = new Bitmap(AssetLoader.Open(new Uri(AssetRoot + "cliff.jpg"))),
            Width = 400,
            Height = 266,
            Stretch = Stretch.UniformToFill,
        };
        ToolTipService.SetToolTip(image, new WinUI.Avalonia.Controls.ToolTip
        {
            Content = "Non-occluding ToolTip.",
            Placement = PlacementMode.Bottom,
            PlacementRect = new Rect(40, 20, 220, 230)
        });

        return new[]
        {
            new GalleryExampleSpec("A button with a simple ToolTip.", simpleButton, Source: "<Button Content=\"Button with a simple ToolTip.\"\n        winui:ToolTipService.ToolTip=\"Simple ToolTip\" />"),
            new GalleryExampleSpec("A TextBlock with an offset ToolTip.", offsetText, Source: "<TextBlock Text=\"TextBlock with an offset ToolTip.\"\n           winui:ToolTipService.ToolTip=\"Offset ToolTip.\"\n           winui:ToolTipService.Placement=\"Right\" />"),
            new GalleryExampleSpec("An Image with a ToolTip using PlacementRect.", image, Source: "<Image Source=\"cliff.jpg\" Width=\"400\" Height=\"266\">\n  <winui:ToolTipService.ToolTip>\n    <winui:ToolTip PlacementRect=\"40,20,220,230\" Placement=\"Bottom\">Non-occluding ToolTip.</winui:ToolTip>\n  </winui:ToolTipService.ToolTip>\n</Image>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> PersonPicturePage()
    {
        using var photoStream = AssetLoader.Open(new Uri(AssetRoot + "Landscape/LandscapeImage3.jpg"));
        var photo = Bitmap.DecodeToWidth(photoStream, 280);
        using var badgeStream = AssetLoader.Open(new Uri(AssetRoot + "ladybug.png"));
        var badgeImage = Bitmap.DecodeToWidth(badgeStream, 128);

        var profile = new WinPersonPicture { Name = "ProfilePreview", HorizontalAlignment = HorizontalAlignment.Left };
        var output = OutputText("Profile image");
        var type = new WinRadioButtons { Header = "Profile type", SelectedIndex = 0 };
        foreach (var option in new[] { "Profile image", "Display name", "Initials", "Group", "No profile" })
            type.Items.Add(option);
        var name = new WinTextBox { Header = "Display name", Width = 188, Text = "Amari Rivera" };
        void Refresh()
        {
            profile.ProfilePicture = type.SelectedIndex == 0 ? photo : null;
            profile.DisplayName = type.SelectedIndex == 1 ? name.Text : null;
            profile.Initials = type.SelectedIndex == 2 ? "JL" : null;
            profile.IsGroup = type.SelectedIndex == 3;
            name.IsEnabled = type.SelectedIndex == 1;
            output.Text = type.SelectedIndex switch
            {
                0 => "Profile image",
                3 => "Group icon",
                _ => profile.TemplateSettings.ActualInitials is { Length: > 0 } text ? $"Initials: {text}" : "Contact icon"
            };
        }
        type.SelectionChanged += (_, _) => Refresh();
        name.TextChanged += (_, _) => Refresh();
        Refresh();

        var person = new WinPersonPicture
        {
            Name = "BadgePreview", Contact = new PersonPictureContact { FirstName = "Avery", LastName = "Chen" },
            HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 8, 0)
        };
        var kind = new WinComboBox
        {
            Header = "Badge", Width = 188, ItemsSource = new[] { "Number", "Glyph", "Image", "None" }, SelectedIndex = 0
        };
        var count = new WinNumberBox
        {
            Header = "Unread messages", Width = 188, Value = 12, Minimum = 0, Maximum = 999,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline
        };
        var diameter = new WinComboBox
        {
            Header = "Size", Width = 188, ItemsSource = new[] { 32, 48, 64, 96, 128 }, SelectedIndex = 3
        };
        void RefreshBadge()
        {
            count.IsEnabled = kind.SelectedIndex == 0;
            person.BadgeNumber = count.IsEnabled && double.IsFinite(count.Value) ? (int)count.Value : 0;
            person.BadgeGlyph = kind.SelectedIndex == 1 ? "\uE73E" : null;
            person.BadgeImageSource = kind.SelectedIndex == 2 ? badgeImage : null;
            person.BadgeText = kind.SelectedIndex switch { 0 => "unread messages", 1 => "verified", 2 => "ladybug", _ => null };
            if (diameter.SelectedItem is int side) person.Width = person.Height = side;
        }
        kind.SelectionChanged += (_, _) => RefreshBadge();
        count.ValueChanged += (_, _) => RefreshBadge();
        diameter.SelectionChanged += (_, _) => RefreshBadge();
        RefreshBadge();
        return
        [
            new GalleryExampleSpec("Choose a profile or edit the display name.", profile, Output: output,
                Options: new StackPanel { Width = 188, Spacing = 12, Children = { type, name } }, OptionsWidth: 188, OutputBelow: true,
                Source: "<winui:PersonPicture DisplayName=\"Amari Rivera\" />"),
            new GalleryExampleSpec("Change the badge and the size of a contact picture.", person,
                Options: new StackPanel { Width = 188, Spacing = 12, Children = { kind, count, diameter } }, OptionsWidth: 188,
                Source: "<winui:PersonPicture DisplayName=\"Avery Chen\" BadgeNumber=\"12\" BadgeText=\"unread messages\" />")
        ];
    }
    private static IReadOnlyList<GalleryExampleSpec> ImagePage()
    {
        var treetops = new Bitmap(AssetLoader.Open(new Uri(AssetRoot + "treetops.jpg")));
        var valley = new Bitmap(AssetLoader.Open(new Uri(AssetRoot + "valley.jpg")));
        var cliff = new Bitmap(AssetLoader.Open(new Uri(AssetRoot + "cliff.jpg")));
        var basic = new Image { Source = treetops, Height = 100, HorizontalAlignment = HorizontalAlignment.Center };
        var basicOutput = OutputText("Image loaded. Source: 400 × 265 pixels; rendered: 151 × 100.");

        var decoded = new Image { Source = treetops, Height = 100, HorizontalAlignment = HorizontalAlignment.Center };
        var decodedOutput = OutputText("Decode height: 100 pixels. Decoded: 151 × 100 pixels; rendered: 151 × 100.");

        var stretch = new Image
        {
            Source = valley,
            Width = 100,
            Height = 100,
            Stretch = Stretch.None,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        var stretchOutput = OutputText("Stretch: None; rendered: 100 × 100.");
        var mode = new WinRadioButtons { Header = "Image stretch mode", SelectedIndex = 0 };
        foreach (var value in new[] { "None", "Fill", "Uniform", "UniformToFill" })
            mode.Items.Add(value);
        mode.SelectionChanged += (_, _) =>
        {
            stretch.Stretch = mode.SelectedIndex switch
            {
                1 => Stretch.Fill,
                2 => Stretch.Uniform,
                3 => Stretch.UniformToFill,
                _ => Stretch.None,
            };
            stretchOutput.Text = $"Stretch: {stretch.Stretch}; rendered: 100 × 100.";
        };

        var nineGrid = new StackPanel
        {
            Spacing = 8,
            Children =
            {
                new TextBlock { Text = "The normal image", TextWrapping = TextWrapping.Wrap },
                new Image { Source = cliff, Height = 82, HorizontalAlignment = HorizontalAlignment.Left },
                new TextBlock { Text = "Image stretched evenly", TextWrapping = TextWrapping.Wrap },
                new Image { Source = cliff, Height = 164, HorizontalAlignment = HorizontalAlignment.Left, Stretch = Stretch.Fill, Width = 300 },
                new TextBlock { Text = "Image stretched using nine grid", TextWrapping = TextWrapping.Wrap },
                new Image { Source = cliff, Height = 164, HorizontalAlignment = HorizontalAlignment.Left, Stretch = Stretch.Fill, Width = 360 },
            },
        };

        var svg = new Image
        {
            Source = new Bitmap(AssetLoader.Open(new Uri(AssetRoot + "ControlImages/Image.png"))),
            Height = 100,
            Stretch = Stretch.Uniform,
        };

        var gif = new Image
        {
            Source = new Bitmap(AssetLoader.Open(new Uri(AssetRoot + "ControlImages/Image.png"))),
            Height = 100,
            Stretch = Stretch.Uniform,
        };

        return new[]
        {
            new GalleryExampleSpec("A basic image from a local file.", basic, Output: basicOutput, Source: "<Image Height=\"100\" Source=\"treetops.jpg\" />"),
            new GalleryExampleSpec("An image decoded to the rendering size", decoded, Output: decodedOutput, Source: "<BitmapImage UriSource=\"treetops.jpg\" DecodePixelHeight=\"100\" />"),
            new GalleryExampleSpec("Image stretching.", stretch, Output: stretchOutput, Options: new StackPanel { Children = { mode } }, Source: "<Image Stretch=\"{x:Bind StretchMode}\" Height=\"100\" Width=\"100\" />"),
            new GalleryExampleSpec("Nine grid images.", nineGrid, Source: "<Image NineGrid=\"3,3,3,3\" />"),
            new GalleryExampleSpec("An SVG image.", svg, Output: OutputText("Image loaded. Source: 100 × 100 pixels; rendered: 100 × 100."), Source: "<Image Source=\"image.svg\" Height=\"100\" />"),
            new GalleryExampleSpec("Animated GIF playback.", gif, Output: OutputText("Animated bitmap: Yes; playback: Playing; rendered: 100 × 100."), Source: "<Image Source=\"animated.gif\" Height=\"100\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> MediaPlayerPage()
    {
        var player = new MediaPlayerElement
        {
            MaxWidth = 400,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Height = 225,
            Source = Path.Combine(AppContext.BaseDirectory, "Assets", "ladybug.mp4"),
            AreTransportControlsEnabled = true,
            AutoPlay = false,
            PosterSource = new Bitmap(AssetLoader.Open(new Uri(AssetRoot + "ladybug.png"))),
        };
        var open = new Button { Content = "Open a file" };
        static TextBlock Status(MediaPlayerElement element)
        {
            var output = OutputText();
            var media = element.MediaPlayer;
            bool released = false;
            static string Time(TimeSpan t) => t.TotalHours >= 1
                ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}"
                : $"{Math.Max(0, t.Minutes)}:{Math.Max(0, t.Seconds):00}";
            void Update()
            {
                if (released) return;
                var duration = media.Duration;
                var status = !media.IsAvailable ? "Player unavailable" :
                    media.State == MediaPlaybackState.Opening && duration > TimeSpan.Zero && !element.AutoPlay
                        ? "Ready to play" : media.State.ToString();
                output.Text = $"{status}\nPosition: {Time(media.Position)} / {(duration > TimeSpan.Zero ? Time(duration) : "--:--")}";
            }
            void QueueUpdate() => global::Avalonia.Threading.Dispatcher.UIThread.Post(Update);
            media.StateChanged += (_, _) => QueueUpdate();
            media.PositionChanged += (_, _) => QueueUpdate();
            media.DurationChanged += (_, _) => QueueUpdate();
            element.DetachedFromVisualTree += (_, _) => global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                if (released || TopLevel.GetTopLevel(element) != null) return;
                released = true;
                media.Dispose();
            });
            Update();
            return output;
        }
        static void ConnectPreview(MediaPlayerElement target)
        {
            target.TransportControls.ThumbnailRequested += (_, args) =>
            {
                var source = target.MediaPlayer.Source;
                if (source is null) return;
                var sample = Path.GetFileNameWithoutExtension(source);
                if (sample is not ("ladybug" or "fishes") ||
                    source != Path.Combine(AppContext.BaseDirectory, "Assets", sample + ".mp4")) return;
                var index = Math.Clamp((int)args.Position.TotalSeconds, 0, sample == "ladybug" ? 11 : 12);
                using var preview = AssetLoader.Open(new Uri($"{AssetRoot}MediaThumbnails/{sample}-{index:00}.jpg"));
                args.SetThumbnailImage(preview);
            };
        }

        var firstOutput = Status(player);
        ConnectPreview(player);
        var controls = player.TransportControls;
        controls.IsPlaybackRateButtonVisible = controls.IsPlaybackRateEnabled = true;
        controls.IsRepeatButtonVisible = controls.IsRepeatEnabled = true;
        var compact = new CheckBox { Content = "Compact" };
        var more = new CheckBox { Content = "Track and skip buttons" };
        compact.IsCheckedChanged += (_, _) => controls.IsCompact = compact.IsChecked == true;
        var poster = player.PosterSource;
        void SwitchTrack(object? sender, EventArgs args)
        {
            var next = Path.GetFileName(player.Source) == "ladybug.mp4" ? "fishes.mp4" : "ladybug.mp4";
            player.PosterSource = next == "ladybug.mp4" ? poster : null;
            player.Source = Path.Combine(AppContext.BaseDirectory, "Assets", next);
            player.MediaPlayer.Play();
        }
        controls.NextTrackRequested += SwitchTrack;
        controls.PreviousTrackRequested += SwitchTrack;
        more.IsCheckedChanged += (_, _) =>
        {
            var enabled = more.IsChecked == true;
            controls.IsPreviousTrackButtonVisible = controls.IsNextTrackButtonVisible = enabled;
            controls.IsStopEnabled = controls.IsStopButtonVisible = enabled;
            controls.IsSkipBackwardEnabled = controls.IsSkipBackwardButtonVisible = enabled;
            controls.IsSkipForwardEnabled = controls.IsSkipForwardButtonVisible = enabled;
            controls.IsFastRewindEnabled = controls.IsFastRewindButtonVisible = enabled;
            controls.IsFastForwardEnabled = controls.IsFastForwardButtonVisible = enabled;
        };
        open.Click += async (_, _) =>
        {
            var top = TopLevel.GetTopLevel(open);
            if (top is null)
                return;
            var files = await top.StorageProvider.OpenFilePickerAsync(new global::Avalonia.Platform.Storage.FilePickerOpenOptions
            {
                Title = "Open media",
                AllowMultiple = false,
            });
            if (files.Count > 0)
            {
                player.PosterSource = null;
                player.Source = files[0].Path.LocalPath;
            }
        };

        var auto = new MediaPlayerElement
        {
            MaxWidth = 400,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Height = 225,
            Source = Path.Combine(AppContext.BaseDirectory, "Assets", "fishes.mp4"),
            AreTransportControlsEnabled = true,
            AutoPlay = true,
        };
        var autoOutput = Status(auto);
        ConnectPreview(auto);

        return new[]
        {
            new GalleryExampleSpec("A media player element with transport controls.", player, Output: firstOutput, Options: new WrapPanel
            {
                ItemSpacing = 16, LineSpacing = 8, Children = { open, compact, more }
            }, Source: """
                <winui:MediaPlayerElement Source="ladybug.mp4" AreTransportControlsEnabled="True">
                  <winui:MediaPlayerElement.TransportControls>
                    <winui:MediaTransportControls IsPlaybackRateButtonVisible="True" IsPlaybackRateEnabled="True"
                                                  IsRepeatButtonVisible="True" IsRepeatEnabled="True" />
                  </winui:MediaPlayerElement.TransportControls>
                </winui:MediaPlayerElement>
                """),
            new GalleryExampleSpec("A media player element that autoplays the video.", auto, Output: autoOutput, Source: "<winui:MediaPlayerElement Source=\"fishes.mp4\" AutoPlay=\"True\" AreTransportControlsEnabled=\"True\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> ContentDialogPage()
    {
        var save = new Button { Content = "Show save dialog" };
        var saveOutput = OutputText("No choice yet");
        var saveDialog = new WinContentDialog
        {
            Title = "Save your work?",
            Content = "Your changes will be lost if you close this document without saving.",
            PrimaryButtonText = "Save",
            SecondaryButtonText = "Don't Save",
            CloseButtonText = "Cancel"
        };
        save.Click += async (_, _) =>
        {
            if (TopLevel.GetTopLevel(save) is not { } owner || WinContentDialog.IsOpen(owner)) return;
            saveOutput.Text = await saveDialog.ShowAsync(owner) switch
            {
                ContentDialogResult.Primary => "Saved",
                ContentDialogResult.Secondary => "Closed without saving",
                _ => "Cancelled"
            };
        };

        var replace = new Button { Content = "Show replace dialog" };
        var replaceOutput = OutputText("No choice yet");
        var replaceDialog = new WinContentDialog
        {
            Title = "Replace file?",
            Content = "A file named Report.pdf already exists in this folder.",
            PrimaryButtonText = "Replace",
            CloseButtonText = "Keep",
            DefaultButton = ContentDialogButton.Primary
        };
        replace.Click += async (_, _) =>
        {
            if (TopLevel.GetTopLevel(replace) is not { } owner || WinContentDialog.IsOpen(owner)) return;
            var result = await replaceDialog.ShowAsync(owner);
            replaceOutput.Text = result == ContentDialogResult.Primary ? "Replaced" : "Kept the original";
        };

        var rename = new Button { Content = "Rename document", HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center };
        var filename = new WinTextBox { Text = "Report.pdf", Watermark = "File name" };
        var renameOutput = OutputText("Report.pdf");
        var inline = new WinContentDialog
        {
            Title = "Rename document",
            Content = filename,
            PrimaryButtonText = "Rename",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary,
        };
        filename.TextChanged += (_, _) => inline.IsPrimaryButtonEnabled = !string.IsNullOrWhiteSpace(filename.Text);
        var panel = new Grid { Height = 304, Children = { rename, inline } };
        rename.Click += async (_, _) =>
        {
            if (TopLevel.GetTopLevel(rename) is not { } owner || WinContentDialog.IsOpen(owner)) return;
            filename.Text = renameOutput.Text;
            filename.SelectAll();
            if (await inline.ShowAsync(ContentDialogPlacement.InPlace) == ContentDialogResult.Primary)
                renameOutput.Text = filename.Text!.Trim();
        };

        return new[]
        {
            new GalleryExampleSpec("A content dialog without a default button.", save, Output: saveOutput,
                Source: """<winui:ContentDialog Title="Save your work?" Content="Your changes will be lost if you close this document without saving." PrimaryButtonText="Save" SecondaryButtonText="Don't Save" CloseButtonText="Cancel" />"""),
            new GalleryExampleSpec("A content dialog with a primary default button.", replace, Output: replaceOutput,
                Source: """<winui:ContentDialog Title="Replace file?" Content="A file named Report.pdf already exists in this folder." DefaultButton="Primary" PrimaryButtonText="Replace" CloseButtonText="Keep" />"""),
            new GalleryExampleSpec("A dialog displayed inside its parent grid.", panel, Output: renameOutput, StretchSample: true,
                OutputBelow: true, Source: """
                <Grid Height="304">
                  <Button Content="Rename document" Click="RenameClick" HorizontalAlignment="Center" VerticalAlignment="Center" />
                  <winui:ContentDialog x:Name="RenameDialog" Title="Rename document" DefaultButton="Primary"
                                       PrimaryButtonText="Rename" CloseButtonText="Cancel">
                    <winui:TextBox Text="Report.pdf" Watermark="File name" />
                  </winui:ContentDialog>
                </Grid>
                <!-- In RenameClick, await RenameDialog.ShowAsync(ContentDialogPlacement.InPlace). -->
                """)
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> TeachingTipPage()
    {
        var targetedButton = new Button { Content = "Show TeachingTip" };
        var tip = new WinTeachingTip
        {
            Title = "This is the title",
            Subtitle = "And this is the subtitle",
            ActionButtonContent = "Action button",
            CloseButtonContent = "Close button",
            Target = targetedButton,
            IsLightDismissEnabled = true,
            PreferredPlacement = TeachingTipPlacementMode.Bottom,
        };
        targetedButton.Click += (_, _) => tip.IsOpen = true;
        tip.ActionButtonClick += (_, _) => tip.IsOpen = false;

        var nonTargetedButton = new Button { Content = "Show TeachingTip" };
        var nonTargeted = new WinTeachingTip
        {
            Title = "This is the title",
            Subtitle = "And this is the subtitle",
            ActionButtonContent = "Action button",
            CloseButtonContent = "Close button",
            PreferredPlacement = TeachingTipPlacementMode.Bottom,
        };
        nonTargetedButton.Click += (_, _) => nonTargeted.IsOpen = true;
        nonTargeted.ActionButtonClick += (_, _) => nonTargeted.IsOpen = false;

        var status = OutputText("Ready");
        var keepOpen = new CheckBox { Content = "Cancel closing" };
        var deferClose = new CheckBox { Content = "Delay closing" };
        nonTargeted.Opened += (_, _) => status.Text = "Open";
        nonTargeted.Closing += async (_, e) =>
        {
            var cancel = keepOpen.IsChecked == true;
            using var deferral = e.GetDeferral();
            if (deferClose.IsChecked == true)
            {
                status.Text = $"Closing ({e.Reason})";
                await System.Threading.Tasks.Task.Delay(800);
            }
            e.Cancel = cancel;
            if (cancel) status.Text = "Closing canceled";
        };
        nonTargeted.Closed += (_, e) => status.Text = $"Closed ({e.Reason})";

        var heroButton = new Button { Content = "Show TeachingTip" };
        var hero = new WinTeachingTip
        {
            Title = "This is the title",
            Subtitle = "And this is the subtitle",
            HeroContent = new Image
            {
                Source = new Bitmap(AssetLoader.Open(new Uri(AssetRoot + "Landscape/LandscapeImage6.jpg"))),
                Stretch = Stretch.UniformToFill,
                Height = 120,
            },
            Target = heroButton,
            PreferredPlacement = TeachingTipPlacementMode.Bottom,
        };
        heroButton.Click += (_, _) => hero.IsOpen = true;

        return new[]
        {
            new GalleryExampleSpec("Show a targeted TeachingTip on a button.", new Panel { Children = { targetedButton, tip } }, Source: "<TeachingTip Target=\"{x:Bind Button}\" IsOpen=\"True\" />"),
            new GalleryExampleSpec("Show a non-targeted TeachingTip with buttons.", new Panel { Children = { nonTargetedButton, nonTargeted } },
                Output: status, Options: new StackPanel { Spacing = 8, Children = { keepOpen, deferClose } },
                Source: """
                    tip.Closing += async (_, e) =>
                    {
                        var cancel = keepOpen.IsChecked == true;
                        using var deferral = e.GetDeferral();
                        if (deferClose.IsChecked == true) await Task.Delay(800);
                        e.Cancel = cancel;
                    };
                    """),
            new GalleryExampleSpec("Show a targeted TeachingTip with hero content on a button.", new Panel { Children = { heroButton, hero } }, Source: "<TeachingTip HeroContent=\"...\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> PopupPage()
    {
        var show = new Button { Content = "Show popup" };
        var popup = new P.Popup
        {
            PlacementTarget = show,
            DesiredPlacement = P.PopupPlacementMode.BottomEdgeAlignedLeft,
            IsLightDismissEnabled = true,
            VerticalOffset = 8,
            HorizontalOffset = 0,
            Child = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16),
                Child = new StackPanel
                {
                    Spacing = 8,
                    Children =
                    {
                        new TextBlock { Text = "Simple Popup", FontWeight = FontWeight.SemiBold },
                        new TextBlock { Text = "Displays content on top of existing content, within the bounds of the application window.", TextWrapping = TextWrapping.Wrap, Width = 240 },
                        new Button { Content = "Close", HorizontalAlignment = HorizontalAlignment.Right },
                    },
                },
            },
        };
        var popupBorder = (Border)popup.Child!;
        popupBorder.Bind(Border.BackgroundProperty, new DynamicResourceExtension("FlyoutPresenterBackground"));
        popupBorder.Bind(Border.BorderBrushProperty, new DynamicResourceExtension("CardStrokeColorDefaultBrush"));
        if (popupBorder.Child is StackPanel panel && panel.Children[^1] is Button close)
            close.Click += (_, _) => popup.IsOpen = false;
        show.Click += (_, _) => popup.IsOpen = true;
        var lightDismiss = new WinToggleSwitch { Header = "IsLightDismissEnabled", IsOn = true, OnContent = "True", OffContent = "False" };
        lightDismiss.PropertyChanged += (_, args) =>
        {
            if (args.Property == WinToggleSwitch.IsOnProperty)
                popup.IsLightDismissEnabled = lightDismiss.IsOn;
        };
        var vertical = new WinNumberBox { Value = 8, Header = "Vertical offset", Width = 156, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact };
        var horizontal = new WinNumberBox { Value = 0, Header = "Horizontal offset", Width = 156, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact };
        vertical.PropertyChanged += (_, e) =>
        {
            if (e.Property == WinNumberBox.ValueProperty && double.IsFinite(vertical.Value)) popup.VerticalOffset = vertical.Value;
        };
        horizontal.PropertyChanged += (_, e) =>
        {
            if (e.Property == WinNumberBox.ValueProperty && double.IsFinite(horizontal.Value)) popup.HorizontalOffset = horizontal.Value;
        };
        var placement = new WinComboBox { ItemsSource = Enum.GetValues<P.PopupPlacementMode>(), SelectedItem = popup.DesiredPlacement, HorizontalAlignment = HorizontalAlignment.Stretch };
        placement.SelectionChanged += (_, _) =>
        {
            if (placement.SelectedItem is P.PopupPlacementMode mode) popup.DesiredPlacement = mode;
        };
        var status = OutputText("Closed");
        void Report() => status.Text = $"Actual placement: {popup.ActualPlacement}";
        popup.ActualPlacementChanged += (_, _) => Report();
        popup.Opened += (_, _) => Report();
        popup.Closed += (_, _) => status.Text = "Closed";
        return new[]
        {
            new GalleryExampleSpec("Position a popup relative to its button", new Panel { Children = { show, popup } },
                Options: new StackPanel { Spacing = 8, Children = { lightDismiss, new TextBlock { Text = "Desired placement" }, placement, vertical, horizontal } },
                Output: status, Source: """<Popup PlacementTarget="{Binding #ShowButton}" DesiredPlacement="BottomEdgeAlignedLeft" IsLightDismissEnabled="True" VerticalOffset="8"><Border Padding="16"><TextBlock Text="Simple Popup" /></Border></Popup>"""),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> FlyoutPage()
    {
        var confirm = new Button { Content = "Empty cart", Classes = { "accent" } };
        var cancel = new Button { Content = "Cancel" };
        var flyout = new Flyout
        {
            Placement = P.FlyoutPlacementMode.Bottom,
            Content = new StackPanel
            {
                Spacing = 16,
                Children =
                {
                    new TextBlock { Text = "Remove all items from your cart?", MaxWidth = 240, TextWrapping = TextWrapping.Wrap },
                    new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { confirm, cancel } }
                }
            }
        };
        var button = new Button { Content = "Empty cart", Flyout = flyout };
        var status = OutputText("3 items in cart");
        confirm.Click += (_, _) => { status.Text = "Cart emptied"; flyout.Hide(); };
        cancel.Click += (_, _) => { status.Text = "Canceled"; flyout.Hide(); };
        var preview = new Flyout { Content = new TextBlock { Text = "The highlighted area stays visible." } };
        var anchor = new Button { Content = "Show preview" };
        anchor.Click += (_, _) => preview.ShowAt(anchor, new P.FlyoutShowOptions
        {
            Placement = P.FlyoutPlacementMode.Top,
            Position = new Point(anchor.Bounds.Width / 2, 0),
            ExclusionRect = new Rect(-12, -12, anchor.Bounds.Width + 24, anchor.Bounds.Height + 24),
            ShowMode = P.FlyoutShowMode.Transient
        });
        var frame = new Border { Padding = new Thickness(11), CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1),
            HorizontalAlignment = HorizontalAlignment.Left, Child = anchor };
        frame.Bind(Border.BorderBrushProperty, new DynamicResourceExtension("AccentFillColorDefaultBrush"));
        return new[]
        {
            new GalleryExampleSpec("Confirm a command in a flyout", button, Output: status, Source: """<Button Content="Empty cart"><Button.Flyout><Flyout Placement="Bottom"><TextBlock Text="Remove all items from your cart?" /></Flyout></Button.Flyout></Button>"""),
            new GalleryExampleSpec("Keep focus on the button and exclude its surrounding frame", frame,
                Source: """preview.ShowAt(anchor, new FlyoutShowOptions { Position = new Point(anchor.Bounds.Width / 2, 0), ExclusionRect = new Rect(-12, -12, anchor.Bounds.Width + 24, anchor.Bounds.Height + 24), ShowMode = FlyoutShowMode.Transient });""")
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> MenuBarPage()
    {
        GalleryExampleSpec Build(string header, string source, bool shortcuts = false, bool formats = false)
        {
            var status = OutputText(shortcuts ? "Try Ctrl+N" : "Select a command");
            WinMenuFlyoutItem Item(string text, Key key)
            {
                var item = new WinMenuFlyoutItem { Text = text };
                item.Click += (_, _) => status.Text = text;
                if (shortcuts) item.KeyboardAccelerators.Add(new() { Key = key, Modifiers = global::Avalonia.Input.KeyModifiers.Control });
                return item;
            }
            var file = new WinMenuBarItem { Title = "File", Items = { Item("New", Key.N), Item("Open", Key.O), Item("Save", Key.S) } };
            var edit = new WinMenuBarItem { Title = "Edit", Items =
                { Item("Undo", Key.Z), Item("Redo", Key.Y), new MenuFlyoutSeparator(), Item("Cut", Key.X), Item("Copy", Key.C), Item("Paste", Key.V) } };
            if (formats)
            {
                var sub = new MenuFlyoutSubItem { Text = "File format" };
                RadioMenuFlyoutItem.SetAreCheckStatesEnabled(sub, true);
                foreach (var label in new[] { "Plain text", "Markdown", "Rich text" })
                {
                    var option = new RadioMenuFlyoutItem { Text = label, GroupName = "Formats", IsChecked = label == "Markdown" };
                    option.Click += (_, _) => status.Text = label;
                    sub.Items.Add(option);
                }
                file.Items.Add(new MenuFlyoutSeparator());
                file.Items.Add(sub);
            }
            var bar = new WinMenuBar { Items = { file, edit, new WinMenuBarItem { Title = "Help", Items = { Item("About", Key.H) } } } };
            return new GalleryExampleSpec(header, bar, Output: status, Source: source);
        }
        return new[]
        {
            Build("A simple MenuBar", """<MenuBar><MenuBarItem Title="File"><MenuFlyoutItem Text="New" /></MenuBarItem></MenuBar>"""),
            Build("MenuBar with keyboard accelerators", """<MenuFlyoutItem Text="New"><MenuFlyoutItem.KeyboardAccelerators><KeyboardAccelerator Key="N" Modifiers="Control" /></MenuFlyoutItem.KeyboardAccelerators></MenuFlyoutItem>""", shortcuts: true),
            Build("MenuBar with submenus, separators, and radio items", """<MenuFlyoutSubItem Text="File format" RadioMenuFlyoutItem.AreCheckStatesEnabled="True"><RadioMenuFlyoutItem Text="Markdown" IsChecked="True" /></MenuFlyoutSubItem>""", formats: true)
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> CommandBarFlyoutPage()
    {
        var image = new Image
        {
            Source = new Bitmap(AssetLoader.Open(new Uri(AssetRoot + "rainier.jpg"))),
            Height = 300,
            Stretch = Stretch.Uniform,
        };
        var output = OutputText();
        var flyout = new WinCommandBarFlyout { ShouldConstrainToRootBounds = true };
        var scale = new ScaleTransform(1, 1);
        image.RenderTransform = scale;
        var zoomIn = new WinAppBarButton { Label = "Zoom in", Icon = new SymbolIcon { Symbol = Symbol.ZoomIn } };
        var zoomOut = new WinAppBarButton { Label = "Zoom out", Icon = new SymbolIcon { Symbol = Symbol.ZoomOut } };
        var reset = new WinAppBarButton { Label = "Reset zoom", Icon = new SymbolIcon { Symbol = Symbol.Refresh } };
        reset.KeyboardAccelerators.Add(new KeyboardAccelerator
        {
            Key = global::Avalonia.Input.Key.R, Modifiers = global::Avalonia.Input.KeyModifiers.Control
        });
        var flip = new AppBarToggleButton { Label = "Mirror image" };
        double zoom = 1;
        void Update(double value)
        {
            zoom = Math.Clamp(value, 1, 3);
            scale.ScaleX = flip.IsChecked == true ? -zoom : zoom;
            scale.ScaleY = zoom;
            zoomIn.IsEnabled = zoom < 3;
            zoomOut.IsEnabled = zoom > 1;
            output.Text = $"Zoom {zoom:P0}" + (flip.IsChecked == true ? " · Mirrored" : "");
        }
        zoomIn.Click += (_, _) => Update(zoom + .25);
        zoomOut.Click += (_, _) => Update(zoom - .25);
        flip.IsCheckedChanged += (_, _) => Update(zoom);
        reset.Click += (_, _) => Update(1);
        flyout.PrimaryCommands.AddRange([zoomIn, zoomOut]);
        flyout.SecondaryCommands.AddRange([reset, flip]);
        Update(1);
        image.ContextFlyout = flyout;
        var hint = new TextBlock
        {
            Text = "Click or right click the image to open a CommandBarFlyout",
            TextWrapping = TextWrapping.Wrap,
        };
        var imageButton = new global::Avalonia.Controls.Button
        {
            Content = new Border { Child = image, ClipToBounds = true, CornerRadius = new CornerRadius(4) },
            Padding = default,
            Margin = new Thickness(0, 12, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = Brushes.Transparent,
            BorderThickness = default,
            Flyout = flyout,
        };

        return new[]
        {
            new GalleryExampleSpec(
                "CommandBarFlyout for commands on an in-app object",
                new StackPanel { Children = { hint, imageButton } },
                Output: output,
                Source: """
                    <CommandBarFlyout>
                      <CommandBarFlyout.PrimaryCommands>
                        <AppBarButton Label="Zoom in" Icon="ZoomIn" Click="ZoomIn" />
                        <AppBarButton Label="Zoom out" Icon="ZoomOut" Click="ZoomOut" />
                      </CommandBarFlyout.PrimaryCommands>
                      <CommandBarFlyout.SecondaryCommands>
                        <AppBarButton Label="Reset zoom" Icon="Refresh" Click="ResetZoom" />
                        <AppBarToggleButton Label="Mirror image" IsCheckedChanged="Mirror" />
                      </CommandBarFlyout.SecondaryCommands>
                    </CommandBarFlyout>
                    """),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> CommandBarPage()
    {
        var bar = new WinCommandBar
        {
            DefaultLabelPosition = CommandBarDefaultLabelPosition.Right,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsSticky = true,
        };
        var output = OutputText("Choose a command.");
        WinAppBarButton Command(string label, Symbol symbol)
        {
            var command = new WinAppBarButton { Label = label, Icon = new SymbolIcon { Symbol = symbol } };
            command.Click += (_, _) => output.Text = $"{command.Label} clicked";
            return command;
        }
        var add = Command("Add", Symbol.Add);
        var edit = Command("Edit", Symbol.Edit);
        var share = Command("Share", Symbol.Share);
        bar.PrimaryCommands.AddRange([add, edit, share]);
        var secondary = Command("Delete", Symbol.Delete);
        bar.SecondaryCommands.Add(secondary);
        var sample = new Border { Child = bar };
        var caption = new TextBlock { Text = "Document", Margin = new Thickness(8, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
        bar.Content = caption;
        bar.VerticalAlignment = VerticalAlignment.Top;

        var showHide = new Button { Content = "Show or hide labels", HorizontalAlignment = HorizontalAlignment.Stretch };
        showHide.Click += (_, _) =>
            bar.DefaultLabelPosition = bar.DefaultLabelPosition == CommandBarDefaultLabelPosition.Right
                ? CommandBarDefaultLabelPosition.Collapsed : CommandBarDefaultLabelPosition.Right;
        var open = new Button { Content = "Open command bar", HorizontalAlignment = HorizontalAlignment.Stretch };
        open.Click += (_, _) => bar.IsOpen = true;
        var close = new Button { Content = "Close command bar", HorizontalAlignment = HorizontalAlignment.Stretch };
        close.Click += (_, _) => bar.IsOpen = false;
        var modify = new Button { Content = "Modify content", HorizontalAlignment = HorizontalAlignment.Stretch };
        var count = 1;
        modify.Click += (_, _) =>
        {
            add.Label = $"Button {++count}";
        };
        var addSecondary = new Button { Content = "Add secondary commands", HorizontalAlignment = HorizontalAlignment.Stretch };
        addSecondary.Click += (_, _) =>
        {
            if (!bar.SecondaryCommands.Contains(secondary))
                bar.SecondaryCommands.Add(secondary);
        };
        var removeSecondary = new Button { Content = "Remove secondary commands", HorizontalAlignment = HorizontalAlignment.Stretch };
        removeSecondary.Click += (_, _) => bar.SecondaryCommands.Remove(secondary);
        var options = new StackPanel
        {
            Spacing = 8,
            Children = { showHide, open, close, modify, addSecondary, removeSecondary },
        };

        return new[]
        {
            new GalleryExampleSpec(
                "A command bar with labels on the side free floating in a page",
                sample,
                Output: output,
                Options: options,
                StretchSample: true,
                Source: "<CommandBar DefaultLabelPosition=\"Right\"><CommandBar.PrimaryCommands><AppBarButton Label=\"Add\" /></CommandBar.PrimaryCommands></CommandBar>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> AppBarButtonPage()
    {
        WinAppBarButton Button(string label, WinIconElement icon) => new() { Label = label, Icon = icon };

        var symbol = Button("SymbolIcon", new SymbolIcon { Symbol = Symbol.Camera });
        var bitmap = Button("BitmapIcon", new BitmapIcon { ShowAsMonochrome = false, UriSource = new Uri(AssetRoot + "Home/AppIcon.png") });
        var font = Button("FontIcon", new FontIcon { Glyph = "\uE8B8" });
        var path = Button("PathIcon", new WinUI.Avalonia.Controls.PathIcon { Data = Geometry.Parse("M 2,2 L 14,8 L 2,14 Z") });

        var keyboard = Button("Keyboard", new SymbolIcon { Symbol = Symbol.Save });
        keyboard.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = global::Avalonia.Input.Key.S, Modifiers = global::Avalonia.Input.KeyModifiers.Control });
        var flyoutButton = Button("Flyout", new SymbolIcon { Symbol = Symbol.Edit });
        flyoutButton.Flyout = new Flyout
        {
            Placement = WinUI.Avalonia.Controls.Primitives.FlyoutPlacementMode.Bottom,
            Content = new WinTextBox { Watermark = "Input text here", Width = 240 },
        };

        static TextBlock Status(WinAppBarButton button)
        {
            var status = new TextBlock { Text = "Clicks: 0" };
            int count = 0;
            button.Click += (_, _) => status.Text = $"Clicks: {++count}";
            return status;
        }

        return new[]
        {
            new GalleryExampleSpec("An AppBarButton with a symbol icon.", symbol, Output: Status(symbol), Source: "<AppBarButton Label=\"SymbolIcon\" Icon=\"Camera\" />"),
            new GalleryExampleSpec("An AppBarButton with a bitmap icon.", bitmap, Output: Status(bitmap), Source: "<AppBarButton Label=\"BitmapIcon\"><AppBarButton.Icon><BitmapIcon UriSource=\"AppIcon.png\" ShowAsMonochrome=\"False\" /></AppBarButton.Icon></AppBarButton>"),
            new GalleryExampleSpec("An AppBarButton with a font icon.", font, Output: Status(font), Source: "<AppBarButton Label=\"FontIcon\"><AppBarButton.Icon><FontIcon Glyph=\"&#xE8B8;\" /></AppBarButton.Icon></AppBarButton>"),
            new GalleryExampleSpec("An AppBarButton with a path icon.", path, Output: Status(path), Source: "<AppBarButton Label=\"PathIcon\"><AppBarButton.Icon><PathIcon Data=\"M 2,2 L 14,8 L 2,14 Z\" /></AppBarButton.Icon></AppBarButton>"),
            new GalleryExampleSpec("An AppBarButton with a KeyboardAccelerator", keyboard, Output: Status(keyboard), Source: "<AppBarButton Label=\"Keyboard\" Icon=\"Save\"><AppBarButton.KeyboardAccelerators><KeyboardAccelerator Key=\"S\" Modifiers=\"Control\" /></AppBarButton.KeyboardAccelerators></AppBarButton>"),
            new GalleryExampleSpec("An AppBarButton that opens a Flyout containing an input control.", flyoutButton, Output: Status(flyoutButton), Source: "<AppBarButton Label=\"Flyout\"><AppBarButton.Flyout><Flyout><TextBox /></Flyout></AppBarButton.Flyout></AppBarButton>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> AppBarSeparatorPage()
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 4,
            Children =
            {
                new WinAppBarButton { Label = "Attach Camera", Icon = new SymbolIcon { Symbol = Symbol.Camera }, IsCompact = true },
                new WinAppBarSeparator(),
                new WinAppBarButton { Label = "Like", Icon = new SymbolIcon { Symbol = Symbol.Like }, IsCompact = true },
                new WinAppBarButton { Label = "Dislike", Icon = new SymbolIcon { Symbol = Symbol.Dislike }, IsCompact = true },
                new WinAppBarSeparator(),
                new WinAppBarButton { Label = "More", Icon = new SymbolIcon { Symbol = Symbol.More }, IsCompact = true },
            },
        };
        return new[]
        {
            new GalleryExampleSpec("AppBarButtons separated by AppBarSeparators.", panel, Source: "<AppBarButton Label=\"Attach Camera\" /><AppBarSeparator /><AppBarButton Label=\"Like\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> NavigationViewPage()
    {
        WinNavigationView BuildNav(NavigationViewPaneDisplayMode mode, bool footer = false,
            bool bind = false, bool hierarchy = false, bool followFocus = false, string? header = null)
        {
            var nav = new WinNavigationView
            {
                MaxWidth = 744,
                MinHeight = 500,
                PaneDisplayMode = mode,
                OpenPaneLength = 320,
                CompactPaneLength = 48,
                IsPaneOpen = false,
                IsBackButtonVisible = NavigationViewBackButtonVisible.Visible,
                IsSettingsVisible = true,
                IsPaneToggleButtonVisible = true,
                PaneTitle = "Pane Title",
                HorizontalAlignment = HorizontalAlignment.Stretch,
            };
            nav.Header = header;
            nav.SelectionFollowsFocus = followFocus ? NavigationViewSelectionFollowsFocus.Enabled
                : NavigationViewSelectionFollowsFocus.Disabled;
            if (bind)
            {
                var names = new System.Collections.ObjectModel.ObservableCollection<string>
                    { "Home", "Library", "Downloads", "Account" };
                nav.MenuItemsSource = names;
                nav.SelectedItem = names[0];
                nav.IsPaneOpen = true;
            }
            else
            {
                foreach (var symbol in new[] { Symbol.Play, Symbol.Contact, Symbol.Refresh, Symbol.Download })
                    nav.MenuItems.Add(new WinNavigationViewItem
                    {
                        Content = $"Menu Item {nav.MenuItems.Count + 1}",
                        Icon = new SymbolIcon { Symbol = symbol, FontSize = 16 },
                    });
                nav.SelectedItem = nav.MenuItems[0];
            }
            if (hierarchy)
            {
                var account = (WinNavigationViewItem)nav.MenuItems[1];
                account.Content = "Account";
                account.MenuItems.Add(new WinNavigationViewItem { Content = "Document options" });
                account.MenuItems.Add(new WinNavigationViewItem { Content = "Privacy" });
                nav.IsPaneOpen = true;
                account.IsExpanded = true;
            }
            if (footer)
                nav.FooterMenuItems.Add(new WinNavigationViewItem
                    { Content = "Help", Icon = new SymbolIcon { Symbol = Symbol.Help, FontSize = 16 } });

            var title = new TextBlock
            {
                Text = bind ? "Home" : "Sample Page 1", TextWrapping = TextWrapping.Wrap,
                FontSize = 28, FontWeight = FontWeight.SemiBold,
            };
            var content = new StackPanel { Margin = new Thickness(12, 20, 12, 16), Spacing = 12 };
            content.Children.Add(title);
            content.Children.Add(GalleryTilePage.Create(0));
            nav.Content = content;
            var history = new Stack<object>();
            object? previous = nav.SelectedItem;
            var goingBack = false;
            nav.IsBackEnabled = false;
            nav.SelectionChanged += (_, e) =>
            {
                if (e.SelectedItem is null || Equals(previous, e.SelectedItem)) return;
                if (!goingBack && previous is not null) history.Push(previous);
                previous = e.SelectedItem;
                nav.IsBackEnabled = history.Count > 0;
                var index = nav.MenuItems.IndexOf(e.SelectedItem);
                title.Text = index >= 0 && !hierarchy ? $"Sample Page {index + 1}"
                    : e.SelectedItemContainer?.Content?.ToString() ?? e.SelectedItem.ToString();
                content.Children[1] = GalleryTilePage.Create(index >= 0 ? index : history.Count);
            };
            nav.BackRequested += (_, _) =>
            {
                if (!history.TryPop(out var item)) return;
                goingBack = true;
                try { nav.SelectedItem = item; }
                finally { goingBack = false; }
            };
            return nav;
        }

        var paneMode = new WinComboBox { Width = 156, HorizontalAlignment = HorizontalAlignment.Left };
        paneMode.Items.Add("Left");
        paneMode.Items.Add("Top");
        paneMode.Items.Add("LeftCompact");
        var current = BuildNav(NavigationViewPaneDisplayMode.LeftCompact);
        paneMode.SelectedIndex = 2;
        paneMode.SelectionChanged += (_, _) =>
        {
            current.PaneDisplayMode = paneMode.SelectedIndex switch
            {
                1 => NavigationViewPaneDisplayMode.Top,
                2 => NavigationViewPaneDisplayMode.LeftCompact,
                _ => NavigationViewPaneDisplayMode.Left,
            };
        };
        var paneOptions = new StackPanel { Spacing = 6, Children = { new TextBlock { Text = "Pane position:", FontSize = 14 }, paneMode } };
        var firstSample = new StackPanel
        {
            Spacing = 16,
            Children =
            {
                T("If you have five or more equally important navigation categories that should prominently appear on larger window widths, consider using a left navigation pane.", secondary: true),
                paneOptions,
                current,
            },
        };

        return new[]
        {
            new GalleryExampleSpec("NavigationView with selectable pane position", firstSample, StretchSample: true, Source: "<NavigationView PaneDisplayMode=\"LeftCompact\"><NavigationView.MenuItems>...</NavigationView.MenuItems></NavigationView>"),
            new GalleryExampleSpec("NavigationView with PaneDisplayMode set to Top", BuildNav(NavigationViewPaneDisplayMode.Top), StretchSample: true, Source: "<NavigationView PaneDisplayMode=\"Top\" />"),
            new GalleryExampleSpec("NavigationView that switches pane orientation based on window width", BuildNav(NavigationViewPaneDisplayMode.Auto), StretchSample: true, Source: "<NavigationView PaneDisplayMode=\"Auto\" />"),
            new GalleryExampleSpec("Tying selection and focus - Tabs", BuildNav(NavigationViewPaneDisplayMode.Top, followFocus: true), StretchSample: true, Source: "<NavigationView SelectionFollowsFocus=\"Enabled\" />"),
            new GalleryExampleSpec("Data binding", BuildNav(NavigationViewPaneDisplayMode.Left, bind: true), StretchSample: true, Source: "<NavigationView MenuItemsSource=\"{x:Bind MenuItems}\" />"),
            new GalleryExampleSpec("NavigationView with Footer Menu Items", BuildNav(NavigationViewPaneDisplayMode.Left, footer: true), StretchSample: true, Source: "<NavigationView.FooterMenuItems>...</NavigationView.FooterMenuItems>"),
            new GalleryExampleSpec("Hierarchical NavigationView", BuildNav(NavigationViewPaneDisplayMode.Left, hierarchy: true), StretchSample: true, Source: "<NavigationViewItem Content=\"Account\"><NavigationViewItem Content=\"Document options\">...</NavigationViewItem></NavigationViewItem>"),
            new GalleryExampleSpec("API in action", BuildNav(NavigationViewPaneDisplayMode.Left, header: "This is Header Text"), StretchSample: true, Source: "<NavigationView Header=\"This is Header Text\" PaneTitle=\"Pane Title\" />"),
        };
    }
}
