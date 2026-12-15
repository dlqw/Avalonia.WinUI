using Avalonia;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public class PathIcon : IconElement
{
    public static readonly StyledProperty<Geometry?> DataProperty =
        AvaloniaProperty.Register<PathIcon, Geometry?>(nameof(Data));

    static PathIcon()
    {
        AffectsMeasure<PathIcon>(DataProperty);
        AffectsRender<PathIcon>(DataProperty, ForegroundProperty);
    }

    public Geometry? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var bounds = Data?.Bounds ?? default;
        return new Size(
            double.IsInfinity(availableSize.Width) ? Math.Max(0, bounds.Width) : Math.Min(availableSize.Width, Math.Max(0, bounds.Width)),
            double.IsInfinity(availableSize.Height) ? Math.Max(0, bounds.Height) : Math.Min(availableSize.Height, Math.Max(0, bounds.Height)));
    }

    public override void Render(DrawingContext context)
    {
        if (Data is not { } geometry || Bounds.Width <= 0 || Bounds.Height <= 0)
            return;

        var bounds = geometry.Bounds;
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return;

        var scale = Math.Min(Bounds.Width / bounds.Width, Bounds.Height / bounds.Height);
        var tx = (Bounds.Width - bounds.Width * scale) / 2 - bounds.X * scale;
        var ty = (Bounds.Height - bounds.Height * scale) / 2 - bounds.Y * scale;
        using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(tx, ty)))
            context.DrawGeometry(ResolveForeground(), null, geometry);
    }
}
