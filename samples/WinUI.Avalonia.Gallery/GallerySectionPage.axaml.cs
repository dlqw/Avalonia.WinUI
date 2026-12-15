using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace WinUI.Avalonia.Gallery;

public partial class GallerySectionPage : UserControl
{
    public GallerySectionPage()
        : this("Settings", null, Array.Empty<GalleryItemInfo>())
    {
    }

    public GallerySectionPage(string title, string? description, IEnumerable<GalleryItemInfo> items)
    {
        InitializeComponent();
        PageTitle.Text = title;
        PageDescription.Text = description;
        PageDescription.IsVisible = !string.IsNullOrWhiteSpace(description);
        ItemsControl.ItemsSource = items
            .Select(item => new GalleryCardModel(item, GalleryAssets.LoadControlImage(item)))
            .ToArray();
    }

    public event EventHandler<string>? ItemInvoked;

    private void OnCardClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string id })
            ItemInvoked?.Invoke(this, id);
    }
}
