using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace WinUI.Avalonia.Controls;

public enum VirtualizationMode { Standard, Recycling }

public sealed class CleanUpVirtualizedItemEventArgs(object? value, Control element)
    : RoutedEventArgs(VirtualizingStackPanel.CleanUpVirtualizedItemEvent)
{
    public object? Value { get; } = value;
    public Control UIElement { get; } = element;
    public bool Cancel { get; set; }
}

public class VirtualizingStackPanel : Primitives.OrientedVirtualizingPanel
{
    public static readonly AttachedProperty<VirtualizationMode> VirtualizationModeProperty =
        AvaloniaProperty.RegisterAttached<VirtualizingStackPanel, AvaloniaObject, VirtualizationMode>(
            "VirtualizationMode", VirtualizationMode.Recycling, inherits: true);
    public static readonly StyledProperty<bool> AreScrollSnapPointsRegularProperty =
        AvaloniaProperty.Register<VirtualizingStackPanel, bool>(nameof(AreScrollSnapPointsRegular));
    public static readonly RoutedEvent<CleanUpVirtualizedItemEventArgs> CleanUpVirtualizedItemEvent =
        RoutedEvent.Register<VirtualizingStackPanel, CleanUpVirtualizedItemEventArgs>("CleanUpVirtualizedItem",
            RoutingStrategies.Bubble);

    public bool AreScrollSnapPointsRegular
    {
        get => GetValue(AreScrollSnapPointsRegularProperty);
        set => SetValue(AreScrollSnapPointsRegularProperty, value);
    }

    public event EventHandler<CleanUpVirtualizedItemEventArgs> CleanUpVirtualizedItem
    {
        add => AddHandler(CleanUpVirtualizedItemEvent, value);
        remove => RemoveHandler(CleanUpVirtualizedItemEvent, value);
    }

    public static VirtualizationMode GetVirtualizationMode(AvaloniaObject target) => target.GetValue(VirtualizationModeProperty);
    public static void SetVirtualizationMode(AvaloniaObject target, VirtualizationMode mode) =>
        target.SetValue(VirtualizationModeProperty, mode);
    public static bool GetIsVirtualizing(AvaloniaObject target) => target is ItemsControl { ItemsPanelRoot: VirtualizingPanel };

    private protected override bool AllowReuse =>
        GetVirtualizationMode(this) == VirtualizationMode.Recycling &&
        (ItemsControl == null || GetVirtualizationMode(ItemsControl) == VirtualizationMode.Recycling);

    private protected override bool RetainContainer(int index, Control element)
    {
        var args = new CleanUpVirtualizedItemEventArgs(Items[index], element);
        RaiseEvent(args);
        return args.Cancel;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == OrientationProperty || change.Property == AreScrollSnapPointsRegularProperty)
        {
            AreHorizontalSnapPointsRegular = AreScrollSnapPointsRegular && Orientation == Orientation.Horizontal;
            AreVerticalSnapPointsRegular = AreScrollSnapPointsRegular && Orientation == Orientation.Vertical;
        }
    }
}
