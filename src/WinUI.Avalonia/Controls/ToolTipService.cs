using NativeTip = Avalonia.Controls.ToolTip;
using Avalonia;
using Avalonia.Controls;

namespace WinUI.Avalonia.Controls;

/// <summary>
/// WinUI compatible attached tooltip properties. Values that have a direct Avalonia
/// equivalent are projected onto the native tooltip service.
/// </summary>
public sealed class ToolTipService
{
    private ToolTipService()
    {
    }

    public static readonly AttachedProperty<object?> ToolTipProperty =
        AvaloniaProperty.RegisterAttached<ToolTipService, Control, object?>("ToolTip");

    public static readonly AttachedProperty<PlacementMode> PlacementProperty =
        AvaloniaProperty.RegisterAttached<ToolTipService, Control, PlacementMode>("Placement", PlacementMode.Top);

    public static readonly AttachedProperty<Control?> PlacementTargetProperty =
        AvaloniaProperty.RegisterAttached<ToolTipService, Control, Control?>("PlacementTarget");

    public static readonly AttachedProperty<Rect?> PlacementRectProperty =
        AvaloniaProperty.RegisterAttached<ToolTipService, Control, Rect?>("PlacementRect");

    public static readonly AttachedProperty<int> InitialShowDelayProperty =
        AvaloniaProperty.RegisterAttached<ToolTipService, Control, int>("InitialShowDelay", 400);

    public static readonly AttachedProperty<int> BetweenShowDelayProperty =
        AvaloniaProperty.RegisterAttached<ToolTipService, Control, int>("BetweenShowDelay", 100);

    public static readonly AttachedProperty<int> ShowDurationProperty =
        AvaloniaProperty.RegisterAttached<ToolTipService, Control, int>("ShowDuration", 5000);

    static ToolTipService()
    {
        ToolTipProperty.Changed.AddClassHandler<Control>((control, change) =>
        {
            var next = change.GetNewValue<object?>();
            var wasOpen = NativeTip.GetIsOpen(control);
            if (wasOpen) NativeTip.SetIsOpen(control, false);
            var tip = next switch
            {
                null => null,
                NativeTip instance => instance,
                _ => new ToolTip { Content = next }
            };
            NativeTip.SetTip(control, tip);
            if (wasOpen && tip is not null) NativeTip.SetIsOpen(control, true);
        });
        PlacementProperty.Changed.AddClassHandler<Control>((control, _) => RefreshPlacement(control));
        PlacementRectProperty.Changed.AddClassHandler<Control>((control, _) => RefreshPlacement(control));
        PlacementTargetProperty.Changed.AddClassHandler<Control>((control, _) => RefreshPlacement(control));
        InitialShowDelayProperty.Changed.AddClassHandler<Control>((control, change) =>
            NativeTip.SetShowDelay(control, change.GetNewValue<int>()));
        BetweenShowDelayProperty.Changed.AddClassHandler<Control>((control, change) =>
            NativeTip.SetBetweenShowDelay(control, change.GetNewValue<int>()));
        ShowDurationProperty.Changed.AddClassHandler<Control>((control, _) =>
        {
            if (NativeTip.GetTip(control) is ToolTip tip) tip.RestartDuration();
        });
    }

    private static void RefreshPlacement(Control control)
    {
        if (NativeTip.GetTip(control) is ToolTip tip) tip.UpdatePlacement();
        else if (NativeTip.GetTip(control) is NativeTip) NativeTip.SetPlacement(control, GetPlacement(control));
    }

    public static object? GetToolTip(Control element) => element.GetValue(ToolTipProperty);
    public static void SetToolTip(Control element, object? value) => element.SetValue(ToolTipProperty, value);

    public static PlacementMode GetPlacement(Control element) => element.GetValue(PlacementProperty);
    public static void SetPlacement(Control element, PlacementMode value) => element.SetValue(PlacementProperty, value);

    public static Control? GetPlacementTarget(Control element) => element.GetValue(PlacementTargetProperty);
    public static void SetPlacementTarget(Control element, Control? value) => element.SetValue(PlacementTargetProperty, value);

    public static Rect? GetPlacementRect(Control element) => element.GetValue(PlacementRectProperty);
    public static void SetPlacementRect(Control element, Rect? value) => element.SetValue(PlacementRectProperty, value);

    public static int GetInitialShowDelay(Control element) => element.GetValue(InitialShowDelayProperty);
    public static void SetInitialShowDelay(Control element, int value) => element.SetValue(InitialShowDelayProperty, value);

    public static int GetBetweenShowDelay(Control element) => element.GetValue(BetweenShowDelayProperty);
    public static void SetBetweenShowDelay(Control element, int value) => element.SetValue(BetweenShowDelayProperty, value);

    public static int GetShowDuration(Control element) => element.GetValue(ShowDurationProperty);
    public static void SetShowDuration(Control element, int value) => element.SetValue(ShowDurationProperty, value);
}
