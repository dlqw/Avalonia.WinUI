using Avalonia;
using Avalonia.Controls;

namespace WinUI.Avalonia.Controls;

public class FlyoutPresenter : global::Avalonia.Controls.FlyoutPresenter
{
    protected override Type StyleKeyOverride => typeof(global::Avalonia.Controls.FlyoutPresenter);
    public static readonly StyledProperty<bool> IsDefaultShadowEnabledProperty =
        AvaloniaProperty.Register<FlyoutPresenter, bool>(nameof(IsDefaultShadowEnabled), true);

    public bool IsDefaultShadowEnabled
    {
        get => GetValue(IsDefaultShadowEnabledProperty);
        set => SetValue(IsDefaultShadowEnabledProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsDefaultShadowEnabledProperty)
            PseudoClasses.Set(":no-shadow", !IsDefaultShadowEnabled);
    }
}

public class MenuFlyoutPresenter : global::Avalonia.Controls.MenuFlyoutPresenter
{
    public MenuFlyoutPresenter() => Grid.SetIsSharedSizeScope(this, true);

    public Primitives.MenuFlyoutPresenterTemplateSettings TemplateSettings { get; } = new();

    protected override Size MeasureOverride(Size availableSize)
    {
        TemplateSettings.FlyoutContentMinWidth = Math.Min(availableSize.Width, MinWidth);
        return base.MeasureOverride(availableSize);
    }

    public static readonly StyledProperty<SystemBackdrop?> SystemBackdropProperty =
        Primitives.FlyoutBase.SystemBackdropProperty.AddOwner<MenuFlyoutPresenter>();

    public SystemBackdrop? SystemBackdrop
    {
        get => GetValue(SystemBackdropProperty);
        set => SetValue(SystemBackdropProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(global::Avalonia.Controls.MenuFlyoutPresenter);
    public static readonly StyledProperty<bool> IsDefaultShadowEnabledProperty =
        AvaloniaProperty.Register<MenuFlyoutPresenter, bool>(nameof(IsDefaultShadowEnabled), true);

    public bool IsDefaultShadowEnabled
    {
        get => GetValue(IsDefaultShadowEnabledProperty);
        set => SetValue(IsDefaultShadowEnabledProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsDefaultShadowEnabledProperty)
            PseudoClasses.Set(":no-shadow", !IsDefaultShadowEnabled);
    }
}

public class TimePickerFlyoutPresenter : global::Avalonia.Controls.TimePickerPresenter
{
    protected override Type StyleKeyOverride => typeof(global::Avalonia.Controls.TimePickerPresenter);
    public static readonly StyledProperty<bool> IsDefaultShadowEnabledProperty =
        AvaloniaProperty.Register<TimePickerFlyoutPresenter, bool>(nameof(IsDefaultShadowEnabled), true);

    public bool IsDefaultShadowEnabled
    {
        get => GetValue(IsDefaultShadowEnabledProperty);
        set => SetValue(IsDefaultShadowEnabledProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsDefaultShadowEnabledProperty)
            PseudoClasses.Set(":no-shadow", !IsDefaultShadowEnabled);
    }
}

public class PickerFlyoutPresenter : FlyoutPresenter { }
public class ListPickerFlyoutPresenter : FlyoutPresenter { }
