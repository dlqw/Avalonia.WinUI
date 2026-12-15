using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.Gallery;

public sealed class GalleryNavItemModel : INotifyPropertyChanged
{
    private bool _isSelected;

    public GalleryNavItemModel(GalleryItemInfo item)
    {
        Item = item;
        Image = GalleryAssets.LoadControlImage(item);
    }

    public GalleryItemInfo Item { get; }
    public string Title => Item.Title;
    public Bitmap? Image { get; }
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
                return;
            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class GalleryNavGroupModel : INotifyPropertyChanged
{
    private bool _isExpanded;

    public GalleryNavGroupModel(GalleryGroupInfo group)
    {
        Group = group;
        Items = group.Items.Select(item => new GalleryNavItemModel(item)).ToArray();
    }

    public GalleryGroupInfo Group { get; }
    public string Title => Group.Title;
    public string Icon => Group.Icon;
    public IReadOnlyList<GalleryNavItemModel> Items { get; }
    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (_isExpanded == value)
                return;
            _isExpanded = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsExpanded)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ChevronGlyph)));
        }
    }

    public string ChevronGlyph => IsExpanded ? "\uE70E" : "\uE70D";

    public event PropertyChangedEventHandler? PropertyChanged;
}

public partial class GalleryWindow : Window
{
    private readonly GalleryNavGroupModel[] _groups;
    private bool _paneOpen = true;
    private bool _wasNarrow;
    private bool _narrowExpanded;

    public GalleryPreferences Preferences { get; }
    public string CurrentPage { get; private set; } = "home";
    private readonly Stack<string> _back = new();
    private readonly Stack<string> _forward = new();
    private bool _traversing;

    public GalleryWindow() : this(new GalleryPreferences()) { }

    public GalleryWindow(GalleryPreferences preferences)
    {
        Preferences = preferences;
        InitializeComponent();
        CompactSizing.SetIsCompact(PageHost, preferences.Compact);
        var guides = GallerySupplementalCatalog.Items.Where(i => i.Id != "search").Select(GalleryCatalog.ToItem).ToArray();
        _groups = GalleryCatalog.Groups.Append(new GalleryGroupInfo("guides", "Design & resources", "\uE8A5", guides))
            .Select(group => new GalleryNavGroupModel(group)).ToArray();
        AddHandler(KeyDownEvent, OnShortcut, RoutingStrategies.Tunnel);
        NavigationGroups.ItemsSource = _groups;
        SearchBox.ItemsSource = GallerySearchIndex.Entries;
        SearchBox.TextMemberPath = nameof(GallerySearchEntry.Title);
        SearchBox.DisplayMemberPath = nameof(GallerySearchEntry.Title);
        PropertyChanged += OnWindowPropertyChanged;
        ContentFrame.SizeChanged += (_, _) => UpdateContentClip();
        SizeChanged += OnWindowSizeChanged;
        PaneDismiss.PointerPressed += (_, e) => { CollapseNarrowPane(); e.Handled = true; };
        ShowHome();
    }

    private void OnWindowPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == WindowStateProperty)
            UpdateMaximizeGlyph();
    }

    private void UpdateContentClip()
    {
        var width = ContentFrame.Bounds.Width;
        var height = ContentFrame.Bounds.Height;
        if (width <= 8 || height <= 8)
            return;
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new Point(0, 8), true);
            context.LineTo(new Point(0, 0));
            context.LineTo(new Point(width, 0));
            context.LineTo(new Point(width, height));
            context.LineTo(new Point(0, height));
            context.LineTo(new Point(0, 8));
            context.ArcTo(new Point(8, 0), new Size(8, 8), 0, false, SweepDirection.Clockwise);
            context.EndFigure(true);
        }
        ContentFrame.Clip = geometry;
    }

    private void UpdateMaximizeGlyph()
    {
        var glyph = MaximizeButton.GetVisualDescendants().OfType<FontIcon>().FirstOrDefault();
        if (glyph is not null)
            glyph.Glyph = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
    }

    private void ShowHome()
    {
        BeginPage("home");
        var page = new GalleryHomePage(Preferences);
        page.NavigationRequested += (_, id) => ShowItem(id);
        PageHost.Content = page;
        ClearSelection();
        HomeButton.Classes.Add("selected");
        CollapseNarrowPane();
    }

    private void BeginPage(string id)
    {
        if (!_traversing && CurrentPage != id)
        {
            _back.Push(CurrentPage);
            _forward.Clear();
        }
        CurrentPage = id;
        BackButton.IsEnabled = _back.Count > 0;
        Preferences.Visit(id);
    }

    private void MoveHistory(Stack<string> from, Stack<string> to)
    {
        if (!from.TryPop(out var id)) return;
        to.Push(CurrentPage);
        _traversing = true;
        try { ShowItem(id); }
        finally { _traversing = false; }
    }

    private void OnBackClick(object? sender, RoutedEventArgs e) => MoveHistory(_back, _forward);

    private void OnShortcut(object? sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Left or Key.Right or Key.F or Key.Escape) ||
            ContentDialog.IsOpen(this))
            return;
        if (e.Key == Key.Escape && _narrowExpanded)
            CollapseNarrowPane();
        else if (e.KeyModifiers == KeyModifiers.Alt && e.Key == Key.Left)
            MoveHistory(_back, _forward);
        else if (e.KeyModifiers == KeyModifiers.Alt && e.Key == Key.Right)
            MoveHistory(_forward, _back);
        else if (e.KeyModifiers == KeyModifiers.Control && e.Key == Key.F)
        {
            var editor = SearchBox.GetVisualDescendants().OfType<global::Avalonia.Controls.TextBox>().FirstOrDefault();
            editor?.Focus();
            editor?.SelectAll();
        }
        else return;
        e.Handled = true;
    }

    internal void ShowItem(string id)
    {
        id = id.Trim().ToLowerInvariant();
        if (string.Equals(id, "home", StringComparison.OrdinalIgnoreCase))
        {
            ShowHome();
            return;
        }
        if (string.Equals(id, "settings", StringComparison.OrdinalIgnoreCase))
        {
            ShowSettings();
            return;
        }
        if (id == "search")
        {
            var query = SearchBox.Text ?? string.Empty;
            ShowResults(query, GallerySearchIndex.Search(query).Where(entry => entry.Id != "search").ToArray());
            return;
        }
        if (GalleryCatalog.FindGroup(id) is { } group)
        {
            BeginPage(id);
            ClearSelection();
            var section = new GallerySectionPage(group.Title, null, group.Items);
            section.ItemInvoked += (_, target) => ShowItem(target);
            PageHost.Content = section;
            CollapseNarrowPane();
            return;
        }
        var item = GalleryCatalog.Find(id);
        if (item is null)
        {
            if (GallerySupplementalCatalog.Find(id) is { } supplemental)
            {
                BeginPage(id);
                SelectNavigationItem(id);
                PageHost.Content = supplemental.Create();
                CollapseNarrowPane();
            }
            return;
        }
        BeginPage(id);
        SelectNavigationItem(id);
        Control page = id switch
        {
            "button" => new GalleryButtonPage(),
            "checkbox" => new GalleryCheckBoxPage(),
            "combobox" => new GalleryComboBoxPage(),
            "toggleswitch" => new GalleryToggleSwitchPage(),
            "scrollviewer" => new GalleryScrollViewerPage(),
            "acrylic" => new GalleryAcrylicPage(),
            "compactsizing" => new GalleryCompactSizingPage(),
            "selectorbar" => new GallerySelectorBarPage(),
            _ => GalleryReferencePageFactory.TryCreate(item, out var referencePage)
                ? referencePage
                : new GalleryItemPage(item),
        };
        if (page is GalleryReferencePage reference)
            reference.NavigationRequested += (_, target) => ShowItem(target);
        PageHost.Content = page;
        CollapseNarrowPane();
    }

    private void SelectNavigationItem(string id)
    {
        ClearSelection();
        var target = _groups.FirstOrDefault(group => group.Items.Any(entry => entry.Item.Id == id));
        foreach (var group in _groups)
        {
            foreach (var entry in group.Items)
                entry.IsSelected = entry.Item.Id == id;
            if (group != target)
                group.IsExpanded = false;
        }
        if (target is not null)
            target.IsExpanded = true;
        Dispatcher.UIThread.Post(BringSelectionIntoView, DispatcherPriority.Loaded);
    }

    private void BringSelectionIntoView()
    {
        var selected = NavigationGroups.GetVisualDescendants()
            .OfType<Button>()
            .FirstOrDefault(button => button.Tag is GalleryNavItemModel { IsSelected: true });
        if (!_wasNarrow || _narrowExpanded) selected?.BringIntoView();
        foreach (var button in NavigationGroups.GetVisualDescendants().OfType<Button>())
        {
            if (button.Tag is not GalleryNavGroupModel group)
                continue;
            var groupSelected = group.Items.Any(model => model.IsSelected);
            if (groupSelected && _wasNarrow && !_narrowExpanded) button.BringIntoView();
            if (groupSelected && !button.Classes.Contains("selected"))
                button.Classes.Add("selected");
            else if (!groupSelected && button.Classes.Contains("selected"))
                button.Classes.Remove("selected");
        }
    }

    private void ShowSettings()
    {
        BeginPage("settings");
        PageHost.Content = new GallerySettingsPage(Preferences, PageHost);
        ClearSelection();
        SettingsButton.Classes.Add("selected");
        CollapseNarrowPane();
    }

    private void ClearSelection()
    {
        foreach (var button in NavigationGroups.GetVisualDescendants().OfType<Button>())
            if (button.Tag is GalleryNavGroupModel)
                button.Classes.Remove("selected");
        HomeButton.Classes.Remove("selected");
        SettingsButton.Classes.Remove("selected");
        foreach (var group in _groups)
        {
            group.IsExpanded = false;
            foreach (var item in group.Items)
                item.IsSelected = false;
        }
    }

    private void OnHomeClick(object? sender, RoutedEventArgs e)
    {
        ShowHome();
    }

    private void OnGroupClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: GalleryNavGroupModel group })
            return;
        if (_wasNarrow && !_narrowExpanded)
        {
            _narrowExpanded = true;
            group.IsExpanded = true;
            ApplyPaneState();
            return;
        }
        var expand = !group.IsExpanded;
        if (expand && GalleryCatalog.FindGroup(group.Group.Id) is not null && !_wasNarrow)
            ShowItem(group.Group.Id);
        group.IsExpanded = expand;
    }

    private void OnNavigationItemClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: GalleryNavItemModel model })
            ShowItem(model.Item.Id);
    }

    private void OnSettingsClick(object? sender, RoutedEventArgs e)
    {
        ShowSettings();
    }

    private void OnPaneToggleClick(object? sender, RoutedEventArgs e)
    {
        if (_wasNarrow)
            _narrowExpanded = !_narrowExpanded;
        else
            _paneOpen = !_paneOpen;
        ApplyPaneState();
    }

    private void OnWindowSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        var narrow = Bounds.Width > 0 && Bounds.Width < 900;
        if (narrow == _wasNarrow)
            return;
        _wasNarrow = narrow;
        _narrowExpanded = false;
        ApplyPaneState();
    }

    private void CollapseNarrowPane()
    {
        if (!_wasNarrow || !_narrowExpanded)
            return;
        _narrowExpanded = false;
        ApplyPaneState();
    }

    private void ApplyPaneState()
    {
        var columns = ((Grid)Sidebar.Parent!).ColumnDefinitions;
        PaneDismiss.IsVisible = _narrowExpanded;
        Sidebar.Width = _narrowExpanded ? 320 : double.NaN;
        Grid.SetColumnSpan(Sidebar, _narrowExpanded ? 2 : 1);
        Sidebar.HorizontalAlignment = _narrowExpanded
            ? global::Avalonia.Layout.HorizontalAlignment.Left : global::Avalonia.Layout.HorizontalAlignment.Stretch;
        if (!_wasNarrow)
        {
            Sidebar.IsVisible = _paneOpen;
            Sidebar.Classes.Remove("compact");
            columns[0].Width = new GridLength(_paneOpen ? 320 : 0);
            return;
        }
        Sidebar.IsVisible = true;
        if (_narrowExpanded)
            Sidebar.Classes.Remove("compact");
        else
            Sidebar.Classes.Add("compact");
        columns[0].Width = new GridLength(50);
    }

    private void OnSearchQuerySubmitted(object? sender, AutoSuggestBoxQuerySubmittedEventArgs e)
    {
        if (e.ChosenSuggestion is GallerySearchEntry chosen)
        {
            ShowItem(chosen.Id);
            return;
        }
        var query = e.QueryText?.Trim();
        if (string.IsNullOrWhiteSpace(query))
            return;
        const string prefix = "winui-avalonia://gallery/";
        if (query.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            query = query[prefix.Length..];
        var matches = GallerySearchIndex.Search(query);
        if (matches.Count > 0)
        {
            var exact = matches.FirstOrDefault(entry =>
                string.Equals(entry.Title, query, StringComparison.CurrentCultureIgnoreCase) ||
                string.Equals(entry.Id, query, StringComparison.OrdinalIgnoreCase));
            if (exact is not null || matches.Count == 1)
                ShowItem((exact ?? matches[0]).Id);
            else
                ShowResults(query, matches);
            return;
        }
        ShowResults(query, matches);
    }

    private void ShowResults(string query, IReadOnlyList<GallerySearchEntry> matches)
    {
        BeginPage("search");
        ClearSelection();
        var items = matches.Select(entry => GalleryCatalog.FindSample(entry.Id)
            ?? new GalleryItemInfo(entry.Id, entry.Title, entry.Subtitle, "", "Image.png", false, false));
        var results = new GallerySectionPage("Search results", $"{matches.Count} matches for “{query}”", items);
        results.ItemInvoked += (_, id) => ShowItem(id);
        PageHost.Content = results;
        CollapseNarrowPane();
    }

    private void OnTitleBarPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed)
            return;
        if (e.Source is Control source && IsInteractive(source))
            return;
        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            e.Handled = true;
            return;
        }
        BeginMoveDrag(e);
        e.Handled = true;
    }

    private bool IsInteractive(Control source)
    {
        for (Visual? current = source; current is not null && !ReferenceEquals(current, TitleBarHost); current = current.GetVisualParent())
        {
            if (current is Button or global::Avalonia.Controls.TextBox or AutoSuggestBox)
                return true;
        }
        return false;
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void OnMinimizeClick(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximizeClick(object? sender, RoutedEventArgs e) => ToggleMaximize();

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();
}
