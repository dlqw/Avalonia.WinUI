using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public sealed class SliderPresenter : Decorator
{
    public static readonly StyledProperty<IBrush?> TickBrushProperty =
        AvaloniaProperty.Register<SliderPresenter, IBrush?>(nameof(TickBrush));

    public IBrush? TickBrush
    {
        get => GetValue(TickBrushProperty);
        set => SetValue(TickBrushProperty, value);
    }

    static SliderPresenter() => AffectsRender<SliderPresenter>(TickBrushProperty);

    protected override Size MeasureOverride(Size availableSize)
    {
        Child?.Measure(availableSize);
        var thumb = Child?.DesiredSize ?? default;
        return TemplatedParent is Slider { Horizontal: false }
            ? new Size(32.8, thumb.Height) : new Size(thumb.Width, 32.8);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (TemplatedParent is Slider slider && Child is { } thumb)
        {
            var size = thumb.DesiredSize;
            var fraction = slider.Inverted ? 1 - slider.Fraction : slider.Fraction;
            var x = (finalSize.Width - size.Width) * (slider.Horizontal ? fraction : .5);
            var y = (finalSize.Height - size.Height) * (slider.Horizontal ? .5 : fraction);
            thumb.Arrange(new Rect(new Point(x, y), size));
        }
        return finalSize;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.DrawRectangle(Brushes.Transparent, null, new Rect(Bounds.Size));
        if (TemplatedParent is not Slider slider || Child is not { } thumb) return;
        var horizontal = slider.Horizontal;
        var size = Bounds.Size;
        var track = horizontal ? new Rect(0, size.Height / 2 - 2, size.Width, 4)
            : new Rect(size.Width / 2 - 2, 0, 4, size.Height);
        if (slider is ColorSlider color)
        {
            color.DrawGradient(context, track);
            return;
        }

        context.DrawRectangle(slider.Background, null, track, 2, 2);
        var start = slider.Inverted ? thumb.Bounds.Center : default;
        var end = slider.Inverted ? new Point(size.Width, size.Height) : thumb.Bounds.Center;
        var fill = horizontal ? new Rect(start.X, track.Y, end.X - start.X, 4)
            : new Rect(track.X, start.Y, 4, end.Y - start.Y);
        if (fill.Width > 0 && fill.Height > 0)
            context.DrawRectangle(slider.Foreground, null, fill, 2, 2);

        SliderTicks.Draw(context, size, horizontal, slider.Inverted,
            horizontal ? thumb.Bounds.Width : thumb.Bounds.Height, slider.Maximum - slider.Minimum,
            slider.TickFrequency, slider.TickPlacement, TickBrush, TopLevel.GetTopLevel(this)?.RenderScaling ?? 1);
    }
}
