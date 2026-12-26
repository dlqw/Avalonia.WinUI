using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace Avalonia.WinUI.Gallery;

public sealed class GalleryCardModel
{
    public GalleryCardModel(GalleryItemInfo item, Bitmap? image)
    {
        Id = item.Id;
        Title = item.Title;
        Subtitle = item.Subtitle;
        Image = image;
    }

    public string Id { get; }
    public string Title { get; }
    public string Subtitle { get; }
    public Bitmap? Image { get; }
}

public sealed class GalleryHeaderTileModel
{
    public GalleryHeaderTileModel(string title, string description, string link, string glyph, Bitmap? image, string? pathData = null)
    {
        Title = title;
        Description = description;
        Link = link;
        Glyph = glyph;
        Image = image;
        PathGeometry = string.IsNullOrWhiteSpace(pathData) ? null : StreamGeometry.Parse(pathData);
    }

    public string Title { get; }
    public string Description { get; }
    public string Link { get; }
    public string Glyph { get; }
    public Bitmap? Image { get; }
    public Geometry? PathGeometry { get; }
    public bool HasImage => Image is not null;
    public bool HasGlyph => Image is null && PathGeometry is null;
    public bool HasPath => PathGeometry is not null;
}

public sealed class GalleryHomeViewModel
{
    public GalleryHomeViewModel(GalleryPreferences preferences)
    {
        Version = GalleryCatalog.Version;
        Title = GalleryCatalog.Title;
        RecentLabel = GalleryCatalog.Recent;
        FavoritesLabel = GalleryCatalog.Favorites;
        RecentlyVisitedLabel = GalleryCatalog.RecentlyVisited;
        RecentlyUpdatedLabel = GalleryCatalog.RecentlyUpdated;
        NoFavoritesLabel = GalleryCatalog.NoFavorites;
        FavoritesDescription = GalleryCatalog.FavoritesDescription;
        FavoriteItems = Cards(preferences.Favorites).OrderBy(item => item.Title).ToArray();
        RecentItems = Cards(preferences.Recent);
        UpdatedItems = GalleryCatalog.Items
            .Where(item => item.IsNew || item.IsUpdated)
            .Select(CreateCard)
            .ToArray();

        HeaderTiles = new[]
        {
            new GalleryHeaderTileModel(
                "Getting started",
                "Install Avalonia.WinUI and apply the theme to your app.",
                "https://github.com/dlqw/Avalonia.WinUI#安装与配置",
                string.Empty,
                GalleryAssets.Load("avares://Avalonia.WinUI.Gallery/Assets/Home/AppIcon.png")),
            new GalleryHeaderTileModel(
                "Design",
                "Guidelines and toolkits for creating stunning WinUI experiences.",
                "https://learn.microsoft.com/windows/apps/design/",
                string.Empty,
                GalleryAssets.Load("avares://Avalonia.WinUI.Gallery/Assets/Home/Header-WindowsDesign.png")),
            new GalleryHeaderTileModel(
                "Avalonia on GitHub",
                "Explore the Avalonia framework source code.",
                "https://github.com/AvaloniaUI/Avalonia",
                string.Empty,
                null,
                "M48.854 0C21.839 0 0 22 0 49.217c0 21.756 13.993 40.172 33.405 46.69 2.427.49 3.316-1.059 3.316-2.362 0-1.141-.08-5.052-.08-9.127-13.59 2.934-16.42-5.867-16.42-5.867-2.184-5.704-5.42-7.17-5.42-7.17-4.448-3.015.324-3.015.324-3.015 4.934.326 7.523 5.052 7.523 5.052 4.367 7.496 11.404 5.378 14.235 4.074.404-3.178 1.699-5.378 3.074-6.6-10.839-1.141-22.243-5.378-22.243-24.283 0-5.378 1.94-9.778 5.014-13.2-.485-1.222-2.184-6.275.486-13.038 0 0 4.125-1.304 13.426 5.052a46.97 46.97 0 0 1 12.214-1.63c4.125 0 8.33.571 12.213 1.63 9.302-6.356 13.427-5.052 13.427-5.052 2.67 6.763.97 11.816.485 13.038 3.155 3.422 5.015 7.822 5.015 13.2 0 18.905-11.404 23.06-22.324 24.283 1.78 1.548 3.316 4.481 3.316 9.126 0 6.6-.08 11.897-.08 13.526 0 1.304.89 2.853 3.316 2.364 19.412-6.52 33.405-24.935 33.405-46.691C97.707 22 75.788 0 48.854 0z"),
            new GalleryHeaderTileModel(
                "WinUI documentation",
                "Get started with WinUI and explore detailed documentation.",
                "https://aka.ms/winui-getstarted",
                string.Empty,
                GalleryAssets.Load("avares://Avalonia.WinUI.Gallery/Assets/Home/Header-WinUI.png")),
            new GalleryHeaderTileModel(
                "Community Toolkit",
                "A collection of helper functions, controls, and app services.",
                "https://apps.microsoft.com/store/detail/windows-community-toolkit-sample-app/9NBLGGH4TLCQ",
                string.Empty,
                GalleryAssets.Load("avares://Avalonia.WinUI.Gallery/Assets/Home/Header-Toolkit.png")),
            new GalleryHeaderTileModel(
                "Code samples",
                "Find samples that demonstrate specific tasks, features, and APIs.",
                "https://learn.microsoft.com/windows/apps/get-started/samples",
                "\uE943",
                null),
            new GalleryHeaderTileModel(
                "Partner Center",
                "Upload your app to the Store.",
                "https://developer.microsoft.com/windows/",
                string.Empty,
                GalleryAssets.Load("avares://Avalonia.WinUI.Gallery/Assets/Home/Header-Store.dark.png")),
        };
    }

    public string Version { get; }
    public string Title { get; }
    public string RecentLabel { get; }
    public string FavoritesLabel { get; }
    public string RecentlyVisitedLabel { get; }
    public string RecentlyUpdatedLabel { get; }
    public string NoFavoritesLabel { get; }
    public string FavoritesDescription { get; }
    public IReadOnlyList<GalleryCardModel> RecentItems { get; }
    public IReadOnlyList<GalleryCardModel> UpdatedItems { get; }
    public IReadOnlyList<GalleryHeaderTileModel> HeaderTiles { get; }

    public IReadOnlyList<GalleryCardModel> FavoriteItems { get; }
    public bool HasFavorites => FavoriteItems.Count != 0;
    public bool HasRecent => RecentItems.Count != 0;

    private static GalleryCardModel[] Cards(IEnumerable<string> ids) =>
        ids.Select(GalleryCatalog.FindSample).OfType<GalleryItemInfo>().Select(CreateCard).ToArray();

    private static GalleryCardModel CreateCard(GalleryItemInfo item) => new(item, GalleryAssets.LoadControlImage(item));
}

public partial class GalleryHomePage : UserControl
{
    public GalleryHomePage() : this(new GalleryPreferences()) { }

    public GalleryHomePage(GalleryPreferences preferences)
    {
        InitializeComponent();
        HeroImage.Source = GalleryAssets.Load("avares://Avalonia.WinUI.Gallery/Assets/Home/GalleryHeaderImage.png");
        DataContext = new GalleryHomeViewModel(preferences);
        SizeChanged += (_, _) => UpdateHeroWidth();
    }

    protected override void OnAttachedToVisualTree(global::Avalonia.VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        UpdateHeroWidth();
    }

    private void UpdateHeroWidth()
    {
        if (TopLevel.GetTopLevel(this) is { } topLevel)
            HeroImage.Width = Math.Max(860, topLevel.Bounds.Width);
    }

    public event EventHandler<string>? NavigationRequested;

    private void OnHomeCardClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string id })
            NavigationRequested?.Invoke(this, id);
    }

    private void OnHeaderTileClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string link } || string.IsNullOrWhiteSpace(link))
            return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel?.Launcher is { } launcher)
            _ = launcher.LaunchUriAsync(new Uri(link));
    }

    private void OnRecentFilterClick(object? sender, RoutedEventArgs e)
    {
        RecentFilterButton.Classes.Add("selected");
        FavoritesFilterButton.Classes.Remove("selected");
        RecentContent.IsVisible = true;
        FavoritesContent.IsVisible = false;
    }

    private void OnFavoritesFilterClick(object? sender, RoutedEventArgs e)
    {
        FavoritesFilterButton.Classes.Add("selected");
        RecentFilterButton.Classes.Remove("selected");
        RecentContent.IsVisible = false;
        FavoritesContent.IsVisible = true;
    }
}
