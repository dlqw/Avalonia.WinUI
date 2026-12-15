using System.Collections;
using System.Collections.Specialized;
using Avalonia.Utilities;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public class NavigationViewItem : NavigationViewItemBase, IWeakEventSubscriber<NotifyCollectionChangedEventArgs>
{
    public static readonly StyledProperty<IconElement?> IconProperty =
        AvaloniaProperty.Register<NavigationViewItem, IconElement?>(nameof(Icon));
    public static readonly StyledProperty<bool> IsExpandedProperty =
        AvaloniaProperty.Register<NavigationViewItem, bool>(nameof(IsExpanded));
    public static readonly StyledProperty<IEnumerable?> MenuItemsSourceProperty =
        AvaloniaProperty.Register<NavigationViewItem, IEnumerable?>(nameof(MenuItemsSource));
    public static readonly StyledProperty<double> CompactPaneLengthProperty =
        AvaloniaProperty.Register<NavigationViewItem, double>(nameof(CompactPaneLength), 48d);
    public static readonly StyledProperty<bool> HasUnrealizedChildrenProperty =
        AvaloniaProperty.Register<NavigationViewItem, bool>(nameof(HasUnrealizedChildren));
    public static readonly DirectProperty<NavigationViewItem, bool> IsChildSelectedProperty =
        AvaloniaProperty.RegisterDirect<NavigationViewItem, bool>(nameof(IsChildSelected), item => item.IsChildSelected);
    public static readonly StyledProperty<bool> SelectsOnInvokedProperty =
        AvaloniaProperty.Register<NavigationViewItem, bool>(nameof(SelectsOnInvoked), true);
    public static readonly StyledProperty<object?> InfoBadgeProperty =
        AvaloniaProperty.Register<NavigationViewItem, object?>(nameof(InfoBadge));

    private readonly AvaloniaList<object> _menuItems = new();
    private readonly List<NavigationViewItemBase> _children = new();
    private bool _childSelected;
    private Border? _row;
    internal bool HasChildren => HasUnrealizedChildren || _children.Count > 0;
    private FontIcon? _chevron;
    private StackPanel? _childrenPanel;
    private bool _pressed;
    private StackPanel? _popupPanel;
    private Popup? _popup;
    private bool _inPopup;
    private bool _top;
    private bool _compact;

    internal void SetPresentation(bool top, bool compact)
    {
        if (_top == top && _compact == compact) return;
        _top = top;
        _compact = compact;
        UpdateState();
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        if (_inPopup && IsExpanded) SetCurrentValue(IsExpandedProperty, false);
    }

    private void ArrangeChildren()
    {
        if (_childrenPanel == null) return;
        var popup = (_top || _compact) && _popup != null && _popupPanel != null;
        if (popup != _inPopup)
        {
            _inPopup = popup;
            _childrenPanel.Children.Clear();
            _popupPanel?.Children.Clear();
            foreach (var child in _children)
                (popup ? _popupPanel! : _childrenPanel).Children.Add(child);
        }

        var show = IsExpanded && _children.Count != 0;
        _childrenPanel.IsVisible = !_inPopup && show;
        if (_popup == null) return;
        _popup.PlacementTarget = _row;
        _popup.Placement = _top ? PlacementMode.BottomEdgeAlignedLeft : PlacementMode.RightEdgeAlignedTop;
        _popup.IsOpen = _inPopup && show && IsEffectivelyVisible;
    }

    private void OnPopupKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.Key != Key.Escape) return;
        SetCurrentValue(IsExpandedProperty, false);
        Focus(NavigationMethod.Tab);
        args.Handled = true;
    }


    public NavigationViewItem()
    {
        _menuItems.CollectionChanged += OnChildrenChanged;
        GotFocus += (_, e) =>
        {
            if (e.Source == this && e.NavigationMethod != NavigationMethod.Pointer) Owner?.SelectFromFocus(this);
        };
        PointerPressed += OnPointerPressed;
        PointerReleased += OnPointerReleased;
        KeyDown += OnKeyDown;
        AddHandler(PointerCaptureLostEvent, OnPointerCaptureLost);
    }

    public AvaloniaList<object> MenuItems => _menuItems;
    public IReadOnlyList<NavigationViewItemBase> ChildContainers => _children;
    internal object? DataItem { get; init; }
    internal IDisposable? ContainerTheme { get; set; }
    internal bool IsSettingsItem { get; init; }

    public IconElement? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public bool IsExpanded
    {
        get => GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    public bool IsChildSelected
    {
        get => _childSelected;
        internal set
        {
            SetAndRaise(IsChildSelectedProperty, ref _childSelected, value);
            PseudoClasses.Set(":childselected", value);
        }
    }

    public double CompactPaneLength
    {
        get => GetValue(CompactPaneLengthProperty);
        set => SetValue(CompactPaneLengthProperty, value);
    }

    public bool HasUnrealizedChildren
    {
        get => GetValue(HasUnrealizedChildrenProperty);
        set => SetValue(HasUnrealizedChildrenProperty, value);
    }

    public IEnumerable? MenuItemsSource
    {
        get => GetValue(MenuItemsSourceProperty);
        set => SetValue(MenuItemsSourceProperty, value);
    }

    public bool SelectsOnInvoked
    {
        get => GetValue(SelectsOnInvokedProperty);
        set => SetValue(SelectsOnInvokedProperty, value);
    }

    public object? InfoBadge
    {
        get => GetValue(InfoBadgeProperty);
        set => SetValue(InfoBadgeProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_row != null)
        {
            _row.PointerEntered -= OnRowPointer;
            _row.PointerExited -= OnRowPointer;
        }
        _childrenPanel?.Children.Clear();
        _popupPanel?.Children.Clear();
        if (_popup != null)
        {
            _popup.Closed -= OnPopupClosed;
            _popup.Close();
        }
        _inPopup = false;
        if (_popupPanel != null) _popupPanel.KeyDown -= OnPopupKeyDown;
        base.OnApplyTemplate(e);
        _popup = e.NameScope.Find<Popup>("PART_ChildrenPopup");
        _popupPanel = e.NameScope.Find<StackPanel>("PART_PopupPanel");
        if (_popupPanel != null) _popupPanel.KeyDown += OnPopupKeyDown;
        if (_popup != null) _popup.Closed += OnPopupClosed;
        _row = e.NameScope.Find<Border>("PART_Root");
        if (_row != null)
        {
            _row.PointerEntered += OnRowPointer;
            _row.PointerExited += OnRowPointer;
        }
        _chevron = e.NameScope.Find<FontIcon>("PART_Chevron");
        _childrenPanel = e.NameScope.Find<StackPanel>("PART_ChildrenPanel");
        if (_childrenPanel != null)
            foreach (var item in _children) _childrenPanel.Children.Add(item);
        UpdateIconState();
        UpdateState();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IconProperty) UpdateIconState();
        else if (change.Property == MenuItemsSourceProperty)
        {
            if (change.OldValue is INotifyCollectionChanged previous)
                WeakEvents.CollectionChanged.Unsubscribe(previous, this);
            if (change.NewValue is INotifyCollectionChanged current)
                WeakEvents.CollectionChanged.Subscribe(current, this);
            BuildChildren();
        }
        else if (change.Property == IsSelectedProperty)
        {
            UpdateState();
            Owner?.OnContainerSelection(this);
        }
        else if (change.Property == IsExpandedProperty)
        {
            Owner?.OnExpansionChanged(this);
            UpdateState();
        }
        else if (change.Property == HasUnrealizedChildrenProperty || change.Property == IsEnabledProperty)
            UpdateState();
    }

    private void OnChildrenChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (MenuItemsSource == null) BuildChildren();
    }

    void IWeakEventSubscriber<NotifyCollectionChangedEventArgs>.OnEvent(object? sender, WeakEvent ev,
        NotifyCollectionChangedEventArgs e) => BuildChildren();

    private void OnRowPointer(object? sender, PointerEventArgs e) => UpdateIconState();

    private void UpdateIconState()
    {
        if (Icon is AnimatedIcon animated)
            animated.SetCurrentValue(AnimatedIcon.StateProperty,
                _pressed ? "Pressed" : _row?.IsPointerOver == true ? "PointerOver" : "Normal");
    }

    private void UpdateState()
    {
        PseudoClasses.Set(":selected", IsSelected);
        PseudoClasses.Set(":expanded", IsExpanded);
        if (_chevron is not null)
        {
            _chevron.IsVisible = HasChildren && !_compact;
            _chevron.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
            _chevron.RenderTransform = new RotateTransform(IsExpanded ? 90 : 0);
        }
        ArrangeChildren();
    }

    internal void BuildChildren(bool notify = true)
    {
        _childrenPanel?.Children.Clear();
        _popupPanel?.Children.Clear();
        foreach (var old in _children) old.Owner = null;
        _children.Clear();
        foreach (var item in MenuItemsSource ?? MenuItems)
        {
            if (item == null) continue;
            var container = Owner?.CreateContainer(item) ?? item as NavigationViewItemBase
                ?? new NavigationViewItem { Content = item, DataItem = item };
            container.Classes.Set("child", true);
            _children.Add(container);
            (_inPopup ? _popupPanel : _childrenPanel)?.Children.Add(container);
        }
        UpdateState();
        if (notify) Owner?.OnChildrenRebuilt();
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || !IsEffectivelyEnabled)
            return;
        Focus();
        _pressed = true;
        UpdateIconState();
        PseudoClasses.Set(":pressed", true);
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_pressed)
            return;
        _pressed = false;
        UpdateIconState();
        PseudoClasses.Set(":pressed", false);
        e.Pointer.Capture(null);
        if (_row != null && new Rect(_row.Bounds.Size).Contains(e.GetPosition(_row)))
        {
            Owner?.InvokeItem(this);
            e.Handled = true;
        }
    }

    private void OnPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        _pressed = false;
        UpdateIconState();
        PseudoClasses.Set(":pressed", false);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Source != this) return;
        if (e.Key is Key.Enter or Key.Space)
        {
            Owner?.InvokeItem(this);
            e.Handled = true;
        }
        else if (e.Key == Key.Right && HasChildren)
        {
            SetCurrentValue(IsExpandedProperty, true);
            e.Handled = true;
        }
        else if (e.Key == Key.Left && HasChildren)
        {
            SetCurrentValue(IsExpandedProperty, false);
            e.Handled = true;
        }
    }
}

public class NavigationViewItemHeader : NavigationViewItemBase;

public class NavigationViewItemSeparator : NavigationViewItemBase;
