using System.Globalization;

namespace WinUI.Avalonia.Controls;

/// <summary>A single shared coordinate system for all series bound to one axis.</summary>
internal sealed class ChartScale(CartesianAxis axis)
{
    private readonly Dictionary<object, int> _positions = [];
    private double _min;
    private double _max;
    private double _padding;
    private TimeSpan _offset;
    public CartesianAxis Axis { get; } = axis;
    public List<(double Position, string Label)> Ticks { get; } = [];
    public double Step { get; private set; } = 1;

    internal static double Number(object? value)
    {
        if (value is null) return double.NaN;
        if (value is DateTimeOffset stamp) return stamp.ToUnixTimeMilliseconds();
        if (value is DateTime date) return new DateTimeOffset(date).ToUnixTimeMilliseconds();
        if (value is not IConvertible convertible) return double.NaN;
        try { return convertible.ToDouble(CultureInfo.CurrentCulture); }
        catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException) { return double.NaN; }
    }

    public void SetRange(IEnumerable<object?> samples, bool includeZero, bool padEnds)
    {
        if (Axis is CategoryAxis category)
        {
            var labels = samples.OfType<object>().Distinct().ToArray();
            if (category.SortKey == CategorySortKey.Value)
                labels = labels.OrderBy(x => x, Comparer<object>.Create((a,b) =>
                    a.GetType() == b.GetType() && a is IComparable comparable
                        ? comparable.CompareTo(b) : string.Compare(a.ToString(), b.ToString(), StringComparison.CurrentCulture))).ToArray();
            if (category.SortOrder == SortOrder.Descending) Array.Reverse(labels);
            Step = 1d / Math.Max(1, labels.Length);
            for (var i = 0; i < labels.Length; i++)
            {
                _positions[labels[i]] = i;
                Ticks.Add(((i + 0.5) * Step, labels[i].ToString() ?? string.Empty));
            }
            return;
        }

        var inputs = samples.ToArray();
        var numbers = inputs.Select(Number).Where(double.IsFinite).Distinct().Order().ToArray();
        if (numbers.Length == 0) return;
        _min = numbers[0];
        _max = numbers[^1];
        if (Axis is DateTimeAxis dates)
        {
            _offset = dates.Minimum?.Offset ?? inputs.OfType<DateTimeOffset>().FirstOrDefault().Offset;
            if (dates.Minimum is { } start) _min = start.ToUnixTimeMilliseconds();
            if (dates.Maximum is { } end) _max = end.ToUnixTimeMilliseconds();
            if (_max <= _min) _max = _min + TimeSpan.FromDays(1).TotalMilliseconds;
        }
        else
        {
            if (includeZero) { _min = Math.Min(0, _min); _max = Math.Max(0, _max); }
            if (Axis is LinearAxis linear)
            {
                if (linear.Minimum is { } low && double.IsFinite(low)) _min = low;
                if (linear.Maximum is { } high && double.IsFinite(high)) _max = high;
            }
            if (_max <= _min) _max = _min + 1;
        }
        var span = _max - _min;
        if (!double.IsFinite(span) || span <= 0) return;
        if (padEnds)
        {
            var gap = numbers.Zip(numbers.Skip(1), (a, b) => b - a).DefaultIfEmpty(span).Min();
            _padding = Math.Min(gap, span) / 2;
            Step = 2 * _padding / (span + 2 * _padding);
        }
        if (Axis is DateTimeAxis calendar)
        {
            DateTicks(calendar, span);
            return;
        }
        var spacing = (Axis as LinearAxis)?.Spacing;
        var delta = spacing is > 0 && double.IsFinite(spacing.Value) ? spacing.Value : span / 4;
        // Limit tick generation on tiny configured increments without accumulating floating-point error.
        var stride = Math.Max(1, Math.Ceiling(span / delta / 512));
        for (var i = 0; i <= 512; i++)
        {
            var tick = _min + i * stride * delta;
            if (!double.IsFinite(tick) || tick > _max + span * 1e-12) break;
            Ticks.Add((Normalize(tick), tick.ToString("G5", CultureInfo.CurrentCulture)));
        }
    }

    private void DateTicks(DateTimeAxis axis, double span)
    {
        var days = TimeSpan.FromMilliseconds(Math.Min(span, TimeSpan.MaxValue.TotalMilliseconds / 2)).TotalDays;
        var interval = axis.IntervalType == DateTimeIntervalType.Auto
            ? days switch { <= 14 => DateTimeIntervalType.Day, <= 70 => DateTimeIntervalType.Week,
                <= 730 => DateTimeIntervalType.Month, _ => DateTimeIntervalType.Year } : axis.IntervalType;
        var format = string.IsNullOrEmpty(axis.LabelFormat)
            ? interval switch { DateTimeIntervalType.Month => "MMM yy", DateTimeIntervalType.Year => "yyyy", _ => "MMM d" }
            : axis.LabelFormat;
        var units = interval switch { DateTimeIntervalType.Day => days, DateTimeIntervalType.Week => days / 7,
            DateTimeIntervalType.Month => days / 30, _ => days / 365 };
        var jump = Math.Max(1, (int)Math.Ceiling(units / 256));
        try
        {
            var first = DateTimeOffset.FromUnixTimeMilliseconds((long)_min).ToOffset(_offset);
            for (var i = 0; i <= 256; i++)
            {
                var tick = interval switch
                {
                    DateTimeIntervalType.Month => first.AddMonths(i * jump),
                    DateTimeIntervalType.Year => first.AddYears(i * jump),
                    DateTimeIntervalType.Week => first.AddDays(7 * i * jump),
                    _ => first.AddDays(i * jump)
                };
                if (tick.ToUnixTimeMilliseconds() > _max) break;
                string label;
                try { label = tick.ToString(format, CultureInfo.CurrentCulture); }
                catch (FormatException) { label = tick.ToString("d"); }
                Ticks.Add((Normalize(tick.ToUnixTimeMilliseconds()), label));
            }
        }
        catch (ArgumentOutOfRangeException) { /* Dates outside the representable calendar have no ticks. */ }
    }

    public double Position(object? value) => Axis is CategoryAxis
        ? value is not null && _positions.TryGetValue(value, out var index) ? (index + 0.5) * Step : double.NaN
        : Normalize(Number(value));

    private double Normalize(double value) => (value - _min + _padding) / (_max - _min + 2 * _padding);
}
