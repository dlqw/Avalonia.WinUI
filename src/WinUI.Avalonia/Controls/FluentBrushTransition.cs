using System.Diagnostics;
using System.Runtime.CompilerServices;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Threading;

namespace WinUI.Avalonia.Controls;

/// <summary>Interpolates translucent colors in premultiplied space to avoid bright hover flashes.</summary>
public class FluentBrushTransition : InterpolatingTransitionBase<IBrush?>
{
    protected override IBrush? Interpolate(double progress, IBrush? oldValue, IBrush? newValue)
    {
        if (progress >= 1) return newValue;
        if (oldValue is not (ISolidColorBrush or null) || newValue is not (ISolidColorBrush or null))
            return progress <= 0 ? oldValue : newValue;

        var from = oldValue as ISolidColorBrush;
        var to = newValue as ISolidColorBrush;
        if (EnsureCompletion && Delay == TimeSpan.Zero && Duration > TimeSpan.Zero &&
            Easing is LinearEasing && Dispatcher.UIThread.CheckAccess())
        {
            // When a transition is interrupted, freeze its current color before
            // Avalonia uses it as the starting value of the reverse transition.
            var clock = Clocks.GetValue(Dispatcher.UIThread, static _ => new CompletionClock());
            if (oldValue is SolidColorBrush previous) clock.Cancel(previous);
            var color = Blend(from, to, Math.Max(0, progress));
            var target = Blend(from, to, 1);
            if (color == target) return newValue;
            var frame = new SolidColorBrush(color);
            var remaining = Duration.TotalMilliseconds * (1 - progress);
            clock.Schedule(frame, target, remaining);
            return frame;
        }

        if (progress <= 0) return oldValue;
        return new ImmutableSolidColorBrush(Blend(from, to, progress));
    }

    /// <summary>
    /// For short interactive transitions, let the UI dispatcher finish the active
    /// brush when the compositor stops supplying frames. Theme brushes are never mutated.
    /// </summary>
    public bool EnsureCompletion { get; set; }

    private static Color Blend(ISolidColorBrush? from, ISolidColorBrush? to, double progress)
    {
        var a = from?.Color ?? default;
        var b = to?.Color ?? default;
        var left = (1 - progress) * a.A * (from?.Opacity ?? 1);
        var right = progress * b.A * (to?.Opacity ?? 1);
        var alpha = left + right;
        if (alpha <= 0) return Colors.Transparent;
        static byte Byte(double value) => (byte)Math.Clamp(Math.Round(value), 0, 255);
        byte Channel(byte x, byte y) => Byte((left * x + right * y) / alpha);
        return Color.FromArgb(Byte(alpha), Channel(a.R, b.R), Channel(a.G, b.G), Channel(a.B, b.B));
    }

    // Share a single deadline timer across templates, including lists with many visible rows.
    // Only temporary brush values are retained, never visuals or data contexts.
    private readonly record struct Deadline(long Timestamp, Color Target);
    private static readonly ConditionalWeakTable<Dispatcher, CompletionClock> Clocks = new();

    private sealed class CompletionClock
    {
        private readonly Dictionary<SolidColorBrush, Deadline> _pending = new(ReferenceEqualityComparer.Instance);
        private readonly List<SolidColorBrush> _expired = [];
        private readonly DispatcherTimer _timer = new(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };

        public CompletionClock() => _timer.Tick += CompleteFrames;

        public void Cancel(SolidColorBrush previous) => _pending.Remove(previous);

        public void Schedule(SolidColorBrush frame, Color target, double milliseconds)
        {
            _pending.Add(frame, new(Stopwatch.GetTimestamp() +
                (long)(milliseconds * Stopwatch.Frequency / 1000), target));
            if (!_timer.IsEnabled) _timer.Start();
        }

        private void CompleteFrames(object? sender, EventArgs e)
        {
            long now = Stopwatch.GetTimestamp();
            foreach (var (brush, deadline) in _pending)
                if (deadline.Timestamp <= now) _expired.Add(brush);

            // Setting a brush can synchronously trigger more property changes.
            foreach (var brush in _expired)
                if (_pending.Remove(brush, out var deadline)) brush.Color = deadline.Target;
            _expired.Clear();
            if (_pending.Count == 0) _timer.Stop();
        }
    }
}
