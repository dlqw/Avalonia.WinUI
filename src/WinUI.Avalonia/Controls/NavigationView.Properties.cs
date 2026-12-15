using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Styling;

namespace WinUI.Avalonia.Controls;

public enum NavigationViewDisplayMode { Minimal, Compact, Expanded }
public enum NavigationViewOverflowLabelMode { MoreLabel, NoLabel }
public enum NavigationViewShoulderNavigationEnabled { WhenSelectionFollowsFocus, Always, Never }

public class StyleSelector
{
    public ControlTheme? SelectStyle(object item, Control container) => SelectStyleCore(item, container);
    protected virtual ControlTheme? SelectStyleCore(object item, Control container) => null;
}

public sealed class NavigationViewDisplayModeChangedEventArgs(NavigationViewDisplayMode displayMode) : EventArgs
{
    public NavigationViewDisplayMode DisplayMode { get; } = displayMode;
}

public sealed class NavigationViewPaneClosingEventArgs : EventArgs
{
    public bool Cancel { get; set; }
}

public sealed class NavigationViewItemExpandingEventArgs(NavigationViewItem item) : EventArgs
{
    public NavigationViewItemBase ExpandingItemContainer { get; } = item;
    public object ExpandingItem { get; } = item.DataItem ?? item;
}

public sealed class NavigationViewItemCollapsedEventArgs(NavigationViewItem item) : EventArgs
{
    public NavigationViewItemBase CollapsedItemContainer { get; } = item;
    public object CollapsedItem { get; } = item.DataItem ?? item;
}

public sealed class NavigationViewTemplateSettings : AvaloniaObject
{
    public static readonly DirectProperty<NavigationViewTemplateSettings, double> TopPaddingProperty =
        AvaloniaProperty.RegisterDirect<NavigationViewTemplateSettings, double>(nameof(TopPadding), s => s.TopPadding);

    private double _topPadding;
    public double TopPadding
    {
        get => _topPadding;
        internal set => SetAndRaise(TopPaddingProperty, ref _topPadding, value);
    }

    public static readonly DirectProperty<NavigationViewTemplateSettings, Visibility> OverflowButtonVisibilityProperty =
        AvaloniaProperty.RegisterDirect<NavigationViewTemplateSettings, Visibility>(nameof(OverflowButtonVisibility), s => s.OverflowButtonVisibility);

    private Visibility _overflowButtonVisibility;
    public Visibility OverflowButtonVisibility
    {
        get => _overflowButtonVisibility;
        internal set => SetAndRaise(OverflowButtonVisibilityProperty, ref _overflowButtonVisibility, value);
    }

    public static readonly DirectProperty<NavigationViewTemplateSettings, Visibility> PaneToggleButtonVisibilityProperty =
        AvaloniaProperty.RegisterDirect<NavigationViewTemplateSettings, Visibility>(nameof(PaneToggleButtonVisibility), s => s.PaneToggleButtonVisibility);

    private Visibility _paneToggleButtonVisibility;
    public Visibility PaneToggleButtonVisibility
    {
        get => _paneToggleButtonVisibility;
        internal set => SetAndRaise(PaneToggleButtonVisibilityProperty, ref _paneToggleButtonVisibility, value);
    }

    public static readonly DirectProperty<NavigationViewTemplateSettings, Visibility> BackButtonVisibilityProperty =
        AvaloniaProperty.RegisterDirect<NavigationViewTemplateSettings, Visibility>(nameof(BackButtonVisibility), s => s.BackButtonVisibility);

    private Visibility _backButtonVisibility;
    public Visibility BackButtonVisibility
    {
        get => _backButtonVisibility;
        internal set => SetAndRaise(BackButtonVisibilityProperty, ref _backButtonVisibility, value);
    }

    public static readonly DirectProperty<NavigationViewTemplateSettings, Visibility> TopPaneVisibilityProperty =
        AvaloniaProperty.RegisterDirect<NavigationViewTemplateSettings, Visibility>(nameof(TopPaneVisibility), s => s.TopPaneVisibility);

    private Visibility _topPaneVisibility;
    public Visibility TopPaneVisibility
    {
        get => _topPaneVisibility;
        internal set => SetAndRaise(TopPaneVisibilityProperty, ref _topPaneVisibility, value);
    }

    public static readonly DirectProperty<NavigationViewTemplateSettings, Visibility> LeftPaneVisibilityProperty =
        AvaloniaProperty.RegisterDirect<NavigationViewTemplateSettings, Visibility>(nameof(LeftPaneVisibility), s => s.LeftPaneVisibility);

    private Visibility _leftPaneVisibility;
    public Visibility LeftPaneVisibility
    {
        get => _leftPaneVisibility;
        internal set => SetAndRaise(LeftPaneVisibilityProperty, ref _leftPaneVisibility, value);
    }

    public static readonly DirectProperty<NavigationViewTemplateSettings, bool> SingleSelectionFollowsFocusProperty =
        AvaloniaProperty.RegisterDirect<NavigationViewTemplateSettings, bool>(nameof(SingleSelectionFollowsFocus), s => s.SingleSelectionFollowsFocus);

    private bool _singleSelectionFollowsFocus;
    public bool SingleSelectionFollowsFocus
    {
        get => _singleSelectionFollowsFocus;
        internal set => SetAndRaise(SingleSelectionFollowsFocusProperty, ref _singleSelectionFollowsFocus, value);
    }

    public static readonly DirectProperty<NavigationViewTemplateSettings, double> PaneToggleButtonWidthProperty =
        AvaloniaProperty.RegisterDirect<NavigationViewTemplateSettings, double>(nameof(PaneToggleButtonWidth), s => s.PaneToggleButtonWidth);

    private double _paneToggleButtonWidth;
    public double PaneToggleButtonWidth
    {
        get => _paneToggleButtonWidth;
        internal set => SetAndRaise(PaneToggleButtonWidthProperty, ref _paneToggleButtonWidth, value);
    }

    public static readonly DirectProperty<NavigationViewTemplateSettings, double> SmallerPaneToggleButtonWidthProperty =
        AvaloniaProperty.RegisterDirect<NavigationViewTemplateSettings, double>(nameof(SmallerPaneToggleButtonWidth), s => s.SmallerPaneToggleButtonWidth);

    private double _smallerPaneToggleButtonWidth;
    public double SmallerPaneToggleButtonWidth
    {
        get => _smallerPaneToggleButtonWidth;
        internal set => SetAndRaise(SmallerPaneToggleButtonWidthProperty, ref _smallerPaneToggleButtonWidth, value);
    }

    public static readonly DirectProperty<NavigationViewTemplateSettings, double> OpenPaneLengthProperty =
        AvaloniaProperty.RegisterDirect<NavigationViewTemplateSettings, double>(nameof(OpenPaneLength), s => s.OpenPaneLength);

    private double _openPaneLength;
    public double OpenPaneLength
    {
        get => _openPaneLength;
        internal set => SetAndRaise(OpenPaneLengthProperty, ref _openPaneLength, value);
    }
}

public partial class NavigationView
{
    public event EventHandler<NavigationViewDisplayModeChangedEventArgs>? DisplayModeChanged;
    public event EventHandler<NavigationViewPaneClosingEventArgs>? PaneClosing;
    public event EventHandler? PaneOpening;
    public event EventHandler<NavigationViewItemExpandingEventArgs>? Expanding;
    public event EventHandler<NavigationViewItemCollapsedEventArgs>? Collapsed;

    public static readonly DirectProperty<NavigationView, NavigationViewTemplateSettings> TemplateSettingsProperty =
        AvaloniaProperty.RegisterDirect<NavigationView, NavigationViewTemplateSettings>(nameof(TemplateSettings), s => s.TemplateSettings);

    public NavigationViewTemplateSettings TemplateSettings { get; } = new();

    public static readonly DirectProperty<NavigationView, NavigationViewDisplayMode> DisplayModeProperty =
        AvaloniaProperty.RegisterDirect<NavigationView, NavigationViewDisplayMode>(nameof(DisplayMode), s => s.DisplayMode);

    private NavigationViewDisplayMode _displayMode;
    public NavigationViewDisplayMode DisplayMode
    {
        get => _displayMode;
        internal set => SetAndRaise(DisplayModeProperty, ref _displayMode, value);
    }

    public static readonly StyledProperty<bool> IsPaneVisibleProperty =
        AvaloniaProperty.Register<NavigationView, bool>(nameof(IsPaneVisible), true);

    public bool IsPaneVisible
    {
        get => GetValue(IsPaneVisibleProperty);
        set => SetValue(IsPaneVisibleProperty, value);
    }

    public static readonly StyledProperty<bool> IsTitleBarAutoPaddingEnabledProperty =
        AvaloniaProperty.Register<NavigationView, bool>(nameof(IsTitleBarAutoPaddingEnabled), true);

    public bool IsTitleBarAutoPaddingEnabled
    {
        get => GetValue(IsTitleBarAutoPaddingEnabledProperty);
        set => SetValue(IsTitleBarAutoPaddingEnabledProperty, value);
    }

    public static readonly StyledProperty<IEnumerable?> FooterMenuItemsSourceProperty =
        AvaloniaProperty.Register<NavigationView, IEnumerable?>(nameof(FooterMenuItemsSource));

    public IEnumerable? FooterMenuItemsSource
    {
        get => GetValue(FooterMenuItemsSourceProperty);
        set => SetValue(FooterMenuItemsSourceProperty, value);
    }

    public static readonly StyledProperty<ControlTheme?> MenuItemContainerStyleProperty =
        AvaloniaProperty.Register<NavigationView, ControlTheme?>(nameof(MenuItemContainerStyle));

    public ControlTheme? MenuItemContainerStyle
    {
        get => GetValue(MenuItemContainerStyleProperty);
        set => SetValue(MenuItemContainerStyleProperty, value);
    }

    public static readonly StyledProperty<StyleSelector?> MenuItemContainerStyleSelectorProperty =
        AvaloniaProperty.Register<NavigationView, StyleSelector?>(nameof(MenuItemContainerStyleSelector));

    public StyleSelector? MenuItemContainerStyleSelector
    {
        get => GetValue(MenuItemContainerStyleSelectorProperty);
        set => SetValue(MenuItemContainerStyleSelectorProperty, value);
    }

    public static readonly StyledProperty<ControlTheme?> PaneToggleButtonStyleProperty =
        AvaloniaProperty.Register<NavigationView, ControlTheme?>(nameof(PaneToggleButtonStyle));

    public ControlTheme? PaneToggleButtonStyle
    {
        get => GetValue(PaneToggleButtonStyleProperty);
        set => SetValue(PaneToggleButtonStyleProperty, value);
    }

    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<NavigationView, IDataTemplate?>(nameof(HeaderTemplate));

    public IDataTemplate? HeaderTemplate
    {
        get => GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    public static readonly StyledProperty<NavigationViewOverflowLabelMode> OverflowLabelModeProperty =
        AvaloniaProperty.Register<NavigationView, NavigationViewOverflowLabelMode>(nameof(OverflowLabelMode));

    public NavigationViewOverflowLabelMode OverflowLabelMode
    {
        get => GetValue(OverflowLabelModeProperty);
        set => SetValue(OverflowLabelModeProperty, value);
    }

    public static readonly StyledProperty<NavigationViewShoulderNavigationEnabled> ShoulderNavigationEnabledProperty =
        AvaloniaProperty.Register<NavigationView, NavigationViewShoulderNavigationEnabled>(nameof(ShoulderNavigationEnabled));

    public NavigationViewShoulderNavigationEnabled ShoulderNavigationEnabled
    {
        get => GetValue(ShoulderNavigationEnabledProperty);
        set => SetValue(ShoulderNavigationEnabledProperty, value);
    }
}
