using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.MarkupExtensions;

namespace WinUI.Avalonia.Gallery;

public sealed record GalleryPreview(
    Control Content,
    string Source,
    string Header,
    Control? Output = null,
    Control? Options = null);

public sealed class GalleryItemPage : UserControl
{
    public GalleryItemPage(GalleryItemInfo item)
    {
        var preview = GalleryPreviewFactory.Create(item);
        var header = new GalleryPageHeader
        {
            Title = item.Title,
            Description = GalleryPageDescriptions.Get(item),
        };

        var example = new GalleryControlExample
        {
            Header = preview.Header,
            Sample = preview.Content,
            Output = preview.Output,
            Options = preview.Options,
            Source = preview.Source,
        };

        var content = new StackPanel
        {
            Margin = new Thickness(36, 24, 36, 36),
            Children =
            {
                header,
                example,
            },
        };

        var scroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            AllowAutoHide = true,
            
            Content = content,
        };
        scroll.Bind(ScrollViewer.BackgroundProperty, new DynamicResourceExtension("GalleryContentBackgroundBrush"));
        Content = scroll;
    }
}
