using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;

namespace WinUI.Avalonia.Gallery;

public sealed record GallerySupplementalItem(
    string Id,
    string Title,
    string Subtitle,
    string Description,
    Func<Control> Create);

public static class GallerySupplementalCatalog
{
    public static IReadOnlyList<GallerySupplementalItem> Items { get; } = new GallerySupplementalItem[]
    {
        new("listbox", "ListBox", "A control that presents an inline list of selectable items.",
            "A control that presents an inline list of items.", () => GallerySupplementalPages.CreateListBoxPage()),
        new("animatedvisualplayer", "AnimatedVisualPlayer", "An element to render and control playback of motion graphics.",
            "An element to render and control playback of motion graphics.", () => GallerySupplementalPages.CreateAnimatedVisualPlayerPage()),
        new("xamlresources", "Resources", "Creating and using XAML resources.",
            "XAML resources, theme resources and resource lookup.", () => GallerySupplementalPages.CreateResourcesPage()),
        new("xamlstyles", "Style", "Reusable property settings for controls.",
            "Styles are reusable collections of property settings for a specific control type.", () => GallerySupplementalPages.CreateStylesPage()),
        new("geometry", "Geometry", "Shape, size and rounding in the Fluent design system.",
            "Geometry describes the shape, size and position of UI elements on screen.", () => GallerySupplementalPages.CreateGeometryPage()),
        new("iconography", "Iconography", "Browse and search the Fluent System Icons library.",
            "Browse and search the Fluent System Icons library. Click any icon to see usage details.", () => GallerySupplementalPages.CreateIconographyPage()),
        new("typography", "Typography", "Type ramp, variable fonts and text styles.",
            "Typography helps provide structure and hierarchy to UI.", () => GallerySupplementalPages.CreateTypographyPage()),
        new("colors", "Colors", "Text, fill, stroke and background color tokens.",
            "Color communicates meaning, hierarchy and state across the Fluent design system.", () => GallerySupplementalPages.CreateColorsPage()),
        new("search", "Search results", "Control and sample search results.",
            "Search results across the WinUI Gallery catalog.", () => GallerySupplementalPages.CreateSearchPage()),
    };

    public static GallerySupplementalItem? Find(string id) =>
        Items.FirstOrDefault(item => string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));
}
