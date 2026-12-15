using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;

namespace WinUI.Avalonia.Controls;

public partial class ToggleSwitch : global::Avalonia.Controls.ToggleSwitch
{
    public static readonly StyledProperty<bool> IsOnProperty =
        AvaloniaProperty.Register<ToggleSwitch, bool>(nameof(IsOn), defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<ToggleSwitch, object?>(nameof(Header));

    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<ToggleSwitch, IDataTemplate?>(nameof(HeaderTemplate));

    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<ToggleSwitch, string?>(nameof(Description));

    public bool IsOn
    {
        get => GetValue(IsOnProperty);
        set => SetValue(IsOnProperty, value);
    }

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

    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public static readonly RoutedEvent<RoutedEventArgs> ToggledEvent =
        RoutedEvent.Register<ToggleSwitch, RoutedEventArgs>(nameof(Toggled), RoutingStrategies.Bubble);

    public event EventHandler<RoutedEventArgs> Toggled
    {
        add => AddHandler(ToggledEvent, value);
        remove => RemoveHandler(ToggledEvent, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsOnProperty)
        {
            if (IsChecked != IsOn) SetCurrentValue(IsCheckedProperty, (bool?)IsOn);
            RaiseEvent(new RoutedEventArgs(ToggledEvent, this));
        }
        else if ((change.Property == IsEffectivelyEnabledProperty && !IsEffectivelyEnabled) ||
                 (change.Property == ToggleSwitchDragBehavior.IsEnabledProperty && !ToggleSwitchDragBehavior.GetIsEnabled(this)))
            CancelInteraction();
        else if (change.Property == HeaderProperty)
            FluentHeader.SetHeader(this, Header);
        else if (change.Property == HeaderTemplateProperty)
            FluentHeader.SetHeaderTemplate(this, HeaderTemplate);
        else if (change.Property == DescriptionProperty)
            FluentHeader.SetDescription(this, Description);
    }

    protected override void OnIsCheckedChanged(RoutedEventArgs e)
    {
        if (IsOn != (IsChecked == true)) SetCurrentValue(IsOnProperty, IsChecked == true);
        base.OnIsCheckedChanged(e);
    }
}
