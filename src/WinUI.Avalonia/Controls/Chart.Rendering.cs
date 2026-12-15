using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public partial class Chart
{
    private static readonly IBrush[] Palette =
    [
        Brush.Parse("#3089DB"), Brush.Parse("#AD68DE"), Brush.Parse("#13A08F"),
        Brush.Parse("#E47E35"), Brush.Parse("#DD557E"), Brush.Parse("#7681E4")
    ];

    private static IBrush ColorOf(Trace trace, int index) => trace.Series.Stroke ??
        (trace.Series as BarSeries)?.Fill ?? Palette[index % Palette.Length];

    private static FormattedText Format(string text, IBrush brush, bool bold = false) =>
        new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            bold ? new Typeface(FontFamily.Default, weight: FontWeight.SemiBold) : Typeface.Default, 12, brush);

    private static void Text(DrawingContext context, string text, IBrush brush, Point at, double align = 0.5)
    {
        var label = Format(text, brush);
        context.DrawText(label, new Point(at.X - label.Width * align, at.Y - label.Height / 2));
    }

    public override void Render(DrawingContext context)
    {
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        _plot = default;
        if (Bounds.Width < 40 || Bounds.Height < 40 || Count == 0) return;
        var ink = this.TryFindResource("TextFillColorPrimaryBrush", ActualThemeVariant, out var resource)
            && resource is IBrush brush ? brush : Brushes.Gray;
        using var opacity = context.PushOpacity(IsEffectivelyEnabled ? 1 : 0.5);
        var top = ShowLegend ? DrawLegend(context, ink) : 0;
        var bottom = 10d;
        var left = 12d;
        var right = 18d;
        var axes = new List<(ChartScale Scale, bool Horizontal, bool Far, double Offset)>();
        var first = true;
        foreach (var scale in _vertical.Where(s => s.Axis.IsVisible))
        {
            var width = (scale.Axis.ShowTickLabels
                ? Math.Min(Bounds.Width / 4, scale.Ticks.Select(t => Format(t.Label, ink).Width).DefaultIfEmpty().Max()) + 14 : 4)
                + (string.IsNullOrEmpty(scale.Axis.Label) ? 0 : 20);
            axes.Add((scale, false, !first, first ? 0 : right - 18));
            if (first) left += width;
            else right += width;
            first = false;
        }
        first = true;
        var extraTop = 0d;
        foreach (var scale in _horizontal.Where(s => s.Axis.IsVisible))
        {
            var height = (scale.Axis.ShowTickLabels ? 24 : 4) + (string.IsNullOrEmpty(scale.Axis.Label) ? 0 : 20);
            axes.Add((scale, true, !first, first ? 0 : extraTop));
            if (first) bottom += height;
            else extraTop += height;
            first = false;
        }
        top += extraTop + 23;
        if (Bounds.Width <= left + right || Bounds.Height <= top + bottom) return;
        _plot = new Rect(left, top, Bounds.Width - left - right, Bounds.Height - top - bottom);
        foreach (var axis in axes)
            DrawAxis(context, axis.Scale, axis.Horizontal, axis.Far, axis.Offset, ink);
        if (SelectedIndex >= 0 && _traces.FirstOrDefault(t => t.Count > SelectedIndex) is { } selected)
        {
            var scale = selected.Independent;
            var center = scale.Position(selected.Labels[SelectedIndex]);
            var width = scale.Axis is CategoryAxis ? scale.Step : Math.Min(0.05, scale.Step);
            if (center is >= 0 and <= 1)
            {
                using var clip = context.PushClip(_plot);
                using var fade = context.PushOpacity(0.08);
                var rect = selected.Horizontal
                    ? new Rect(_plot.Left, Y(center + width / 2), _plot.Width, _plot.Height * width)
                    : new Rect(X(center - width / 2), _plot.Top, _plot.Width * width, _plot.Height);
                context.FillRectangle(ink, rect);
            }
        }
        // Draw fills before strokes and labels so series later in the collection cannot obscure another label.
        for (var layer = 0; layer < 3; layer++)
            for (var i = 0; i < _traces.Count; i++)
                DrawSeries(context, _traces[i], i, layer, ink);
    }

    private double X(double fraction) => _plot.Left + _plot.Width * fraction;
    private double Y(double fraction) => _plot.Bottom - _plot.Height * fraction;

    private double DrawLegend(DrawingContext context, IBrush ink)
    {
        var x = 12d;
        var y = 4d;
        if (!string.IsNullOrEmpty(LegendTitle))
        {
            var heading = Format(LegendTitle, ink, true);
            context.DrawText(heading, new Point(x, y));
            x += heading.Width + 24;
        }
        for (var i = 0; i < _traces.Count; i++)
        {
            var trace = _traces[i];
            var label = trace.Series.Title;
            if (SelectedIndex >= 0 && SelectedIndex < trace.Count && ChartScale.Number(trace.Values[SelectedIndex]) is var value &&
                double.IsFinite(value)) label += $"   {value:0.##}";
            var text = Format(label, ink);
            if (x > 12 && x + text.Width + 16 > Bounds.Width - 8) { x = 12; y += 22; }
            context.DrawEllipse(ColorOf(trace, i), null, new Point(x + 5, y + 8), 5, 5);
            context.DrawText(text, new Point(x + 17, y));
            x += text.Width + 40;
        }
        return y + 20;
    }

    private void DrawAxis(DrawingContext context, ChartScale scale, bool horizontal, bool far, double offset, IBrush ink)
    {
        var axis = scale.Axis;
        var origin = horizontal ? far ? _plot.Top - offset : _plot.Bottom + offset
            : far ? _plot.Right + offset : _plot.Left - offset;
        var sign = horizontal != far ? 1 : -1;
        Point At(double value, double shift = 0) => horizontal
            ? new Point(X(value), origin + shift * sign)
            : new Point(origin + shift * sign, Y(value));
        void Grid(double position, bool minor)
        {
            var color = minor ? axis.GridLineMinorBrush : axis.GridLineMajorBrush;
            using var fade = context.PushOpacity(color is not null ? 1 : minor ? 0.065 : 0.14);
            context.DrawLine(new Pen(color ?? ink), horizontal ? new Point(X(position), _plot.Top) : new Point(_plot.Left, Y(position)),
                horizontal ? new Point(X(position), _plot.Bottom) : new Point(_plot.Right, Y(position)));
        }
        var pixels = horizontal ? _plot.Width : _plot.Height;
        var stride = Math.Max(1, (int)Math.Ceiling(scale.Ticks.Count * (horizontal ? 44 : 20) / pixels));
        var maxLabelWidth = 0d;
        double? previous = null;
        for (var i = 0; i < scale.Ticks.Count; i += stride)
        {
            var (position, label) = scale.Ticks[i];
            if (position is < 0 or > 1 || !double.IsFinite(position)) continue;
            if (axis.GridLines != GridLines.None) Grid(position, false);
            if (axis.GridLines == GridLines.Minor && i + stride < scale.Ticks.Count)
                Grid((position + scale.Ticks[i + stride].Position) / 2, true);
            if (axis.ShowTickMarks) context.DrawLine(new Pen(axis.TickBrush ?? ink), At(position), At(position, 4));
            if (!axis.ShowTickLabels) continue;
            var formatted = Format(label, axis.TickLabelBrush ?? ink);
            var p = At(position, horizontal ? 15 : 9);
            var x = p.X - (horizontal ? formatted.Width / 2 : far ? 0 : formatted.Width);
            if (horizontal)
            {
                x = Math.Clamp(x, 0, Math.Max(0, Bounds.Width - formatted.Width));
                if (previous is { } last && x < last + 6) continue;
                previous = x + formatted.Width;
            }
            maxLabelWidth = Math.Max(maxLabelWidth, formatted.Width);
            context.DrawText(formatted, new Point(x, p.Y - formatted.Height / 2));
        }
        if (axis.AxisLineBrush is { } axisBrush)
            context.DrawLine(new Pen(axisBrush), At(0), At(1));
        if (string.IsNullOrEmpty(axis.Label)) return;
        var center = At(0.5, axis.ShowTickLabels ? horizontal ? 34 : maxLabelWidth + 23 : 14);
        if (horizontal) Text(context, axis.Label, ink, center);
        else
        {
            using var transform = context.PushTransform(Matrix.CreateRotation(-Math.PI / 2) * Matrix.CreateTranslation(center.X, center.Y));
            Text(context, axis.Label, ink, default);
        }
    }

    private void DrawSeries(DrawingContext context, Trace trace, int index, int layer, IBrush ink)
    {
        var series = trace.Series;
        if (layer == 0 && series.Kind == ChartSeriesKind.Line || layer == 1 && trace.Bars) return;
        var color = ColorOf(trace, index);
        var dash = series.StrokeDashStyle switch
        {
            StrokeDashStyle.Dash => DashStyle.Dash,
            StrokeDashStyle.Dot => DashStyle.Dot,
            StrokeDashStyle.DashDot => DashStyle.DashDot,
            StrokeDashStyle.DashDotDot => DashStyle.DashDotDot,
            _ => null
        };
        var pen = new Pen(color, Math.Max(0, series.StrokeThickness), dash, PenLineCap.Round, PenLineJoin.Round);
        var barCount = _traces.Count(t => t.Bars && t.Independent == trace.Independent);
        var slot = _traces.Take(index).Count(t => t.Bars && t.Independent == trace.Independent);
        var band = trace.Independent.Step * (trace.Horizontal ? _plot.Height : _plot.Width) * 0.7;
        var width = band / Math.Max(1, barCount);
        var baseline = Math.Clamp(trace.Dependent.Position(0), 0, 1);
        var zero = trace.Horizontal ? X(baseline) : Y(baseline);
        using var clip = context.PushClip(layer < 2 ? _plot : new Rect(Bounds.Size));
        var run = new List<Point>();
        void Flush()
        {
            if (run.Count < 2) { run.Clear(); return; }
            var path = new StreamGeometry();
            using (var draw = path.Open())
            {
                draw.BeginFigure(layer == 0 ? run[0].WithY(zero) : run[0], layer == 0);
                if (layer == 0) draw.LineTo(run[0]);
                for (var i = 1; i < run.Count; i++) draw.LineTo(run[i]);
                if (layer == 0) draw.LineTo(run[^1].WithY(zero));
                draw.EndFigure(layer == 0);
            }
            var fill = (series as AreaSeries)?.Fill;
            using var alpha = context.PushOpacity(layer == 0 && fill is null ? 0.18 : 1);
            context.DrawGeometry(layer == 0 ? fill ?? color : null, layer == 1 ? pen : null, path);
            run.Clear();
        }
        for (var i = 0; i < trace.Count; i++)
        {
            var u = trace.Independent.Position(trace.Labels[i]);
            var v = trace.Dependent.Position(trace.Values[i]);
            if (!double.IsFinite(u) || !double.IsFinite(v)) { Flush(); continue; }
            var shift = trace.Bars ? (slot + 0.5) * width - band / 2 : 0;
            var point = trace.Horizontal ? new Point(X(v), Y(u) + shift) : new Point(X(u) + shift, Y(v));
            if (layer < 2)
            {
                if (!trace.Bars) { run.Add(point); continue; }
                if (!double.IsFinite(zero)) continue;
                var rect = trace.Horizontal
                    ? new Rect(Math.Min(zero, point.X), point.Y - width * 0.45, Math.Abs(point.X - zero), width * 0.9)
                    : new Rect(point.X - width * 0.45, Math.Min(zero, point.Y), width * 0.9, Math.Abs(point.Y - zero));
                var fill = (series as BarSeries)?.Fill;
                context.DrawRectangle(fill ?? color, fill is not null && series.Stroke is not null ? pen : null, rect, 3, 3);
                continue;
            }
            if (u is < 0 or > 1 || v is < 0 or > 1) continue;
            series.DataMarkerOverrides.TryGetValue((uint)i, out var marker);
            if (marker is not null || !trace.Bars && (ShowMarkers && series.ShowDataMarkers || i == SelectedIndex) ||
                series is BarSeries { ShowDataMarkers: true } && ShowMarkers)
                DrawMarker(context, marker?.Shape ?? series.MarkerShape, marker?.Brush ?? series.DataMarkerBrush ?? color,
                    point, i == SelectedIndex ? 6 : 3.5);
            series.DataLabelOverrides.TryGetValue((uint)i, out var label);
            if (ShowDataLabels || series.ShowDataLabels || label is not null)
            {
                var text = label?.Text ?? ChartScale.Number(trace.Values[i]).ToString("0.##");
                var at = trace.Horizontal ? point.WithX(point.X + (v >= baseline ? 7 : -7))
                    : point.WithY(point.Y - (v >= baseline ? 14 : -14));
                Text(context, text, label?.Brush ?? series.DataLabelBrush ?? ink, at, trace.Horizontal ? v >= baseline ? 0 : 1 : 0.5);
            }
        }
        Flush();
    }

    private static void DrawMarker(DrawingContext context, MarkerShape shape, IBrush brush, Point p, double r)
    {
        Point At(double x, double y) => new(p.X + x * r, p.Y + y * r);
        var pen = new Pen(brush, 1.8, lineCap: PenLineCap.Round);
        switch (shape)
        {
            case MarkerShape.Circle: context.DrawEllipse(brush, null, p, r, r); break;
            case MarkerShape.Square: context.FillRectangle(brush, new Rect(At(-1, -1), At(1, 1))); break;
            case MarkerShape.Diamond:
            case MarkerShape.Triangle:
                var path = new StreamGeometry();
                using (var draw = path.Open())
                {
                    var diamond = shape == MarkerShape.Diamond;
                    draw.BeginFigure(At(0, -1.25), true);
                    draw.LineTo(At(1.15, diamond ? 0 : 1));
                    if (diamond) draw.LineTo(At(0, 1.25));
                    draw.LineTo(At(-1.15, diamond ? 0 : 1));
                    draw.EndFigure(true);
                }
                context.DrawGeometry(brush, null, path);
                break;
            case MarkerShape.X:
            case MarkerShape.Plus:
            case MarkerShape.Asterisk:
                if (shape != MarkerShape.Plus)
                {
                    context.DrawLine(pen, At(-1, -1), At(1, 1));
                    context.DrawLine(pen, At(1, -1), At(-1, 1));
                }
                if (shape != MarkerShape.X)
                {
                    context.DrawLine(pen, At(0, -1), At(0, 1));
                    context.DrawLine(pen, At(-1, 0), At(1, 0));
                }
                break;
            case MarkerShape.ShortDash:
            case MarkerShape.LongDash:
                var span = shape == MarkerShape.ShortDash ? 1 : 2;
                context.DrawLine(pen, At(-span, 0), At(span, 0));
                break;
        }
    }
}
