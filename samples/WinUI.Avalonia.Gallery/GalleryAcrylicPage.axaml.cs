using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.Gallery;

public partial class GalleryAcrylicPage : UserControl
{
    public GalleryAcrylicPage()
    {
        InitializeComponent();
    }

    private void OnLuminosityOpacityChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (LuminosityAcrylic is not null)
            LuminosityAcrylic.TintOpacity = e.NewValue;
    }

    private void OnCustomOpacityChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (CustomAcrylic is not null)
            CustomAcrylic.TintOpacity = e.NewValue;
    }

    private void OnCustomTintChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (CustomAcrylic is null)
            return;
        CustomAcrylic.TintColor = CustomTintComboBox.SelectedIndex switch
        {
            1 => Colors.Red,
            2 => Colors.Blue,
            _ => Colors.Black,
        };
    }

    private void OnCustomFallbackChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (CustomAcrylic is null)
            return;
        CustomAcrylic.FallbackColor = CustomFallbackComboBox.SelectedIndex == 1
            ? Colors.Yellow
            : Colors.Green;
    }

    private void OnLuminosityOnlyChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (LuminosityAcrylic is not null)
            LuminosityAcrylic.TintLuminosityOpacity = e.NewValue;
    }
}
