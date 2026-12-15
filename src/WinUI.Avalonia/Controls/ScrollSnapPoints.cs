using Avalonia;
using Avalonia.Animation.Easings;

namespace WinUI.Avalonia.Controls;

public enum ScrollSnapPointsAlignment { Near, Center, Far }
public enum ScrollingAnimationMode { Disabled, Enabled, Auto }
public enum ScrollingInteractionState { Idle, Interaction, Inertia, Animation }
public enum ScrollingSnapPointsMode { Default, Ignore }

public sealed class ScrollingScrollOptions(ScrollingAnimationMode animationMode = ScrollingAnimationMode.Auto,
    ScrollingSnapPointsMode snapPointsMode = ScrollingSnapPointsMode.Default)
{
    public ScrollingAnimationMode AnimationMode { get; set; } = animationMode;
    public ScrollingSnapPointsMode SnapPointsMode { get; set; } = snapPointsMode;
}

public sealed class ScrollingZoomOptions(ScrollingAnimationMode animationMode = ScrollingAnimationMode.Auto,
    ScrollingSnapPointsMode snapPointsMode = ScrollingSnapPointsMode.Default)
{
    public ScrollingAnimationMode AnimationMode { get; set; } = animationMode;
    public ScrollingSnapPointsMode SnapPointsMode { get; set; } = snapPointsMode;
}

public abstract class SnapPointBase
{
    internal abstract double Nearest(double target, double viewport);
    internal static double Finite(double value, string name) =>
        double.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(name);

    internal static double Positive(double value, string name) =>
        Finite(value, name) > 0 ? value : throw new ArgumentOutOfRangeException(name);

    // Compute the nearest member analytically, even for a very large interval count.
    internal sealed class Sequence
    {
        public Sequence(double offset, double interval, double start, double end)
        {
            Offset = Finite(offset, nameof(offset));
            Interval = Positive(interval, nameof(interval));
            Start = Finite(start, nameof(start));
            End = Finite(end, nameof(end));
            if (end <= start) throw new ArgumentOutOfRangeException(nameof(end));
            if (offset < start || offset > end) throw new ArgumentOutOfRangeException(nameof(offset));
        }

        public double Offset { get; }
        public double Interval { get; }
        public double Start { get; }
        public double End { get; }

        public double Nearest(double position)
        {
            var steps = Math.Round((position - Offset) / Interval, MidpointRounding.AwayFromZero);
            var first = Math.Ceiling((Start - Offset) / Interval - 1e-10);
            var last = Math.Floor((End - Offset) / Interval + 1e-10);
            return Math.Clamp(Offset + Math.Clamp(steps, first, last) * Interval, Start, End);
        }
    }
}

public abstract class ScrollSnapPointBase(ScrollSnapPointsAlignment alignment) : SnapPointBase
{
    public ScrollSnapPointsAlignment Alignment { get; } = alignment;
    protected double Shift(double viewport) => Alignment switch
    {
        ScrollSnapPointsAlignment.Center => viewport / 2,
        ScrollSnapPointsAlignment.Far => viewport,
        _ => 0
    };
}

public sealed class ScrollSnapPoint(double value, ScrollSnapPointsAlignment alignment = ScrollSnapPointsAlignment.Near)
    : ScrollSnapPointBase(alignment)
{
    public double Value { get; } = Finite(value, nameof(value));
    internal override double Nearest(double target, double viewport) => Value - Shift(viewport);
}

public sealed class RepeatedScrollSnapPoint(double offset, double interval, double start, double end,
    ScrollSnapPointsAlignment alignment = ScrollSnapPointsAlignment.Near) : ScrollSnapPointBase(alignment)
{
    private readonly Sequence _sequence = new(offset, interval, start, end);
    public double Offset => _sequence.Offset;
    public double Interval => _sequence.Interval;
    public double Start => _sequence.Start;
    public double End => _sequence.End;
    internal override double Nearest(double target, double viewport) =>
        _sequence.Nearest(target + Shift(viewport)) - Shift(viewport);
}

public abstract class ZoomSnapPointBase : SnapPointBase { }

public sealed class ZoomSnapPoint(double value) : ZoomSnapPointBase
{
    public double Value { get; } = Positive(value, nameof(value));
    internal override double Nearest(double target, double viewport) => Value;
}

public sealed class RepeatedZoomSnapPoint(double offset, double interval, double start, double end) : ZoomSnapPointBase
{
    private readonly Sequence _sequence = new(offset, interval, Positive(start, nameof(start)), end);
    public double Offset => _sequence.Offset;
    public double Interval => _sequence.Interval;
    public double Start => _sequence.Start;
    public double End => _sequence.End;
    internal override double Nearest(double target, double viewport) => _sequence.Nearest(target);
}

public sealed class ScrollingScrollCompletedEventArgs(int correlationId) : EventArgs
{
    public int CorrelationId { get; } = correlationId;
}

public sealed class ScrollingZoomCompletedEventArgs(int correlationId) : EventArgs
{
    public int CorrelationId { get; } = correlationId;
}

public abstract class ScrollingAnimationStartingEventArgs(int correlationId) : EventArgs
{
    public int CorrelationId { get; } = correlationId;
    public TimeSpan Duration { get; set; } = TimeSpan.FromMilliseconds(250);
    public Easing Easing { get; set; } = new CubicEaseOut();
}

public sealed class ScrollingScrollAnimationStartingEventArgs(int correlationId, Vector start, Vector end)
    : ScrollingAnimationStartingEventArgs(correlationId)
{
    public Vector StartPosition { get; } = start;
    public Vector EndPosition { get; } = end;
}

public sealed class ScrollingZoomAnimationStartingEventArgs(int correlationId, double start, double end, Point center)
    : ScrollingAnimationStartingEventArgs(correlationId)
{
    public double StartZoomFactor { get; } = start;
    public double EndZoomFactor { get; } = end;
    public Point CenterPoint { get; } = center;
}
