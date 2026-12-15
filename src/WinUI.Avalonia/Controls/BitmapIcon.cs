using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace WinUI.Avalonia.Controls;

public class BitmapIcon : IconElement
{
    public static readonly StyledProperty<IImage?> SourceProperty =
        AvaloniaProperty.Register<BitmapIcon, IImage?>(nameof(Source));

    public static readonly StyledProperty<bool> ShowAsMonochromeProperty =
        AvaloniaProperty.Register<BitmapIcon, bool>(nameof(ShowAsMonochrome), true);

    public static readonly StyledProperty<Uri?> UriSourceProperty =
        AvaloniaProperty.Register<BitmapIcon, Uri?>(nameof(UriSource));

    public static readonly StyledProperty<Stretch> StretchProperty =
        AvaloniaProperty.Register<BitmapIcon, Stretch>(nameof(Stretch), Stretch.Uniform);

    static BitmapIcon()
    {
        AffectsMeasure<BitmapIcon>(SourceProperty);
        AffectsRender<BitmapIcon>(SourceProperty, ShowAsMonochromeProperty, StretchProperty, ForegroundProperty);
    }

    public IImage? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public Uri? UriSource
    {
        get => GetValue(UriSourceProperty);
        set => SetValue(UriSourceProperty, value);
    }

    public bool ShowAsMonochrome
    {
        get => GetValue(ShowAsMonochromeProperty);
        set => SetValue(ShowAsMonochromeProperty, value);
    }

    public Stretch Stretch
    {
        get => GetValue(StretchProperty);
        set => SetValue(StretchProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == UriSourceProperty)
        {
            Source = ImageAssetLoader.Load(UriSource);
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    protected override Size MeasureOverride(Size availableSize) =>
        MeasureIconSource(availableSize, Source?.Size ?? default);

    public override void Render(DrawingContext context)
    {
        if (Source is not { } source || Bounds.Width <= 0 || Bounds.Height <= 0)
            return;

        if (!ShowAsMonochrome)
        {
            DrawStretched(context, source);
            return;
        }

        if (source is not IImageBrushSource brushSource)
        {
            DrawStretched(context, source);
            return;
        }

        var brush = new ImageBrush(brushSource)
        {
            Stretch = Stretch,
            AlignmentX = AlignmentX.Center,
            AlignmentY = AlignmentY.Center,
        };
        using (context.PushOpacityMask(brush, new Rect(Bounds.Size)))
            context.FillRectangle(ResolveForeground(), new Rect(Bounds.Size));
    }

    private void DrawStretched(DrawingContext context, IImage source)
    {
        var target = new Rect(Bounds.Size);
        var sourceRect = new Rect(source.Size);
        if (Stretch == Stretch.Fill)
        {
            context.DrawImage(source, sourceRect, target);
            return;
        }

        var scale = Stretch == Stretch.UniformToFill
            ? Math.Max(target.Width / source.Size.Width, target.Height / source.Size.Height)
            : Math.Min(target.Width / source.Size.Width, target.Height / source.Size.Height);
        var width = source.Size.Width * scale;
        var height = source.Size.Height * scale;
        var dest = new Rect((target.Width - width) / 2, (target.Height - height) / 2, width, height);
        context.DrawImage(source, sourceRect, dest);
    }
}

internal static class ImageAssetLoader
{
    public static IImage? Load(Uri? uri)
    {
        if (uri is null)
            return null;
        try
        {
            using var stream = AssetLoader.Open(uri);
            return new Bitmap(stream);
        }
        catch
        {
            return null;
        }
    }
}

