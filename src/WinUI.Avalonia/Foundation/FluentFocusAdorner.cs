using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace WinUI.Avalonia.Foundation;

public sealed class FluentFocusAdorner : Control
{
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        AvaloniaProperty.Register<FluentFocusAdorner, CornerRadius>(nameof(CornerRadius), new CornerRadius(7));

    public static readonly StyledProperty<double> OffsetProperty =
        AvaloniaProperty.Register<FluentFocusAdorner, double>(nameof(Offset), -3);

    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public double Offset
    {
        get => GetValue(OffsetProperty);
        set => SetValue(OffsetProperty, value);
    }

    static FluentFocusAdorner()
    {
        AffectsRender<FluentFocusAdorner>(CornerRadiusProperty, OffsetProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<FluentFocusAdorner>(false);
        FocusableProperty.OverrideDefaultValue<FluentFocusAdorner>(false);
    }

    public override void Render(DrawingContext context)
    {
        var outer = FindBrush("FocusStrokeColorOuterBrush", Brushes.White);
        var inner = FindBrush("FocusStrokeColorInnerBrush", Brushes.Black);
        var d = Offset;
        var rect = new Rect(-d, -d, Bounds.Width + d * 2, Bounds.Height + d * 2);
        if (rect.Width <= 0 || rect.Height <= 0)
            return;

        var radius = CornerRadius;
        var outerRadius = new CornerRadius(
            Math.Max(0, radius.TopLeft - d),
            Math.Max(0, radius.TopRight - d),
            Math.Max(0, radius.BottomRight - d),
            Math.Max(0, radius.BottomLeft - d));

        var outerPen = new Pen(outer, 2);
        var innerPen = new Pen(inner, 1);
        context.DrawRectangle(null, outerPen, new RoundedRect(rect.Deflate(1), outerRadius));
        context.DrawRectangle(null, innerPen, new RoundedRect(rect.Deflate(2.5), outerRadius));
    }

    private IBrush FindBrush(string key, IBrush fallback)
    {
        return this.TryFindResource(key, ActualThemeVariant, out var value) && value is IBrush brush
            ? brush
            : fallback;
    }
}
