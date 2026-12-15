using System;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Media;
using WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.Gallery;

public partial class GalleryComboBoxPage : UserControl
{
    public GalleryComboBoxPage()
    {
        InitializeComponent();
        ApplyFont(FontComboBox.SelectedItem as string);
        FontSizeComboBox.SelectionChanged += (_, _) =>
        {
            if (FontSizeComboBox.SelectedItem is string text &&
                double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var size))
                FontSizeOutput.FontSize = size;
        };
    }

    private void OnColorChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ColorPreview is null || ColorComboBox?.SelectedItem is not string color)
            return;
        ColorPreview.Background = new SolidColorBrush(Color.Parse(color));
    }

    private void OnFontChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (FontComboBox is not null)
            ApplyFont(FontComboBox.SelectedItem as string);
    }

    private void ApplyFont(string? font)
    {
        if (FontOutput is null || string.IsNullOrWhiteSpace(font))
            return;
        FontOutput.FontFamily = new FontFamily(font);
    }

    private async void OnFontSizeSubmitted(object? sender, ComboBoxTextSubmittedEventArgs e)
    {
        if (FontSizeOutput is null)
            return;
        e.Handled = true;
        var text = e.Text ?? FontSizeComboBox.Text;
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var size) &&
            size is >= 8 and <= 100)
        {
            FontSizeOutput.FontSize = size;
            FontSizeOutput.Text = "You can set the font size used for this text.";
            return;
        }

        if (TopLevel.GetTopLevel(this) is not { } owner)
            return;
        var dialog = new ContentDialog
        {
            Content = "The font size must be a number between 8 and 100.",
            CloseButtonText = "Close",
        };
        await dialog.ShowAsync(owner);
    }
}
