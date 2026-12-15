using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace WinUI.Avalonia.Controls;

public enum CommandBarLabelPosition { Default, Collapsed }

public enum CommandBarDefaultLabelPosition
{
    Bottom,
    Right,
    Collapsed
}

public enum CommandBarOverflowButtonVisibility
{
    Auto,
    Visible,
    Collapsed
}

public class AppBarButton : Button, ICommandBarElement
{
    public CommandBarLabelPosition LabelPosition
    {
        get => GetValue(LabelPositionProperty);
        set => SetValue(LabelPositionProperty, value);
    }

    public static readonly StyledProperty<string?> KeyboardAcceleratorTextOverrideProperty =
        AvaloniaProperty.Register<AppBarButton, string?>(nameof(KeyboardAcceleratorTextOverride));

    public string? KeyboardAcceleratorTextOverride
    {
        get => GetValue(KeyboardAcceleratorTextOverrideProperty);
        set => SetValue(KeyboardAcceleratorTextOverrideProperty, value);
    }

    public AppBarButtonTemplateSettings TemplateSettings { get; } = new();

    internal void InvokeAccelerator() => OnClick();

    public static readonly StyledProperty<int> DynamicOverflowOrderProperty =
        AvaloniaProperty.Register<AppBarButton, int>(nameof(DynamicOverflowOrder), validate: value => value >= 0);
    public int DynamicOverflowOrder
    {
        get => GetValue(DynamicOverflowOrderProperty);
        set => SetValue(DynamicOverflowOrderProperty, value);
    }
    public bool IsInOverflow => GetValue(CommandBar.IsInOverflowProperty);
    public static readonly StyledProperty<IconElement?> IconProperty =
        AvaloniaProperty.Register<AppBarButton, IconElement?>(nameof(Icon));

    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<AppBarButton, string?>(nameof(Label));

    public static readonly StyledProperty<bool> IsCompactProperty =
        AvaloniaProperty.Register<AppBarButton, bool>(nameof(IsCompact));

    public static readonly StyledProperty<bool> AllowFocusOnInteractionProperty =
        AvaloniaProperty.Register<AppBarButton, bool>(nameof(AllowFocusOnInteraction), true);

    public static readonly DirectProperty<AppBarButton, AvaloniaList<KeyboardAccelerator>> KeyboardAcceleratorsProperty =
        AvaloniaProperty.RegisterDirect<AppBarButton, AvaloniaList<KeyboardAccelerator>>(
            nameof(KeyboardAccelerators), owner => owner._keyboardAccelerators);

    private readonly AvaloniaList<KeyboardAccelerator> _keyboardAccelerators = new();

    public AppBarButton()
    {
        KeyboardAcceleratorHost.Attach(this, _keyboardAccelerators, OnClick);
        AppBarButton.ApplyLabelPosition(this);
    }

    public AvaloniaList<KeyboardAccelerator> KeyboardAccelerators => _keyboardAccelerators;

    public static readonly AttachedProperty<CommandBarLabelPosition> LabelPositionProperty =
        AvaloniaProperty.RegisterAttached<AppBarButton, Control, CommandBarLabelPosition>(
            "LabelPosition", defaultValue: CommandBarLabelPosition.Default);

    static AppBarButton()
    {
        LabelPositionProperty.Changed.AddClassHandler<Control>((control, _) => ApplyLabelPosition(control));
    }

    public IconElement? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public bool IsCompact
    {
        get => GetValue(IsCompactProperty);
        set => SetValue(IsCompactProperty, value);
    }

    public bool AllowFocusOnInteraction
    {
        get => GetValue(AllowFocusOnInteractionProperty);
        set => SetValue(AllowFocusOnInteractionProperty, value);
    }

    public static CommandBarLabelPosition GetLabelPosition(Control control) => control.GetValue(LabelPositionProperty);
    public static void SetLabelPosition(Control control, CommandBarLabelPosition value) => control.SetValue(LabelPositionProperty, value);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == CommandProperty)
            ApplyCommandPresentation();
        else if (change.Property == IsCompactProperty)
            Classes.Set("compact", IsCompact);
    }

    private void ApplyCommandPresentation()
    {
        if (Command is not XamlUICommand command)
            return;
        if (Label is null && command.Label is not null)
            SetCurrentValue(LabelProperty, command.Label);
        if (Icon is null && command.IconSource is not null)
            SetCurrentValue(IconProperty, command.IconSource.CreateIconElement());
    }

    internal static void ApplyLabelPosition(Control control)
    {
        var position = control.Classes.Contains("overflow") ? CommandBarDefaultLabelPosition.Right :
            GetLabelPosition(control) == CommandBarLabelPosition.Collapsed ? CommandBarDefaultLabelPosition.Collapsed :
            control.GetValue(BarPositionProperty);
        control.Classes.Set("labelBottom", position == CommandBarDefaultLabelPosition.Bottom);
        control.Classes.Set("labelRight", position == CommandBarDefaultLabelPosition.Right);
        control.Classes.Set("labelCollapsed", position == CommandBarDefaultLabelPosition.Collapsed);
    }

    internal static readonly AttachedProperty<CommandBarDefaultLabelPosition> BarPositionProperty =
        AvaloniaProperty.RegisterAttached<AppBarButton, Control, CommandBarDefaultLabelPosition>("BarPosition");

    internal static void SetPresentation(Control control, CommandBarDefaultLabelPosition position,
        bool compact, bool menu, bool floating, bool labels)
    {
        control.Classes.Set("overflow", menu);
        control.Classes.Set("floating", floating && !menu);
        control.Classes.Set("floatingLabels", floating && labels && !menu);
        control.SetCurrentValue(BarPositionProperty, position);
        if (control is AppBarButton button) button.SetCurrentValue(IsCompactProperty, compact);
        if (control is AppBarToggleButton toggle) toggle.SetCurrentValue(AppBarToggleButton.IsCompactProperty, compact);
        ApplyLabelPosition(control);
    }
}

public class AppBarToggleButton : ToggleButton, ICommandBarElement
{
    public static readonly AttachedProperty<CommandBarLabelPosition> LabelPositionProperty = AppBarButton.LabelPositionProperty;
    public CommandBarLabelPosition LabelPosition
    {
        get => GetValue(LabelPositionProperty);
        set => SetValue(LabelPositionProperty, value);
    }

    public static readonly StyledProperty<string?> KeyboardAcceleratorTextOverrideProperty =
        AvaloniaProperty.Register<AppBarToggleButton, string?>(nameof(KeyboardAcceleratorTextOverride));

    public string? KeyboardAcceleratorTextOverride
    {
        get => GetValue(KeyboardAcceleratorTextOverrideProperty);
        set => SetValue(KeyboardAcceleratorTextOverrideProperty, value);
    }

    public AppBarToggleButtonTemplateSettings TemplateSettings { get; } = new();

    internal void InvokeAccelerator() => OnClick();

    public static readonly StyledProperty<int> DynamicOverflowOrderProperty =
        AvaloniaProperty.Register<AppBarToggleButton, int>(nameof(DynamicOverflowOrder), validate: value => value >= 0);
    public int DynamicOverflowOrder
    {
        get => GetValue(DynamicOverflowOrderProperty);
        set => SetValue(DynamicOverflowOrderProperty, value);
    }
    public bool IsInOverflow => GetValue(CommandBar.IsInOverflowProperty);
    public static readonly StyledProperty<IconElement?> IconProperty =
        AvaloniaProperty.Register<AppBarToggleButton, IconElement?>(nameof(Icon));

    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<AppBarToggleButton, string?>(nameof(Label));

    public static readonly StyledProperty<bool> IsCompactProperty =
        AvaloniaProperty.Register<AppBarToggleButton, bool>(nameof(IsCompact));

    public static readonly StyledProperty<bool> AllowFocusOnInteractionProperty =
        AvaloniaProperty.Register<AppBarToggleButton, bool>(nameof(AllowFocusOnInteraction), true);

    public static readonly DirectProperty<AppBarToggleButton, AvaloniaList<KeyboardAccelerator>> KeyboardAcceleratorsProperty =
        AvaloniaProperty.RegisterDirect<AppBarToggleButton, AvaloniaList<KeyboardAccelerator>>(
            nameof(KeyboardAccelerators), owner => owner._keyboardAccelerators);

    private readonly AvaloniaList<KeyboardAccelerator> _keyboardAccelerators = new();

    public AppBarToggleButton()
    {
        KeyboardAcceleratorHost.Attach(this, _keyboardAccelerators, OnClick);
        AppBarButton.ApplyLabelPosition(this);
    }

    public AvaloniaList<KeyboardAccelerator> KeyboardAccelerators => _keyboardAccelerators;

    public IconElement? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public bool IsCompact
    {
        get => GetValue(IsCompactProperty);
        set => SetValue(IsCompactProperty, value);
    }

    public bool AllowFocusOnInteraction
    {
        get => GetValue(AllowFocusOnInteractionProperty);
        set => SetValue(AllowFocusOnInteractionProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsCompactProperty)
        {
            Classes.Set("compact", IsCompact);
            return;
        }
        if (change.Property != CommandProperty || Command is not XamlUICommand command)
            return;
        if (Label is null && command.Label is not null)
            SetCurrentValue(LabelProperty, command.Label);
        if (Icon is null && command.IconSource is not null)
            SetCurrentValue(IconProperty, command.IconSource.CreateIconElement());
    }
}

public class AppBarSeparator : TemplatedControl, ICommandBarElement
{
    public static readonly StyledProperty<int> DynamicOverflowOrderProperty =
        AvaloniaProperty.Register<AppBarSeparator, int>(nameof(DynamicOverflowOrder), validate: value => value >= 0);
    public int DynamicOverflowOrder
    {
        get => GetValue(DynamicOverflowOrderProperty);
        set => SetValue(DynamicOverflowOrderProperty, value);
    }
    public bool IsInOverflow => GetValue(CommandBar.IsInOverflowProperty);
    public static readonly StyledProperty<bool> IsCompactProperty = AppBarButton.IsCompactProperty.AddOwner<AppBarSeparator>();
    public bool IsCompact { get => GetValue(IsCompactProperty); set => SetValue(IsCompactProperty, value); }
}


public class AppBarElementContainer : ContentControl, ICommandBarElement
{
    public static readonly StyledProperty<int> DynamicOverflowOrderProperty =
        AvaloniaProperty.Register<AppBarElementContainer, int>(nameof(DynamicOverflowOrder), validate: value => value >= 0);
    public int DynamicOverflowOrder
    {
        get => GetValue(DynamicOverflowOrderProperty);
        set => SetValue(DynamicOverflowOrderProperty, value);
    }
    public bool IsInOverflow => GetValue(CommandBar.IsInOverflowProperty);
    protected override Type StyleKeyOverride => typeof(ContentControl);
    public static readonly StyledProperty<bool> IsCompactProperty = AppBarButton.IsCompactProperty.AddOwner<AppBarElementContainer>();
    public bool IsCompact { get => GetValue(IsCompactProperty); set => SetValue(IsCompactProperty, value); }
}
