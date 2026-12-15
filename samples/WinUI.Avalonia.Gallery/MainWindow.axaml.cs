using TextBox = WinUI.Avalonia.Controls.TextBox;
using ComboBox = WinUI.Avalonia.Controls.ComboBox;
using Avalonia;
using ThemeVariant = global::Avalonia.Styling.ThemeVariant;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Markup.Xaml;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using System;
using System.IO;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using WinUI.Avalonia.Controls;
using SplitView = WinUI.Avalonia.Controls.SplitView;
using SplitViewDisplayMode = WinUI.Avalonia.Controls.SplitViewDisplayMode;

namespace WinUI.Avalonia.Gallery;

public partial class MainWindow : Window
{
    private DispatcherTimer? _feedbackTimer;
    private Popup? _demoPopup;

    public MainWindow()
    {
        AvaloniaXamlLoader.Load(this);
        var navigation = this.FindControl<WinUI.Avalonia.Controls.NavigationView>("DemoNavigation");
        var homeItem = this.FindControl<WinUI.Avalonia.Controls.NavigationViewItem>("HomeNavigationItem");
        if (navigation is not null && homeItem is not null)
            navigation.SelectedItem = homeItem;

        var highlightedText = this.FindControl<RichTextBlock>("HighlightedRichText");
        if (highlightedText is not null)
        {
            var highlighter = new TextHighlighter
            {
                Background = new SolidColorBrush(Color.Parse("#FFFCE100")),
                Foreground = Brushes.Black,
            };
            highlighter.Ranges.Add(new TextRange(0, 13));
            highlighter.Ranges.Add(new TextRange(26, 27));
            highlightedText.TextHighlighters.Add(highlighter);
        }

        var calendar = this.FindControl<CalendarView>("DemoCalendar");
        var calendarMode = this.FindControl<RadioButtons>("CalendarModeSelector");
        if (calendar is not null && calendarMode is not null)
        {
            calendarMode.SelectionChanged += (_, _) =>
            {
                calendar.DisplayMode = calendarMode.SelectedIndex switch
                {
                    1 => CalendarViewDisplayMode.Year,
                    2 => CalendarViewDisplayMode.Decade,
                    _ => CalendarViewDisplayMode.Month,
                };
            };
        }
        if (calendar is not null)
        {
            var groupLabels = this.FindControl<CheckBox>("CalendarGroupLabelsToggle");
            if (groupLabels is not null)
            {
                groupLabels.IsCheckedChanged += (_, _) =>
                    calendar.IsGroupLabelVisible = groupLabels.IsChecked == true;
            }

            var outOfScope = this.FindControl<CheckBox>("CalendarOutOfScopeToggle");
            if (outOfScope is not null)
            {
                outOfScope.IsCheckedChanged += (_, _) =>
                    calendar.IsOutOfScopeEnabled = outOfScope.IsChecked == true;
            }

            var calendarSelectionMode = this.FindControl<ComboBox>("CalendarSelectionModeSelector");
            if (calendarSelectionMode is not null)
            {
                calendarSelectionMode.SelectionChanged += (_, _) =>
                {
                    calendar.SelectionMode = calendarSelectionMode.SelectedIndex switch
                    {
                        1 => CalendarViewSelectionMode.Multiple,
                        2 => CalendarViewSelectionMode.Range,
                        3 => CalendarViewSelectionMode.None,
                        _ => CalendarViewSelectionMode.Single,
                    };
                };
            }

            var calendarLanguage = this.FindControl<ComboBox>("CalendarLanguageSelector");
            if (calendarLanguage is not null)
            {
                calendarLanguage.SelectionChanged += (_, _) =>
                {
                    calendar.Language = calendarLanguage.SelectedIndex switch
                    {
                        1 => "fr-FR",
                        2 => "de-DE",
                        3 => "ja-JP",
                        _ => "en-US",
                    };
                };
            }

            var calendarIdentifier = this.FindControl<ComboBox>("CalendarIdentifierSelector");
            if (calendarIdentifier is not null)
            {
                calendarIdentifier.SelectionChanged += (_, _) =>
                {
                    calendar.CalendarIdentifier = calendarIdentifier.SelectedIndex switch
                    {
                        1 => "HebrewCalendar",
                        2 => "HijriCalendar",
                        3 => "JapaneseCalendar",
                        4 => "PersianCalendar",
                        _ => "GregorianCalendar",
                    };
                };
            }
        }

        var listViewClickOutput = this.FindControl<TextBlock>("ListViewClickOutput");

        var colorListBox = this.FindControl<ListBox>("ColorListBox");
        var colorListBoxOutput = this.FindControl<TextBlock>("ColorListBoxOutput");
        if (colorListBox is not null && colorListBoxOutput is not null)
        {
            colorListBox.SelectionChanged += (_, _) =>
            {
                var label = colorListBox.SelectedItem switch
                {
                    ListBoxItem item => item.Content?.ToString(),
                    { } value => value.ToString(),
                    _ => null,
                };
                colorListBoxOutput.Text = label is null ? "Selected color" : $"Selected color {label}";
            };
        }

        var themeCombo = this.FindControl<ComboBox>("ThemeCombo");
        if (themeCombo is not null)
        {
            themeCombo.SelectionChanged += (_, _) =>
            {
                Application.Current!.RequestedThemeVariant = themeCombo.SelectedIndex switch
                {
                    1 => ThemeVariant.Dark,
                    2 => WinUI.Avalonia.WinUIThemeVariants.HighContrast,
                    _ => ThemeVariant.Light,
                };
            };
        }

        var demoTabView = this.FindControl<TabView>("DemoTabView");
        if (demoTabView is not null)
        {
            GalleryReferenceSamples.ConfigureTabActions(demoTabView);
            demoTabView.TabDroppedOutside += (_, args) =>
            {
                if (args.Handled)
                    return;

                var source = args.Tab;
                demoTabView.RemoveTab(source);
                var tearOut = new TabView
                {
                    CanReorderTabs = true,
                    CanTearOutTabs = true,
                    SelectedItem = source,
                };
                tearOut.Items.Add(source);
                GalleryReferenceSamples.ConfigureTabActions(tearOut);
                var window = new Window
                {
                    Title = source.Header?.ToString() ?? "Tab",
                    Width = 720,
                    Height = 480,
                    Content = tearOut,
                    WindowStartupLocation = WindowStartupLocation.CenterScreen,
                };
                window.Show();
                args.Handled = true;
            };
        }

        var refresh = this.FindControl<RefreshContainer>("DemoRefresh");
        var refreshStatus = this.FindControl<TextBlock>("RefreshStatus");
        if (refresh is not null)
        {
            refresh.RefreshRequested += (_, args) =>
            {
                var deferral = args.GetDeferral();
                if (refreshStatus is not null)
                    refreshStatus.Text = "Refresh completed.";
                deferral.Complete();
            };
        }

        var richEdit = this.FindControl<RichEditBox>("DemoRichEdit");
        if (richEdit is not null)
        {
            var document = richEdit.Document;
            document.SetText(TextSetOptions.None, "WinUI rich text supports bold, italic, underline and color formatting.");
            document.Selection.SetRange(0, 19);
            document.Selection.CharacterFormat.Bold = FormatEffect.On;
            document.Selection.SetRange(20, 27);
            document.Selection.CharacterFormat.Italic = FormatEffect.On;
            document.Selection.SetRange(29, 38);
            document.Selection.CharacterFormat.Underline = FormatEffect.On;
            document.Selection.SetRange(document.TextLength, document.TextLength);
        }

        var mediaPlayer = this.FindControl<MediaPlayerElement>("DemoMediaPlayer");
        if (mediaPlayer is not null)
        {
            var mediaStatus = this.FindControl<TextBlock>("MediaStatusText");
            var samplePath = Path.Combine(AppContext.BaseDirectory, "Assets", "sample.mp4");
            mediaPlayer.Source = samplePath;
            mediaPlayer.SubtitleSource = Path.Combine(AppContext.BaseDirectory, "Assets", "sample.srt");
            mediaPlayer.PosterSource = new Bitmap(AssetLoader.Open(new Uri("avares://WinUI.Avalonia.Gallery/Assets/poster.png")));
            mediaPlayer.MediaPlayer.StateChanged += (_, state) =>
            {
                if (mediaStatus is not null)
                    mediaStatus.Text = mediaPlayer.MediaPlayer.InitializationError is { } error
                        ? error
                        : state.ToString();
            };
            if (mediaStatus is not null)
                mediaStatus.Text = mediaPlayer.MediaPlayer.InitializationError ?? "Ready";
        }

        var searchBox = this.FindControl<AutoSuggestBox>("SearchBox");
        if (searchBox is not null)
        {
            searchBox.ItemsSource = new[]
            {
                "Button", "CheckBox", "ComboBox", "InfoBar",
                "NavigationView", "NumberBox", "Slider", "TabView"
            };
        }

        var customCommand = new XamlUICommand { Label = "Custom command", Description = "Runs a custom XamlUICommand." };
        customCommand.ExecuteRequested += (_, _) => ShowFeedback("Custom command executed");
        var commandButton = this.FindControl<Button>("DemoCommandButton");
        if (commandButton is not null)
            commandButton.Command = customCommand;

        var standardCommand = new StandardUICommand(StandardUICommandKind.Delete);
        standardCommand.ExecuteRequested += (_, _) => ShowFeedback("Standard delete command executed");
        var standardCommandButton = this.FindControl<Button>("DemoStandardCommandButton");
        if (standardCommandButton is not null)
            standardCommandButton.Command = standardCommand;

        SetupSelectAllDemo();

        var splitView = this.FindControl<SplitView>("DemoSplitView");
        var splitMode = this.FindControl<ComboBox>("SplitViewModeSelector");
        var splitToggle = this.FindControl<ToggleButton>("SplitViewPaneToggle");
        if (splitView is not null && splitMode is not null)
        {
            splitMode.SelectionChanged += (_, _) =>
            {
                splitView.DisplayMode = splitMode.SelectedIndex switch
                {
                    1 => SplitViewDisplayMode.CompactOverlay,
                    2 => SplitViewDisplayMode.Overlay,
                    3 => SplitViewDisplayMode.CompactInline,
                    _ => SplitViewDisplayMode.Inline,
                };
            };
        }
        if (splitView is not null && splitToggle is not null)
        {
            splitToggle.IsCheckedChanged += (_, _) => splitView.IsPaneOpen = splitToggle.IsChecked == true;
            splitView.PropertyChanged += (_, e) =>
            {
                if (e.Property == SplitView.IsPaneOpenProperty)
                {
                    splitToggle.IsChecked = splitView.IsPaneOpen;
                    splitToggle.Content = splitView.IsPaneOpen ? "Pane open" : "Pane closed";
                }
            };
        }

        var incrementalList = this.FindControl<WinUI.Avalonia.Controls.ListView>("IncrementalListView");
        if (incrementalList is not null)
        {
            var incrementalSource = new IncrementalContactSource();
            incrementalSource.LoadInitial();
            incrementalList.ItemsSource = incrementalSource;
        }

        var selectorList = this.FindControl<WinUI.Avalonia.Controls.ListView>("SelectorListView");
        if (selectorList is not null)
        {
            selectorList.ItemTemplateSelector = new KindTemplateSelector
            {
                TextTemplate = new FuncDataTemplate<string>((text, _) => new TextBlock
                {
                    Text = $"Text: {text}",
                    VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center,
                }),
                NumberTemplate = new FuncDataTemplate<int>((number, _) => new TextBlock
                {
                    Text = $"Number: {number}",
                    FontWeight = FontWeight.SemiBold,
                    VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center,
                }),
            };
            selectorList.ItemsSource = new object[] { "String item", 42, "Another string", 7 };
        }

        var groupedList = this.FindControl<WinUI.Avalonia.Controls.ListView>("GroupedListView");
        if (groupedList is not null)
        {
            var source = new CollectionViewSource
            {
                IsSourceGrouped = true,
                Source = new[]
                {
                    new ContactGroup("B", new[]
                    {
                        new Contact("Bianca", "Bell"), new Contact("Noah", "Bennett"),
                    }),
                    new ContactGroup("L", new[]
                    {
                        new Contact("Ava", "Larsen"), new Contact("Liam", "Lopez"),
                    }),
                    new ContactGroup("R", new[]
                    {
                        new Contact("Mia", "Reed"), new Contact("Owen", "Reyes"),
                    }),
                },
            };
            groupedList.ItemsSource = source.View;
        }

        var virtualRepeater = this.FindControl<ItemsRepeater>("VirtualRepeater");
        if (virtualRepeater is not null)
            virtualRepeater.ItemsSource = Enumerable.Range(1, 200)
                .Select(index => $"Virtual item {index:000}")
                .ToList();

        var formattedNumberBox = this.FindControl<NumberBox>("FormattedNumberBox");
        if (formattedNumberBox is not null)
            formattedNumberBox.NumberFormatter = new DecimalFormatter { FractionDigits = 0 };

        var revealToggle = this.FindControl<CheckBox>("RevealPasswordToggle");
        var passwordBox = this.FindControl<PasswordBox>("DemoPasswordBox");
        if (revealToggle is not null && passwordBox is not null)
        {
            revealToggle.IsCheckedChanged += (_, _) =>
                passwordBox.PasswordRevealMode = revealToggle.IsChecked == true
                    ? PasswordRevealMode.Visible
                    : PasswordRevealMode.Peek;
        }
    }

    private int _repeatCount;
    private bool _updatingSelectAll;

    private void OnSwipeItemInvoked(object? sender, WinUI.Avalonia.Controls.SwipeItemInvokedEventArgs e)
        => ShowFeedback(sender is SwipeItem { Text: { } text } ? $"Swipe action: {text}" : "Swipe action");

    private void OnSplitViewPaneToggle(object? sender, RoutedEventArgs e)
    {
        var split = this.FindControl<SplitView>("DemoSplitView");
        if (split is not null)
            split.IsPaneOpen = this.FindControl<ToggleButton>("SplitViewPaneToggle")?.IsChecked == true;
    }

    private void OnRepeatButtonClick(object? sender, RoutedEventArgs e)
    {
        _repeatCount++;
        var status = this.FindControl<TextBlock>("RepeatStatus");
        if (status is not null)
            status.Text = $"Repeats: {_repeatCount}";
    }

    private void SetupSelectAllDemo()
    {
        var parent = this.FindControl<CheckBox>("SelectAllDemo");
        var children = new[]
        {
            this.FindControl<CheckBox>("SelectAllAlpha"),
            this.FindControl<CheckBox>("SelectAllBeta"),
            this.FindControl<CheckBox>("SelectAllGamma"),
        };
        if (parent is null || children.Any(child => child is null))
            return;

        parent.IsCheckedChanged += (_, _) =>
        {
            if (_updatingSelectAll)
                return;
            _updatingSelectAll = true;
            foreach (var child in children)
                child!.IsChecked = parent.IsChecked;
            _updatingSelectAll = false;
        };

        foreach (var child in children)
        {
            child!.IsCheckedChanged += (_, _) =>
            {
                if (_updatingSelectAll)
                    return;
                _updatingSelectAll = true;
                var checkedCount = children.Count(item => item!.IsChecked == true);
                parent.IsChecked = checkedCount == 0
                    ? false
                    : checkedCount == children.Length ? true : null;
                _updatingSelectAll = false;
            };
        }
    }

    private async void OnOpenRtfClick(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open rich text",
            AllowMultiple = false,
            FileTypeFilter = new[] { new FilePickerFileType("Rich Text Format") { Patterns = new[] { "*.rtf" } } },
        });
        if (files.Count == 0 || this.FindControl<RichEditBox>("DemoRichEdit") is not { } editor)
            return;
        await using var stream = await files[0].OpenReadAsync();
        editor.Document.LoadFromStream(stream);
    }

    private async void OnSaveRtfClick(object? sender, RoutedEventArgs e)
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save rich text",
            DefaultExtension = "rtf",
            SuggestedFileName = "document.rtf",
            FileTypeChoices = new[] { new FilePickerFileType("Rich Text Format") { Patterns = new[] { "*.rtf" } } },
        });
        if (file is null || this.FindControl<RichEditBox>("DemoRichEdit") is not { } editor)
            return;
        await using var stream = await file.OpenWriteAsync();
        editor.Document.SaveToStream(stream);
    }

    private void OnShowEmptySuggestionsClick(object? sender, RoutedEventArgs e)
    {
        var box = this.FindControl<AutoSuggestBox>("EmptySuggestionBox");
        if (box is null)
            return;
        box.ItemsSource = Array.Empty<object>();
        box.IsSuggestionListOpen = true;
        box.Focus();
    }

    private sealed class IncrementalContactSource : ObservableCollection<string>, ISupportIncrementalLoading
    {
        private int _loaded;

        public bool HasMoreItems => _loaded < 120;

        public void LoadInitial()
        {
            for (var i = 0; i < 20; i++)
                Add($"Contact {++_loaded:000}");
        }

        public System.Threading.Tasks.Task<int> LoadMoreItemsAsync(int count)
        {
            var added = 0;
            while (added < count && HasMoreItems)
            {
                Add($"Contact {++_loaded:000}");
                added++;
            }
            return System.Threading.Tasks.Task.FromResult(added);
        }
    }

    private sealed class KindTemplateSelector : DataTemplateSelector
    {
        public IDataTemplate? TextTemplate { get; set; }

        public IDataTemplate? NumberTemplate { get; set; }

        public override IDataTemplate? SelectTemplate(object? item, Control? container)
            => item is int ? NumberTemplate : TextTemplate;
    }

    private sealed record Contact(string FirstName, string LastName)
    {
        public string Name => $"{FirstName} {LastName}";

        public string Initials => FirstName.Length == 0 ? string.Empty : FirstName[..1];
    }

    private sealed record ContactGroup(string Key, IReadOnlyList<Contact> Items);

    private static readonly string[] SearchableControls =
    {
        "Button", "CheckBox", "ComboBox", "ContentDialog", "InfoBar", "ListView",
        "NavigationView", "NumberBox", "PipsPager", "Slider", "TabView", "TreeView"
    };

    private void OnListViewItemClick(object? sender, ItemClickEventArgs e)
    {
        var item = e.ClickedItem switch
        {
            ListViewItem container => container.Content?.ToString(),
            { } value => value.ToString(),
            _ => null,
        };
        var output = this.FindControl<TextBlock>("ListViewClickOutput");
        if (output is not null)
            output.Text = item is null ? "Clicked" : $"Clicked {item}";
    }

    private void OnSearchBoxTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (sender is not AutoSuggestBox box)
            return;

        var query = box.Text?.Trim() ?? string.Empty;
        var matches = SearchableControls
            .Where(name => query.Length == 0 || name.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        box.ItemsSource = matches.Length > 0 ? matches : new[] { "No results found" };
        if (query.Length > 0)
            box.IsSuggestionListOpen = true;
    }

    private void OnSearchBoxSuggestionChosen(object? sender, AutoSuggestBoxSuggestionChosenEventArgs e)
    {
        var status = this.FindControl<TextBlock>("SuggestionStatus");
        if (status is not null)
            status.Text = $"Chosen {e.SelectedItem}";
    }

    private void OnSearchQuerySubmitted(object? sender, AutoSuggestBoxQuerySubmittedEventArgs e)
    {
        var status = this.FindControl<TextBlock>("QueryStatus");
        if (status is not null)
            status.Text = string.IsNullOrWhiteSpace(e.QueryText)
                ? "Empty query"
                : $"Submitted {e.QueryText}";
    }

    private void OnSearchQuerySuggestionChosen(object? sender, AutoSuggestBoxSuggestionChosenEventArgs e)
    {
        if (sender is AutoSuggestBox box && e.SelectedItem is string text)
            box.Text = text;
    }

    private void OnCaptureStartClick(object? sender, RoutedEventArgs e)
    {
        var capture = this.FindControl<CaptureElement>("DemoCapture");
        if (capture is null)
            return;
        var samplePath = Path.Combine(AppContext.BaseDirectory, "Assets", "sample.mp4");
        capture.StartPreview(samplePath);
        capture.Preview.MediaPlayer.Volume = 0;
    }

    private async void OnCapturePhotoClick(object? sender, RoutedEventArgs e)
    {
        var capture = this.FindControl<CaptureElement>("DemoCapture");
        if (capture is null)
            return;
        var directory = Path.Combine(AppContext.BaseDirectory, "Assets");
        Directory.CreateDirectory(directory);
        var fileName = Path.Combine(directory, "capture.png");
        await Task.Delay(350);
        var captured = await capture.CapturePhotoAsync(fileName);
        if (captured is not null)
        {
            this.FindControl<Image>("CapturePhotoImage")!.Source = new Bitmap(captured);
            this.FindControl<TextBlock>("MediaStatusText")!.Text = "Photo captured";
        }
        else
        {
            this.FindControl<TextBlock>("MediaStatusText")!.Text = "Snapshot failed";
        }
    }

    private void OnCaptureMirrorClick(object? sender, RoutedEventArgs e)
    {
        if (sender is CheckBox checkBox && this.FindControl<CaptureElement>("DemoCapture") is { } capture)
            capture.IsMirroring = checkBox.IsChecked == true;
    }

    private void OnPopupDemoClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button button)
            return;
        if (_demoPopup?.IsOpen == true)
        {
            _demoPopup.Close();
            _demoPopup = null;
            return;
        }

        var popup = new Popup
        {
            PlacementTarget = button,
            Placement = PlacementMode.BottomEdgeAlignedLeft,
            IsLightDismissEnabled = true,
            Child = new Border
            {
                Background = button.FindResource("FlyoutPresenterBackground") as IBrush,
                BorderBrush = button.FindResource("FlyoutBorderThemeBrush") as IBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16),
                Child = new TextBlock { Text = "Popup content hosted above the page." }
            }
        };
        _demoPopup = popup;
        popup.Closed += (_, _) => _demoPopup = null;
        popup.Open();
    }

    private void OnMediaPlayClick(object? sender, RoutedEventArgs e)
    {
        this.FindControl<MediaPlayerElement>("DemoMediaPlayer")?.MediaPlayer.Play();
    }

    private void OnMediaPauseClick(object? sender, RoutedEventArgs e)
    {
        this.FindControl<MediaPlayerElement>("DemoMediaPlayer")?.MediaPlayer.Pause();
    }

    private void OnRichBoldClick(object? sender, RoutedEventArgs e)
    {
        if (sender is ToggleButton toggle && this.FindControl<RichEditBox>("DemoRichEdit") is { } editor)
        {
            editor.Document.Selection.CharacterFormat.Bold =
                toggle.IsChecked == true ? FormatEffect.On : FormatEffect.Off;
            editor.Focus();
        }
    }

    private void OnRichItalicClick(object? sender, RoutedEventArgs e)
    {
        if (sender is ToggleButton toggle && this.FindControl<RichEditBox>("DemoRichEdit") is { } editor)
        {
            editor.Document.Selection.CharacterFormat.Italic =
                toggle.IsChecked == true ? FormatEffect.On : FormatEffect.Off;
            editor.Focus();
        }
    }

    private void OnRichUnderlineClick(object? sender, RoutedEventArgs e)
    {
        if (sender is ToggleButton toggle && this.FindControl<RichEditBox>("DemoRichEdit") is { } editor)
        {
            editor.Document.Selection.CharacterFormat.Underline =
                toggle.IsChecked == true ? FormatEffect.On : FormatEffect.Off;
            editor.Focus();
        }
    }

    private void OnRichRedClick(object? sender, RoutedEventArgs e)
    {
        if (this.FindControl<RichEditBox>("DemoRichEdit") is { } editor)
        {
            editor.Document.Selection.CharacterFormat.Foreground = new SolidColorBrush(Colors.Red);
            editor.Focus();
        }
    }

    private void OnRichUndoClick(object? sender, RoutedEventArgs e)
    {
        if (this.FindControl<RichEditBox>("DemoRichEdit") is { } editor)
            editor.Undo();
    }

    private void OnShowCenteredTeachingTipClick(object? sender, RoutedEventArgs e)
    {
        var tip = this.FindControl<TeachingTip>("CenteredTeachingTip");
        if (tip is not null)
            tip.IsOpen = true;
    }

    private void OnItemsViewUniformClick(object? sender, RoutedEventArgs e)
    {
        var view = this.FindControl<ItemsView>("DemoItemsView");
        if (view is not null)
            view.Layout = new UniformGridLayout { MinItemWidth = 220, MinItemHeight = 80, HorizontalSpacing = 12, VerticalSpacing = 12, ItemsStretch = UniformGridLayoutItemsStretch.Fill };
    }

    private void OnItemsViewStackClick(object? sender, RoutedEventArgs e)
    {
        var view = this.FindControl<ItemsView>("DemoItemsView");
        if (view is not null)
            view.Layout = new StackLayout { Orientation = global::Avalonia.Layout.Orientation.Vertical, Spacing = 8 };
    }

    private void OnItemsViewWrapClick(object? sender, RoutedEventArgs e)
    {
        var view = this.FindControl<ItemsView>("DemoItemsView");
        if (view is not null)
            view.Layout = new WrapLayout { ItemWidth = 200, ItemHeight = 64 };
    }

    private void OnBreadcrumbClicked(object? sender, BreadcrumbBarItemClickedEventArgs e)
        => ShowFeedback($"Breadcrumb {e.Index}: {e.Item}");

    private void OnComboTextSubmitted(object? sender, ComboBoxTextSubmittedEventArgs e)
    {
        if (this.FindControl<TextBlock>("ClickFeedbackText") is { } feedback)
            feedback.Text = $"Combo text: {e.Text}";
    }

    private void OnAnyButtonClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button button || !button.IsEnabled)
            return;

        var label = button.Content as string;
        if (string.IsNullOrWhiteSpace(label) && button is AppBarButton appBarButton)
            label = appBarButton.Label;
        if (string.IsNullOrWhiteSpace(label))
            label = button.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault()?.Text;
        if (string.IsNullOrWhiteSpace(label))
            label = "Button";

        ShowFeedback(label + " clicked");
    }

    private void OnMenuItemClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem item)
            ShowFeedback(Convert.ToString(item.Header) + " selected");
    }

    private void ShowFeedback(string message)
    {
        var feedback = this.FindControl<Border>("ClickFeedback");
        var text = this.FindControl<TextBlock>("ClickFeedbackText");
        if (feedback is null || text is null)
            return;

        text.Text = message;
        feedback.Opacity = 1;
        _feedbackTimer?.Stop();
        _feedbackTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.2) };
        _feedbackTimer.Tick += (_, _) =>
        {
            _feedbackTimer?.Stop();
            feedback.Opacity = 0;
        };
        _feedbackTimer.Start();
    }

    private void OnLightThemeClick(object? sender, RoutedEventArgs e) => SetTheme(ThemeVariant.Light, 0);

    private void OnDarkThemeClick(object? sender, RoutedEventArgs e) => SetTheme(ThemeVariant.Dark, 1);

    private void SetTheme(ThemeVariant variant, int index)
    {
        Application.Current!.RequestedThemeVariant = variant;
        var combo = this.FindControl<ComboBox>("ThemeCombo");
        if (combo is not null)
            combo.SelectedIndex = index;
    }

    private async void OnScrollViewClick(object? sender, RoutedEventArgs e)
    {
        var scrollView = this.FindControl<ScrollView>("DemoScrollView");
        if (scrollView is not null)
            await scrollView.ScrollToAsync(0, scrollView.Extent.Height - scrollView.Viewport.Height, TimeSpan.FromMilliseconds(250));
    }

    private async void OnScrollConstantClick(object? sender, RoutedEventArgs e)
    {
        var scrollView = this.FindControl<ScrollView>("DemoScrollView");
        if (scrollView is not null)
            await scrollView.ScrollToAsync(0, scrollView.Extent.Height - scrollView.Viewport.Height, ScrollViewAnimationMode.ConstantVelocity);
    }

    private async void OnScrollAccordionClick(object? sender, RoutedEventArgs e)
    {
        var scrollView = this.FindControl<ScrollView>("DemoScrollView");
        if (scrollView is not null)
            await scrollView.ScrollToAsync(0, scrollView.Extent.Height - scrollView.Viewport.Height, ScrollViewAnimationMode.Accordion);
    }

    private void OnScrollTeleportClick(object? sender, RoutedEventArgs e)
    {
        var scrollView = this.FindControl<ScrollView>("DemoScrollView");
        if (scrollView is not null)
            _ = scrollView.ScrollToAsync(0, scrollView.Extent.Height - scrollView.Viewport.Height, ScrollViewAnimationMode.Teleportation);
    }

    private async void OnLottiePlayClick(object? sender, RoutedEventArgs e)
    {
        var player = this.FindControl<AnimatedVisualPlayer>("DemoLottiePlayer");
        if (player is null)
            return;

        var status = this.FindControl<TextBlock>("LottieStatus");
        if (status is not null)
            status.Text = $"Playing {player.Duration.TotalSeconds:0.#} s";
        await player.PlayAsync(TimeSpan.Zero, player.Duration, true);
    }

    private void OnLottiePauseClick(object? sender, RoutedEventArgs e)
    {
        var player = this.FindControl<AnimatedVisualPlayer>("DemoLottiePlayer");
        player?.Pause();
        var status = this.FindControl<TextBlock>("LottieStatus");
        if (status is not null && player is not null)
            status.Text = $"Paused at {player.Progress:P0}";
    }

    private void OnLottieStopClick(object? sender, RoutedEventArgs e)
    {
        var player = this.FindControl<AnimatedVisualPlayer>("DemoLottiePlayer");
        player?.Stop();
        var status = this.FindControl<TextBlock>("LottieStatus");
        if (status is not null)
            status.Text = "Stopped";
    }

    private void OnLottieProgressChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        var player = this.FindControl<AnimatedVisualPlayer>("DemoLottiePlayer");
        player?.SetProgress(e.NewValue);
        var status = this.FindControl<TextBlock>("LottieStatus");
        if (status is not null)
            status.Text = $"Progress {e.NewValue:P0}";
    }

    private void OnApplyMicaClick(object? sender, RoutedEventArgs e)
    {
        SystemBackdrop.Apply(this, SystemBackdropKind.Mica);
        var status = this.FindControl<TextBlock>("BackdropStatus");
        if (status is not null)
            status.Text = "Mica requested from DWM";
    }

    private void OnApplyAcrylicClick(object? sender, RoutedEventArgs e)
    {
        SystemBackdrop.Apply(this, SystemBackdropKind.Acrylic);
        var status = this.FindControl<TextBlock>("BackdropStatus");
        if (status is not null)
            status.Text = "Acrylic requested from DWM";
    }

    private void OnClearBackdropClick(object? sender, RoutedEventArgs e)
    {
        SystemBackdrop.Clear(this);
        var status = this.FindControl<TextBlock>("BackdropStatus");
        if (status is not null)
            status.Text = "System backdrop cleared";
    }

    private async void OnEntranceTransitionClick(object? sender, RoutedEventArgs e)
    {
        var card = this.FindControl<Border>("TransitionDemoCard");
        if (card is null)
            return;
        card.Opacity = 1;
        await new EntranceThemeTransition().PlayAsync(card);
    }

    private async void OnPopupTransitionClick(object? sender, RoutedEventArgs e)
    {
        var card = this.FindControl<Border>("TransitionDemoCard");
        if (card is null)
            return;
        card.Opacity = 1;
        await new PopupThemeTransition().PlayAsync(card);
    }

    private async void OnAddDeleteTransitionClick(object? sender, RoutedEventArgs e)
    {
        var card = this.FindControl<Border>("TransitionDemoCard");
        if (card is null)
            return;
        var transition = new AddDeleteThemeTransition();
        if (card.IsVisible)
        {
            await transition.PlayAsync(card, forward: false);
            card.IsVisible = false;
        }
        else
        {
            card.IsVisible = true;
            card.Opacity = 1;
            await transition.PlayAsync(card, forward: true);
        }
    }

    private void OnConnectedAnimationClick(object? sender, RoutedEventArgs e)
    {
        var source = this.FindControl<Button>("ConnectedSourceButton");
        var destination = this.FindControl<Border>("ConnectedDestination");
        if (source is null || destination is null)
            return;

        var service = ConnectedAnimationService.GetForCurrentView(this);
        if (service is null)
            return;

        var animation = service.PrepareToAnimate("gallery-detail", source);
        Dispatcher.UIThread.Post(() => animation.TryStart(destination));
    }

    private void OnOpenWindowClick(object? sender, RoutedEventArgs e)
    {
        var window = new MainWindow
        {
            Width = 900,
            Height = 700,
            WindowStartupLocation = WindowStartupLocation.CenterScreen
        };
        window.Show();
    }

    private void OnFrameContinuumClick(object? sender, RoutedEventArgs e)
    {
        var frame = this.FindControl<Frame>("DemoFrame");
        frame?.Navigate(new TextBlock
        {
            Text = "Continuum page",
            Margin = new Thickness(24),
            FontSize = 20,
            FontWeight = FontWeight.SemiBold,
        }, new ContinuumNavigationTransitionInfo());
    }

    private void OnFramePageOneClick(object? sender, RoutedEventArgs e) => ShowFramePage("Page one", true);

    private void OnFramePageTwoClick(object? sender, RoutedEventArgs e) => ShowFramePage("Page two", false);

    private void ShowFramePage(string title, bool reverse)
    {
        var frame = this.FindControl<Frame>("DemoFrame");
        frame?.Navigate(new TextBlock
        {
            Text = title,
            Margin = new Thickness(24),
            FontSize = 20,
            FontWeight = global::Avalonia.Media.FontWeight.SemiBold
        }, reverse);
    }

    private void OnShowTeachingTipClick(object? sender, RoutedEventArgs e)
    {
        var tip = this.FindControl<TeachingTip>("DemoTeachingTip");
        if (tip is not null)
            tip.IsOpen = true;
    }

    private async void OnShowDialogClick(object? sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            Title = "Delete this file?",
            Content = "This action cannot be undone. The file will be moved to the Recycle Bin.",
            PrimaryButtonText = "Delete",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary
        };
        await dialog.ShowAsync(this);
    }
}
