using System.Diagnostics;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;

namespace WinUI.Avalonia.Controls;

// TransitioningContentControl reuses its presenters. One motion owns both until completion or cancellation.
internal sealed class NavigationMotion
{
    internal sealed record Pose(double X = 0, double Y = 0, double Scale = 1, double Rotation = 0);
    private static readonly ConditionalWeakTable<Visual, NavigationMotion> Active = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly TaskCompletionSource _done = new();
    private readonly long _start = Stopwatch.GetTimestamp();
    private readonly TimeSpan _duration;
    private readonly Easing _easing;
    private readonly Layer? _leaving;
    private readonly Layer? _entering;
    private CancellationTokenRegistration _registration;

    public static Task Play(Visual? from, Visual? to, Pose incoming, Pose outgoing, TimeSpan duration,
        Easing easing, CancellationToken token)
    {
        if (token.IsCancellationRequested) return Task.FromCanceled(token);
        if (from != null) Stop(from);
        if (to != null) Stop(to);
        if (from == to || duration <= TimeSpan.Zero || !ItemCollectionTransitionProvider.AnimationsEnabled())
            return Task.CompletedTask;

        var motion = new NavigationMotion(from, to, incoming, outgoing, duration, easing);
        motion._timer.Start();
        motion._registration = token.Register(motion.Cancel);
        if (motion._done.Task.IsCompleted) motion._registration.Dispose();
        return motion._done.Task;
    }

    internal static void Stop(Visual visual)
    {
        if (Active.TryGetValue(visual, out var motion)) motion.Cancel();
    }

    private NavigationMotion(Visual? from, Visual? to, Pose incoming, Pose outgoing, TimeSpan duration, Easing easing)
    {
        _duration = duration;
        _easing = easing;
        if (from != null)
        {
            Active.Add(from, this);
            _leaving = new Layer(from, outgoing, true);
        }
        if (to != null)
        {
            Active.Add(to, this);
            _entering = new Layer(to, incoming, false);
        }
        _timer.Tick += Tick;
    }

    private void Tick(object? sender, EventArgs args)
    {
        var fraction = Stopwatch.GetElapsedTime(_start) / _duration;
        if (fraction >= 1)
        {
            Finish();
            _done.TrySetResult();
            return;
        }
        try
        {
            var progress = _easing.Ease(fraction);
            _entering?.Apply(1 - progress);
            _leaving?.Apply(progress);
        }
        catch (Exception ex)
        {
            Finish();
            _done.TrySetException(ex);
        }
    }

    private void Cancel()
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(Cancel);
            return;
        }
        if (_done.Task.IsCompleted) return;
        Finish();
        _done.TrySetCanceled();
    }

    private void Finish()
    {
        _timer.Stop();
        _timer.Tick -= Tick;
        _registration.Unregister();
        _leaving?.Dispose();
        _entering?.Dispose();
    }

    private sealed class Layer : IDisposable
    {
        private readonly Visual _visual;
        private readonly Pose _pose;
        private readonly double _opacity;
        private readonly MatrixTransform _matrix = new();
        private readonly Rotate3DTransform? _turn;
        private readonly IDisposable? _transform;
        private readonly IDisposable? _input;
        private IDisposable? _fade;

        public Layer(Visual visual, Pose pose, bool leaving)
        {
            _visual = visual;
            _pose = pose;
            _opacity = visual.Opacity;
            var group = new TransformGroup();
            if (visual.RenderTransform is { } original) group.Children.Add(new MatrixTransform(original.Value));
            if (pose.Rotation != 0)
            {
                _turn = new Rotate3DTransform(0, 0, 0, 0, 0, 0, 800);
                group.Children.Add(_turn);
            }
            group.Children.Add(_matrix);
            _transform = visual.SetValue(Visual.RenderTransformProperty, group, BindingPriority.Animation);
            if (leaving && visual is InputElement element)
                _input = element.SetValue(InputElement.IsHitTestVisibleProperty, false, BindingPriority.Animation);
            Apply(leaving ? 0 : 1);
        }

        public void Apply(double weight)
        {
            var scale = 1 + (_pose.Scale - 1) * weight;
            _matrix.Matrix = new Matrix(scale, 0, 0, scale, _pose.X * weight, _pose.Y * weight);
            if (_turn != null) _turn.AngleY = _pose.Rotation * weight;
            var old = _fade;
            _fade = _visual.SetValue(Visual.OpacityProperty, _opacity * Math.Clamp(1 - weight, 0, 1), BindingPriority.Animation);
            old?.Dispose();
        }

        public void Dispose()
        {
            Active.Remove(_visual);
            _fade?.Dispose();
            _transform?.Dispose();
            _input?.Dispose();
        }
    }
}
