using Avalonia;
using Avalonia.Headless;
using System.Globalization;

namespace WinUI.Avalonia.Gallery;

internal static class Program
{
    internal static bool BackdropDemoRequested { get; private set; }

    internal static WinUI.Avalonia.Controls.SystemBackdropKind BackdropDemoKind { get; private set; } =
        WinUI.Avalonia.Controls.SystemBackdropKind.Mica;

    [STAThread]
    public static void Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = new CultureInfo("en-US");
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.CurrentUICulture = new CultureInfo("en-US");
        BackdropDemoRequested = args.Contains("--backdrop-demo");
        BackdropDemoKind = args.SkipWhile(arg => arg != "--backdrop-demo").Skip(1).FirstOrDefault() switch
        {
            "mica-alt" => WinUI.Avalonia.Controls.SystemBackdropKind.MicaAlt,
            "acrylic" => WinUI.Avalonia.Controls.SystemBackdropKind.Acrylic,
            "none" => WinUI.Avalonia.Controls.SystemBackdropKind.None,
            _ => WinUI.Avalonia.Controls.SystemBackdropKind.Mica,
        };

        if (args.Contains("--screenshots") ||
            args.Contains("--screenshots-sections") ||
            args.Contains("--verify-gallery") ||
            args.Contains("--menu-smoke") ||
            args.Contains("--gallery-clone") ||
            args.Contains("--catalog-smoke") ||
            args.Contains("--page-samples") ||
            args.Contains("--theme-samples") ||
            args.Contains("--scrollview-smoke") ||
            args.Contains("--acrylic-smoke") ||
            args.Contains("--verify-layout") ||
            args.Contains("--route-screenshots"))
        {
            AppBuilder.Configure<App>()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
                .UseSkia()
                .SetupWithoutStarting();
            if (args.Contains("--screenshots-sections"))
                ScreenshotHarness.RunSections();
            else if (args.Contains("--verify-gallery"))
                ScreenshotHarness.RunVerification();
            else if (args.Contains("--menu-smoke"))
                ScreenshotHarness.RunMenuSmoke();
            else if (args.Contains("--gallery-clone"))
                ScreenshotHarness.RunGalleryClone();
            else if (args.Contains("--catalog-smoke"))
                ScreenshotHarness.RunCatalogSmoke();
            else if (args.Contains("--page-samples"))
                ScreenshotHarness.RunPageSamples();
            else if (args.Contains("--theme-samples"))
                ScreenshotHarness.RunThemeSamples();
            else if (args.Contains("--scrollview-smoke"))
                ScreenshotHarness.RunScrollViewSmoke();
            else if (args.Contains("--acrylic-smoke"))
                ScreenshotHarness.RunAcrylicSmoke();
            else if (args.Contains("--verify-layout"))
                ScreenshotHarness.RunRouteScreenshots(verifyLayout: true);
            else if (args.Contains("--route-screenshots"))
                ScreenshotHarness.RunRouteScreenshots();
            else
                ScreenshotHarness.Run();
            return;
        }

        BuildAvaloniaApp(BackdropDemoRequested || args.Contains("--system-composition"))
            .StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() => BuildAvaloniaApp(false);

    private static AppBuilder BuildAvaloniaApp(bool useSystemComposition)
    {
        var builder = AppBuilder.Configure<App>().UsePlatformDetect();
        GalleryRendering.Configure(builder, useSystemComposition);
        return builder.LogToTrace();
    }
}
