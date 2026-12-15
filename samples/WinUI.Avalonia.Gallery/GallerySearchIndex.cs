using System;
using System.Collections.Generic;
using System.Linq;

namespace WinUI.Avalonia.Gallery;

public sealed record GallerySearchEntry(string Id, string Title, string Subtitle, bool IsSupplemental = false)
{
    public override string ToString() => Title;
}

public static class GallerySearchIndex
{
    public static IReadOnlyList<GallerySearchEntry> Entries { get; } = Build();

    public static IReadOnlyList<GallerySearchEntry> Search(string? query)
    {
        var text = query?.Trim();
        if (string.IsNullOrEmpty(text))
            return Entries;
        return Entries
            .Where(entry =>
                entry.Title.Contains(text, StringComparison.CurrentCultureIgnoreCase) ||
                entry.Subtitle.Contains(text, StringComparison.CurrentCultureIgnoreCase) ||
                entry.Id.Contains(text, StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }

    private static IReadOnlyList<GallerySearchEntry> Build()
    {
        var entries = new List<GallerySearchEntry>
        {
            new("home", "Home", "Gallery overview"),
            new("settings", "Settings", "Gallery settings"),
        };
        entries.AddRange(GalleryCatalog.Items.Select(item =>
            new GallerySearchEntry(item.Id, item.Title, item.Subtitle)));
        entries.AddRange(GallerySupplementalCatalog.Items.Select(item =>
            new GallerySearchEntry(item.Id, item.Title, item.Subtitle, true)));
        return entries
            .OrderBy(entry => entry.Title, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(entry => entry.Id, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
