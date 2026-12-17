using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Threading;

namespace WinUI.Avalonia.Controls;

public class ProgressRing : RangeBase
{
    public static readonly StyledProperty<bool> IsActiveProperty =
        AvaloniaProperty.Register<ProgressRing, bool>(nameof(IsActive), true);
    public static readonly StyledProperty<bool> IsIndeterminateProperty =
        AvaloniaProperty.Register<ProgressRing, bool>(nameof(IsIndeterminate), true);
    public static readonly StyledProperty<double> StrokeThicknessProperty =
        AvaloniaProperty.Register<ProgressRing, double>(nameof(StrokeThickness), 4);

    private double _rotation;
    private double _phase;
    private readonly DispatcherTimer _timer;
    private bool _attached;

    static ProgressRing()
    {
        AffectsRender<ProgressRing>(IsActiveProperty, IsIndeterminateProperty, StrokeThicknessProperty,
            RangeBase.ValueProperty, RangeBase.MinimumProperty, RangeBase.MaximumProperty, ForegroundProperty, BackgroundProperty);
        FocusableProperty.OverrideDefaultValue<ProgressRing>(false);
        MinWidthProperty.OverrideDefaultValue<ProgressRing>(24);
        MinHeightProperty.OverrideDefaultValue<ProgressRing>(24);
    }

    public ProgressRing()
    {
        _timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += OnTick;
    }

    public bool IsActive
    {
        get => GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public bool IsIndeterminate
    {
        get => GetValue(IsIndeterminateProperty);
        set => SetValue(IsIndeterminateProperty, value);
    }

    public double StrokeThickness
    {
        get => GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        UpdateTimer();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _attached = false;
        _timer.Stop();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsActiveProperty || change.Property == IsIndeterminateProperty || change.Property == IsVisibleProperty)
            UpdateTimer();
    }

    private void UpdateTimer()
    {
        if (IsActive && IsIndeterminate && IsVisible && _attached)
        {
            if (!_timer.IsEnabled)
                _timer.Start();
        }
        else
        {
            _timer.Stop();
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        _rotation = (_rotation + 4.5) % 360;
        _phase += 0.07;
        InvalidateVisual();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? 32 : availableSize.Width;
        var height = double.IsInfinity(availableSize.Height) ? 32 : availableSize.Height;
        return new Size(width, height);
    }

    public override void Render(DrawingContext context)
    {
        if (!IsActive)
            return;

        var size = Math.Min(Bounds.Width, Bounds.Height);
        var thickness = StrokeThickness;
        var radius = Math.Max(0, size / 2 - thickness / 2);
        if (radius <= 0 || !double.IsFinite(thickness) || thickness <= 0)
            return;

        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        var foreground = ResolveForeground();
        var pen = new Pen(foreground, thickness, lineCap: PenLineCap.Round);

        if (IsIndeterminate)
        {
            if (Background is { } background)
                context.DrawEllipse(null, new Pen(background, thickness), center, radius, radius);
            var sweep = 78 + 52 * Math.Sin(_phase);
            var secondSweep = 78 + 52 * Math.Sin(_phase + Math.PI);
            DrawArc(context, center, radius, _rotation - 90, sweep, pen);
            DrawArc(context, center, radius, _rotation + 90, secondSweep, pen);
            return;
        }

        var track = Background ?? FindBrush("ControlStrongFillColorDefaultBrush", new SolidColorBrush(Color.FromArgb(40, 128, 128, 128)));
        context.DrawEllipse(null, new Pen(track, thickness), center, radius, radius);
        var range = Maximum - Minimum;
        var fraction = range <= 0 ? 0 : Math.Clamp((Value - Minimum) / range, 0, 1);
        if (fraction > 0)
            DrawArc(context, center, radius, -90, 360 * fraction, pen);
    }

    private static void DrawArc(DrawingContext context, Point center, double radius, double startAngle, double sweepAngle, IPen pen)
    {
        if (sweepAngle <= 0)
            return;
        sweepAngle = Math.Min(sweepAngle, 359.99);
        var start = PointOnCircle(center, radius, startAngle);
        var end = PointOnCircle(center, radius, startAngle + sweepAngle);
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(start, false);
            ctx.ArcTo(end, new Size(radius, radius), 0, sweepAngle > 180, SweepDirection.Clockwise);
        }
        context.DrawGeometry(null, pen, geometry);
    }

    private static Point PointOnCircle(Point center, double radius, double angle)
    {
        var radians = angle * Math.PI / 180;
        return new Point(center.X + radius * Math.Cos(radians), center.Y + radius * Math.Sin(radians));
    }

    private IBrush ResolveForeground()
    {
        if (Foreground is { } brush)
            return brush;
        return FindBrush("AccentFillColorDefaultBrush", Brushes.DodgerBlue);
    }

    private IBrush FindBrush(string key, IBrush fallback)
    {
        return this.TryFindResource(key, ActualThemeVariant, out var value) && value is IBrush brush ? brush : fallback;
    }
}
