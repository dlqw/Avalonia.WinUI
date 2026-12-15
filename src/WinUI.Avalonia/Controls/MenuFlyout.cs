using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Metadata;
using Avalonia.Styling;
using AvMenu = Avalonia.Controls.MenuFlyout;

namespace WinUI.Avalonia.Controls;

public class MenuFlyout : Primitives.FlyoutBase
{
    // Retain Avalonia's ItemCollection semantics for both inline items and live ItemsSource changes.
    private readonly AvMenu _source = new();
    private TopLevel? _shortcutRoot;

    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty = AvMenu.ItemsSourceProperty.AddOwner<MenuFlyout>();
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty = AvMenu.ItemTemplateProperty.AddOwner<MenuFlyout>();
    public static readonly StyledProperty<ControlTheme?> ItemContainerThemeProperty = AvMenu.ItemContainerThemeProperty.AddOwner<MenuFlyout>();
    public static readonly StyledProperty<ControlTheme?> MenuFlyoutPresenterStyleProperty = FlyoutPresenterThemeProperty;

    public MenuFlyout() => ShouldConstrainToRootBounds = false;

    [Content]
    public ItemCollection Items => _source.Items;

    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public IDataTemplate? ItemTemplate
    {
        get => GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    public ControlTheme? ItemContainerTheme
    {
        get => GetValue(ItemContainerThemeProperty);
        set => SetValue(ItemContainerThemeProperty, value);
    }

    public ControlTheme? MenuFlyoutPresenterStyle
    {
        get => FlyoutPresenterTheme;
        set => FlyoutPresenterTheme = value;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemsSourceProperty) _source.ItemsSource = ItemsSource;
    }

    protected override Control CreatePresenter()
    {
        var presenter = new MenuFlyoutPresenter
        {
            ItemsSource = Items,
            [!ItemsControl.ItemTemplateProperty] = this[!ItemTemplateProperty],
            [!ItemsControl.ItemContainerThemeProperty] = this[!ItemContainerThemeProperty],
            [!MenuFlyoutPresenter.SystemBackdropProperty] = this[!SystemBackdropProperty]
        };
        presenter.AddHandler(InputElement.KeyDownEvent, OnKey, RoutingStrategies.Tunnel);
        return presenter;
    }

    protected override void OnOpened()
    {
        _shortcutRoot = XamlRoot;
        _shortcutRoot?.AddHandler(InputElement.KeyDownEvent, OnKey, RoutingStrategies.Tunnel);
        base.OnOpened();
    }

    protected override void OnClosed()
    {
        _shortcutRoot?.RemoveHandler(InputElement.KeyDownEvent, OnKey);
        _shortcutRoot = null;
        base.OnClosed();
    }

    private void OnKey(object? sender, KeyEventArgs args)
    {
        if (!args.Handled) TryInvokeKeyboardAccelerator(args);
    }

    public override bool TryInvokeKeyboardAccelerator(KeyEventArgs args)
    {
        return TryInvoke(Items, args, Hide);
    }

    internal static bool TryInvoke(IEnumerable items, KeyEventArgs args, Action dismiss)
    {
        if (args.Handled) return false;
        foreach (var item in EnumerateEnabled(items))
        {
            var shortcut = (item as MenuFlyoutItem)?.KeyboardAccelerators.FirstOrDefault(k => k.Matches(args));
            if (shortcut is null && item.InputGesture?.Matches(args) != true) continue;
            if (item.Command?.CanExecute(item.CommandParameter) == false) continue;
            args.Handled = true;
            if (shortcut?.RaiseInvoked() == true) return true;
            if (item.ToggleType != MenuItemToggleType.None)
                item.SetCurrentValue(MenuItem.IsCheckedProperty, item.ToggleType == MenuItemToggleType.Radio || !item.IsChecked);

            // MenuItem.OnClick handles ICommand, including CanExecute, once for each routed click.
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            if (!item.StaysOpenOnClick) dismiss();
            return true;
        }
        return false;
    }

    private static IEnumerable<MenuItem> EnumerateEnabled(IEnumerable items)
    {
        foreach (var value in items)
        {
            if (value is not MenuItem { IsEnabled: true, IsVisible: true } item) continue;
            yield return item;
            foreach (var child in EnumerateEnabled(item.Items)) yield return child;
        }
    }
}
