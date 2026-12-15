using System.Collections.Specialized;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Utilities;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

using AvaloniaScrollViewer = global::Avalonia.Controls.ScrollViewer;

public enum NavigationViewPaneDisplayMode
{
    Auto,
    Left,
    Top,
    LeftCompact,
    LeftMinimal,
}

public enum NavigationViewBackButtonVisible
{
    Collapsed,
    Visible,
    Auto,
}

public enum NavigationViewSelectionFollowsFocus
{
    Disabled,
    Enabled,
}

public class NavigationViewSelectionChangedEventArgs : RoutedEventArgs
{
    public object? SelectedItem { get; init; }
    public NavigationViewItem? SelectedItemContainer { get; init; }
    public NavigationTransitionInfo RecommendedNavigationTransitionInfo { get; init; } = new EntranceNavigationTransitionInfo();
    public bool IsSettingsSelected { get; init; }
}

public class NavigationViewItemInvokedEventArgs : RoutedEventArgs
{
    public object? InvokedItem { get; init; }
    public NavigationViewItem? InvokedItemContainer { get; init; }
    public NavigationTransitionInfo RecommendedNavigationTransitionInfo { get; init; } = new EntranceNavigationTransitionInfo();
    public bool IsSettingsInvoked { get; init; }
}

public class NavigationViewBackRequestedEventArgs : RoutedEventArgs;

public abstract class NavigationViewItemBase : ContentControl
{
    public static readonly StyledProperty<bool> IsSelectedProperty =
        AvaloniaProperty.Register<NavigationViewItemBase, bool>(nameof(IsSelected));

    public bool IsSelected
    {
        get => GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }
    private NavigationView? _owner;
    internal NavigationView? Owner
    {
        get => _owner;
        set
        {
            if (ReferenceEquals(_owner, value)) return;
            _owner = value;
            if (this is NavigationViewItem item)
                foreach (var child in item.ChildContainers) child.Owner = value;
        }
    }
}

public partial class NavigationView : ContentControl, IWeakEventSubscriber<NotifyCollectionChangedEventArgs>
{
    public static readonly StyledProperty<NavigationViewPaneDisplayMode> PaneDisplayModeProperty =
        AvaloniaProperty.Register<NavigationView, NavigationViewPaneDisplayMode>(nameof(PaneDisplayMode), NavigationViewPaneDisplayMode.Auto);
    public static readonly StyledProperty<bool> IsPaneOpenProperty =
        AvaloniaProperty.Register<NavigationView, bool>(nameof(IsPaneOpen), true);
    public static readonly StyledProperty<bool> IsPaneToggleButtonVisibleProperty =
        AvaloniaProperty.Register<NavigationView, bool>(nameof(IsPaneToggleButtonVisible), true);
    public static readonly StyledProperty<NavigationViewBackButtonVisible> IsBackButtonVisibleProperty =
        AvaloniaProperty.Register<NavigationView, NavigationViewBackButtonVisible>(nameof(IsBackButtonVisible), NavigationViewBackButtonVisible.Collapsed);
    public static readonly StyledProperty<bool> IsBackEnabledProperty =
        AvaloniaProperty.Register<NavigationView, bool>(nameof(IsBackEnabled), true);
    public static readonly StyledProperty<bool> IsSettingsVisibleProperty =
        AvaloniaProperty.Register<NavigationView, bool>(nameof(IsSettingsVisible), true);
    public static readonly StyledProperty<double> OpenPaneLengthProperty =
        AvaloniaProperty.Register<NavigationView, double>(nameof(OpenPaneLength), 320d);
    public static readonly StyledProperty<double> CompactPaneLengthProperty =
        AvaloniaProperty.Register<NavigationView, double>(nameof(CompactPaneLength), 48d);
    public static readonly StyledProperty<NavigationViewSelectionFollowsFocus> SelectionFollowsFocusProperty =
        AvaloniaProperty.Register<NavigationView, NavigationViewSelectionFollowsFocus>(nameof(SelectionFollowsFocus));
    public static readonly StyledProperty<double> CompactModeThresholdWidthProperty =
        AvaloniaProperty.Register<NavigationView, double>(nameof(CompactModeThresholdWidth), 641d);
    public static readonly StyledProperty<double> ExpandedModeThresholdWidthProperty =
        AvaloniaProperty.Register<NavigationView, double>(nameof(ExpandedModeThresholdWidth), 1008d);
    public static readonly StyledProperty<bool> AlwaysShowHeaderProperty =
        AvaloniaProperty.Register<NavigationView, bool>(nameof(AlwaysShowHeader), true);
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<NavigationView, object?>(nameof(Header));
    public static readonly StyledProperty<string?> PaneTitleProperty =
        AvaloniaProperty.Register<NavigationView, string?>(nameof(PaneTitle));
    public static readonly StyledProperty<object?> PaneHeaderProperty =
        AvaloniaProperty.Register<NavigationView, object?>(nameof(PaneHeader));
    public static readonly StyledProperty<IDataTemplate?> PaneHeaderTemplateProperty =
        AvaloniaProperty.Register<NavigationView, IDataTemplate?>(nameof(PaneHeaderTemplate));
    public static readonly StyledProperty<object?> PaneCustomContentProperty =
        AvaloniaProperty.Register<NavigationView, object?>(nameof(PaneCustomContent));
    public static readonly StyledProperty<IDataTemplate?> PaneCustomContentTemplateProperty =
        AvaloniaProperty.Register<NavigationView, IDataTemplate?>(nameof(PaneCustomContentTemplate));
    public static readonly StyledProperty<object?> AutoSuggestBoxProperty =
        AvaloniaProperty.Register<NavigationView, object?>(nameof(AutoSuggestBox));
    public static readonly StyledProperty<object?> PaneFooterProperty =
        AvaloniaProperty.Register<NavigationView, object?>(nameof(PaneFooter));
    public static readonly StyledProperty<IDataTemplate?> PaneFooterTemplateProperty =
        AvaloniaProperty.Register<NavigationView, IDataTemplate?>(nameof(PaneFooterTemplate));
    public static readonly StyledProperty<IDataTemplate?> MenuItemTemplateProperty =
        AvaloniaProperty.Register<NavigationView, IDataTemplate?>(nameof(MenuItemTemplate));
    public static readonly StyledProperty<System.Collections.IEnumerable?> MenuItemsSourceProperty =
        AvaloniaProperty.Register<NavigationView, System.Collections.IEnumerable?>(nameof(MenuItemsSource));
    public static readonly StyledProperty<IDataTemplateSelector?> MenuItemTemplateSelectorProperty =
        AvaloniaProperty.Register<NavigationView, IDataTemplateSelector?>(nameof(MenuItemTemplateSelector));
    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<NavigationView, object?>(nameof(SelectedItem));
    public static readonly StyledProperty<object?> ContentOverlayProperty =
        AvaloniaProperty.Register<NavigationView, object?>(nameof(ContentOverlay));

    public static readonly RoutedEvent<NavigationViewSelectionChangedEventArgs> SelectionChangedEvent =
        RoutedEvent.Register<NavigationView, NavigationViewSelectionChangedEventArgs>(nameof(SelectionChanged), RoutingStrategies.Bubble);
    public static readonly RoutedEvent<NavigationViewItemInvokedEventArgs> ItemInvokedEvent =
        RoutedEvent.Register<NavigationView, NavigationViewItemInvokedEventArgs>(nameof(ItemInvoked), RoutingStrategies.Bubble);
    public static readonly RoutedEvent<NavigationViewBackRequestedEventArgs> BackRequestedEvent =
        RoutedEvent.Register<NavigationView, NavigationViewBackRequestedEventArgs>(nameof(BackRequested), RoutingStrategies.Bubble);

    private readonly AvaloniaList<object> _menuItems = new();
    private readonly AvaloniaList<object> _footerMenuItems = new();
    private StackPanel? _menuPanel;
    private StackPanel? _footerPanel;
    private StackPanel? _settingsPanel;
    private Border? _pane;
    private Grid? _paneGrid;
    private Grid? _root;
    private StackPanel? _footerHost;
    private AvTextBlock? _overflowLabel;
    private ContentPresenter? _overlay;
    private AvaloniaScrollViewer? _menuScroll;
    private Border? _contentGrid;
    private Border? _smoke;
    private Button? _toggleButton;
    private Button? _floatingToggleButton;
    private Button? _topOverflowButton;
    private Button? _backButton;
    private AvTextBlock? _paneTitle;
    private ContentPresenter? _paneHeader;
    private ContentPresenter? _paneFooter;
    private ContentPresenter? _paneCustomContent;
    private ContentPresenter? _autoSuggestBox;
    private ContentPresenter? _header;
    private NavigationViewItem? _settingsItem;
    private bool _applyingSelection;

    public NavigationView()
    {
        _menuItems.CollectionChanged += OnMenuCollectionChanged;
        _footerMenuItems.CollectionChanged += OnMenuCollectionChanged;
        SizeChanged += OnSizeChanged;
    }

    public AvaloniaList<object> MenuItems => _menuItems;
    public AvaloniaList<object> FooterMenuItems => _footerMenuItems;

    public NavigationViewPaneDisplayMode PaneDisplayMode
    {
        get => GetValue(PaneDisplayModeProperty);
        set => SetValue(PaneDisplayModeProperty, value);
    }

    public bool IsPaneOpen
    {
        get => GetValue(IsPaneOpenProperty);
        set => SetValue(IsPaneOpenProperty, value);
    }

    public bool IsPaneToggleButtonVisible
    {
        get => GetValue(IsPaneToggleButtonVisibleProperty);
        set => SetValue(IsPaneToggleButtonVisibleProperty, value);
    }

    public NavigationViewBackButtonVisible IsBackButtonVisible
    {
        get => GetValue(IsBackButtonVisibleProperty);
        set => SetValue(IsBackButtonVisibleProperty, value);
    }

    public bool IsBackEnabled
    {
        get => GetValue(IsBackEnabledProperty);
        set => SetValue(IsBackEnabledProperty, value);
    }

    public bool IsSettingsVisible
    {
        get => GetValue(IsSettingsVisibleProperty);
        set => SetValue(IsSettingsVisibleProperty, value);
    }

    public double OpenPaneLength
    {
        get => GetValue(OpenPaneLengthProperty);
        set => SetValue(OpenPaneLengthProperty, value);
    }

    public NavigationViewSelectionFollowsFocus SelectionFollowsFocus
    {
        get => GetValue(SelectionFollowsFocusProperty);
        set => SetValue(SelectionFollowsFocusProperty, value);
    }

    public double CompactModeThresholdWidth
    {
        get => GetValue(CompactModeThresholdWidthProperty);
        set => SetValue(CompactModeThresholdWidthProperty, value);
    }

    public double ExpandedModeThresholdWidth
    {
        get => GetValue(ExpandedModeThresholdWidthProperty);
        set => SetValue(ExpandedModeThresholdWidthProperty, value);
    }

    public double CompactPaneLength
    {
        get => GetValue(CompactPaneLengthProperty);
        set => SetValue(CompactPaneLengthProperty, value);
    }

    public bool AlwaysShowHeader
    {
        get => GetValue(AlwaysShowHeaderProperty);
        set => SetValue(AlwaysShowHeaderProperty, value);
    }

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public string? PaneTitle
    {
        get => GetValue(PaneTitleProperty);
        set => SetValue(PaneTitleProperty, value);
    }

    public object? PaneHeader
    {
        get => GetValue(PaneHeaderProperty);
        set => SetValue(PaneHeaderProperty, value);
    }

    public IDataTemplate? PaneHeaderTemplate
    {
        get => GetValue(PaneHeaderTemplateProperty);
        set => SetValue(PaneHeaderTemplateProperty, value);
    }

    public object? PaneCustomContent
    {
        get => GetValue(PaneCustomContentProperty);
        set => SetValue(PaneCustomContentProperty, value);
    }

    public IDataTemplate? PaneCustomContentTemplate
    {
        get => GetValue(PaneCustomContentTemplateProperty);
        set => SetValue(PaneCustomContentTemplateProperty, value);
    }

    public object? AutoSuggestBox
    {
        get => GetValue(AutoSuggestBoxProperty);
        set => SetValue(AutoSuggestBoxProperty, value);
    }

    public object? PaneFooter
    {
        get => GetValue(PaneFooterProperty);
        set => SetValue(PaneFooterProperty, value);
    }

    public IDataTemplate? PaneFooterTemplate
    {
        get => GetValue(PaneFooterTemplateProperty);
        set => SetValue(PaneFooterTemplateProperty, value);
    }

    public System.Collections.IEnumerable? MenuItemsSource
    {
        get => GetValue(MenuItemsSourceProperty);
        set => SetValue(MenuItemsSourceProperty, value);
    }

    public IDataTemplateSelector? MenuItemTemplateSelector
    {
        get => GetValue(MenuItemTemplateSelectorProperty);
        set => SetValue(MenuItemTemplateSelectorProperty, value);
    }

    public IDataTemplate? MenuItemTemplate
    {
        get => GetValue(MenuItemTemplateProperty);
        set => SetValue(MenuItemTemplateProperty, value);
    }

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public object? ContentOverlay
    {
        get => GetValue(ContentOverlayProperty);
        set => SetValue(ContentOverlayProperty, value);
    }

    public NavigationViewItem? SettingsItem => _settingsItem;

    public NavigationViewPaneDisplayMode CurrentDisplayMode => EffectiveDisplayMode;

    public event EventHandler<NavigationViewSelectionChangedEventArgs>? SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);
        remove => RemoveHandler(SelectionChangedEvent, value);
    }

    public event EventHandler<NavigationViewItemInvokedEventArgs>? ItemInvoked
    {
        add => AddHandler(ItemInvokedEvent, value);
        remove => RemoveHandler(ItemInvokedEvent, value);
    }

    public event EventHandler<NavigationViewBackRequestedEventArgs>? BackRequested
    {
        add => AddHandler(BackRequestedEvent, value);
        remove => RemoveHandler(BackRequestedEvent, value);
    }

    public event EventHandler? PaneOpened;
    public event EventHandler? PaneClosed;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        DetachTemplateParts();
        base.OnApplyTemplate(e);
        _root = e.NameScope.Find<Grid>("PART_Root");
        _overlay = e.NameScope.Find<ContentPresenter>("PART_ContentOverlay");
        _footerHost = e.NameScope.Find<StackPanel>("PART_FooterHost");
        _overflowLabel = e.NameScope.Find<AvTextBlock>("PART_OverflowLabel");
        _menuPanel = e.NameScope.Find<StackPanel>("PART_MenuPanel");
        _footerPanel = e.NameScope.Find<StackPanel>("PART_FooterPanel");
        _settingsPanel = e.NameScope.Find<StackPanel>("PART_SettingsPanel");
        _pane = e.NameScope.Find<Border>("PART_Pane");
        _contentGrid = e.NameScope.Find<Border>("PART_ContentGrid");
        _smoke = e.NameScope.Find<Border>("PART_Smoke");
        _toggleButton = e.NameScope.Find<Button>("PART_ToggleButton");
        _floatingToggleButton = e.NameScope.Find<Button>("PART_FloatingToggleButton");
        _backButton = e.NameScope.Find<Button>("PART_BackButton");
        _paneTitle = e.NameScope.Find<AvTextBlock>("PART_PaneTitle");
        _paneHeader = e.NameScope.Find<ContentPresenter>("PART_PaneHeader");
        _paneFooter = e.NameScope.Find<ContentPresenter>("PART_PaneFooter");
        _paneCustomContent = e.NameScope.Find<ContentPresenter>("PART_PaneCustomContent");
        _autoSuggestBox = e.NameScope.Find<ContentPresenter>("PART_AutoSuggestBox");
        UpdatePaneExtras();
        _header = e.NameScope.Find<ContentPresenter>("PART_Header");
        _paneGrid = e.NameScope.Find<Grid>("PART_PaneGrid");
        _menuScroll = e.NameScope.Find<AvaloniaScrollViewer>("PART_MenuScroll");
        _topOverflowButton = e.NameScope.Find<Button>("PART_TopOverflowButton");

        if (_toggleButton is not null)
            _toggleButton.Click += OnToggleClick;
        if (_floatingToggleButton is not null)
            _floatingToggleButton.Click += OnToggleClick;
        if (_backButton is not null)
            _backButton.Click += OnBackClick;
        if (_smoke is not null)
            _smoke.PointerPressed += OnSmokePressed;
        if (_menuScroll is not null)
            _menuScroll.SizeChanged += OnMenuScrollSizeChanged;
        if (_menuPanel is not null)
            _menuPanel.SizeChanged += OnMenuPanelSizeChanged;

        if (!IsSet(IsPaneOpenProperty) && PaneDisplayMode is NavigationViewPaneDisplayMode.LeftCompact
            or NavigationViewPaneDisplayMode.LeftMinimal or NavigationViewPaneDisplayMode.Top)
            SetCurrentValue(IsPaneOpenProperty, false);
        Rebuild();
    }

    private void DetachTemplateParts()
    {
        RestoreOverflow();
        _menuPanel?.Children.Clear();
        _footerPanel?.Children.Clear();
        _settingsPanel?.Children.Clear();
        if (_toggleButton is not null)
            _toggleButton.Click -= OnToggleClick;
        if (_floatingToggleButton is not null)
            _floatingToggleButton.Click -= OnToggleClick;
        if (_backButton is not null)
            _backButton.Click -= OnBackClick;
        if (_smoke is not null)
            _smoke.PointerPressed -= OnSmokePressed;
        if (_menuScroll is not null)
            _menuScroll.SizeChanged -= OnMenuScrollSizeChanged;
        if (_menuPanel is not null)
            _menuPanel.SizeChanged -= OnMenuPanelSizeChanged;
    }

    private void OnMenuScrollSizeChanged(object? sender, SizeChangedEventArgs e) => UpdateTopOverflow();

    private void OnMenuPanelSizeChanged(object? sender, SizeChangedEventArgs e) => UpdateTopOverflow();

    // Keep the natural widths of overflowed items. Their measured widths become zero while hidden.
    private readonly Dictionary<Control, double> _overflowed = new();
    private bool _updatingOverflow;

    private void RestoreOverflow()
    {
        foreach (var item in _overflowed.Keys) item.SetCurrentValue(IsVisibleProperty, true);
        _overflowed.Clear();
        if (_topOverflowButton == null) return;
        _topOverflowButton.IsVisible = false;
        _topOverflowButton.Flyout = null;
        TemplateSettings.OverflowButtonVisibility = Visibility.Collapsed;
    }

    private void UpdateTopOverflow()
    {
        if (_topOverflowButton == null || _menuPanel == null || _menuScroll == null || _updatingOverflow) return;
        if (EffectiveDisplayMode != NavigationViewPaneDisplayMode.Top || !IsPaneVisible)
        {
            RestoreOverflow();
            return;
        }

        var showLabel = OverflowLabelMode == NavigationViewOverflowLabelMode.MoreLabel;
        if (_overflowLabel != null) _overflowLabel.IsVisible = showLabel;
        _topOverflowButton.Width = showLabel ? 82 : 40;
        if (_menuScroll.Parent is not Grid host || host.Bounds.Width <= 0 || !_menuPanel.IsMeasureValid) return;
        _updatingOverflow = true;
        try
        {
            var available = host.Bounds.Width;
            var total = 0d;
            foreach (var child in _menuPanel.Children)
                total += _overflowed.GetValueOrDefault(child, child.DesiredSize.Width);
            if (total <= available + .5)
            {
                RestoreOverflow();
                return;
            }

            available -= _topOverflowButton.Width + _topOverflowButton.Margin.Left + _topOverflowButton.Margin.Right;
            var overflow = false;
            var changed = false;
            foreach (var child in _menuPanel.Children)
            {
                if (!child.IsVisible && !_overflowed.ContainsKey(child)) continue;
                var width = _overflowed.GetValueOrDefault(child, child.DesiredSize.Width);
                overflow |= width > available + .5;
                if (!overflow)
                {
                    available -= width;
                    if (!_overflowed.Remove(child)) continue;
                    child.SetCurrentValue(IsVisibleProperty, true);
                    changed = true;
                }
                else if (_overflowed.TryAdd(child, width))
                {
                    child.SetCurrentValue(IsVisibleProperty, false);
                    changed = true;
                }
            }
            if (!changed && _topOverflowButton.Flyout != null) return;
            var flyout = new MenuFlyout();
            foreach (var item in _menuPanel.Children.OfType<NavigationViewItem>().Where(i => _overflowed.ContainsKey(i)))
                AddOverflowItem(flyout.Items, item);
            _topOverflowButton.Flyout = flyout;
            _topOverflowButton.IsVisible = flyout.Items.Count > 0;
            TemplateSettings.OverflowButtonVisibility = _topOverflowButton.IsVisible ? Visibility.Visible : Visibility.Collapsed;
        }
        finally { _updatingOverflow = false; }
    }

    private void AddOverflowItem(ItemCollection items, NavigationViewItem item)
    {
        var text = item.Content?.ToString();
        if (string.IsNullOrWhiteSpace(text)) return;
        var menuItem = new MenuFlyoutItem
        {
            Header = text, IsEnabled = item.IsEffectivelyEnabled,
            Icon = item.Icon switch
            {
                SymbolIcon symbol => new SymbolIcon { Symbol = symbol.Symbol, FontSize = symbol.FontSize },
                FontIcon font => new FontIcon { Glyph = font.Glyph, FontFamily = font.FontFamily, FontSize = font.FontSize },
                _ => null
            }
        };
        foreach (var child in item.ChildContainers.OfType<NavigationViewItem>())
            AddOverflowItem(menuItem.Items, child);
        if (menuItem.Items.Count == 0) menuItem.Click += (_, _) => InvokeItem(item);
        items.Add(menuItem);
    }

    private IEnumerable<NavigationViewItem> EnumerateMenuItems()
    {
        foreach (var item in EnumerateItems(_menuPanel is null ? EmptyItems : _menuPanel.Children))
        {
            if (item is NavigationViewItem navItem)
                yield return navItem;
        }
        if (IsSettingsVisible && _settingsPanel is not null)
        {
            foreach (var item in EnumerateItems(_settingsPanel.Children))
            {
                if (item is NavigationViewItem navItem)
                    yield return navItem;
            }
        }
        foreach (var item in EnumerateItems(_footerPanel is null ? EmptyItems : _footerPanel.Children))
        {
            if (item is NavigationViewItem navItem)
                yield return navItem;
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == CompactModeThresholdWidthProperty || change.Property == ExpandedModeThresholdWidthProperty)
        {
            if (PaneDisplayMode == NavigationViewPaneDisplayMode.Auto && Bounds.Width > 0)
                ApplyBreakpoint(Bounds.Width);
        }
        else if (change.Property == IsPaneVisibleProperty)
        {
            if (!IsPaneVisible)
            {
                _wasOpen = IsPaneOpen;
                SetCurrentValue(IsPaneOpenProperty, false);
            }
            else if (_wasOpen && EffectiveDisplayMode == NavigationViewPaneDisplayMode.Left)
                SetCurrentValue(IsPaneOpenProperty, true);
            ApplyLayout();
        }
        else if (change.Property == PaneDisplayModeProperty)
        {
            if (_pane != null)
            {
                UpdateDisplayMode();
                SetCurrentValue(IsPaneOpenProperty, IsPaneVisible && EffectiveDisplayMode == NavigationViewPaneDisplayMode.Left);
            }
            ApplyLayout();
        }
        else if (change.Property == OpenPaneLengthProperty || change.Property == CompactPaneLengthProperty ||
            change.Property == IsPaneToggleButtonVisibleProperty || change.Property == IsBackButtonVisibleProperty ||
            change.Property == IsBackEnabledProperty || change.Property == OverflowLabelModeProperty ||
            change.Property == IsTitleBarAutoPaddingEnabledProperty || change.Property == SelectionFollowsFocusProperty)
            ApplyLayout();
        else if (change.Property == IsPaneOpenProperty)
            ChangePane();
        else if (change.Property == FooterMenuItemsSourceProperty || change.Property == MenuItemsSourceProperty)
        {
            if (change.OldValue is INotifyCollectionChanged previous)
                WeakEvents.CollectionChanged.Unsubscribe(previous, this);
            if (change.NewValue is INotifyCollectionChanged current)
                WeakEvents.CollectionChanged.Subscribe(current, this);
            Rebuild();
        }
        else if (change.Property == IsSettingsVisibleProperty || change.Property == MenuItemTemplateProperty ||
                 change.Property == MenuItemTemplateSelectorProperty || change.Property == MenuItemContainerStyleProperty ||
                 change.Property == MenuItemContainerStyleSelectorProperty)
        {
            Rebuild();
        }
        else if (change.Property == SelectedItemProperty)
        {
            ApplySelection(raiseEvent: true);
        }
        else if (change.Property == HeaderProperty || change.Property == HeaderTemplateProperty || change.Property == AlwaysShowHeaderProperty)
        {
            UpdateHeader();
        }
        else if (change.Property == PaneTitleProperty)
        {
            UpdatePaneTitle();
        }
        else if (change.Property == PaneHeaderProperty || change.Property == PaneHeaderTemplateProperty ||
                 change.Property == PaneFooterProperty || change.Property == PaneFooterTemplateProperty)
        {
            UpdatePaneHeaderFooter(EffectiveDisplayMode == NavigationViewPaneDisplayMode.Top);
        }
        else if (change.Property == ContentOverlayProperty)
        {
            UpdateContentOverlay();
        }
    }

    private void OnMenuCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild();

    private void OnSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (PaneDisplayMode != NavigationViewPaneDisplayMode.Auto)
        {
            UpdateTopOverflow();
            return;
        }
        var oldBreakpoint = Breakpoint(e.PreviousSize.Width);
        var newBreakpoint = Breakpoint(e.NewSize.Width);
        if (e.PreviousSize.Width <= 0 || oldBreakpoint != newBreakpoint)
            ApplyBreakpoint(e.NewSize.Width);
        else
            UpdateTopOverflow();
    }

    private void ApplyBreakpoint(double width)
    {
        UpdateDisplayMode();
        var expanded = IsPaneVisible && Breakpoint(width) == 2;
        if (IsPaneOpen != expanded)
            SetCurrentValue(IsPaneOpenProperty, expanded);
        else
            ApplyLayout();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && e.Key is Key.PageUp or Key.PageDown &&
            (e.KeyDeviceType == KeyDeviceType.Gamepad || e.KeyModifiers == KeyModifiers.Control))
            e.Handled = TryShoulderNavigate(e.Key == Key.PageDown);
        if (!e.Handled && e.Key == Key.Escape && IsPaneOpen &&
            EffectiveDisplayMode is NavigationViewPaneDisplayMode.LeftCompact or NavigationViewPaneDisplayMode.LeftMinimal)
        {
            SetCurrentValue(IsPaneOpenProperty, false);
            e.Handled = true;
        }
    }

    private int Breakpoint(double width) =>
        width >= ExpandedModeThresholdWidth ? 2 : width >= CompactModeThresholdWidth ? 1 : 0;

    private NavigationViewPaneDisplayMode EffectiveDisplayMode
    {
        get
        {
            if (PaneDisplayMode != NavigationViewPaneDisplayMode.Auto)
                return PaneDisplayMode;
            return Breakpoint(Bounds.Width <= 0 ? 1180 : Bounds.Width) switch
            {
                2 => NavigationViewPaneDisplayMode.Left,
                1 => NavigationViewPaneDisplayMode.LeftCompact,
                _ => NavigationViewPaneDisplayMode.LeftMinimal,
            };
        }
    }

    private double EffectivePaneWidth
    {
        get
        {
            var mode = EffectiveDisplayMode;
            return mode switch
            {
                NavigationViewPaneDisplayMode.LeftMinimal => IsPaneOpen ? OpenPaneLength : 0,
                NavigationViewPaneDisplayMode.Left => IsPaneOpen ? OpenPaneLength : CompactPaneLength,
                NavigationViewPaneDisplayMode.LeftCompact => IsPaneOpen ? OpenPaneLength : CompactPaneLength,
                NavigationViewPaneDisplayMode.Top => 0,
                _ => IsPaneOpen ? OpenPaneLength : CompactPaneLength,
            };
        }
    }

    // Animated Width can still describe the previous pane while reversing or resizing.
    private bool IsExpandedPane => IsPaneOpen && EffectiveDisplayMode != NavigationViewPaneDisplayMode.Top &&
        OpenPaneLength > CompactPaneLength;

    private void ApplyLayout()
    {
        if (_pane is null || _contentGrid is null || _smoke is null || _menuPanel is null || _footerPanel is null)
            return;

        UpdateDisplayMode();
        var mode = EffectiveDisplayMode;
        var paneWidth = EffectivePaneWidth;
        var isTop = mode == NavigationViewPaneDisplayMode.Top;
        var isOverlay = IsPaneOpen && mode is NavigationViewPaneDisplayMode.LeftMinimal or NavigationViewPaneDisplayMode.LeftCompact;
        var contentMargin = mode switch
        {
            NavigationViewPaneDisplayMode.LeftMinimal => 0,
            NavigationViewPaneDisplayMode.LeftCompact => CompactPaneLength,
            NavigationViewPaneDisplayMode.Top => 0,
            _ => paneWidth,
        };
        var isExpanded = IsExpandedPane;

        _paneGrid?.SetCurrentValue(MarginProperty, isTop ? default(Thickness) : new Thickness(0, 4, 0, 0));
        _menuPanel.Margin = isTop ? default : new Thickness(0, 4, 0, 0);
        if (isTop)
        {
            _pane.Width = double.NaN;
            _pane.Height = 48;
            _pane.IsVisible = true;
            _pane.HorizontalAlignment = HorizontalAlignment.Stretch;
            _pane.VerticalAlignment = VerticalAlignment.Top;
            _contentGrid.Margin = new Thickness(0, 48, 0, 0);
            if (_paneGrid is not null)
            {
                _paneGrid.RowDefinitions[0].Height = new GridLength(0);
                _paneGrid.RowDefinitions[1].Height = new GridLength(0);
                _paneGrid.RowDefinitions[2].Height = new GridLength(1, GridUnitType.Star);
                _paneGrid.RowDefinitions[3].Height = new GridLength(0);
                _paneGrid.RowDefinitions[4].Height = new GridLength(0);
            }
            _menuPanel.Orientation = Orientation.Horizontal;
            if (_menuScroll is not null)
            {
                _menuScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden;
                _menuScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            }
        }
        else
        {
            _pane.Width = paneWidth;
            _pane.Height = double.NaN;
            _pane.IsVisible = paneWidth > 0;
            _pane.HorizontalAlignment = HorizontalAlignment.Left;
            _pane.VerticalAlignment = VerticalAlignment.Stretch;
            _contentGrid.Margin = new Thickness(contentMargin, 0, 0, 0);
            if (_paneGrid is not null)
            {
                _paneGrid.RowDefinitions[0].Height = GridLength.Auto;
                _paneGrid.RowDefinitions[1].Height = GridLength.Auto;
                _paneGrid.RowDefinitions[2].Height = new GridLength(1, GridUnitType.Star);
                _paneGrid.RowDefinitions[3].Height = GridLength.Auto;
                _paneGrid.RowDefinitions[4].Height = GridLength.Auto;
            }
            _menuPanel.Orientation = Orientation.Vertical;
            if (_menuScroll is not null)
            {
                _menuScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
                _menuScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            }
        }
        if (_paneGrid != null && _settingsPanel != null && _footerHost != null)
        {
            Grid.SetRow(_settingsPanel, isTop ? 2 : 5);
            Grid.SetRow(_footerHost, isTop ? 2 : 4);
            Grid.SetColumn(_settingsPanel, isTop ? 2 : 0);
            Grid.SetColumn(_footerHost, isTop ? 1 : 0);
            _settingsPanel.Orientation = _footerPanel.Orientation = isTop ? Orientation.Horizontal : Orientation.Vertical;
            _settingsPanel.IsVisible = IsSettingsVisible;
            _footerPanel.IsVisible = true;
            _footerHost.Margin = isTop ? default : new Thickness(0, 0, 0, 4);
            _paneGrid.RowDefinitions[5].Height = isTop ? new GridLength(0) : GridLength.Auto;
        }
        _smoke.IsVisible = isOverlay && IsPaneVisible;
        if (!IsPaneVisible)
        {
            _pane.IsVisible = false;
            _contentGrid.Margin = default;
        }
        _contentGrid.CornerRadius = isExpanded ? new CornerRadius(8, 0, 0, 0) : default;

        if (_toggleButton is not null)
            _toggleButton.IsVisible = IsPaneToggleButtonVisible && _pane.IsVisible && !isTop;
        if (_floatingToggleButton is not null)
            _floatingToggleButton.IsVisible = IsPaneVisible && IsPaneToggleButtonVisible && !_pane.IsVisible && mode == NavigationViewPaneDisplayMode.LeftMinimal;
        if (_backButton is not null)
        {
            _backButton.IsVisible = !isTop && IsBackButtonVisible switch
            {
                NavigationViewBackButtonVisible.Visible => true,
                NavigationViewBackButtonVisible.Auto => false,
                _ => false,
            };
            _backButton.IsEnabled = IsBackEnabled;
        }
        if (_toggleButton is not null)
        {
            var compactHeader = !isTop && _pane.IsVisible && paneWidth <= CompactPaneLength + 0.5;
            Grid.SetColumn(_toggleButton, compactHeader ? 0 : 1);
            Grid.SetRow(_toggleButton, compactHeader && _backButton?.IsVisible == true ? 1 : 0);
        }
        if (_toggleButton is not null)
            _toggleButton.Margin = new Thickness(4, 4, 4, 0);

        UpdatePaneTitle();
        UpdatePaneExtras();
        UpdatePaneHeaderFooter(isTop);
        UpdateHeader();
        UpdateContentOverlay();
        UpdateSettings();
        PseudoClasses.Set(":expanded", isExpanded);
        PseudoClasses.Set(":compact", !isExpanded && paneWidth > 0);
        PseudoClasses.Set(":minimal", mode == NavigationViewPaneDisplayMode.LeftMinimal);
        PseudoClasses.Set(":top", mode == NavigationViewPaneDisplayMode.Top);

        var compact = !isTop && paneWidth <= CompactPaneLength + 0.5;
        foreach (var item in Containers())
        {
            item.Classes.Set("top", isTop && _roots.Contains(item));
            var compactRoot = compact && _roots.Contains(item);
            item.Classes.Set("compact", compactRoot);
            if (item is NavigationViewItem nav)
            {
                nav.SetCurrentValue(NavigationViewItem.CompactPaneLengthProperty, CompactPaneLength);
                nav.SetPresentation(isTop && _roots.Contains(item), compactRoot);
            }
        }
        UpdateTopOverflow();
    }

    private static readonly Control[] EmptyItems = Array.Empty<Control>();

    private static IEnumerable<NavigationViewItemBase> EnumerateItems(IEnumerable<Control> children)
    {
        foreach (var child in children)
        {
            if (child is NavigationViewItemBase item)
                yield return item;
        }
    }

    private void UpdateHeader()
    {
        if (_header is null)
            return;
        _header.ContentTemplate = HeaderTemplate;
        _header.Content = Header;
        _header.IsVisible = AlwaysShowHeader && Header is not null;
        _header.Margin = IsExpandedPane ? new Thickness(52, 28, 24, 0) : new Thickness(56, 44, 24, 0);
    }

    private void UpdatePaneTitle()
    {
        if (_paneTitle is null)
            return;
        _paneTitle.Text = PaneTitle;
        _paneTitle.IsVisible = IsExpandedPane && !string.IsNullOrEmpty(PaneTitle);
    }

    private void UpdatePaneExtras()
    {
        if (_paneCustomContent is not null)
        {
            _paneCustomContent.Content = PaneCustomContent;
            _paneCustomContent.ContentTemplate = PaneCustomContentTemplate;
            _paneCustomContent.IsVisible = IsExpandedPane && PaneCustomContent is not null;
            foreach (var item in _paneCustomContent.GetLogicalDescendants().OfType<NavigationViewItem>())
                item.Owner = this;
        }
        if (_autoSuggestBox is not null)
        {
            _autoSuggestBox.Content = AutoSuggestBox;
            _autoSuggestBox.IsVisible = IsExpandedPane && AutoSuggestBox is not null;
        }
    }

    private void UpdatePaneHeaderFooter(bool isTop)
    {
        if (_paneHeader is not null)
        {
            _paneHeader.Content = PaneHeader;
            _paneHeader.ContentTemplate = PaneHeaderTemplate;
            _paneHeader.IsVisible = IsExpandedPane && !isTop && PaneHeader is not null;
        }
        if (_paneFooter is not null)
        {
            _paneFooter.Content = PaneFooter;
            _paneFooter.ContentTemplate = PaneFooterTemplate;
            _paneFooter.IsVisible = IsExpandedPane && !isTop && PaneFooter is not null;
        }
    }

    private void UpdateContentOverlay()
    {
        if (_overlay is { } overlay)
        {
            overlay.Content = ContentOverlay;
            overlay.IsVisible = ContentOverlay is not null;
        }
    }

    private void Rebuild()
    {
        if (_menuPanel == null || _footerPanel == null || _settingsPanel == null || _building) return;
        _building = true;
        try
        {
            RestoreOverflow();
            foreach (var old in _roots) old.Owner = null;
            _roots.Clear();
            _menuPanel.Children.Clear();
            _footerPanel.Children.Clear();
            _settingsPanel.Children.Clear();
            void Populate(System.Collections.IEnumerable source, StackPanel panel)
            {
                foreach (var data in source)
                {
                    if (data == null) continue;
                    var item = CreateContainer(data);
                    item.Classes.Set("child", false);
                    _roots.Add(item);
                    panel.Children.Add(item);
                }
            }
            Populate(MenuItemsSource ?? _menuItems, _menuPanel);
            Populate(FooterMenuItemsSource ?? _footerMenuItems, _footerPanel);

            if (IsSettingsVisible)
            {
                _settingsItem ??= new NavigationViewItem
                {
                    Content = "Settings",
                    Icon = new SymbolIcon { Symbol = Symbol.Settings, FontSize = 16 },
                    IsSettingsItem = true
                };
                _settingsItem.Owner = this;
                _roots.Add(_settingsItem);
                _settingsPanel.Children.Add(new NavigationViewItemSeparator { Margin = new Thickness(4, 0) });
                _settingsPanel.Children.Add(_settingsItem);
            }
            else _settingsItem = null;
            _restoreExpansion.RemoveWhere(item => item.Owner != this);
        }
        finally { _building = false; }
        ApplyLayout();
        ReconcileSelection();
    }

    internal NavigationViewItemBase CreateContainer(object item)
    {
        var container = item as NavigationViewItemBase ?? new NavigationViewItem
        {
            Content = item,
            ContentTemplate = MenuItemTemplateSelector?.SelectTemplate(item, this) ?? MenuItemTemplate,
            DataContext = item,
            DataItem = item
        };
        container.Owner = this;
        if (container is NavigationViewItem nav)
        {
            var style = MenuItemContainerStyleSelector?.SelectStyle(item, nav) ?? MenuItemContainerStyle;
            nav.ContainerTheme?.Dispose();
            nav.ContainerTheme = style == null ? null :
                nav.SetValue(ThemeProperty, style, global::Avalonia.Data.BindingPriority.Style);
            if (nav.MenuItemsSource != null || nav.MenuItems.Count > 0) nav.BuildChildren(false);
        }
        return container;
    }

    void IWeakEventSubscriber<NotifyCollectionChangedEventArgs>.OnEvent(object? sender, WeakEvent ev,
        NotifyCollectionChangedEventArgs e) => Rebuild();

    private void ApplySelection(bool raiseEvent)
    {
        if (_applyingSelection || _menuPanel == null) return;
        NavigationViewItem? selected;
        _applyingSelection = true;
        try
        {
            selected = ContainerFromMenuItem(SelectedItem) as NavigationViewItem;
            if (selected == null && SelectedItem != null)
                selected = Containers().OfType<NavigationViewItem>().FirstOrDefault(i => i.DataItem == null && Equals(i.Content, SelectedItem));
            if (SelectedItem == null && !raiseEvent && !_selectionApplied)
            {
                selected = Containers().OfType<NavigationViewItem>().FirstOrDefault(i => i.IsSelected);
                if (selected != null) SetCurrentValue(SelectedItemProperty, SelectionValue(selected));
            }
            _selectionApplied = selected != null;
            foreach (var item in _roots) UpdateSelectionState(item, selected);
        }
        finally { _applyingSelection = false; }
        if (!raiseEvent) return;
        RaiseEvent(new NavigationViewSelectionChangedEventArgs
        {
            RoutedEvent = SelectionChangedEvent,
            SelectedItem = selected is null ? null : SelectionValue(selected),
            SelectedItemContainer = selected,
            IsSettingsSelected = selected?.IsSettingsItem == true,
        });
        if (selected is { HasChildren: false } && DisplayMode != NavigationViewDisplayMode.Expanded)
            SetCurrentValue(IsPaneOpenProperty, false);
    }

    private static bool UpdateSelectionState(NavigationViewItemBase item, NavigationViewItem? selected)
    {
        if (item is not NavigationViewItem nav) return false;
        var childSelected = false;
        foreach (var child in nav.ChildContainers) childSelected |= UpdateSelectionState(child, selected);
        nav.IsChildSelected = childSelected;
        nav.SetCurrentValue(NavigationViewItemBase.IsSelectedProperty, ReferenceEquals(item, selected));
        return childSelected || nav.IsSelected;
    }

    internal bool IsContainerSelected(NavigationViewItem item) => item.IsSelected;

    internal void SelectFromFocus(NavigationViewItem item)
    {
        if (SelectionFollowsFocus != NavigationViewSelectionFollowsFocus.Enabled || !item.SelectsOnInvoked)
            return;
        var value = SelectionValue(item);
        if (!Equals(SelectedItem, value))
            SetCurrentValue(SelectedItemProperty, value);
    }

    internal void InvokeItem(NavigationViewItem item)
    {
        if (item.HasChildren)
        {
            if (item.IsExpanded) Collapse(item);
            else Expand(item);
        }

        if (item.SelectsOnInvoked)
        {
            var value = SelectionValue(item);
            if (!Equals(SelectedItem, value))
                SetCurrentValue(SelectedItemProperty, value);
            else
                ApplySelection(raiseEvent: false);
        }

        RaiseEvent(new NavigationViewItemInvokedEventArgs
        {
            RoutedEvent = ItemInvokedEvent,
            InvokedItem = SelectionValue(item),
            InvokedItemContainer = item,
            IsSettingsInvoked = item.IsSettingsItem,
        });
        if (!item.HasChildren && (EffectiveDisplayMode == NavigationViewPaneDisplayMode.Top || !IsPaneOpen))
        {
            foreach (var root in _roots.OfType<NavigationViewItem>().Where(i => i.IsExpanded).ToArray())
                Collapse(root);
        }
        if (!item.HasChildren && item.SelectsOnInvoked &&
            EffectiveDisplayMode is NavigationViewPaneDisplayMode.LeftCompact or NavigationViewPaneDisplayMode.LeftMinimal)
            SetCurrentValue(IsPaneOpenProperty, false);
    }

    private static object? SelectionValue(NavigationViewItem item) => item.DataItem ?? item;

    private void OnToggleClick(object? sender, RoutedEventArgs e)
    {
        SetCurrentValue(IsPaneOpenProperty, !IsPaneOpen);
    }

    private void OnBackClick(object? sender, RoutedEventArgs e)
    {
        RaiseEvent(new NavigationViewBackRequestedEventArgs { RoutedEvent = BackRequestedEvent });
    }

    private void OnSmokePressed(object? sender, PointerPressedEventArgs e)
    {
        SetCurrentValue(IsPaneOpenProperty, false);
        e.Handled = true;
    }
}
