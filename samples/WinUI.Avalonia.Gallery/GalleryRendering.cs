using Avalonia;

namespace WinUI.Avalonia.Gallery;

internal static class GalleryRendering
{
    internal static void Configure(AppBuilder builder, bool useSystemComposition)
    {
        // A stalled composition surface can hold the first frame of short pointer transitions.
        // The main gallery is opaque. Backdrop demos launched directly need system composition.
        if (!useSystemComposition && OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            builder.With(new Win32PlatformOptions
            {
                CompositionMode =
                [
                    Win32CompositionMode.LowLatencyDxgiSwapChain,
                    Win32CompositionMode.WinUIComposition,
                    Win32CompositionMode.DirectComposition,
                    Win32CompositionMode.RedirectionSurface
                ]
            });
        }
    }
}
