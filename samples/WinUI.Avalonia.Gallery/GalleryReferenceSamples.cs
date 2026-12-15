using System.Collections.Generic;
using Avalonia.Controls;

namespace WinUI.Avalonia.Gallery;

internal static partial class GalleryReferenceSamples
{
    public static IReadOnlyList<GalleryExampleSpec>? Create(string id) => ExtendedSamples.Create(id) ?? BasicInput(id) ?? Collections(id) ?? Overlays(id) ?? Layout(id) ?? Text(id) ?? BasicMore(id) ?? More(id);
}
