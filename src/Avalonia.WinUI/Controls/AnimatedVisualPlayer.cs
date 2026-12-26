using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Threading;
using SkiaSharp;
using SkottieAnimation = SkiaSharp.Skottie.Animation;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace Avalonia.WinUI.Controls;

/// <summary>
/// Creates a disposable animated visual for an <see cref="AnimatedVisualPlayer"/>.
/// Creation runs on the UI thread. Seek and Render run together on the rendering
/// thread. Disposal can occur on either thread after the last frame is released.
/// </summary>
public interface IAnimatedVisualSource
{
    IAnimatedVisual? TryCreateAnimatedVisual(Control host, out string? diagnostics);
}

/// <summary>
/// Platform-neutral animated visual contract. The player owns the visual and
/// disposes it when its source changes or the control leaves the visual tree.
/// </summary>
public interface IAnimatedVisual : IDisposable
{
    TimeSpan Duration { get; }

    Size NaturalSize { get; }

    void Seek(TimeSpan time);

    bool Render(ImmediateDrawingContext context, Rect bounds, Stretch stretch);
}

/// <summary>
/// WinUI AnimatedVisualPlayer equivalent. Playback is driven by a render-priority
/// clock, while rendering is delegated to an IAnimatedVisual. The built-in
/// LottieVisualSource uses Skottie, so this control reaches full Bodymovin
/// fidelity without generated C# animation code.
/// </summary>
public class AnimatedVisualPlayer : Decorator
{
    public static readonly StyledProperty<IAnimatedVisualSource?> SourceProperty =
        AvaloniaProperty.Register<AnimatedVisualPlayer, IAnimatedVisualSource?>(nameof(Source));

    public static readonly StyledProperty<bool> AutoPlayProperty =
        AvaloniaProperty.Register<AnimatedVisualPlayer, bool>(nameof(AutoPlay), true);

    public static readonly StyledProperty<bool> IsLoopingProperty =
        AvaloniaProperty.Register<AnimatedVisualPlayer, bool>(nameof(IsLooping));

    public static readonly StyledProperty<double> PlaybackRateProperty =
        AvaloniaProperty.Register<AnimatedVisualPlayer, double>(nameof(PlaybackRate), 1d);

    public static readonly StyledProperty<Stretch> StretchProperty =
        AvaloniaProperty.Register<AnimatedVisualPlayer, Stretch>(nameof(Stretch), Stretch.Uniform);

    public static readonly StyledProperty<Control?> FallbackContentProperty =
        AvaloniaProperty.Register<AnimatedVisualPlayer, Control?>(nameof(FallbackContent));

    private readonly Stopwatch _clock = new();
    private DispatcherTimer? _timer;
    private TaskCompletionSource? _completion;
    private VisualLease? _visual;
    private TimeSpan _currentTime;
    private TimeSpan _playFrom;
    private TimeSpan _playTo;
    private bool _loop;
    private bool _attached;
    private bool _hasPlayback;
    private TimeSpan _resumeTo;
    private bool _resumeLoop;

    static AnimatedVisualPlayer()
    {
        AffectsMeasure<AnimatedVisualPlayer>(SourceProperty, FallbackContentProperty);
        AffectsRender<AnimatedVisualPlayer>(SourceProperty, StretchProperty);
    }

    public IAnimatedVisualSource? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public bool AutoPlay
    {
        get => GetValue(AutoPlayProperty);
        set => SetValue(AutoPlayProperty, value);
    }

    public bool IsLooping
    {
        get => GetValue(IsLoopingProperty);
        set => SetValue(IsLoopingProperty, value);
    }

    public double PlaybackRate
    {
        get => GetValue(PlaybackRateProperty);
        set => SetValue(PlaybackRateProperty, value);
    }

    public Stretch Stretch
    {
        get => GetValue(StretchProperty);
        set => SetValue(StretchProperty, value);
    }

    public Control? FallbackContent
    {
        get => GetValue(FallbackContentProperty);
        set => SetValue(FallbackContentProperty, value);
    }

    public bool IsPlaying { get; private set; }

    public bool IsAnimatedVisualLoaded => _visual is not null;

    public TimeSpan Duration => _visual?.Duration ?? TimeSpan.Zero;

    public TimeSpan CurrentTime => _currentTime;

    public double Progress => Duration <= TimeSpan.Zero
        ? 0
        : Math.Clamp(_currentTime.TotalMilliseconds / Duration.TotalMilliseconds, 0, 1);

    public string? Diagnostics { get; private set; }

    public event EventHandler? DiagnosticsChanged;

    public event EventHandler? PlaybackEnded;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        RecreateVisual();
        if (AutoPlay && _visual is not null)
            Play();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _attached = false;
        Pause();
        ReleaseVisual();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SourceProperty)
        {
            Pause();
            if (!_attached) return;
            RecreateVisual();
            if (AutoPlay && _visual is not null)
                Play();
        }
        else if (change.Property == FallbackContentProperty)
        {
            UpdateFallbackContent();
        }
        else if (change.Property == StretchProperty)
        {
            InvalidateVisual();
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (_visual is not null && _visual.NaturalSize.Width > 0 && _visual.NaturalSize.Height > 0)
            return _visual.NaturalSize;

        if (FallbackContent is not null)
        {
            FallbackContent.Measure(availableSize);
            return FallbackContent.DesiredSize;
        }

        return new Size(0, 0);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        FallbackContent?.Arrange(new Rect(finalSize));
        return finalSize;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (_visual is null || Bounds.Width <= 0 || Bounds.Height <= 0)
            return;

        context.Custom(new LottieDrawOperation(_visual, new Rect(Bounds.Size), _currentTime, Stretch));
    }

    public void Play()
    {
        if (_visual is null || _attached == false)
            return;

        var from = _currentTime >= Duration ? TimeSpan.Zero : _currentTime;
        _ = PlayAsync(from, Duration, IsLooping);
    }

    public Task PlayAsync()
    {
        var from = _currentTime >= Duration ? TimeSpan.Zero : _currentTime;
        return PlayAsync(from, Duration, IsLooping);
    }

    public Task PlayAsync(TimeSpan from, TimeSpan to, bool loop)
    {
        if (_visual is null || _visual.Duration <= TimeSpan.Zero)
            return Task.CompletedTask;

        Pause();
        _playFrom = ClampTime(from);
        _playTo = ClampTime(to);
        if (_playTo == _playFrom)
            _playTo = _visual.Duration;
        _loop = loop;
        _hasPlayback = true;
        _resumeTo = _playTo;
        _resumeLoop = loop;
        _currentTime = _playFrom;
        IsPlaying = true;
        _completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _clock.Restart();
        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, OnTick);
        _timer.Start();
        InvalidateVisual();
        return _completion.Task;
    }

    public Task PlayAsync(double fromProgress, double toProgress, bool loop = false)
    {
        var duration = Duration;
        if (duration <= TimeSpan.Zero)
            return Task.CompletedTask;
        return PlayAsync(TimeSpan.FromTicks((long)(duration.Ticks * fromProgress)),
            TimeSpan.FromTicks((long)(duration.Ticks * toProgress)), loop);
    }

    public void Pause()
    {
        if (!IsPlaying)
            return;

        StopTimer();
        IsPlaying = false;
        _resumeTo = _playTo;
        _resumeLoop = _loop;
        _completion?.TrySetResult();
        _completion = null;
    }

    public void Resume()
    {
        if (_visual is null || !_hasPlayback)
            return;
        _ = PlayAsync(_currentTime, _resumeTo, _resumeLoop);
    }

    public void Stop()
    {
        Pause();
        SetProgress(0);
    }

    public void SetProgress(double progress)
    {
        if (_visual is null)
            return;

        _currentTime = TimeSpan.FromTicks((long)(_visual.Duration.Ticks * Math.Clamp(progress, 0, 1)));
        InvalidateVisual();
    }

    public void SetProgress(TimeSpan time)
    {
        if (_visual is null)
            return;

        _currentTime = ClampTime(time);
        InvalidateVisual();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (_visual is null || !IsPlaying)
            return;

        var rate = PlaybackRate;
        if (Math.Abs(rate) < 0.000001)
            return;

        var elapsed = TimeSpan.FromTicks((long)(_clock.Elapsed.Ticks * rate));
        var next = _playFrom + elapsed;
        var finished = _playTo >= _playFrom ? next >= _playTo : next <= _playTo;
        if (finished)
        {
            if (_loop)
            {
                _clock.Restart();
                next = _playFrom;
            }
            else
            {
                _currentTime = _playTo;
                InvalidateVisual();
                StopTimer();
                IsPlaying = false;
                _completion?.TrySetResult();
                _completion = null;
                PlaybackEnded?.Invoke(this, EventArgs.Empty);
                return;
            }
        }

        _currentTime = next;
        InvalidateVisual();
    }

    private void StopTimer()
    {
        if (_timer is null)
            return;

        _timer.Stop();
        _timer.Tick -= OnTick;
        _timer = null;
        _clock.Stop();
    }

    private void RecreateVisual()
    {
        ReleaseVisual();
        Diagnostics = null;
        if (Source is null)
        {
            UpdateFallbackContent();
            return;
        }

        if (Source.TryCreateAnimatedVisual(this, out var diagnostics) is { } visual)
            _visual = new VisualLease(visual);
        Diagnostics = diagnostics;
        DiagnosticsChanged?.Invoke(this, EventArgs.Empty);
        _currentTime = TimeSpan.Zero;
        UpdateFallbackContent();
        InvalidateMeasure();
        InvalidateVisual();
    }

    private void ReleaseVisual()
    {
        StopTimer();
        IsPlaying = false;
        _completion?.TrySetResult();
        _completion = null;
        _visual?.Release();
        _visual = null;
    }

    private void UpdateFallbackContent()
    {
        Child = _visual is null ? FallbackContent : null;
        InvalidateMeasure();
        InvalidateVisual();
    }

    private TimeSpan ClampTime(TimeSpan time)
    {
        if (_visual is null)
            return TimeSpan.Zero;

        if (time < TimeSpan.Zero)
            return TimeSpan.Zero;
        if (time > _visual.Duration)
            return _visual.Duration;
        return time;
    }

    // A queued frame can outlive its control. Never wait on the compositor during navigation.
    private sealed class VisualLease(IAnimatedVisual visual)
    {
        private int _references = 1;
        public TimeSpan Duration { get; } = visual.Duration;
        public Size NaturalSize { get; } = visual.NaturalSize;

        public void Retain() => Interlocked.Increment(ref _references);

        public void Release()
        {
            if (Interlocked.Decrement(ref _references) == 0)
                visual.Dispose();
        }

        public void Draw(ImmediateDrawingContext context, Rect bounds, TimeSpan time, Stretch stretch)
        {
            visual.Seek(time);
            visual.Render(context, bounds, stretch);
        }
    }

    private sealed class LottieDrawOperation : ICustomDrawOperation
    {
        private readonly VisualLease _lease;
        private readonly TimeSpan _time;
        private readonly Stretch _stretch;

        public LottieDrawOperation(VisualLease lease, Rect bounds, TimeSpan time, Stretch stretch)
        {
            lease.Retain();
            _lease = lease;
            Bounds = bounds;
            _time = time;
            _stretch = stretch;
        }

        public Rect Bounds { get; }
        public bool HitTest(Point p) => false;
        public void Render(ImmediateDrawingContext context) => _lease.Draw(context, Bounds, _time, _stretch);

        public bool Equals(ICustomDrawOperation? other) =>
            other is LottieDrawOperation frame && frame._lease == _lease &&
            frame.Bounds == Bounds && frame._time == _time && frame._stretch == _stretch;

        public void Dispose() => _lease.Release();
    }
}

/// <summary>
/// Lottie/Bodymovin source backed by Skottie. Source can point at an avares or
/// file URI, or supply JSON directly. Parsing errors are surfaced through the
/// player's Diagnostics property instead of throwing on the UI thread.
/// </summary>
public sealed class LottieVisualSource : IAnimatedVisualSource
{
    public Uri? Source { get; set; }

    public string? Json { get; set; }

    public IAnimatedVisual? TryCreateAnimatedVisual(Control host, out string? diagnostics)
    {
        diagnostics = null;
        try
        {
            var json = Json ?? LoadJson();
            if (string.IsNullOrWhiteSpace(json))
            {
                diagnostics = "Lottie source is empty.";
                return null;
            }

            var animation = SkottieAnimation.Parse(json);
            if (animation is null)
            {
                diagnostics = "Skottie could not parse the Lottie JSON.";
                return null;
            }

            return new LottieAnimatedVisual(animation);
        }
        catch (Exception ex)
        {
            diagnostics = ex.Message;
            return null;
        }
    }

    private string? LoadJson()
    {
        if (Source is null)
            return null;

        if (Source.IsAbsoluteUri && Source.Scheme == "avares")
        {
            using var stream = AssetLoader.Open(Source);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }

        if (Source.IsFile)
            return File.ReadAllText(Source.LocalPath);

        return null;
    }

    private sealed class LottieAnimatedVisual : IAnimatedVisual
    {
        private readonly SkottieAnimation _animation;

        public LottieAnimatedVisual(SkottieAnimation animation)
        {
            _animation = animation;
            NaturalSize = new Size(animation.Size.Width, animation.Size.Height);
        }

        public TimeSpan Duration => _animation.Duration;

        public Size NaturalSize { get; }

        public void Seek(TimeSpan time)
        {
            _animation.SeekFrameTime(Math.Max(0, time.TotalSeconds), null);
        }

        public bool Render(ImmediateDrawingContext context, Rect bounds, Stretch stretch)
        {
            var feature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
            if (feature is null)
                return false;

            using var lease = feature.Lease();
            var canvas = lease.SkCanvas;
            if (canvas is null)
                return false;

            var scaleX = bounds.Width / Math.Max(1, NaturalSize.Width);
            var scaleY = bounds.Height / Math.Max(1, NaturalSize.Height);
            var scale = stretch switch
            {
                Stretch.Fill => 1,
                Stretch.UniformToFill => Math.Max(scaleX, scaleY),
                Stretch.None => 1,
                _ => Math.Min(scaleX, scaleY),
            };
            var drawWidth = NaturalSize.Width * scale;
            var drawHeight = NaturalSize.Height * scale;
            var left = bounds.X + (bounds.Width - drawWidth) / 2;
            var top = bounds.Y + (bounds.Height - drawHeight) / 2;

            canvas.Save();
            canvas.ClipRect(new SKRect(
                (float)bounds.Left,
                (float)bounds.Top,
                (float)bounds.Right,
                (float)bounds.Bottom));
            canvas.Translate((float)left, (float)top);
            canvas.Scale((float)scale, (float)scale);
            _animation.Render(canvas, new SKRect(0, 0, (float)NaturalSize.Width, (float)NaturalSize.Height));
            canvas.Restore();
            return true;
        }

        public void Dispose() => _animation.Dispose();
    }
}
