using Avalonia.Controls;
using Avalonia.Interactivity;

namespace WinUI.Avalonia.Gallery;

public partial class GalleryButtonPage : UserControl
{
    private int _textClicks;
    private int _imageClicks;

    public GalleryButtonPage()
    {
        InitializeComponent();
    }

    private void OnSimpleButtonClick(object? sender, RoutedEventArgs e)
    {
        Output1.Text = $"Clicks  {++_textClicks}";
    }

    private void OnImageButtonClick(object? sender, RoutedEventArgs e)
    {
        Output2.Text = $"Clicks  {++_imageClicks}";
    }

    private void OnDisableChanged(object? sender, RoutedEventArgs e)
    {
        if (DisableButton1 is null || Button1 is null || Output1 is null) return;
        Button1.IsEnabled = DisableButton1.IsChecked != true;
        Output1.Text = Button1.IsEnabled ? $"Clicks  {_textClicks}" : $"Disabled   ·   Clicks  {_textClicks}";
    }
}
