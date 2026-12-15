using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;

namespace WinUI.Avalonia.Gallery;

internal static class GalleryTilePage
{
    private static readonly string[] PageColors = ["#60CDFF", "#8A8A8A", "#D6D6D6", "#B4B4B4", "#7A7A7A"];

    public static Control Create(int index)
    {
        var accent = new Border();
        if (index == 0)
            accent.Bind(Border.BackgroundProperty,
                new DynamicResourceExtension("AccentFillColorDefaultBrush"));
        else
            accent.Background = new SolidColorBrush(Color.Parse(PageColors[index % PageColors.Length]));
        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*,*"),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto"),
            ColumnSpacing = 8,
            RowSpacing = 8,
        };
        accent.MinHeight = 308;
        Grid.SetRowSpan(accent, 2);
        grid.Children.Add(accent);
        for (var i = 0; i < 4; i++)
        {
            var tile = new Border
            {
                MinHeight = 150,
                Background = new SolidColorBrush(Color.Parse((i == 0 || i == 3) ? "#A9A9A9" : "#D3D3D3")),
            };
            Grid.SetRow(tile, i / 2);
            Grid.SetColumn(tile, 1 + i % 2);
            grid.Children.Add(tile);
        }

        var body = new TextBlock
        {
            Text = "Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua. Ut enim ad minim veniam, quis nostrud exercitation ullamco laboris nisi ut aliquip ex ea commodo consequat. Duis aute irure dolor in reprehenderit in voluptate velit esse cillum dolore eu fugiat nulla pariatur. Excepteur sint occaecat cupidatat non proident, sunt in culpa qui officia deserunt mollit anim id est laborum.",
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 20,
            Margin = new Thickness(0, 12, 0, 0),
        };
        Grid.SetRow(body, 2);
        Grid.SetColumnSpan(body, 3);
        grid.Children.Add(body);
        return grid;
    }
}

internal class GalleryTileNavigationPage : Controls.Page
{
    protected override void OnNavigatedTo(Controls.NavigationEventArgs e)
    {
        if (Content == null) Content = GalleryTilePage.Create((int)e.Parameter!);
    }
}

internal sealed class GalleryStartPage : GalleryTileNavigationPage
{
    public GalleryStartPage() => NavigationCacheMode = Controls.NavigationCacheMode.Required;
}
