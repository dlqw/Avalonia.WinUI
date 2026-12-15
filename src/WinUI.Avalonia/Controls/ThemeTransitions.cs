using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace WinUI.Avalonia.Controls;

/// <summary>
/// Shared WinUI theme transition contract. Transitions animate a realized
/// control directly, so they can be applied by page hosts, panels or custom
/// controls without requiring UWP's TransitionCollection.
/// </summary>
public abstract class ThemeTransition
{
    public TimeSpan Duration { get; set; } = TimeSpan.FromMilliseconds(250);

    public Easing Easing { get; set; } = new CubicEaseOut();

    public Task PlayAsync(Control target, bool forward = true)
    {
        ArgumentNullException.ThrowIfNull(target);
        var from = forward ? StartState : EndState;
        var to = forward ? EndState : StartState;
        return AnimateAsync(target, from, to, Duration, Easing, forward);
    }

    protected abstract TransitionState StartState { get; }

    protected virtual TransitionState EndState => TransitionState.Identity;

    protected static Task AnimateAsync(
        Control target,
        TransitionState from,
        TransitionState to,
        TimeSpan duration,
        Easing easing,
        bool forward)
    {
        var originalOpacity = target.Opacity;
        var originalTransform = target.RenderTransform;
        var originalOrigin = target.RenderTransformOrigin;
        var scale = new ScaleTransform(from.Scale, from.Scale);
        var translate = new TranslateTransform(from.X, from.Y);
        var group = new TransformGroup();
        group.Children.Add(scale);
        group.Children.Add(translate);
        target.RenderTransformOrigin = RelativePoint.Center;
        target.RenderTransform = group;
        target.Opacity = from.Opacity;

        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var clock = Stopwatch.StartNew();
        var effective = duration <= TimeSpan.Zero ? TimeSpan.FromMilliseconds(1) : duration;
        DispatcherTimer? timer = null;
        timer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, (_, _) =>
        {
            var progress = Math.Clamp(clock.Elapsed.TotalMilliseconds / effective.TotalMilliseconds, 0, 1);
            var eased = easing.Ease(progress);
            target.Opacity = from.Opacity + (to.Opacity - from.Opacity) * eased;
            scale.ScaleX = scale.ScaleY = from.Scale + (to.Scale - from.Scale) * eased;
            translate.X = from.X + (to.X - from.X) * eased;
            translate.Y = from.Y + (to.Y - from.Y) * eased;

            if (progress < 1)
                return;

            timer?.Stop();
            target.RenderTransform = originalTransform;
            target.RenderTransformOrigin = originalOrigin;
            target.Opacity = forward ? originalOpacity : 0;
            completion.TrySetResult();
        });
        timer.Start();
        return completion.Task;
    }

    protected readonly record struct TransitionState(double Opacity, double Scale, double X, double Y)
    {
        public static TransitionState Identity => new(1, 1, 0, 0);
    }
}

public enum EdgeTransitionLocation
{
    Top,
    Bottom,
    Left,
    Right
}

public sealed class EntranceThemeTransition : ThemeTransition
{
    public double FromHorizontalOffset { get; set; }

    public double FromVerticalOffset { get; set; } = 16;

    public bool IsStaggeringEnabled { get; set; } = true;

    protected override TransitionState StartState => new(0, 1, FromHorizontalOffset, FromVerticalOffset);
}

public sealed class ContentThemeTransition : ThemeTransition
{
    public ContentThemeTransition()
    {
        Duration = TimeSpan.FromMilliseconds(167);
    }

    protected override TransitionState StartState => new(0, 1, 0, 0);
}

public sealed class PopupThemeTransition : ThemeTransition
{
    public PopupThemeTransition()
    {
        Duration = TimeSpan.FromMilliseconds(167);
    }

    public double FromHorizontalOffset { get; set; }

    public double FromVerticalOffset { get; set; }

    protected override TransitionState StartState => new(0, 0.95, FromHorizontalOffset, FromVerticalOffset);
}

public sealed class AddDeleteThemeTransition : ThemeTransition
{
    public AddDeleteThemeTransition()
    {
        Duration = TimeSpan.FromMilliseconds(200);
    }

    protected override TransitionState StartState => new(0, 0.8, 0, 0);
}

public sealed class PaneThemeTransition : ThemeTransition
{
    public EdgeTransitionLocation Edge { get; set; } = EdgeTransitionLocation.Left;

    public bool FromRight
    {
        get => Edge == EdgeTransitionLocation.Right;
        set => Edge = value ? EdgeTransitionLocation.Right : EdgeTransitionLocation.Left;
    }

    protected override TransitionState StartState => Edge switch
    {
        EdgeTransitionLocation.Right => new(0, 1, 32, 0),
        EdgeTransitionLocation.Top => new(0, 1, 0, -32),
        EdgeTransitionLocation.Bottom => new(0, 1, 0, 32),
        _ => new(0, 1, -32, 0),
    };
}

public sealed class EdgeUIThemeTransition : ThemeTransition
{
    public EdgeTransitionLocation Edge { get; set; } = EdgeTransitionLocation.Top;

    public bool FromBottom
    {
        get => Edge == EdgeTransitionLocation.Bottom;
        set => Edge = value ? EdgeTransitionLocation.Bottom : EdgeTransitionLocation.Top;
    }

    protected override TransitionState StartState => Edge switch
    {
        EdgeTransitionLocation.Bottom => new(0, 1, 0, 16),
        EdgeTransitionLocation.Left => new(0, 1, -16, 0),
        EdgeTransitionLocation.Right => new(0, 1, 16, 0),
        _ => new(0, 1, 0, -16),
    };
}

public sealed class RepositionThemeTransition : ThemeTransition
{
    protected override TransitionState StartState => TransitionState.Identity;
}

public sealed class ReorderThemeTransition : ThemeTransition
{
    public ReorderThemeTransition()
    {
        Duration = TimeSpan.FromMilliseconds(200);
    }

    protected override TransitionState StartState => new(1, 1, 0, 12);
}
