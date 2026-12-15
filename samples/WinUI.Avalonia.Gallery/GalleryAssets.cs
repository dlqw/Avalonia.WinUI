using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace WinUI.Avalonia.Gallery;

public static class GalleryAssets
{
    private static readonly Dictionary<string, Bitmap> Cache = new();

    public static Bitmap? Load(string uri)
    {
        if (Cache.TryGetValue(uri, out var cached))
            return cached;
        try
        {
            using var stream = AssetLoader.Open(new Uri(uri));
            var bitmap = new Bitmap(stream);
            Cache[uri] = bitmap;
            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    public static Bitmap? LoadControlImage(GalleryItemInfo item)
    {
        if (item.Image is not ("CreateMultipleWindows" or "MapControl" or "WebView2"))
            return Load($"avares://WinUI.Avalonia.Gallery/Assets/ControlImages/{item.Image}");
        if (Cache.TryGetValue(item.Image, out var cached))
            return cached;

        var icon = new RenderTargetBitmap(new PixelSize(128, 128), new Vector(192, 192));
        using (var context = icon.CreateDrawingContext())
            DrawControlImage(context, item.Image);
        Cache[item.Image] = icon;
        return icon;
    }

    private static void DrawControlImage(DrawingContext dc, string name)
    {
        static LinearGradientBrush Gradient(string start, string end) => new()
        {
            StartPoint = RelativePoint.TopLeft,
            EndPoint = RelativePoint.BottomRight,
            GradientStops = { new GradientStop(Color.Parse(start), 0), new GradientStop(Color.Parse(end), 1) }
        };

        var sky = Gradient("#70E5FF", "#1270E4");
        var cobalt = Gradient("#257EEF", "#3334A9");
        var paper = Gradient("#FFFFFF", "#C3E4FF");
        void Path(string data, IBrush fill) => dc.DrawGeometry(fill, null, StreamGeometry.Parse(data));
        void Window(double x, double y, IBrush frame)
        {
            dc.DrawRectangle(frame, null, new Rect(x, y, 43, 34), 5, 5);
            dc.DrawRectangle(paper, null, new Rect(x + 3, y + 9, 37, 22), 2, 2);
            for (var i = 0; i < 3; i++)
                dc.DrawEllipse(Brushes.White, null, new Point(x + 6 + 5 * i, y + 4.5), 1.3, 1.3);
        }

        switch (name)
        {
            case "CreateMultipleWindows":
                Window(3, 8, sky);
                Window(18, 23, cobalt);
                dc.DrawRectangle(sky, null, new Rect(24, 35, 10, 16), 2, 2);
                break;
            case "MapControl":
                Path("M4,24 L22,18 L22,52 L4,58 Z", sky);
                Path("M22,18 L41,25 L41,59 L22,52 Z", cobalt);
                Path("M41,25 L60,19 L60,53 L41,59 Z", Gradient("#68F1CD", "#12999B"));
                Path("M33,43 C28,36 18,26 18,19 A15,15 0 1 1 48,19 C48,26 38,36 33,43 Z",
                    Gradient("#FFAD60", "#CD184B"));
                dc.DrawEllipse(Brushes.White, null, new Point(33, 19), 6, 6);
                break;
            case "WebView2":
                Window(4, 9, cobalt);
                var center = new Point(40, 38);
                var line = new Pen(Brushes.White, 1.8);
                dc.DrawEllipse(sky, null, center, 21, 21);
                dc.DrawEllipse(null, line, center, 9, 19);
                dc.DrawEllipse(null, line, center, 19, 19);
                dc.DrawLine(line, new Point(21, 38), new Point(59, 38));
                break;
        }
    }
}
