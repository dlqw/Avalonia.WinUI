using Slider = Avalonia.Controls.Slider;
using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using ShapePath = Avalonia.Controls.Shapes.Path;
using Avalonia.Threading;
using Avalonia.WinUI.Controls;
using WinPipsPager = Avalonia.WinUI.Controls.PipsPager;
using WinFlipView = Avalonia.WinUI.Controls.FlipView;
using WinScrollView = Avalonia.WinUI.Controls.ScrollView;
using WinSemanticZoom = Avalonia.WinUI.Controls.SemanticZoom;
using WinAnimatedIcon = Avalonia.WinUI.Controls.AnimatedIcon;
using WinThemeShadow = Avalonia.WinUI.Controls.ThemeShadow;
using WinComboBox = Avalonia.WinUI.Controls.ComboBox;
using WinRadioButtons = Avalonia.WinUI.Controls.RadioButtons;
using WinToggleSwitch = Avalonia.WinUI.Controls.ToggleSwitch;
using WinCalendarDatePicker = Avalonia.WinUI.Controls.CalendarDatePicker;
using WinCalendarView = Avalonia.WinUI.Controls.CalendarView;
using WinPathIcon = Avalonia.WinUI.Controls.PathIcon;
using WinListView = Avalonia.WinUI.Controls.ListView;
using WinNumberBox = Avalonia.WinUI.Controls.NumberBox;
using WinParallaxView = Avalonia.WinUI.Controls.ParallaxView;
using WinRefreshVisualizer = Avalonia.WinUI.Controls.RefreshVisualizer;

namespace Avalonia.WinUI.Gallery;

internal static partial class GalleryReferenceSamples
{
    private static IReadOnlyList<GalleryExampleSpec>? More(string id) => id switch
    {
        "pipspager" => PipsPagerPage(),
        "scrollview" => ScrollViewPage(),
        "semanticzoom" => SemanticZoomPage(),
        "iconelement" => IconElementPage(),
        "animatedicon" => AnimatedIconPage(),
        "line" => LinePage(),
        "radialgradientbrush" => RadialGradientBrushPage(),
        "themeshadow" => ThemeShadowPage(),
        "systembackdropelement" => SystemBackdropElementPage(),
        "systembackdrops" => SystemBackdropsPage(),
        "createmultiplewindows" => CreateMultipleWindowsPage(),
        "titlebar" => TitleBarPage(),
        "pulltorefresh" => PullToRefreshPage(),
        "calendardatepicker" => CalendarDatePickerPage(),
        "calendarview" => CalendarViewPage(),
        "captureelement" => CaptureElementPage(),
        "pagetransition" => PageTransitionsPage(),
        "parallaxview" => ParallaxViewPage(),
        _ => null,
    };

    private static IReadOnlyList<GalleryExampleSpec> PullToRefreshPage()
    {
        var list = new ListBox
        {
            Width = 260,
            Height = 320,
            ItemsSource = new[]
            {
                "Item 1", "Item 2", "Item 3", "Item 4", "Item 5", "Item 6", "Item 7", "Item 8",
            },
        };
        var pull = new PullToRefresh
        {
            Width = 260,
            Height = 320,
            Content = list,
        };
        var options = new StackPanel
        {
            Spacing = 12,
            Width = 288,
            Children =
            {
                new CheckBox { Content = "Disable container", Width = 158 },
                new TextBlock { Text = "PullToRefresh works with touch input. Drag down on the list to refresh.", TextWrapping = TextWrapping.Wrap, FontSize = 12 },
            },
        };
        var output = new TextBlock { Text = "RefreshState: Idle", FontSize = 14, Width = 80, TextWrapping = TextWrapping.Wrap };
        pull.RefreshStateChanged += (_, e) => output.Text = $"RefreshState: {e.NewState}";

        var friends = new ListBox
        {
            Width = 220,
            Height = 320,
            ItemsSource = new[] { "Mike", "Ben", "Barbra", "Claire", "Justin", "Shawn", "Drew", "Lili" },
        };
        var visualizer = new WinRefreshVisualizer
        {
            Content = new SymbolIcon { Symbol = Symbol.AddFriend, FontSize = 20 },
        };
        var customPull = new PullToRefresh
        {
            Width = 220,
            Height = 320,
            Visualizer = visualizer,
            Content = friends,
        };
        var customStatus = OutputText("Ready.");
        var customCount = OutputText("Syncs completed: 0");
        var visualizerState = OutputText("Visualizer state: Idle");
        var syncs = 0;
        customPull.RefreshRequested += (_, args) =>
        {
            var deferral = args.GetDeferral();
            customStatus.Text = "Refreshing...";
            visualizerState.Text = $"Visualizer state: {customPull.RefreshState}";
            DispatcherTimer.RunOnce(() =>
            {
                friends.Items.Insert(0, $"New friend {syncs + 1}");
                syncs++;
                customCount.Text = $"Syncs completed: {syncs}";
                customStatus.Text = "Ready.";
                visualizerState.Text = $"Visualizer state: {customPull.RefreshState}";
                deferral.Complete();
            }, TimeSpan.FromMilliseconds(800));
        };
        visualizer.RefreshStateChanged += (_, e) => visualizerState.Text = $"Visualizer state: {e.NewState}";
        var requestCustomRefresh = new Button { Content = "Request refresh", HorizontalAlignment = HorizontalAlignment.Left };
        requestCustomRefresh.Click += (_, _) => customPull.RequestRefresh();
        var customOptions = new StackPanel
        {
            Spacing = 12,
            Width = 288,
            Children =
            {
                T("Pull down on the list to refresh, or use the button to start a refresh programmatically.", secondary: true),
                requestCustomRefresh,
            },
        };
        var customOutput = new StackPanel { Spacing = 8, Width = 80, Children = { customStatus, customCount, visualizerState } };

        return new[]
        {
            new GalleryExampleSpec("Basic PullToRefresh", pull, Output: output, Options: options, Source: "<PullToRefresh>\n  <ListBox />\n</PullToRefresh>"),
            new GalleryExampleSpec("Custom Icon PullToRefresh", customPull, Output: customOutput, Options: customOptions, Source: "<RefreshContainer>\n  <RefreshContainer.Visualizer>\n    <RefreshVisualizer>\n      <RefreshVisualizer.Content>\n        <SymbolIcon Symbol=\"AddFriend\" />\n      </RefreshVisualizer.Content>\n    </RefreshVisualizer>\n  </RefreshContainer.Visualizer>\n  <ListView />\n</RefreshContainer>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> CalendarDatePickerPage()
    {
        var picker = new WinCalendarDatePicker
        {
            Header = "Calendar",
            PlaceholderText = "Pick a date",
            Width = 300,
            IsTodayHighlighted = true,
        };
        return new[]
        {
            new GalleryExampleSpec("CalendarDatePicker with a header and placeholder text.", picker, Source: "<CalendarDatePicker Header=\"Calendar\" PlaceholderText=\"Pick a date\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> CalendarViewPage()
    {
        var calendar = new WinCalendarView
        {
            Width = 440,
            Height = 430,
            SelectedDate = new DateTimeOffset(2026, 10, 18, 0, 0, 0, TimeSpan.Zero),
            IsGroupLabelVisible = true,
            IsOutOfScopeEnabled = true,
            SelectionMode = CalendarViewSelectionMode.Single,
        };
        var groupLabel = new CheckBox { Content = "IsGroupLabelVisible", IsChecked = true };
        groupLabel.IsCheckedChanged += (_, _) => calendar.IsGroupLabelVisible = groupLabel.IsChecked == true;
        var outOfScope = new CheckBox { Content = "IsOutOfScopeEnabled", IsChecked = true };
        outOfScope.IsCheckedChanged += (_, _) => calendar.IsOutOfScopeEnabled = outOfScope.IsChecked == true;
        var selectionMode = new WinComboBox
        {
            Header = "SelectionMode",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = new[] { "Single", "Multiple", "None" },
            SelectedIndex = 0,
        };
        selectionMode.SelectionChanged += (_, _) => calendar.SelectionMode = selectionMode.SelectedIndex switch
        {
            1 => CalendarViewSelectionMode.Multiple,
            2 => CalendarViewSelectionMode.None,
            _ => CalendarViewSelectionMode.Single,
        };
        var calendarId = new WinComboBox
        {
            Header = "CalendarIdentifier",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = new[]
            {
                "GregorianCalendar", "HebrewCalendar", "HijriCalendar", "JapaneseCalendar", "JulianCalendar",
                "KoreanCalendar", "PersianCalendar", "TaiwanCalendar", "ThaiCalendar", "UmAlQuraCalendar"
            },
            SelectedIndex = 0,
        };
        calendarId.SelectionChanged += (_, _) =>
        {
            if (calendarId.SelectedItem is string identifier) calendar.CalendarIdentifier = identifier;
        };
        var language = new WinComboBox
        {
            Header = "Language",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = new[] { "English", "简体中文", "Français", "Deutsch", "日本語", "العربية", "עברית" },
            SelectedIndex = 0,
        };
        string[] languages = { "en-US", "zh-CN", "fr-FR", "de-DE", "ja-JP", "ar-SA", "he-IL" };
        calendar.Language = languages[0];
        language.SelectionChanged += (_, _) =>
        {
            if (language.SelectedIndex >= 0) calendar.Language = languages[language.SelectedIndex];
        };
        var options = new StackPanel { Width = 210, Spacing = 12, Children = { groupLabel, outOfScope, selectionMode, calendarId, language } };
        var booking = new WinCalendarView { SelectionMode = CalendarViewSelectionMode.Multiple };
        booking.CalendarViewDayItemChanging += (_, e) =>
        {
            if (e.InRecycleQueue) return;
            e.Item.IsBlackout = e.Item.Date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            if (!e.Item.IsBlackout && e.Item.Date.Day % 3 == 0)
                e.RegisterUpdateCallback((_, next) => next.Item.SetDensityColors(new[] { Color.Parse("#16895B"), Color.Parse("#297AD8") }));
        };
        var selected = OutputText("Select one or more weekdays.");
        booking.SelectedDatesChanged += (_, _) =>
            selected.Text = $"{booking.SelectedDates.Count} weekdays selected.";
        return new[]
        {
            new GalleryExampleSpec("A basic calendar view.", calendar, Options: options, OptionsWidth: 210, Source: "<winui:CalendarView Language=\"en-US\" IsGroupLabelVisible=\"True\" IsOutOfScopeEnabled=\"True\" />"),
            new GalleryExampleSpec("Weekends are unavailable. Colored bars show existing bookings.", booking,
                Output: selected, OutputBelow: true, OutputBelowSpanAll: true,
                Source: "calendar.CalendarViewDayItemChanging += (_, e) =>\n{\n    if (e.InRecycleQueue) return;\n    e.Item.IsBlackout = e.Item.Date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;\n    if (!e.Item.IsBlackout && e.Item.Date.Day % 3 == 0)\n        e.RegisterUpdateCallback((_, next) => next.Item.SetDensityColors(new[] { Colors.Green, Colors.Blue }));\n};"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> CaptureElementPage()
    {
        var preview = new CaptureElement { Width = 320, Height = 240 };
        var status = new TextBlock { Text = "Preview stopped.", TextWrapping = TextWrapping.Wrap, MaxWidth = 320 };
        var sample = new StackPanel { Spacing = 12, Children = { preview, status } };
        var mirror = new WinToggleSwitch { Header = "Mirror preview" };
        var devices = new global::Avalonia.Controls.ComboBox { Width = 202, PlaceholderText = "Default camera" };
        var start = new Button { Content = "Start preview" };
        var stop = new Button { Content = "Stop preview", IsEnabled = false };
        var photo = new Button { Content = "Save photo", IsEnabled = false };
        var settings = new Button { Content = "Privacy settings", IsVisible = false };
        var options = new StackPanel { Spacing = 12, Children = { devices, mirror, start, stop, photo, settings } };
        var cameras = new List<CaptureDevice>();
        var detached = false;
        mirror.Toggled += (_, _) => preview.IsMirroring = mirror.IsOn;
        settings.Click += (_, _) =>
        {
            if (!CaptureElement.OpenCameraPrivacySettings())
                status.Text = "Open the camera permissions in your system settings.";
        };
        preview.PreviewFailed += (_, failure) =>
        {
            status.Text = failure.IsPermissionDenied ? "Camera permission denied." : failure.Message;
            settings.IsVisible = failure.IsPermissionDenied && OperatingSystem.IsWindows();
            start.IsEnabled = devices.IsEnabled = true;
            stop.IsEnabled = photo.IsEnabled = false;
        };
        preview.Preview.MediaPlayer.StateChanged += (_, state) =>
        {
            if (state == MediaPlaybackState.Playing)
            {
                status.Text = "Live preview";
                photo.IsEnabled = true;
            }
            else if (state is MediaPlaybackState.Stopped or MediaPlaybackState.Ended)
            {
                start.IsEnabled = devices.IsEnabled = true;
                stop.IsEnabled = photo.IsEnabled = false;
                status.Text = "Preview stopped.";
            }
        };
        start.Click += async (_, _) =>
        {
            settings.IsVisible = false;
            status.Text = "Looking for a camera…";
            start.IsEnabled = devices.IsEnabled = false;
            if (cameras.Count == 0)
            {
                cameras.AddRange(await Task.Run(() => CaptureElement.AvailableDevices));
                if (detached) return;
                // VLC may not enumerate DirectShow devices. Let it resolve the system default.
                if (OperatingSystem.IsWindows())
                    cameras.Insert(0, new CaptureDevice("Default camera", "dshow://", [":dshow-adev=none"]));
                if (cameras.Count == 0)
                {
                    status.Text = "No camera found. Connect a device and try again.";
                    start.IsEnabled = devices.IsEnabled = true;
                    return;
                }
                devices.ItemsSource = cameras.Select(device => device.Name).ToArray();
                devices.SelectedIndex = 0;
            }
            status.Text = "Starting preview…";
            stop.IsEnabled = true;
            preview.SwitchCamera(cameras[Math.Max(0, devices.SelectedIndex)]);
        };
        stop.Click += (_, _) => preview.StopPreview();
        photo.Click += async (_, _) =>
        {
            if (TopLevel.GetTopLevel(sample) is not { } top) return;
            var file = await top.StorageProvider.SaveFilePickerAsync(new()
            {
                SuggestedFileName = "Photo.png", DefaultExtension = "png",
                FileTypeChoices = [global::Avalonia.Platform.Storage.FilePickerFileTypes.ImagePng]
            });
            if (file is null || detached) return;
            if (!file.Path.IsFile)
            {
                status.Text = "Choose a local file.";
                return;
            }
            photo.IsEnabled = false;
            var saved = await preview.CapturePhotoAsync(file.Path.LocalPath);
            status.Text = saved is null ? "The camera did not return a photo." : $"Saved {file.Name}";
            photo.IsEnabled = preview.IsPreviewing;
        };
        sample.Unloaded += (_, _) =>
        {
            detached = true;
            preview.StopPreview();
            preview.Preview.MediaPlayer.Dispose();
        };
        return [new GalleryExampleSpec("Start a camera preview and save a photo", sample,
            Options: options, Source: """<winui:CaptureElement Width="320" Height="240" IsMirroring="True" />""")];
    }

    private static IReadOnlyList<GalleryExampleSpec> PageTransitionsPage()
    {
        var frame = new Frame { Width = 586, ClipToBounds = true };
        var output = OutputText("Page 1");
        frame.Navigate(typeof(GalleryStartPage), 0);

        var modes = new WinRadioButtons
        {
            Header = "Transition modes",
            SelectedIndex = 0,
            Width = 142,
        };
        foreach (var mode in new[] { "Default", "Entrance", "DrillIn", "Suppress", "Slide from Right", "Slide from Left", "Common", "Continuum" })
            modes.Items.Add(mode);

        var forward = new Button { Content = "Navigate Forward", Width = 142, HorizontalAlignment = HorizontalAlignment.Left };
        var back = new Button { Content = "Navigate Backward", Width = 142, HorizontalAlignment = HorizontalAlignment.Left };
        back.IsEnabled = false;
        frame.Navigated += (_, _) =>
        {
            back.IsEnabled = frame.CanGoBack;
            output.Text = $"Page {frame.BackStackDepth + 1}";
        };
        forward.Click += (_, _) =>
        {
            NavigationTransitionInfo? transition = modes.SelectedIndex switch
            {
                1 => new EntranceNavigationTransitionInfo(),
                2 => new DrillInNavigationTransitionInfo(),
                3 => new SuppressNavigationTransitionInfo(),
                4 => new SlideNavigationTransitionInfo { Effect = SlideNavigationTransitionEffect.FromRight },
                5 => new SlideNavigationTransitionInfo { Effect = SlideNavigationTransitionEffect.FromLeft },
                6 => new CommonNavigationTransitionInfo(),
                7 => new ContinuumNavigationTransitionInfo(),
                _ => null
            };
            frame.Navigate(typeof(GalleryTileNavigationPage), frame.BackStackDepth + 1, transition);
        };
        back.Click += (_, _) => frame.GoBack();
        var options = new StackPanel
        {
            Spacing = 8,
            Width = 142,
            Children =
            {
                modes,
                new TextBlock { Text = "Navigate", FontSize = 14, Margin = new Thickness(0, 8, 0, 0) },
                forward,
                back,
            },
        };
        return new[]
        {
            new GalleryExampleSpec("Page transitions", frame, Output: output, Options: options, OutputBelow: true, Source: "<Frame x:Name=\"Pages\" ClipToBounds=\"True\" />\n\n// C#\nPages.Navigate(typeof(GalleryStartPage), 0);\nPages.Navigate(typeof(GalleryTileNavigationPage), 1,\n    new SlideNavigationTransitionInfo { Effect = SlideNavigationTransitionEffect.FromRight });\nif (Pages.CanGoBack) Pages.GoBack();"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> ParallaxViewPage()
    {
        var names = new[]
        {
            "AcrylicBrush", "AnimatedIcon", "AnimatedVisualPlayer", "Animation interop", "AnnotatedScrollBar",
            "App notifications", "AppBarButton", "AppBarToggleButton", "AppWindow", "AutoSuggestBox",
            "BreadcrumbBar", "Button", "CalendarView", "CheckBox", "ComboBox", "CommandBar", "ContentDialog",
            "DatePicker", "Expander", "FlipView", "GridView", "InfoBar", "ListView", "MenuBar", "NumberBox",
            "ProgressBar", "RatingControl", "TabView", "TextBox", "TreeView",
        };
        var listView = new WinListView
        {
            Height = 600,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Top,
            Background = new SolidColorBrush(Color.FromArgb(0x80, 0, 0, 0)),
            Foreground = Brushes.White,
            Header = new TextBlock
            {
                Text = "Scroll the list to see\nparallaxing of image",
                FontSize = 28,
                LineHeight = 36,
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 280,
                Margin = new Thickness(24, 24, 24, 16),
            },
            ItemsSource = names.Select(name => new TextBlock
            {
                Text = name,
                FontSize = 14,
                Foreground = Brushes.White,
                Margin = new Thickness(12, 2),
            }).ToArray(),
        };
        var listBackground = new Image
        {
            Source = Cliff,
            Stretch = Stretch.UniformToFill,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var listParallax = new WinParallaxView
        {
            Source = listView,
            VerticalShift = 500,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Child = listBackground,
        };
        var listRoot = new Grid
        {
            Height = 600,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Children = { listParallax, listView },
        };

        var colors = new[]
        {
            Colors.AliceBlue, Colors.AntiqueWhite, Colors.Aqua, Colors.Aquamarine, Colors.Azure, Colors.Beige,
            Colors.Bisque, Colors.BlanchedAlmond, Colors.BlueViolet, Colors.Brown, Colors.BurlyWood,
            Colors.CadetBlue, Colors.Chartreuse, Colors.Chocolate, Colors.Coral, Colors.CornflowerBlue,
            Colors.Cornsilk, Colors.Crimson, Colors.Cyan,
        };
        var rectangles = new StackPanel();
        foreach (var color in colors)
            rectangles.Children.Add(new Rectangle { Height = 150, Fill = new SolidColorBrush(color) });
        var scrollView = new WinScrollView
        {
            Width = 150,
            Height = 600,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = rectangles,
        };
        var scrollParallax = new WinParallaxView
        {
            Source = scrollView,
            VerticalShift = 500,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Child = new Image
            {
                Source = Cliff,
                Stretch = Stretch.UniformToFill,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Top,
            },
        };
        var rectanglesHeading = new TextBlock
        {
            Text = "Scroll the rectangles to see\nparallaxing of image",
            FontSize = 28,
            LineHeight = 36,
            Foreground = Brushes.White,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            MaxWidth = 280,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 24, 0, 0),
        };
        var scrollRoot = new Grid
        {
            Height = 600,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Children = { scrollParallax, rectanglesHeading, scrollView },
        };

        return new[]
        {
            new GalleryExampleSpec("Parallax on a ListView", listRoot, Source: "<ParallaxView Source=\"listView\" VerticalShift=\"500\">\n  <Image Source=\"cliff.jpg\" />\n</ParallaxView>"),
            new GalleryExampleSpec("Parallax with a ScrollView", scrollRoot, Source: "<ParallaxView Source=\"scrollView\" VerticalShift=\"500\">\n  <Image Source=\"cliff.jpg\" />\n</ParallaxView>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> PipsPagerPage()
    {
        var flipView = new WinFlipView
        {
            Width = 400,
            Height = 270,
            ShowNavigationButtons = false,
            HorizontalAlignment = HorizontalAlignment.Left,
            ItemsSource = Enumerable.Range(1, 8)
                .Select(i => LoadBitmap($"Landscape/LandscapeImage{i}.jpg"))
                .Select(bitmap => ImageControl(bitmap, 400, 270))
                .ToArray(),
            SelectedIndex = 0,
        };
        var pager = new WinPipsPager
        {
            NumberOfPages = 8,
            SelectedPageIndex = 0,
            MaxVisiblePips = 5,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 12, 0, 0),
        };
        pager.SelectedIndexChanged += (_, _) => flipView.SelectedIndex = pager.SelectedPageIndex;
        flipView.SelectionChanged += (_, _) => pager.SelectedPageIndex = flipView.SelectedIndex;
        var sample = new StackPanel
        {
            Width = 400,
            HorizontalAlignment = HorizontalAlignment.Left,
            Children = { flipView, pager },
        };

        var orientationPager = new WinPipsPager
        {
            NumberOfPages = 10,
            SelectedPageIndex = 0,
            MaxVisiblePips = 5,
            HorizontalAlignment = HorizontalAlignment.Left,
            PreviousButtonVisibility = PipsPagerButtonVisibility.Visible,
            NextButtonVisibility = PipsPagerButtonVisibility.Visible,
            WrapMode = PipsPagerWrapMode.None,
        };
        var orientationCombo = new WinComboBox
        {
            Header = "Orientation",
            Width = 154,
            ItemsSource = new[] { "Horizontal", "Vertical" },
            SelectedIndex = 0,
        };
        orientationCombo.SelectionChanged += (_, _) =>
            orientationPager.Orientation = orientationCombo.SelectedIndex == 1 ? Orientation.Vertical : Orientation.Horizontal;
        var previousCombo = new WinComboBox
        {
            Header = "Previous Button Visibility",
            Width = 154,
            ItemsSource = new[] { "Visible", "VisibleOnPointerOver", "Collapsed" },
            SelectedIndex = 0,
        };
        previousCombo.SelectionChanged += (_, _) =>
            orientationPager.PreviousButtonVisibility = (PipsPagerButtonVisibility)previousCombo.SelectedIndex;
        var nextCombo = new WinComboBox
        {
            Header = "Next Button Visibility",
            Width = 154,
            ItemsSource = new[] { "Visible", "VisibleOnPointerOver", "Collapsed" },
            SelectedIndex = 0,
        };
        nextCombo.SelectionChanged += (_, _) =>
            orientationPager.NextButtonVisibility = (PipsPagerButtonVisibility)nextCombo.SelectedIndex;
        var wrapCombo = new WinComboBox
        {
            Header = "Wrap Mode",
            Width = 154,
            ItemsSource = new[] { "None", "Wrap" },
            SelectedIndex = 0,
        };
        wrapCombo.SelectionChanged += (_, _) =>
            orientationPager.WrapMode = wrapCombo.SelectedIndex == 1 ? PipsPagerWrapMode.Wrap : PipsPagerWrapMode.None;
        var orientationOptions = new StackPanel
        {
            Spacing = 12,
            Children = { orientationCombo, previousCombo, nextCombo, wrapCombo },
        };
        foreach (var option in new[] { orientationCombo, previousCombo, nextCombo, wrapCombo })
            option.Width = 212;
        var pageStatus = OutputText("Page 1 of 10");
        orientationPager.SelectedIndexChanged += (_, _) =>
            pageStatus.Text = $"Page {orientationPager.SelectedPageIndex + 1} of {orientationPager.NumberOfPages}";

        return new[]
        {
            new GalleryExampleSpec("PipsPager integrated with a FlipView", sample, Source: "<winui:PipsPager NumberOfPages=\"8\" SelectedPageIndex=\"0\" />"),
            new GalleryExampleSpec("PipsPager with options to change its orientation and button visibility.", orientationPager, Options: orientationOptions, OptionsWidth: 250, Output: pageStatus, OutputBelow: true, Source: "<PipsPager Orientation=\"Horizontal\" NumberOfPages=\"10\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> ScrollViewPage()
    {
        var scrollView = new WinScrollView
        {
            MaxWidth = 400,
            Height = 266,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollMode = ScrollMode.Enabled,
            VerticalScrollMode = ScrollMode.Enabled,
            ZoomMode = ScrollViewZoomMode.Enabled,
            ZoomFactor = .5,
            MinZoomFactor = 0.5f,
            MaxZoomFactor = 4.0f,
            Content = new Image
            {
                Source = Cliff,
                Width = 800,
                Height = 600,
                Stretch = Stretch.UniformToFill,
            },
        };
        static string Describe(WinScrollView view) =>
            $"Horizontal offset: {view.HorizontalOffset:0.0}; vertical offset: {view.VerticalOffset:0.0}; zoom: {view.ZoomFactor:0.0}; state: {view.State}.";
        var output = OutputText(Describe(scrollView));
        scrollView.ViewChanged += (_, _) => output.Text = Describe(scrollView);
        scrollView.StateChanged += (_, _) => output.Text = Describe(scrollView);
        var horizontal = new WinComboBox
        {
            Width = 156,
            ItemsSource = new[] { ScrollMode.Enabled, ScrollMode.Auto, ScrollMode.Disabled },
            SelectedIndex = 0,
        };
        horizontal.SelectionChanged += (_, _) => { if (horizontal.SelectedItem is ScrollMode mode) scrollView.HorizontalScrollMode = mode; };
        var vertical = new WinComboBox
        {
            Width = 156,
            ItemsSource = new[] { ScrollMode.Enabled, ScrollMode.Auto, ScrollMode.Disabled },
            SelectedIndex = 0,
        };
        vertical.SelectionChanged += (_, _) => { if (vertical.SelectedItem is ScrollMode mode) scrollView.VerticalScrollMode = mode; };
        var zoom = new WinComboBox
        {
            Width = 156,
            ItemsSource = new[] { ScrollViewZoomMode.Enabled, ScrollViewZoomMode.Disabled },
            SelectedIndex = 0,
        };
        zoom.SelectionChanged += (_, _) => { if (zoom.SelectedItem is ScrollViewZoomMode mode) scrollView.ZoomMode = mode; };
        var zoomFactor = new Slider
        {
            Minimum = 0.5,
            Maximum = 4.0,
            Value = .5,
            Width = 156,
            TickFrequency = 0.1,
        };
        zoomFactor.PropertyChanged += (_, e) =>
        {
            if (e.Property == RangeBase.ValueProperty && Math.Abs(scrollView.ZoomFactor - zoomFactor.Value) > .0001)
                scrollView.ZoomTo(zoomFactor.Value, null, new ScrollingZoomOptions(ScrollingAnimationMode.Disabled));
        };
        scrollView.ViewChanged += (_, _) =>
        {
            if (Math.Abs(zoomFactor.Value - scrollView.ZoomFactor) > .0001)
                zoomFactor.SetCurrentValue(RangeBase.ValueProperty, scrollView.ZoomFactor);
        };
        var horizontalBar = new WinComboBox
        {
            Width = 156,
            ItemsSource = new[] { "Auto", "Visible", "Hidden", "Disabled" },
            SelectedIndex = 0,
        };
        horizontalBar.SelectionChanged += (_, _) => scrollView.HorizontalScrollBarVisibility = horizontalBar.SelectedIndex switch
        {
            1 => ScrollBarVisibility.Visible,
            2 => ScrollBarVisibility.Hidden,
            3 => ScrollBarVisibility.Disabled,
            _ => ScrollBarVisibility.Auto,
        };
        var verticalBar = new WinComboBox
        {
            Width = 156,
            ItemsSource = new[] { "Auto", "Visible", "Hidden", "Disabled" },
            SelectedIndex = 0,
        };
        verticalBar.SelectionChanged += (_, _) => scrollView.VerticalScrollBarVisibility = verticalBar.SelectedIndex switch
        {
            1 => ScrollBarVisibility.Visible,
            2 => ScrollBarVisibility.Hidden,
            3 => ScrollBarVisibility.Disabled,
            _ => ScrollBarVisibility.Auto,
        };
        var options = new StackPanel
        {
            Spacing = 6,
            Width = 288,
            Children =
            {
                OptionRow("ZoomMode", zoom),
                OptionRow("ZoomFactor", zoomFactor),
                new TextBlock { Text = "ScrollMode", FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 2) },
                OptionRow("Horizontal", horizontal),
                OptionRow("Vertical", vertical),
                new TextBlock { Text = "ScrollBarVisibility", FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 2) },
                OptionRow("Horizontal", horizontalBar),
                OptionRow("Vertical", verticalBar),
            },
        };
        var explanation = new TextBlock
        {
            Text = "Use the wheel to scroll. Hold Ctrl and scroll to zoom, or adjust the zoom slider.",
            MaxWidth = 400,
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        var sample = new StackPanel { Width = 400, Spacing = 12, Children = { explanation, scrollView } };

        var velocityNote = T("This sample shows how to add velocity to a ScrollView. Change the vertical velocity value to give the images momentum.");
        var velocityImages = new StackPanel();
        foreach (var name in new[] { "grapes.jpg", "rainier.jpg", "sunset.jpg", "treetops.jpg", "valley.jpg", "cliff.jpg" })
        {
            velocityImages.Children.Add(new Image
            {
                Source = LoadBitmap(name),
                Width = 400,
                Stretch = Stretch.Uniform,
            });
        }
        var velocityScroll = new WinScrollView
        {
            Width = 400,
            Height = 300,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = velocityImages,
        };
        var velocityOutput = OutputText();
        void UpdateVelocityOutput() => velocityOutput.Text = Describe(velocityScroll);
        velocityScroll.ViewChanged += (_, _) => UpdateVelocityOutput();
        velocityScroll.StateChanged += (_, _) => UpdateVelocityOutput();
        UpdateVelocityOutput();
        var velocity = new WinNumberBox
        {
            Header = "Vertical velocity",
            Width = 156,
            Value = 30,
            Minimum = -200,
            Maximum = 200,
            SmallChange = 10,
            LargeChange = 30,
        };
        velocity.ValueChanged += (_, _) =>
        {
            var value = velocity.Value;
            if (Math.Abs(value) <= 30)
                value = value < 0 ? -30 : 30;
            var maxOffset = Math.Max(0, velocityScroll.Extent.Height - velocityScroll.Viewport.Height);
            if (velocityScroll.Offset.Y <= 0.5 && value < 0)
                value = -value;
            else if (velocityScroll.Offset.Y >= maxOffset - 0.5 && value > 0)
                value = -value;
            velocityScroll.AddScrollVelocity(new Vector(0, value));
            UpdateVelocityOutput();
        };
        var velocityOptions = new StackPanel { Spacing = 12, Width = 288, Children = { velocity } };
        var velocitySample = new StackPanel { Spacing = 16, Children = { velocityNote, velocityScroll } };

        var animationNote = T("Use the options to change the easing and duration of a programmatic scroll.");
        var animationImages = new StackPanel();
        for (var i = 1; i <= 8; i++)
        {
            animationImages.Children.Add(new Image
            {
                Source = LoadBitmap($"Landscape/LandscapeImage{i}.jpg"),
                Width = 400,
                Stretch = Stretch.Uniform,
            });
        }
        var animationScroll = new WinScrollView
        {
            Width = 400,
            Height = 300,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = animationImages,
        };
        var animationOutput = OutputText();
        void UpdateAnimationOutput() => animationOutput.Text = Describe(animationScroll);
        animationScroll.ViewChanged += (_, _) => UpdateAnimationOutput();
        animationScroll.StateChanged += (_, _) => UpdateAnimationOutput();
        UpdateAnimationOutput();
        var animationModes = new WinComboBox
        {
            Header = "Scroll with animation",
            Width = 288,
            ItemsSource = new[] { "Default", "Accordion", "Teleportation" },
            SelectedIndex = 0,
        };
        var animationDuration = new WinNumberBox
        {
            Header = "Duration (ms)",
            Width = 288,
            Value = 1500,
            Minimum = 1000,
            Maximum = 5000,
            SmallChange = 500,
            LargeChange = 1000,
        };
        var scrollAnimated = new Button
        {
            Content = "Scroll with animation",
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        scrollAnimated.Click += (_, _) =>
        {
            var max = Math.Max(0, animationScroll.Extent.Height - animationScroll.Viewport.Height);
            var target = animationScroll.Offset.Y > max / 2 ? max / 5 : 4 * max / 5;
            var mode = animationModes.SelectedIndex switch
            {
                1 => ScrollViewAnimationMode.Accordion,
                2 => ScrollViewAnimationMode.Teleportation,
                _ => ScrollViewAnimationMode.Smooth,
            };
            _ = animationScroll.ScrollToAsync(animationScroll.Offset.X, target, mode,
                TimeSpan.FromMilliseconds(animationDuration.Value));
        };
        var animationOptions = new StackPanel
        {
            Spacing = 12,
            Width = 288,
            Children = { animationModes, animationDuration, scrollAnimated },
        };
        var animationSample = new StackPanel { Spacing = 16, Children = { animationNote, animationScroll } };

        return new[]
        {
            new GalleryExampleSpec("Content inside of a ScrollView.", sample, Output: output, Options: options, OptionsWidth: 320, OutputBelow: true, Source: "<ScrollView Width=\"400\" Height=\"266\" ZoomMode=\"Enabled\" ZoomFactor=\"0.5\">\n  <Image Source=\"cliff.jpg\" Width=\"800\" Height=\"600\" />\n</ScrollView>"),
            new GalleryExampleSpec("Constant velocity scrolling.", velocitySample, Output: velocityOutput, Options: velocityOptions, OptionsWidth: 320, OutputBelow: true, Source: "<ScrollView Width=\"400\" Height=\"300\">\n  <StackPanel>...</StackPanel>\n</ScrollView>"),
            new GalleryExampleSpec("Programmatic scroll with custom animation.", animationSample, Output: animationOutput, Options: animationOptions, OptionsWidth: 320, OutputBelow: true, Source: "<ScrollView ScrollAnimationStarting=\"ScrollView_ScrollAnimationStarting\">...</ScrollView>"),
        };
    }

    private static Control OptionRow(string label, Control control)
    {
        var row = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("96,156"),
            ColumnSpacing = 8,
        };
        row.Children.Add(new TextBlock { Text = label, FontSize = 14, VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(control, 1);
        row.Children.Add(control);
        return row;
    }

    private static IReadOnlyList<GalleryExampleSpec> SemanticZoomPage()
    {
        var groups = new (string Letter, string[] Items)[]
        {
            ("A", new[] { "Aardvark", "Alpaca", "Antelope", "Ape" }),
            ("B", new[] { "Baboon", "Badger", "Bat", "Bear", "Beaver" }),
            ("C", new[] { "Camel", "Cat", "Cheetah", "Chicken" }),
            ("D", new[] { "Deer", "Dog", "Dolphin", "Duck" }),
            ("E", new[] { "Eagle", "Eel", "Elephant", "Emu" }),
            ("F", new[] { "Falcon", "Ferret", "Finch", "Fox" }),
        };
        var hub = new Hub { Orientation = Orientation.Vertical };
        var index = new UniformGrid { Columns = 3, Rows = 2 };
        var zoom = new WinSemanticZoom { Height = 336, ZoomedInView = hub, ZoomedOutView = index };
        hub.SectionHeaderClick += (_, _) => zoom.ChangeView(false);
        foreach (var group in groups)
        {
            var panel = new WrapPanel();
            foreach (var item in group.Items)
            {
                panel.Children.Add(new Border
                {
                    Width = 136, Height = 52, Margin = new Thickness(0, 0, 8, 8), CornerRadius = new CornerRadius(6),
                    Child = new TextBlock { Text = item, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0) }
                });
                panel.Children[^1].Bind(Border.BackgroundProperty,
                    new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("CardBackgroundFillColorDefaultBrush"));
            }
            var section = new HubSection { Header = group.Letter, IsHeaderInteractive = true, Content = panel };
            hub.Sections.Add(section);
            var tile = new Button
            {
                Content = group.Letter, FontSize = 38, Margin = new Thickness(4),
                HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center
            };
            tile.Click += (_, _) =>
            {
                zoom.ChangeView(true, new SemanticZoomLocation { Item = section });
                hub.Focus();
            };
            index.Children.Add(tile);
        }
        return [new GalleryExampleSpec("Select a letter to switch between the index and its group", zoom,
            StretchSample: true, Source: """
                <winui:SemanticZoom>
                  <winui:SemanticZoom.ZoomedInView>
                    <winui:Hub Orientation="Vertical">
                      <winui:HubSection Header="A" IsHeaderInteractive="True">
                        <TextBlock Text="Alpaca" />
                      </winui:HubSection>
                    </winui:Hub>
                  </winui:SemanticZoom.ZoomedInView>
                  <winui:SemanticZoom.ZoomedOutView>
                    <Button Content="A" />
                  </winui:SemanticZoom.ZoomedOutView>
                </winui:SemanticZoom>
                """)];
    }

    private static IReadOnlyList<GalleryExampleSpec> IconElementPage()
    {
        var fan = new BitmapIcon
        {
            Source = new global::Avalonia.Media.Imaging.Bitmap(global::Avalonia.Platform.AssetLoader.Open(new Uri(AssetRoot + "Slices.png"))),
            Width = 50,
            HorizontalAlignment = HorizontalAlignment.Left,
            ShowAsMonochrome = false,
        };
        var monochrome = new CheckBox { Content = "Monochrome", IsChecked = false };
        monochrome.IsCheckedChanged += (_, _) => fan.ShowAsMonochrome = monochrome.IsChecked == true;
        var bitmapDescription = T("The ShowAsMonochrome property (true by default) will result in a solid block of the foreground color if the icon is more than one color. This behavior can be ignored by setting the ShowAsMonochrome property to false.");
        bitmapDescription.Margin = new Thickness(0, 0, 0, 12);
        var bitmapSample = new StackPanel
        {
            Children =
            {
                bitmapDescription,
                fan,
            },
        };
        var bitmapOptions = new StackPanel { Spacing = 8, Children = { monochrome } };

        var fontButton = new Button
        {
            Width = 40,
            Height = 32,
            Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Content = new FontIcon { Glyph = "\uE790", FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 20 },
        };
        var fontSample = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                T("Use FontIcon as the icon for a control if you want to specify a Glyph value from a FontFamily. Windows 10 uses the Segoe MDL2 Assets FontFamily and that is what this example is showing."),
                fontButton,
            },
        };

        var imageButton = new Button
        {
            Width = 100,
            Height = 60,
            Padding = new Thickness(4),
            Content = new ImageIcon
            {
                Source = new global::Avalonia.Media.Imaging.Bitmap(global::Avalonia.Platform.AssetLoader.Open(new Uri(AssetRoot + "Slices.png"))),
                Width = 50,
                Height = 50,
                HorizontalAlignment = HorizontalAlignment.Left,
            },
        };
        var imageSample = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                T("To use an ImageIcon as an icon for a control, you can set ImageSource that has a file format supported by the Image class. The two examples here show a PNG and SVG image as the icon."),
                imageButton,
            },
        };

        var pathButton = new Button
        {
            Content = new WinPathIcon
            {
                Data = Geometry.Parse("M 4,4 L 28,4 L 28,28 L 4,28 Z M 8,8 L 8,24 L 24,24 L 24,8 Z"),
                Width = 24,
                Height = 24,
            },
        };

        var svgButton = new Button
        {
            Content = new ImageIcon
            {
                Source = new global::Avalonia.Media.Imaging.Bitmap(global::Avalonia.Platform.AssetLoader.Open(new Uri(AssetRoot + "camera.png"))),
                Width = 50,
                Height = 50,
            },
        };

        var symbolButton = new Button
        {
            Content = new SymbolIcon { Symbol = Symbol.Setting, FontSize = 24, HorizontalAlignment = HorizontalAlignment.Left },
        };

        return new[]
        {
            new GalleryExampleSpec("A BitmapIcon with a multicolor bitmap image", bitmapSample, Options: bitmapOptions, Source: "<BitmapIcon Source=\"Slices.png\" ShowAsMonochrome=\"False\" Width=\"50\" />"),
            new GalleryExampleSpec("A FontIcon using a glyph from a specific font family in a button", fontSample, Source: "<Button><FontIcon FontFamily=\"Segoe MDL2 Assets\" Glyph=\"&#xE790;\" /></Button>"),
            new GalleryExampleSpec("An ImageIcon using a bitmap image in a button", imageSample, Source: "<Button><ImageIcon Source=\"Slices.png\" Width=\"50\" /></Button>"),
            new GalleryExampleSpec("An ImageIcon using a SVG image in a button", svgButton, Source: "<Button>\n  <ImageIcon Width=\"50\" Source=\"libre-camera-panorama.svg\" />\n</Button>"),
            new GalleryExampleSpec("A PathIcon in a button", pathButton, Source: "<Button><PathIcon Data=\"M 4,4 L 28,4 L 28,28 L 4,28 Z\" /></Button>"),
            new GalleryExampleSpec("A SymbolIcon in a button", symbolButton, Source: "<Button><SymbolIcon Symbol=\"Setting\" FontSize=\"24\" /></Button>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> AnimatedIconPage()
    {
        var fallback = new SymbolIconSource { Symbol = Symbol.Find, FontSize = 28 };
        var icon = new WinAnimatedIcon
        {
            Width = 40,
            Height = 40,
            FallbackIconSource = fallback,
            Frames = new List<AnimatedIconFrame>
            {
                new() { Source = new SymbolIconSource { Symbol = Symbol.Find, FontSize = 28 }, Duration = TimeSpan.FromMilliseconds(300) },
                new() { Source = new SymbolIconSource { Symbol = Symbol.Setting, FontSize = 28 }, Duration = TimeSpan.FromMilliseconds(300) },
            },
            IsPlaying = false,
            IsLooping = true,
        };
        var button = new Button
        {
            Width = 80,
            Height = 60,
            Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Content = icon,
        };
        button.Click += (_, _) => icon.IsPlaying = !icon.IsPlaying;
        var kind = new WinComboBox
        {
            Header = "Kind",
            Width = 308,
            ItemsSource = new[] { "Find", "Settings" },
            SelectedIndex = 0,
        };
        kind.SelectionChanged += (_, _) =>
        {
            icon.IsPlaying = false;
            icon.Source = kind.SelectedIndex == 1 ? new AnimatedSettingsVisualSource() : new AnimatedFindVisualSource();
            icon.FallbackIconSource = new SymbolIconSource
            {
                Symbol = kind.SelectedIndex == 1 ? Symbol.Setting : Symbol.Find,
                FontSize = 28,
            };
        };
        var sample = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                T("Select an icon and press the button to start or pause the frame animation."),
                button,
            },
        };
        var options = new StackPanel { Spacing = 8, Width = 308, Children = { kind } };

        var home = new NavigationViewItem { Content = "Home", Icon = new SymbolIcon { Symbol = Symbol.Home } };
        var preferences = new NavigationViewItem
        {
            Content = "Settings",
            Icon = new WinAnimatedIcon { Width = 24, Height = 24, Source = new AnimatedSettingsVisualSource() }
        };
        var navigation = new NavigationView
        {
            Height = 240, Width = 500, OpenPaneLength = 194, PaneDisplayMode = NavigationViewPaneDisplayMode.Left,
            IsSettingsVisible = false, MenuItems = { home, preferences }, SelectedItem = home
        };
        var selected = new TextBlock { Text = "Home", FontSize = 20, Margin = new Thickness(20) };
        navigation.Content = selected;
        navigation.SelectionChanged += (_, args) => selected.Text = args.SelectedItemContainer?.Content?.ToString();
        var navigationSample = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                T("If you set an AnimatedIcon as the value of the Icon property, the NavigationViewItem will set the states of the AnimatedIcon for you, according to the states of the control."),
                navigation,
            },
        };

        return new[]
        {
            new GalleryExampleSpec("Adding AnimatedIcon to a button", sample, Options: options, OptionsWidth: 310, Source: "<Button><AnimatedIcon State=\"Normal\" /></Button>"),
            new GalleryExampleSpec("Adding AnimatedIcon to a NavigationView", navigationSample, Source: "<NavigationViewItem.Icon><AnimatedIcon /></NavigationViewItem.Icon>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> LinePage()
    {
        var line = new Line
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(200, 0),
            StrokeThickness = 5,
        };
        line.Bind(Shape.StrokeProperty, new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("AccentFillColorDefaultBrush"));
        var canvas = new Canvas { Width = 400, Height = 360, Children = { line } };
        Canvas.SetLeft(line, 36);
        Canvas.SetTop(line, 52);
        var output = new TextBlock
        {
            Text = "Start: (0, 0); end: (200, 0); stroke: 5",
            FontFamily = new FontFamily("Cascadia Mono,Consolas,monospace"),
            FontSize = 13,
            Margin = new Thickness(36, 0, 0, 24),
        };
        var sample = new Grid
        {
            Height = 470,
            RowDefinitions = new RowDefinitions("*,Auto"),
            Children = { canvas, output },
        };
        Grid.SetRow(output, 1);

        var startX = new LabeledSlider("Start point X", 0, 400, 0);
        var startY = new LabeledSlider("Start point Y", 0, 120, 0);
        var endX = new LabeledSlider("End point X", 0, 400, 200);
        var endY = new LabeledSlider("End point Y", 0, 120, 0);
        void Sync()
        {
            line.StartPoint = new Point(startX.Value, startY.Value);
            line.EndPoint = new Point(endX.Value, endY.Value);
            output.Text = $"Start: ({startX.Value:0}, {startY.Value:0}); end: ({endX.Value:0}, {endY.Value:0}); stroke: {line.StrokeThickness:0}";
        }
        startX.ValueChanged += (_, _) => Sync();
        startY.ValueChanged += (_, _) => Sync();
        endX.ValueChanged += (_, _) => Sync();
        endY.ValueChanged += (_, _) => Sync();
        var options = new StackPanel { Spacing = 8, Children = { startX, startY, endX, endY } };

        var polyline = new Polyline
        {
            Points = new List<Point>
            {
                new(10, 100), new(60, 40), new(200, 40), new(250, 100),
            },
            Stroke = Brushes.Black,
            StrokeThickness = 4,
        };
        var polylineCanvas = new Canvas { Width = 320, Height = 170 };
        var polylineDescription = T("Draws a series of connected straight lines.");
        polylineCanvas.Children.Add(polyline);
        Canvas.SetTop(polyline, 20);
        var polylineOutput = OutputText("Points: (10,100) (60,40) (200,40) (250,100); stroke: 4; point labels: Hidden");
        var polylineOptions = new StackPanel
        {
            Width = 220,
            Children =
            {
                new WinToggleSwitch { Header = "Show points", IsOn = false },
                new LabeledSlider("Stroke Thickness", 2, 10, 4),
            },
        };
        var polylineSample = new StackPanel
        {
            Spacing = 8,
            Children = { polylineDescription, polylineCanvas },
        };

        var path = new ShapePath
        {
            Data = Geometry.Parse("M 10,100 C 100,25 300,250 400,75 H 200"),
            Stroke = Brushes.DarkGoldenrod,
            StrokeThickness = 4,
        };
        var pathCanvas = new Canvas { Width = 320, Height = 200 };
        var pathDescription = T("Draws a series of connected lines and curves.");
        pathCanvas.Children.Add(path);
        Canvas.SetTop(path, 20);
        var pathOutput = OutputText("Data: M 10,100 C 100,25 300,250 400,75 H 200; stroke: 4; point labels: Hidden");
        var pathOptions = new StackPanel
        {
            Width = 220,
            Children =
            {
                new WinToggleSwitch { Header = "Show points", IsOn = false },
                new LabeledSlider("Stroke Thickness", 2, 10, 4),
            },
        };
        var pathSample = new StackPanel
        {
            Spacing = 8,
            Children = { pathDescription, pathCanvas },
        };

        var geometry = new GeometryGroup
        {
            FillRule = FillRule.EvenOdd,
            Children =
            {
                new LineGeometry(new Point(10, 10), new Point(50, 30)),
                new EllipseGeometry(new Rect(10, 40, 60, 60)),
                new RectangleGeometry(new Rect(30, 55, 100, 30)),
            },
        };
        var geometryPath = new ShapePath
        {
            Data = geometry,
            Fill = new SolidColorBrush(Color.Parse("#CCCCFF")),
            Stroke = Brushes.Black,
            StrokeThickness = 4,
        };
        var geometryCanvas = new Canvas { Width = 200, Height = 180 };
        var geometryDescription = T("Composite geometry objects can be created using a GeometryGroup.");
        geometryCanvas.Children.Add(geometryPath);
        Canvas.SetTop(geometryPath, 30);
        var geometryOutput = OutputText("Ellipse radius: (30, 30)");
        var geometryOptions = new StackPanel
        {
            Width = 220,
            Children = { new LabeledSlider("RadiusX", 30, 40, 30), new LabeledSlider("RadiusY", 30, 50, 30) },
        };
        var geometrySample = new StackPanel
        {
            Spacing = 8,
            Children = { geometryDescription, geometryCanvas },
        };

        return new[]
        {
            new GalleryExampleSpec("Line", sample, Options: options, OptionsBelow: true, Source: "<Line StartPoint=\"0,0\" EndPoint=\"200,0\" Stroke=\"#60CDFF\" StrokeThickness=\"5\" />"),
            new GalleryExampleSpec("Polyline", polylineSample, Output: polylineOutput, Options: polylineOptions, Source: "<Polyline Points=\"10,100 60,40 200,40 250,100\" Stroke=\"Black\" StrokeThickness=\"4\" />"),
            new GalleryExampleSpec("Path", pathSample, Output: pathOutput, Options: pathOptions, Source: "<Path Data=\"M 10,100 C 100,25 300,250 400,75 H 200\" Stroke=\"DarkGoldenrod\" StrokeThickness=\"4\" />"),
            new GalleryExampleSpec("GeometryGroup", geometrySample, Output: geometryOutput, Options: geometryOptions, Source: "<Path Fill=\"#CCCCFF\" Stroke=\"Black\" StrokeThickness=\"4\">\n  <Path.Data><GeometryGroup FillRule=\"EvenOdd\">...</GeometryGroup></Path.Data>\n</Path>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> RadialGradientBrushPage()
    {
        var brush = new RadialGradientBrush
        {
            Center = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
            GradientOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
            RadiusX = new RelativeScalar(0.5, RelativeUnit.Relative),
            RadiusY = new RelativeScalar(0.5, RelativeUnit.Relative),
            SpreadMethod = GradientSpreadMethod.Pad,
            GradientStops = new GradientStops
            {
                new GradientStop(Color.Parse("#FFEB3B"), 0),
                new GradientStop(Color.Parse("#0000FF"), 1),
            },
        };
        var rectangle = new Rectangle { Width = 200, Height = 200, Fill = brush };
        var sample = new Grid
        {
            Height = 225,
            Children = { rectangle },
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        rectangle.HorizontalAlignment = HorizontalAlignment.Center;
        rectangle.VerticalAlignment = VerticalAlignment.Center;
        var output = new TextBlock
        {
            Text = "MappingMode: RelativeToBoundingBox\nCenter: 0.5, 0.5\nRadiusX: 0.5, RadiusY: 0.5\nGradientOrigin: 0.5, 0.5\nSpreadMethod: Pad",
            FontFamily = new FontFamily("Cascadia Mono,Consolas,monospace"),
            FontSize = 13,
            Margin = new Thickness(0, 0, 0, 12),
        };
        var samplePanel = new StackPanel
        {
            Width = 760,
            Spacing = 4,
            Children =
            {
                sample,
                new TextBlock { Text = "Output", FontWeight = FontWeight.SemiBold },
                output,
            },
        };
        var mappingMode = new WinComboBox
        {
            Header = "MappingMode",
            Width = 192,
            ItemsSource = new[] { "RelativeToBoundingBox", "Absolute" },
            SelectedIndex = 0,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        var centerX = new LabeledSlider("Center.X", 0, 1, 0.5);
        var centerY = new LabeledSlider("Center.Y", 0, 1, 0.5);
        var radiusX = new LabeledSlider("RadiusX", 0, 1, 0.5);
        var radiusY = new LabeledSlider("RadiusY", 0, 1, 0.5);
        var originX = new LabeledSlider("GradientOrigin.X", 0, 1, 0.5);
        var originY = new LabeledSlider("GradientOrigin.Y", 0, 1, 0.5);
        var spread = new WinComboBox
        {
            Header = "SpreadMethod",
            Width = 220,
            ItemsSource = new[] { "Pad", "Reflect", "Repeat" },
            SelectedIndex = 0,
        };
        var options = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("220,220"),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto"),
            ColumnSpacing = 24,
            RowSpacing = 8,
            Children =
            {
                mappingMode, centerX, centerY, radiusX, radiusY, originX, originY, spread,
            },
        };
        Grid.SetColumnSpan(mappingMode, 2);
        Grid.SetColumn(centerY, 1); Grid.SetRow(centerY, 1);
        Grid.SetRow(centerX, 1);
        Grid.SetRow(radiusX, 2);
        Grid.SetColumn(radiusY, 1); Grid.SetRow(radiusY, 2);
        Grid.SetRow(originX, 3);
        Grid.SetColumn(originY, 1); Grid.SetRow(originY, 3);
        Grid.SetRow(spread, 4);
        void Sync()
        {
            brush.Center = new RelativePoint(centerX.Value, centerY.Value, RelativeUnit.Relative);
            brush.GradientOrigin = new RelativePoint(originX.Value, originY.Value, RelativeUnit.Relative);
            brush.RadiusX = new RelativeScalar(radiusX.Value, RelativeUnit.Relative);
            brush.RadiusY = new RelativeScalar(radiusY.Value, RelativeUnit.Relative);
            output.Text = $"MappingMode: RelativeToBoundingBox\nCenter: {centerX.Value:0.##}, {centerY.Value:0.##}\nRadiusX: {radiusX.Value:0.##}, RadiusY: {radiusY.Value:0.##}\nGradientOrigin: {originX.Value:0.##}, {originY.Value:0.##}\nSpreadMethod: {(spread.SelectedItem ?? "Pad")}";
        }
        centerX.ValueChanged += (_, _) => Sync();
        centerY.ValueChanged += (_, _) => Sync();
        radiusX.ValueChanged += (_, _) => Sync();
        radiusY.ValueChanged += (_, _) => Sync();
        originX.ValueChanged += (_, _) => Sync();
        originY.ValueChanged += (_, _) => Sync();
        spread.SelectionChanged += (_, _) =>
        {
            brush.SpreadMethod = (spread.SelectedIndex) switch
            {
                1 => GradientSpreadMethod.Reflect,
                2 => GradientSpreadMethod.Repeat,
                _ => GradientSpreadMethod.Pad,
            };
            Sync();
        };
        return new[]
        {
            new GalleryExampleSpec("RadialGradientBrush Sample", samplePanel, Options: options, OptionsBelow: true, Source: "<RadialGradientBrush Center=\"0.5,0.5\" RadiusX=\"0.5\" RadiusY=\"0.5\" GradientOrigin=\"0.5,0.5\">\n  <GradientStop Color=\"#FFEB3B\" Offset=\"0\" />\n  <GradientStop Color=\"Blue\" Offset=\"1\" />\n</RadialGradientBrush>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> ThemeShadowPage()
    {
        var card = new Border
        {
            Width = 200,
            Height = 200,
            CornerRadius = new CornerRadius(8),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        card.Bind(Border.BackgroundProperty, new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("ControlFillColorDefaultBrush"));
        WinThemeShadow.SetShadow(card, new WinThemeShadow { Depth = 32 });
        var output = new TextBlock
        {
            Text = "Translation: (0, 0, 32)\nReceivers: 1",
            FontSize = 14,
        };
        var outputPanel = new StackPanel
        {
            Spacing = 4,
            Margin = new Thickness(0, 0, 0, 4),
            Children =
            {
                new TextBlock { Text = "Output", FontWeight = FontWeight.SemiBold },
                output,
            },
        };
        var sample = new Grid
        {
            Height = 470,
            RowDefinitions = new RowDefinitions("*,Auto"),
            Children = { card, outputPanel },
        };
        Grid.SetRow(outputPanel, 1);
        var depth = new LabeledSlider("Z-translation", 0, 64, 32)
        {
            Width = 280,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        depth.ValueChanged += (_, _) => output.Text = $"Translation: (0, 0, {depth.Value:0})\nReceivers: 1";
        var options = new StackPanel { Spacing = 8, Children = { depth } };
        return new[]
        {
            new GalleryExampleSpec("ThemeShadow applied to a Border", sample, Options: options, OptionsBelow: true, Source: "<Border Width=\"200\" Height=\"200\">\n  <ThemeShadow.Shadow>\n    <ThemeShadow Depth=\"32\" />\n  </ThemeShadow.Shadow>\n</Border>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> SystemBackdropElementPage()
    {
        var element = new SystemBackdropElement
        {
            Width = 760,
            Height = 400,
            Kind = SystemBackdropKind.Acrylic,
            CornerRadius = new CornerRadius(8),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Content = new Button { Content = "Click Me" },
        };
        var output = new TextBlock
        {
            Text = "A regular browser cannot display system backdrops. View this sample in a desktop host that supports system backdrops.",
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 8, 0, 16),
        };
        var sample = new StackPanel
        {
            Children = { element, new TextBlock { Text = "Output", FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 8, 0, 4) }, output },
        };
        var backdrop = new WinComboBox
        {
            Header = "Backdrop Type",
            Width = 280,
            ItemsSource = new[] { "Acrylic", "Mica", "MicaAlt", "None" },
            SelectedIndex = 0,
        };
        backdrop.SelectionChanged += (_, _) =>
        {
            element.Kind = backdrop.SelectedIndex switch
            {
                1 => SystemBackdropKind.Mica,
                2 => SystemBackdropKind.MicaAlt,
                3 => SystemBackdropKind.None,
                _ => SystemBackdropKind.Acrylic,
            };
        };
        var radius = new LabeledSlider("Corner radius", 0, 24, 8)
        {
            Width = 280,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        radius.ValueChanged += (_, _) => element.CornerRadius = new CornerRadius(radius.Value);
        var options = new StackPanel { Spacing = 8, Children = { backdrop, radius } };
        return new[]
        {
            new GalleryExampleSpec("SystemBackdropElement Sample", sample, Options: options, OptionsBelow: true, Source: "<SystemBackdropElement Kind=\"Acrylic\" CornerRadius=\"8\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> SystemBackdropsPage()
    {
        return new[]
        {
            WindowExample("Backdrop types", BuildBackdropText(), () => new BackdropDemoWindow(),
                "SystemBackdrop.Apply(window, SystemBackdropKind.Mica);"),
            WindowExample("MicaController", T("Select Base or Alt in the sample window. The status area shows the applied material and the platform fallback."),
                () => new BackdropDemoWindow(SystemBackdropKind.Mica, useController: true),
                "var controller = new MicaController { Kind = MicaKind.Base };\ncontroller.AddSystemBackdropTarget(window);\nwindow.Closed += (_, _) => controller.Dispose();"),
            WindowExample("DesktopAcrylicController", T("Switch between Base and Thin acrylic, then remove the material to restore the original window background."),
                () => new BackdropDemoWindow(SystemBackdropKind.Acrylic, useController: true),
                "var controller = new DesktopAcrylicController { Kind = DesktopAcrylicKind.Thin };\ncontroller.AddSystemBackdropTarget(window);\nwindow.Closed += (_, _) => controller.Dispose();")
        };
    }

    private static GalleryExampleSpec WindowExample(string title, Control description, Func<Window> create, string source)
    {
        var status = OutputText("The sample window is closed.");
        var show = new Button { Content = "Show window", HorizontalAlignment = HorizontalAlignment.Left };
        Window? sample = null;
        show.Click += (_, _) =>
        {
            if (sample != null)
            {
                if (sample.WindowState == WindowState.Minimized) sample.WindowState = WindowState.Normal;
                sample.Activate();
                return;
            }
            var window = create();
            sample = window;
            window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            window.Closed += (_, _) =>
            {
                sample = null;
                show.Content = "Show window";
                status.Text = "The sample window is closed.";
            };
            if (TopLevel.GetTopLevel(show) is Window owner)
            {
                window.RequestedThemeVariant = owner.ActualThemeVariant;
                window.Show(owner);
            }
            else window.Show();
            status.Text = $"Opened {window.Title}.";
            show.Content = "Activate window";
        };
        return new GalleryExampleSpec(title, new StackPanel { Spacing = 16, MaxWidth = 640, Children = { description, show } },
            Output: status, OutputBelow: true, OutputBelowSpanAll: true, Source: source);
    }

    private static TextBlock BuildBackdropText()
    {
        var block = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 14, LineHeight = 20 };
        var inlines = block.Inlines!;

        void Text(string text) => inlines.Add(new global::Avalonia.Controls.Documents.Run(text));
        void Bold(string text) => inlines.Add(new global::Avalonia.Controls.Documents.Run(text) { FontWeight = FontWeight.Bold });
        void Break() => inlines.Add(new global::Avalonia.Controls.Documents.LineBreak());

        Text("A window can use one of the following system backdrops:");
        Break();
        Bold("1. Mica");
        Text(" \u2014 An opaque material that samples the desktop wallpaper once to tint the window background. Best for main app windows.");
        Break();
        Bold("2. Mica Alt");
        Text(" \u2014 A variant of Mica with stronger tinting. Recommended for apps with a tabbed title bar.");
        Break();
        Bold("3. Desktop Acrylic (Base)");
        Text(" \u2014 A semi-transparent material that shows a blurred view of the content behind the window.");
        Break();
        Bold("4. Desktop Acrylic (Thin)");
        Text(" \u2014 A lighter variant of Desktop Acrylic with more transparency.");
        Break();
        Break();
        Bold("Mica vs. Acrylic:");
        Text(" Mica is opaque and renders the desktop wallpaper within the window background. Desktop Acrylic is semi-transparent and reveals a blurred view of what is behind the window in real-time. Mica is more performant because it captures the wallpaper only once, while Acrylic updates continuously.");
        Break();
        Break();
        Text("There are three backdrop types in the API:");
        Break();
        Bold("\u2022 SystemBackdrop");
        Text(" \u2014 The base class of every backdrop type.");
        Break();
        Bold("\u2022 MicaBackdrop");
        Text(" \u2014 Applies the Mica material. Set the Kind property to switch between Base and Alt.");
        Break();
        Bold("\u2022 DesktopAcrylicBackdrop");
        Text(" \u2014 Applies the Desktop Acrylic material (Base type only).");
        Break();
        Break();
        Text("All Mica variants require Windows 11 build 22000 or later. In-app acrylic (AcrylicBrush) is a separate XAML brush used within UI elements, not a window backdrop.");
        return block;
    }

    private static IReadOnlyList<GalleryExampleSpec> CreateMultipleWindowsPage()
    {
        var button = new Button { Content = "Create new window", HorizontalAlignment = HorizontalAlignment.Left };
        int openCount = 0;
        var output = OutputText("Open windows  0");
        void UpdateCount(int delta)
        {
            openCount += delta;
            output.Text = $"Open windows  {openCount}";
        }
        button.Click += (_, _) =>
        {
            var window = new Window
            {
                Title = "New window",
                Width = 640,
                Height = 420,
                Content = new TextBlock { Text = "A new top-level window.", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            };
            window.Opened += (_, _) => UpdateCount(1);
            window.Closed += (_, _) => UpdateCount(-1);
            if (TopLevel.GetTopLevel(button) is Window owner) window.Show(owner);
            else window.Show();
        };
        return new[]
        {
            new GalleryExampleSpec("Open multiple windows on the UI thread.", button, Output: output,
                Source: "var window = new Window(); window.Show(owner);"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> TitleBarPage()
    {
        var search = new Avalonia.WinUI.Controls.AutoSuggestBox
        {
            MaxWidth = 220,
            PlaceholderText = "Search...",
            QueryIcon = new SymbolIconSource { Symbol = Symbol.Find, FontSize = 16 },
        };
        var titleBar = new TitleBar
        {
            Title = "Avalonia.WinUI Gallery",
            Subtitle = "Preview",
            Width = 488,
            IsBackButtonVisible = false,
            IsPaneToggleButtonVisible = false,
            IsSystemCaptionButtonsVisible = false,
            Content = search,
            RightHeader = new Border
            {
                Width = 32,
                Height = 32,
                CornerRadius = new CornerRadius(16),
                Child = new TextBlock { Text = "JD", FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            },
        };
        titleBar.Bind(TemplatedControl.BackgroundProperty, new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("CardBackgroundFillColorDefaultBrush"));
        titleBar.IconSource = new ImageIconSource
        {
            UriSource = new Uri("avares://Avalonia.WinUI.Gallery/Assets/Home/AppIcon.png"),
        };
        var preview = new Border
        {
            Width = 488,
            Height = 220,
            Child = new Border
            {
                CornerRadius = new CornerRadius(8),
                ClipToBounds = true,
                VerticalAlignment = VerticalAlignment.Center,
                BorderThickness = new Thickness(1),
                Child = titleBar,
            },
        };
        preview.Child.Bind(Border.BorderBrushProperty, new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("CardStrokeColorDefaultBrush"));
        preview.Child.Bind(Border.BackgroundProperty, new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("CardBackgroundFillColorDefaultBrush"));
        var titleBox = new Avalonia.WinUI.Controls.TextBox { Header = "Title", Text = "Avalonia.WinUI Gallery", Width = 158 };
        var subtitleBox = new Avalonia.WinUI.Controls.TextBox { Header = "Subtitle", Text = "Preview", Width = 158 };
        titleBox.TextChanged += (_, _) => titleBar.Title = titleBox.Text;
        subtitleBox.TextChanged += (_, _) => titleBar.Subtitle = subtitleBox.Text;
        var backSwitch = new WinToggleSwitch { Header = "IsBackButtonVisible", Width = 158 };
        backSwitch.IsCheckedChanged += (_, _) => titleBar.IsBackButtonVisible = backSwitch.IsChecked == true;
        var paneSwitch = new WinToggleSwitch { Header = "IsPaneToggleButtonVisible", Width = 158 };
        paneSwitch.IsCheckedChanged += (_, _) => titleBar.IsPaneToggleButtonVisible = paneSwitch.IsChecked == true;
        titleBox.Width = double.NaN;
        subtitleBox.Width = double.NaN;
        backSwitch.Width = double.NaN;
        paneSwitch.Width = double.NaN;
        var options = new StackPanel { Spacing = 12, Width = 240, Children = { titleBox, subtitleBox, backSwitch, paneSwitch } };
        return new[]
        {
            new GalleryExampleSpec("TitleBar configuration", preview, Options: options, Source: "<TitleBar Title=\"Avalonia.WinUI Gallery\" Subtitle=\"Preview\" />"),
            WindowExample("TitleBar drag regions",
                T("Open the sample window to change which parts of the title bar can move the window. The search field remains interactive."),
                () => TitleBarWindow(true), "TitleBar.SetIsDragRegion(badge, true);\ntitleBar.RecomputeDragRegions();"),
            WindowExample("End to end TitleBar sample",
                T("Try the navigation buttons, search field and window controls in a custom title bar."),
                () => TitleBarWindow(false), "<Window SystemDecorations=\"BorderOnly\">\n  <winui:TitleBar Title=\"Avalonia.WinUI Gallery\" IsSystemCaptionButtonsVisible=\"True\" />\n</Window>"),
        };
    }

    private static Window TitleBarWindow(bool configureDrag)
    {
        var status = T("The window is ready.");
        var search = new AutoSuggestBox { PlaceholderText = "Search", MaxWidth = 210, MinWidth = 72 };
        search.SuggestionTextChanged += (_, _) => status.Text = string.IsNullOrWhiteSpace(search.Text)
            ? "The search field is empty." : $"Search text: {search.Text}";
        var badge = new Border
        {
            CornerRadius = new CornerRadius(12), Padding = new Thickness(12, 3),
            Child = new TextBlock { Text = "Online" }
        };
        badge.Bind(Border.BackgroundProperty, new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("ControlFillColorSecondaryBrush"));
        var content = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 12 };
        Grid.SetColumn(search, 1);
        if (configureDrag) content.Children.Add(badge);
        content.Children.Add(search);
        var titleBar = new TitleBar
        {
            Title = "Avalonia.WinUI Gallery", IsSystemCaptionButtonsVisible = true,
            IsBackButtonVisible = !configureDrag, IsPaneToggleButtonVisible = !configureDrag,
            Content = content
        };
        var body = new StackPanel { Spacing = 18, Margin = new Thickness(28) };
        if (configureDrag)
        {
            var drag = new CheckBox { Content = "Allow dragging from the Online badge", IsChecked = true };
            var automatic = new CheckBox { Content = "Refresh drag regions automatically", IsChecked = titleBar.AutoRefreshDragRegions };
            var update = new Button { Content = "Recompute drag regions" };
            TitleBar.SetIsDragRegion(badge, true);
            drag.IsCheckedChanged += (_, _) => TitleBar.SetIsDragRegion(badge, drag.IsChecked == true);
            automatic.IsCheckedChanged += (_, _) => titleBar.AutoRefreshDragRegions = automatic.IsChecked == true;
            update.Click += (_, _) =>
            {
                titleBar.RecomputeDragRegions();
                status.Text = "The drag regions have been updated.";
            };
            badge.PointerPressed += (_, _) => status.Text = "The badge received a pointer press.";
            body.Children.Add(drag);
            body.Children.Add(automatic);
            body.Children.Add(update);
        }
        else
        {
            var pane = T("Navigation is open.");
            pane.IsVisible = false;
            body.Children.Add(pane);
            titleBar.PaneToggleRequested += (_, _) => pane.IsVisible = !pane.IsVisible;
            titleBar.BackRequested += (_, _) =>
            {
                pane.IsVisible = false;
                search.Text = "";
                status.Text = "Returned to the start.";
            };
        }
        body.Children.Add(status);
        Grid.SetRow(body, 1);
        return new Window
        {
            Title = configureDrag ? "TitleBar drag regions" : "Avalonia.WinUI Gallery",
            Width = 740, Height = 400, MinWidth = 520, MinHeight = 320,
            SystemDecorations = SystemDecorations.BorderOnly,
            Content = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), Children = { titleBar, body } }
        };
    }

    private static Slider Slider(string header, double min, double max, double value, double tick = 0)
        => new()
        {
            Minimum = min,
            Maximum = max,
            Value = value,
            Width = 240,
            TickFrequency = tick,
            Tag = header,
        };
    private sealed class LabeledSlider : StackPanel
    {
        public LabeledSlider(string header, double minimum, double maximum, double value, double tick = 0)
        {
            Spacing = 2;
            HorizontalAlignment = HorizontalAlignment.Stretch;
            Children.Add(new TextBlock { Text = header, FontSize = 14 });
            Slider = new Slider
            {
                Minimum = minimum,
                Maximum = maximum,
                Value = value,
                TickFrequency = tick,
                HorizontalAlignment = HorizontalAlignment.Stretch,
            };
            Slider.PropertyChanged += (_, e) =>
            {
                if (e.Property == RangeBase.ValueProperty)
                    ValueChanged?.Invoke(this, EventArgs.Empty);
            };
            Children.Add(Slider);
        }

        public Slider Slider { get; }

        public double Value => Slider.Value;

        public event EventHandler? ValueChanged;
    }

}
