using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SkiaSharp;
using WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.Gallery;

internal static partial class ExtendedSamples
{
    private static GalleryExampleSpec GraphicsSurface()
    {
        var panel = new SwapChainPanel { Height = 296 };
        var status = new TextBlock
        {
            Foreground = Brushes.White, FontSize = 13, VerticalAlignment = VerticalAlignment.Center
        };
        var toggle = new Button { Content = "Play", Width = 84, Classes = { "accent" } };
        var overlay = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(16), CornerRadius = new CornerRadius(8), Background = Brush.Parse("#DD0C1535"),
            Padding = new Thickness(8, 8, 16, 8),
            Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Children = { toggle, status } }
        };
        panel.Children.Add(overlay);
        var clock = new Stopwatch();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1000d / 60) };
        SKColor[] backgroundColors = [new(12, 17, 52), new(21, 34, 84), new(42, 18, 84)];
        SKColor[] strokeColors = [new(24, 161, 255), new(85, 246, 245), new(148, 87, 252), new(255, 167, 231)];
        double focus = 0.66;
        void Draw()
        {
            if (!panel.IsAttachedToVisualTree() || panel.PixelSize.Width <= 0 || panel.PixelSize.Height <= 0) return;
            double time = clock.Elapsed.TotalSeconds;
            panel.Present(frame =>
            {
                var info = new SKImageInfo(frame.Size.Width, frame.Size.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
                using var surface = SKSurface.Create(info, frame.Address, frame.RowBytes);
                var canvas = surface.Canvas;
                float width = frame.Size.Width, height = frame.Size.Height;
                using var background = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(width, height),
                    backgroundColors, null, SKShaderTileMode.Clamp);
                using var stroke = SKShader.CreateLinearGradient(new SKPoint(0, height), new SKPoint(width, 0),
                    strokeColors, null, SKShaderTileMode.Clamp);
                using var paint = new SKPaint { Shader = background, IsAntialias = true };
                canvas.DrawRect(0, 0, width, height, paint);
                paint.Shader = stroke;
                paint.BlendMode = SKBlendMode.Plus;
                paint.Style = SKPaintStyle.Stroke;
                paint.StrokeWidth = (float)(1.15 * panel.CompositionScaleY);
                using var curve = new SKPath();
                for (int i = 0; i < 64; i++)
                {
                    double phase = i / 63d;
                    curve.Rewind();
                    for (int j = 0; j <= 180; j++)
                    {
                        double x = j / 180d;
                        double amplitude = 0.08 + 0.23 * Math.Exp(-11 * (x - focus) * (x - focus));
                        var y = 0.47 + 0.26 * (phase - 0.5) +
                                amplitude * Math.Sin(x * 7.4 + phase * 3.4 - time * 1.2) +
                                0.10 * Math.Sin(phase * 5.1 - x * 4.8 + time * 0.9);
                        if (j == 0) curve.MoveTo(0, (float)y * height);
                        else curve.LineTo((float)x * width, (float)y * height);
                    }
                    paint.Color = SKColors.White.WithAlpha((byte)(45 + 125 * Math.Pow(Math.Cos(phase * Math.PI * 2), 4)));
                    canvas.DrawPath(curve, paint);
                }
                canvas.Flush();
            });
        }
        panel.PixelSizeChanged += (_, _) =>
        {
            status.Text = $"{panel.PixelSize.Width} × {panel.PixelSize.Height} px";
            Draw();
        };
        panel.AttachedToVisualTree += (_, _) => Dispatcher.UIThread.Post(Draw, DispatcherPriority.Loaded);
        panel.DetachedFromVisualTree += (_, _) => { timer.Stop(); clock.Stop(); toggle.Content = "Play"; };
        panel.PointerMoved += (_, e) =>
        {
            focus = Math.Clamp(e.GetPosition(panel).X / Math.Max(1, panel.Bounds.Width), 0, 1);
            if (!clock.IsRunning) Draw();
        };
        toggle.Click += (_, _) =>
        {
            if (clock.IsRunning) { clock.Stop(); timer.Stop(); toggle.Content = "Play"; }
            else { clock.Start(); timer.Start(); toggle.Content = "Pause"; }
        };
        timer.Tick += (_, _) => Draw();
        return new("Move the pointer over the surface or play the animation", panel, StretchSample: true,
            Source: """
                <winui:SwapChainPanel x:Name="Surface" Height="296">
                  <Button Content="Play" Margin="16" VerticalAlignment="Bottom" />
                </winui:SwapChainPanel>
                """);
    }
}
