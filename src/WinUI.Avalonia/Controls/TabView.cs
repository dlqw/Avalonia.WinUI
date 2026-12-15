using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avalonia.Layout;
using System.Windows.Input;
using Avalonia.Media;
using Avalonia.Threading;
using System;
using System.Collections;

namespace WinUI.Avalonia.Controls;

using AvaloniaScrollViewer = global::Avalonia.Controls.ScrollViewer;

public enum TabViewCloseButtonOverlayMode
{
    Auto,
    OnPointerOver,
    Always,
}

public static class TabCloseButtonOverlayMode
{
    public const TabViewCloseButtonOverlayMode Auto = TabViewCloseButtonOverlayMode.Auto;
    public const TabViewCloseButtonOverlayMode OnPointerOver = TabViewCloseButtonOverlayMode.OnPointerOver;
    public const TabViewCloseButtonOverlayMode Always = TabViewCloseButtonOverlayMode.Always;
}

public enum TabViewWidthMode
{
    Equal,
    SizeToContent,
    Compact,
}

public partial class TabView : ListBox
{
    public static readonly StyledProperty<TabViewWidthMode> TabWidthModeProperty =
        AvaloniaProperty.Register<TabView, TabViewWidthMode>(nameof(TabWidthMode), TabViewWidthMode.Equal);
    public static readonly StyledProperty<bool> IsAddTabButtonVisibleProperty =
        AvaloniaProperty.Register<TabView, bool>(nameof(IsAddTabButtonVisible), true);
    public static readonly StyledProperty<ICommand?> AddTabButtonCommandProperty =
        AvaloniaProperty.Register<TabView, ICommand?>(nameof(AddTabButtonCommand));
    public static readonly StyledProperty<object?> AddTabButtonCommandParameterProperty =
        AvaloniaProperty.Register<TabView, object?>(nameof(AddTabButtonCommandParameter));
    public static readonly StyledProperty<bool> CanReorderTabsProperty =
        AvaloniaProperty.Register<TabView, bool>(nameof(CanReorderTabs), true);

    public static readonly StyledProperty<bool> CanTearOutTabsProperty =
        AvaloniaProperty.Register<TabView, bool>(nameof(CanTearOutTabs));

    public static readonly StyledProperty<object?> TabStripHeaderProperty =
        AvaloniaProperty.Register<TabView, object?>(nameof(TabStripHeader));

    public static readonly StyledProperty<object?> TabStripFooterProperty =
        AvaloniaProperty.Register<TabView, object?>(nameof(TabStripFooter));

    public static readonly StyledProperty<TabViewCloseButtonOverlayMode> CloseButtonOverlayModeProperty =
        AvaloniaProperty.Register<TabView, TabViewCloseButtonOverlayMode>(nameof(CloseButtonOverlayMode));

    public static readonly RoutedEvent<TabViewTabCloseRequestedEventArgs> TabCloseRequestedEvent =
        RoutedEvent.Register<TabView, TabViewTabCloseRequestedEventArgs>(nameof(TabCloseRequested), RoutingStrategies.Bubble);

    public static readonly RoutedEvent<TabViewTabDroppedOutsideEventArgs> TabDroppedOutsideEvent =
        RoutedEvent.Register<TabView, TabViewTabDroppedOutsideEventArgs>(nameof(TabDroppedOutside), RoutingStrategies.Bubble);

    public TabView()
    {
        SelectionMode = SelectionMode.Single | SelectionMode.AlwaysSelected;
        ItemsPanel = new FuncTemplate<Panel?>(() => new StackPanel { Orientation = Orientation.Horizontal });
        ContainerPrepared += (_, _) => ScheduleWidthUpdate();
        AddHandler(PointerPressedEvent, OnTabPointerPressed, RoutingStrategies.Tunnel);
        AddHandler(PointerMovedEvent, OnTabPointerMoved, RoutingStrategies.Tunnel);
        AddHandler(PointerReleasedEvent, OnTabPointerReleased, RoutingStrategies.Tunnel);
        SelectionChanged += (_, _) => ApplyWidthMode();
        Items.CollectionChanged += (_, _) =>
        {
            TabItemsChanged?.Invoke(this, EventArgs.Empty);
            ScheduleWidthUpdate();
        };
    }

    private Control? _stripHeader;
    private Control? _stripFooter;
    private Button? _addButton;

    private void OnStripSizeChanged(object? sender, SizeChangedEventArgs e) => ApplyWidthMode();
    private AvaloniaScrollViewer? _stripScroll;

    public TabViewWidthMode TabWidthMode
    {
        get => GetValue(TabWidthModeProperty);
        set => SetValue(TabWidthModeProperty, value);
    }

    public bool IsAddTabButtonVisible
    {
        get => GetValue(IsAddTabButtonVisibleProperty);
        set => SetValue(IsAddTabButtonVisibleProperty, value);
    }

    public ICommand? AddTabButtonCommand
    {
        get => GetValue(AddTabButtonCommandProperty);
        set => SetValue(AddTabButtonCommandProperty, value);
    }

    public object? AddTabButtonCommandParameter
    {
        get => GetValue(AddTabButtonCommandParameterProperty);
        set => SetValue(AddTabButtonCommandParameterProperty, value);
    }

    public static readonly DirectProperty<TabView, IEnumerable?> TabItemsSourceProperty =
        AvaloniaProperty.RegisterDirect<TabView, IEnumerable?>(nameof(TabItemsSource),
            view => view.ItemsSource, (view, source) => view.ItemsSource = source);
    public static readonly DirectProperty<TabView, IDataTemplate?> TabItemTemplateProperty =
        AvaloniaProperty.RegisterDirect<TabView, IDataTemplate?>(nameof(TabItemTemplate),
            view => view.ItemTemplate, (view, template) => view.ItemTemplate = template);

    public ItemCollection TabItems => Items;

    public System.Collections.IEnumerable? TabItemsSource
    {
        get => ItemsSource;
        set => ItemsSource = value;
    }

    public IDataTemplate? TabItemTemplate
    {
        get => ItemTemplate;
        set => ItemTemplate = value;
    }

    public bool CanReorderTabs
    {
        get => GetValue(CanReorderTabsProperty);
        set => SetValue(CanReorderTabsProperty, value);
    }

    public bool CanTearOutTabs
    {
        get => GetValue(CanTearOutTabsProperty);
        set => SetValue(CanTearOutTabsProperty, value);
    }

    public object? TabStripHeader
    {
        get => GetValue(TabStripHeaderProperty);
        set => SetValue(TabStripHeaderProperty, value);
    }

    public object? TabStripFooter
    {
        get => GetValue(TabStripFooterProperty);
        set => SetValue(TabStripFooterProperty, value);
    }

    public TabViewCloseButtonOverlayMode CloseButtonOverlayMode
    {
        get => GetValue(CloseButtonOverlayModeProperty);
        set => SetValue(CloseButtonOverlayModeProperty, value);
    }

    public event EventHandler? TabItemsChanged;

    public event EventHandler<RoutedEventArgs>? AddTabButtonClick;

    public event EventHandler<TabViewTabCloseRequestedEventArgs>? TabCloseRequested
    {
        add => AddHandler(TabCloseRequestedEvent, value);
        remove => RemoveHandler(TabCloseRequestedEvent, value);
    }

    public event EventHandler<TabViewTabDroppedOutsideEventArgs>? TabDroppedOutside
    {
        add => AddHandler(TabDroppedOutsideEvent, value);
        remove => RemoveHandler(TabDroppedOutsideEvent, value);
    }

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
    {
        recycleKey = null;
        return item is not TabViewItem;
    }

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey)
    {
        var template = TabItemTemplateSelector?.SelectTemplate(item, this) ?? TabItemTemplate;
        var content = template?.Build(item);
        return content as TabViewItem ?? new TabViewItem { Header = item?.ToString(), Content = (object?)content ?? item };
    }

    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        if (ReferenceEquals(container, item)) base.PrepareContainerForItemOverride(container, item, index);
        else if (container is TabViewItem generated) generated.DataContext = item;
        if (container is TabViewItem tab)
        {
            tab.Classes.Set("compact", TabWidthMode == TabViewWidthMode.Compact);
            tab.Classes.Set("sizeToContent", TabWidthMode == TabViewWidthMode.SizeToContent);
            tab.Classes.Set("closeAlways", CloseButtonOverlayMode == TabViewCloseButtonOverlayMode.Always);
            tab.Classes.Set("closeOnPointerOver", CloseButtonOverlayMode == TabViewCloseButtonOverlayMode.OnPointerOver);
        }
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        foreach (var part in new Control?[] { _stripScroll, _stripHeader, _stripFooter, _addButton })
            if (part != null) part.SizeChanged -= OnStripSizeChanged;
        if (_addButton != null) _addButton.Click -= OnAddButtonClick;

        base.OnApplyTemplate(e);
        _stripScroll = e.NameScope.Find<AvaloniaScrollViewer>("PART_StripScroll") ??
            e.NameScope.Find<Control>("PART_ItemsPresenter")?.FindAncestorOfType<AvaloniaScrollViewer>();
        _stripHeader = e.NameScope.Find<Control>("PART_StripHeader");
        _stripFooter = e.NameScope.Find<Control>("PART_StripFooter");
        _addButton = e.NameScope.Find<Button>("PART_AddTabButton");
        foreach (var part in new Control?[] { _stripScroll, _stripHeader, _stripFooter, _addButton })
            if (part != null) part.SizeChanged += OnStripSizeChanged;
        if (_addButton != null) _addButton.Click += OnAddButtonClick;
        ScheduleWidthUpdate();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemsSourceProperty)
            RaisePropertyChanged(TabItemsSourceProperty, change.GetOldValue<IEnumerable?>(), ItemsSource);
        if (change.Property == ItemTemplateProperty)
            RaisePropertyChanged(TabItemTemplateProperty, change.GetOldValue<IDataTemplate?>(), ItemTemplate);
        if (change.Property == TabItemTemplateSelectorProperty)
            RefreshContainers();
        if (change.Property == TabStripHeaderProperty || change.Property == TabStripFooterProperty ||
            change.Property == IsAddTabButtonVisibleProperty)
            ScheduleWidthUpdate();
        if (change.Property == TabWidthModeProperty || change.Property == CloseButtonOverlayModeProperty)
            ApplyWidthMode();
    }

    private bool _updatePending;

    // The presenter processes collection changes after the selection model. Wait until
    // it has removed or reindexed containers before resolving the new content.
    private void ScheduleWidthUpdate()
    {
        if (_updatePending) return;
        _updatePending = true;
        Dispatcher.UIThread.Post(() =>
        {
            _updatePending = false;
            ApplyWidthMode();
        }, DispatcherPriority.Loaded);
    }

    private void ApplyWidthMode()
    {
        UpdateSelectedTab();
        var width = double.NaN;
        if (TabWidthMode == TabViewWidthMode.Equal && ItemCount > 0)
        {
            var available = _stripScroll?.Bounds.Width ?? Bounds.Width;
            if (available > 0)
            {
                var reserved = (_stripHeader?.DesiredSize.Width ?? 0) + (_stripFooter?.DesiredSize.Width ?? 0);
                if (IsAddTabButtonVisible) reserved += _addButton?.DesiredSize.Width ?? 0;
                width = Math.Clamp((available - reserved) / ItemCount, 100, 240);
            }
        }

        for (var i = 0; i < ItemCount; i++)
        {
            if (ContainerFromIndex(i) is not TabViewItem item)
                continue;
            if (TabWidthMode == TabViewWidthMode.Equal)
                item.Width = width;
            else
                item.ClearValue(WidthProperty);
            item.Classes.Set("compact", TabWidthMode == TabViewWidthMode.Compact && !item.IsSelected);
            item.Classes.Set("sizeToContent", TabWidthMode == TabViewWidthMode.SizeToContent);
            item.Classes.Set("closeAlways", CloseButtonOverlayMode == TabViewCloseButtonOverlayMode.Always);
            item.Classes.Set("closeOnPointerOver", CloseButtonOverlayMode == TabViewCloseButtonOverlayMode.OnPointerOver);
        }
    }

    private void OnAddButtonClick(object? sender, RoutedEventArgs e)
    {
        if (AddTabButtonCommand is { } command && command.CanExecute(AddTabButtonCommandParameter))
            command.Execute(AddTabButtonCommandParameter);
        AddTabButtonClick?.Invoke(this, e);
    }

    internal void CloseTab(TabViewItem tab)
    {
        if (!tab.IsClosable || tab.IsClosing || tab.ParentTabView != this) return;
        tab.IsClosing = true;
        try
        {
            var args = new TabViewTabCloseRequestedEventArgs(tab) { RoutedEvent = TabCloseRequestedEvent };
            RaiseEvent(args);
            tab.NotifyCloseRequested(args);
        }
        finally { tab.IsClosing = false; }
    }

    public void RemoveTab(TabViewItem tab)
    {
        var index = IndexFromContainer(tab);
        if (index < 0 || MutableItems is not { } items) return;
        items.RemoveAt(index);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!e.Handled && e.Key == Key.Escape && _pressedTab != null)
        {
            CancelDrag();
            e.Handled = true;
        }
        if (!e.Handled && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            if (e.Key is Key.W or Key.F4 && SelectedTab is { IsClosable: true } tab)
            {
                CloseTab(tab);
                e.Handled = true;
            }
            else if (e.Key == Key.T && IsAddTabButtonVisible)
            {
                OnAddButtonClick(this, new RoutedEventArgs());
                e.Handled = true;
            }
            else if (ItemCount > 0 && (e.Key == Key.Tab || e.Key is >= Key.D1 and <= Key.D9))
            {
                var delta = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? -1 : 1;
                var index = e.Key == Key.Tab ? (SelectedIndex + ItemCount + delta) % ItemCount :
                    e.Key == Key.D9 ? ItemCount - 1 : e.Key - Key.D1;
                if ((uint)index < (uint)ItemCount)
                {
                    SetCurrentValue(SelectedIndexProperty, index);
                    SelectedTab?.Focus(NavigationMethod.Tab);
                    e.Handled = true;
                }
            }
        }
        if (!e.Handled) base.OnKeyDown(e);
    }
}

public class TabViewItem : ListBoxItem
{
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<TabViewItem, object?>(nameof(Header));
    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<TabViewItem, IDataTemplate?>(nameof(HeaderTemplate));
    public static readonly StyledProperty<IconSource?> IconSourceProperty =
        AvaloniaProperty.Register<TabViewItem, IconSource?>(nameof(IconSource));
    public static readonly StyledProperty<bool> IsClosableProperty =
        AvaloniaProperty.Register<TabViewItem, bool>(nameof(IsClosable), true);

    public static readonly DirectProperty<TabViewItem, AvaloniaList<KeyboardAccelerator>> KeyboardAcceleratorsProperty =
        AvaloniaProperty.RegisterDirect<TabViewItem, AvaloniaList<KeyboardAccelerator>>(
            nameof(KeyboardAccelerators), owner => owner._keyboardAccelerators);

    private readonly AvaloniaList<KeyboardAccelerator> _keyboardAccelerators = new();
    private Button? _closeButton;

    public static readonly DirectProperty<TabViewItem, TabViewItemTemplateSettings> TabViewTemplateSettingsProperty =
        AvaloniaProperty.RegisterDirect<TabViewItem, TabViewItemTemplateSettings>(
            nameof(TabViewTemplateSettings), item => item.TabViewTemplateSettings);
    public TabViewItemTemplateSettings TabViewTemplateSettings { get; } = new();

    public event EventHandler<TabViewTabCloseRequestedEventArgs>? CloseRequested;
    internal void NotifyCloseRequested(TabViewTabCloseRequestedEventArgs args) => CloseRequested?.Invoke(this, args);

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        var width = e.NewSize.Width;
        var height = e.NewSize.Height;
        var r = Math.Min(6, Math.Min(width / 2, height));
        var outline = new StreamGeometry();
        using (var context = outline.Open())
        {
            context.BeginFigure(new Point(0, height), true);
            context.LineTo(new Point(0, r));
            context.QuadraticBezierTo(default, new Point(r, 0));
            context.LineTo(new Point(width - r, 0));
            context.QuadraticBezierTo(new Point(width, 0), new Point(width, r));
            context.LineTo(new Point(width, height));
            context.EndFigure(true);
        }
        TabViewTemplateSettings.TabGeometry = outline;
    }

    public TabViewItem()
    {
        KeyboardAcceleratorHost.Attach(this, _keyboardAccelerators, () => RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));
    }

    public AvaloniaList<KeyboardAccelerator> KeyboardAccelerators => _keyboardAccelerators;

    internal bool IsClosing { get; set; }

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public IDataTemplate? HeaderTemplate
    {
        get => GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    public IconSource? IconSource
    {
        get => GetValue(IconSourceProperty);
        set => SetValue(IconSourceProperty, value);
    }

    public TabView? ParentTabView => ItemsControl.ItemsControlFromItemContainer(this) as TabView;

    public bool IsClosable
    {
        get => GetValue(IsClosableProperty);
        set => SetValue(IsClosableProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_closeButton is not null)
            _closeButton.Click -= OnCloseClick;
        base.OnApplyTemplate(e);
        _closeButton = e.NameScope.Find<Button>("PART_CloseButton");
        if (_closeButton is not null)
            _closeButton.Click += OnCloseClick;
        PseudoClasses.Set(":closable", IsClosable);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IconSourceProperty) TabViewTemplateSettings.IconElement = IconSource?.CreateIconElement();
        if (change.Property == IsClosableProperty)
            PseudoClasses.Set(":closable", IsClosable);
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        if (ItemsControl.ItemsControlFromItemContainer(this) is TabView tabView)
            tabView.CloseTab(this);
        e.Handled = true;
    }
}
