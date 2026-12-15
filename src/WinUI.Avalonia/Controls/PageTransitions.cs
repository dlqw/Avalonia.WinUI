using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;

namespace WinUI.Avalonia.Controls;

public abstract class NavigationTransitionInfo
{
}

public sealed class EntranceNavigationTransitionInfo : NavigationTransitionInfo
{
}

public sealed class DrillInNavigationTransitionInfo : NavigationTransitionInfo
{
}

public sealed class SuppressNavigationTransitionInfo : NavigationTransitionInfo
{
}

public sealed class CommonNavigationTransitionInfo : NavigationTransitionInfo
{
    public bool IsStaggeringEnabled { get; set; } = true;
}

public sealed class ContinuumNavigationTransitionInfo : NavigationTransitionInfo
{
    public object? ExitElement { get; set; }
}

public enum SlideNavigationTransitionEffect
{
    FromLeft,
    FromRight,
    FromBottom
}

public sealed class SlideNavigationTransitionInfo : NavigationTransitionInfo
{
    public SlideNavigationTransitionEffect Effect { get; set; } = SlideNavigationTransitionEffect.FromBottom;
}

public sealed class ContinuumPageTransition : IPageTransition
{
    public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken) =>
        NavigationMotion.Play(from, to, new(Y: forward ? 24 : -24, Scale: .92), new(Scale: 1.04),
            TimeSpan.FromMilliseconds(300), new CubicEaseOut(), cancellationToken);
}

public sealed class EntrancePageTransition : IPageTransition
{
    public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken) =>
        NavigationMotion.Play(from, to, new(Y: 140), new(Scale: 1),
            TimeSpan.FromMilliseconds(300), new CubicEaseOut(), cancellationToken);
}

public sealed class DrillInPageTransition : IPageTransition
{
    public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken) =>
        NavigationMotion.Play(from, to, new(Scale: forward ? .94 : 1.06), new(Scale: forward ? 1.06 : .94),
            TimeSpan.FromMilliseconds(forward ? 783 : 333), new CubicEaseOut(), cancellationToken);
}

public sealed class SlidePageTransition : IPageTransition
{
    public SlideNavigationTransitionEffect Effect { get; set; } = SlideNavigationTransitionEffect.FromBottom;
    public TimeSpan Duration { get; set; } = TimeSpan.FromMilliseconds(250);
    public Easing Easing { get; set; } = new CubicEaseOut();

    public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
    {
        var direction = forward ? 1 : -1;
        var x = Effect switch
        {
            SlideNavigationTransitionEffect.FromLeft => -200 * direction,
            SlideNavigationTransitionEffect.FromRight => 200 * direction,
            _ => 0
        };
        var y = Effect == SlideNavigationTransitionEffect.FromBottom ? 200 * direction : 0;
        return NavigationMotion.Play(from, to, new(x, y), new(-.75 * x, -y), Duration, Easing, cancellationToken);
    }
}

public sealed class CommonPageTransition : IPageTransition
{
    public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken) =>
        NavigationMotion.Play(from, to, new(Rotation: forward ? 80 : -80), new(Rotation: forward ? -80 : 80),
            TimeSpan.FromMilliseconds(428), new CubicEaseOut(), cancellationToken);
}
