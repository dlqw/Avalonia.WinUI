using Avalonia;
using Avalonia.Collections;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.VisualTree;
using System.Collections.Specialized;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;

namespace WinUI.Avalonia.Controls;

public abstract class MenuFlyoutItemBase : MenuItem { }

public class MenuFlyoutItem : MenuFlyoutItemBase
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<MenuFlyoutItem, string?>(nameof(Text));

    public static readonly StyledProperty<string?> KeyboardAcceleratorTextOverrideProperty =
        AvaloniaProperty.Register<MenuFlyoutItem, string?>(nameof(KeyboardAcceleratorTextOverride));

    public new static readonly StyledProperty<IconElement?> IconProperty =
        AvaloniaProperty.Register<MenuFlyoutItem, IconElement?>(nameof(Icon));

    public static readonly DirectProperty<MenuFlyoutItem, AvaloniaList<KeyboardAccelerator>> KeyboardAcceleratorsProperty =
        AvaloniaProperty.RegisterDirect<MenuFlyoutItem, AvaloniaList<KeyboardAccelerator>>(
            nameof(KeyboardAccelerators), owner => owner._keyboardAccelerators);

    private readonly AvaloniaList<KeyboardAccelerator> _keyboardAccelerators = new();

    public static readonly DirectProperty<MenuFlyoutItem, string?> AcceleratorTextProperty =
        AvaloniaProperty.RegisterDirect<MenuFlyoutItem, string?>(nameof(AcceleratorText), x => x.AcceleratorText);

    private readonly HashSet<KeyboardAccelerator> _subscriptions = [];
    private string? _acceleratorText;
    private Control? _shortcut;
    private Popup? _popup;
    public string? AcceleratorText => _acceleratorText;
    public Primitives.MenuFlyoutItemTemplateSettings TemplateSettings { get; } = new();

    public MenuFlyoutItem()
    {
        _keyboardAccelerators.CollectionChanged += OnKeyboardAcceleratorsChanged;
    }

    public AvaloniaList<KeyboardAccelerator> KeyboardAccelerators => _keyboardAccelerators;

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string? KeyboardAcceleratorTextOverride
    {
        get => GetValue(KeyboardAcceleratorTextOverrideProperty);
        set => SetValue(KeyboardAcceleratorTextOverrideProperty, value);
    }

    public new IconElement? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TextProperty)
            SetCurrentValue(HeaderProperty, Text);
        else if (change.Property == IconProperty)
            SetCurrentValue(MenuItem.IconProperty, Icon);
        else if (change.Property == KeyboardAcceleratorTextOverrideProperty || change.Property == InputGestureProperty)
        {
            var text = KeyboardAcceleratorTextOverride ?? InputGesture?.ToString();
            SetAndRaise(AcceleratorTextProperty, ref _acceleratorText, text);
            PseudoClasses.Set(":shortcut", !string.IsNullOrWhiteSpace(text));
        }
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _shortcut = e.NameScope.Find<Control>("PART_Accelerator");
        _popup = e.NameScope.Find<Popup>("PART_Popup");
        ConfigureSubmenu();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ConfigureSubmenu();
    }

    private void ConfigureSubmenu()
    {
        // The same row may be reused by a presenter in a native popup or a root overlay.
        if (_popup != null)
            _popup.ShouldUseOverlayLayer = TopLevel.GetTopLevel(this) is not PopupRoot &&
                this.FindLogicalAncestorOfType<MenuFlyoutPresenter>() != null;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var result = base.ArrangeOverride(finalSize);
        TemplateSettings.KeyboardAcceleratorTextMinWidth = _shortcut?.Bounds.Width ?? 0;
        return result;
    }

    private void OnKeyboardAcceleratorsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var previous in _subscriptions) previous.PropertyChanged -= OnShortcutChanged;
        _subscriptions.Clear();
        foreach (var shortcut in _keyboardAccelerators)
            if (_subscriptions.Add(shortcut)) shortcut.PropertyChanged += OnShortcutChanged;
        UpdateGesture();
    }

    private void OnShortcutChanged(object? sender, AvaloniaPropertyChangedEventArgs e) => UpdateGesture();

    private void UpdateGesture() => SetCurrentValue(InputGestureProperty,
        _keyboardAccelerators.FirstOrDefault(k => k.IsEnabled && k.Key != Key.None)?.ToGesture());
}

public class ToggleMenuFlyoutItem : MenuFlyoutItem
{
    public ToggleMenuFlyoutItem()
    {
        ToggleType = MenuItemToggleType.CheckBox;
    }
}

public class RadioMenuFlyoutItem : MenuFlyoutItem
{
    public static readonly AttachedProperty<bool> AreCheckStatesEnabledProperty =
        AvaloniaProperty.RegisterAttached<RadioMenuFlyoutItem, MenuFlyoutSubItem, bool>("AreCheckStatesEnabled");

    public static bool GetAreCheckStatesEnabled(MenuFlyoutSubItem item) => item.GetValue(AreCheckStatesEnabledProperty);
    public static void SetAreCheckStatesEnabled(MenuFlyoutSubItem item, bool value) =>
        item.SetValue(AreCheckStatesEnabledProperty, value);

    public RadioMenuFlyoutItem()
    {
        ToggleType = MenuItemToggleType.Radio;
    }
}

public class MenuFlyoutSubItem : MenuFlyoutItem
{
    private readonly HashSet<RadioMenuFlyoutItem> _observed = [];

    public MenuFlyoutSubItem() => Items.CollectionChanged += (_, _) => UpdateIndicators();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == RadioMenuFlyoutItem.AreCheckStatesEnabledProperty) UpdateIndicators();
    }

    private void UpdateIndicators()
    {
        foreach (var item in _observed) item.PropertyChanged -= OnRadioChanged;
        _observed.Clear();
        var enabled = RadioMenuFlyoutItem.GetAreCheckStatesEnabled(this);
        if (enabled)
            foreach (var item in Items.OfType<RadioMenuFlyoutItem>())
                if (_observed.Add(item)) item.PropertyChanged += OnRadioChanged;
        PseudoClasses.Set(":checkable-submenu", enabled);
        UpdateChecked();
    }

    private void OnRadioChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == IsCheckedProperty) UpdateChecked();
    }

    private void UpdateChecked() => PseudoClasses.Set(":checked-submenu", _observed.Any(i => i.IsChecked));
}

public class SplitMenuFlyoutItem : MenuFlyoutItem
{
    public static readonly StyledProperty<ControlTheme?> SubMenuItemStyleProperty =
        ItemContainerThemeProperty.AddOwner<SplitMenuFlyoutItem>();
    public static readonly StyledProperty<ControlTheme?> SubMenuPresenterStyleProperty =
        AvaloniaProperty.Register<SplitMenuFlyoutItem, ControlTheme?>(nameof(SubMenuPresenterStyle));

    public ControlTheme? SubMenuItemStyle
    {
        get => ItemContainerTheme;
        set => ItemContainerTheme = value;
    }

    public ControlTheme? SubMenuPresenterStyle
    {
        get => GetValue(SubMenuPresenterStyleProperty);
        set => SetValue(SubMenuPresenterStyleProperty, value);
    }

    public SplitMenuFlyoutItem() => PseudoClasses.Set(":split", true);

    private Button? _primary, _secondary;
    private Border? _subMenu;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_primary != null) _primary.Click -= PrimaryClick;
        if (_secondary != null) _secondary.Click -= SecondaryClick;
        _primary = e.NameScope.Find<Button>("PART_PrimaryButton");
        _secondary = e.NameScope.Find<Button>("PART_SecondaryButton");
        _subMenu = e.NameScope.Find<Border>("PART_SubMenu");
        if (_primary != null) _primary.Click += PrimaryClick;
        if (_secondary != null) _secondary.Click += SecondaryClick;
        if (_subMenu != null) _subMenu.Theme = SubMenuPresenterStyle;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SubMenuPresenterStyleProperty && _subMenu != null)
            _subMenu.Theme = SubMenuPresenterStyle;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!e.Handled && e.Key is Key.Enter or Key.Space && ReferenceEquals(e.Source, this))
            PrimaryClick(this, e);
        else base.OnKeyDown(e);
    }

    private void PrimaryClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        var owner = this.FindLogicalAncestorOfType<MenuBase>();
        RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        if (!StaysOpenOnClick) owner?.Close();
    }

    private void SecondaryClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (Flyout != null) Flyout.ShowAt(this);
        else if (ItemCount > 0) SetCurrentValue(IsSubMenuOpenProperty, true);
    }

    public static readonly StyledProperty<FlyoutBase?> FlyoutProperty =
        AvaloniaProperty.Register<SplitMenuFlyoutItem, FlyoutBase?>(nameof(Flyout));

    public FlyoutBase? Flyout
    {
        get => GetValue(FlyoutProperty);
        set => SetValue(FlyoutProperty, value);
    }
}

public class MenuFlyoutSeparator : Separator
{
    protected override Type StyleKeyOverride => typeof(Separator);
}
