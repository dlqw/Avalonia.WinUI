using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using Placement = WinUI.Avalonia.Controls.TickPlacement;
using AvaloniaTickPlacement = Avalonia.Controls.TickPlacement;

namespace WinUI.Avalonia.Controls;

public sealed class SliderTicks : Control
{
    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<SliderTicks, double>(nameof(Minimum));

    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<SliderTicks, double>(nameof(Maximum), 100);

    public static readonly StyledProperty<double> TickFrequencyProperty =
        AvaloniaProperty.Register<SliderTicks, double>(nameof(TickFrequency));

    public static readonly StyledProperty<AvaloniaTickPlacement> TickPlacementProperty =
        AvaloniaProperty.Register<SliderTicks, AvaloniaTickPlacement>(nameof(TickPlacement));

    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<SliderTicks, Orientation>(nameof(Orientation), Orientation.Horizontal);

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<SliderTicks>();

    static SliderTicks()
    {
        AffectsRender<SliderTicks>(MinimumProperty, MaximumProperty, TickFrequencyProperty,
            TickPlacementProperty, IsDirectionReversedProperty, OrientationProperty, ForegroundProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<SliderTicks>(false);
        FocusableProperty.OverrideDefaultValue<SliderTicks>(false);
    }

    public double Minimum
    {
        get => GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public double TickFrequency
    {
        get => GetValue(TickFrequencyProperty);
        set => SetValue(TickFrequencyProperty, value);
    }

    public AvaloniaTickPlacement TickPlacement
    {
        get => GetValue(TickPlacementProperty);
        set => SetValue(TickPlacementProperty, value);
    }

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public static readonly StyledProperty<bool> IsDirectionReversedProperty =
        AvaloniaProperty.Register<SliderTicks, bool>(nameof(IsDirectionReversed));

    public bool IsDirectionReversed
    {
        get => GetValue(IsDirectionReversedProperty);
        set => SetValue(IsDirectionReversedProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        Draw(context, Bounds.Size, horizontal, horizontal ? IsDirectionReversed : !IsDirectionReversed,
            18, Maximum - Minimum, TickFrequency, (Placement)TickPlacement, Foreground,
            TopLevel.GetTopLevel(this)?.RenderScaling ?? 1);
    }

    internal static void Draw(DrawingContext context, Size size, bool horizontal, bool inverted,
        double grip, double range, double frequency, Placement placement, IBrush? brush, double scale)
    {
        if (!(frequency > 0 && range > 0) || brush is null || placement == Placement.None) return;
        var length = horizontal ? size.Width : size.Height;
        var center = (horizontal ? size.Height : size.Width) / 2;
        var span = length - grip;
        if (span <= 0) return;
        var spacing = span / Math.Max(1, range / frequency);
        if (!(spacing > 0)) return;
        // Thin dense ticks by an integral multiple of the interval. Never iterate over the value range.
        spacing *= Math.Ceiling(20 / spacing);
        var pixel = 1 / scale;
        var count = (int)Math.Floor(span / spacing + 1e-9);
        for (int i = 0; i <= count; i++)
        {
            var distance = (grip - pixel) / 2 + i * spacing;
            var offset = Math.Round((inverted ? length - pixel - distance : distance) * scale) / scale;
            if (placement is Placement.TopLeft or Placement.Outside) Mark(center - 8);
            if (placement is Placement.BottomRight or Placement.Outside) Mark(center + 8);
            if (placement == Placement.Inline) Mark(center);

            void Mark(double cross)
            {
                var bounds = horizontal ? new Rect(offset, cross - 2, pixel, 4) : new Rect(cross - 2, offset, 4, pixel);
                context.DrawRectangle(brush, null, bounds);
            }
        }
    }
}
