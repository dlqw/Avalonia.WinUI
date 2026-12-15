using Avalonia;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public class ImageIcon : IconElement
{
    public static readonly StyledProperty<IImage?> SourceProperty =
        AvaloniaProperty.Register<ImageIcon, IImage?>(nameof(Source));

    public static readonly StyledProperty<Stretch> StretchProperty =
        AvaloniaProperty.Register<ImageIcon, Stretch>(nameof(Stretch), Stretch.Uniform);

    static ImageIcon()
    {
        AffectsMeasure<ImageIcon>(SourceProperty);
        AffectsRender<ImageIcon>(SourceProperty, StretchProperty);
    }

    public IImage? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public Stretch Stretch
    {
        get => GetValue(StretchProperty);
        set => SetValue(StretchProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize) =>
        MeasureIconSource(availableSize, Source?.Size ?? default);

    public override void Render(DrawingContext context)
    {
        if (Source is not { } source || Bounds.Width <= 0 || Bounds.Height <= 0)
            return;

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
        var destination = new Rect((target.Width - width) / 2, (target.Height - height) / 2, width, height);
        context.DrawImage(source, sourceRect, destination);
    }
}
