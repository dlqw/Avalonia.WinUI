using Avalonia;

namespace WinUI.Avalonia.Controls.Primitives;

public sealed class MenuFlyoutItemTemplateSettings : AvaloniaObject
{
    public static readonly DirectProperty<MenuFlyoutItemTemplateSettings, double> KeyboardAcceleratorTextMinWidthProperty =
        AvaloniaProperty.RegisterDirect<MenuFlyoutItemTemplateSettings, double>(
            nameof(KeyboardAcceleratorTextMinWidth), x => x.KeyboardAcceleratorTextMinWidth);

    private double _width;
    public double KeyboardAcceleratorTextMinWidth
    {
        get => _width;
        internal set => SetAndRaise(KeyboardAcceleratorTextMinWidthProperty, ref _width, value);
    }
}

public sealed class MenuFlyoutPresenterTemplateSettings : AvaloniaObject
{
    public static readonly DirectProperty<MenuFlyoutPresenterTemplateSettings, double> FlyoutContentMinWidthProperty =
        AvaloniaProperty.RegisterDirect<MenuFlyoutPresenterTemplateSettings, double>(
            nameof(FlyoutContentMinWidth), x => x.FlyoutContentMinWidth);

    private double _width = 96;
    public double FlyoutContentMinWidth
    {
        get => _width;
        internal set => SetAndRaise(FlyoutContentMinWidthProperty, ref _width, value);
    }
}
