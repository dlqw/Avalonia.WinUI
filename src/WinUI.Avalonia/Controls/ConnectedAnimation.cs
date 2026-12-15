using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace WinUI.Avalonia.Controls;

/// <summary>
/// Coordinates WinUI style connected animations inside a top level. A source
/// control is captured at PrepareToAnimate time, then an overlay ghost flies to
/// the destination when TryStart runs. This supports list to detail transitions
/// without coupling the service to a particular navigation framework.
/// </summary>
public sealed class ConnectedAnimationService
{
    private static readonly ConditionalWeakTable<TopLevel, ConnectedAnimationService> Services = new();

    private readonly TopLevel _topLevel;
    private readonly Dictionary<string, ConnectedAnimation> _animations = new(StringComparer.Ordinal);

    private ConnectedAnimationService(TopLevel topLevel)
    {
        _topLevel = topLevel;
    }

    public static ConnectedAnimationService GetForCurrentView(TopLevel topLevel)
    {
        ArgumentNullException.ThrowIfNull(topLevel);
        return Services.GetValue(topLevel, level => new ConnectedAnimationService(level));
    }

    public static ConnectedAnimationService? GetForCurrentView(Control control)
    {
        var topLevel = TopLevel.GetTopLevel(control);
        return topLevel is null ? null : GetForCurrentView(topLevel);
    }

    public TimeSpan DefaultDuration { get; set; } = TimeSpan.FromMilliseconds(300);

    public Easing DefaultEasingFunction { get; set; } = new CubicEaseOut();

    public ConnectedAnimation PrepareToAnimate(string key, Control source)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(source);

        var snapshot = Capture(source);
        var origin = source.TranslatePoint(new Point(0, 0), _topLevel) ?? default;
        var animation = new ConnectedAnimation(
            this,
            key,
            source,
            new Rect(origin, source.Bounds.Size),
            snapshot,
            DefaultDuration,
            DefaultEasingFunction);
        _animations[key] = animation;
        return animation;
    }

    public ConnectedAnimation? GetAnimation(string key)
    {
        return _animations.TryGetValue(key, out var animation) ? animation : null;
    }

    internal void Remove(string key) => _animations.Remove(key);

    internal TopLevel TopLevel => _topLevel;

    internal static IImage? Capture(Control source)
    {
        if (source.Bounds.Width < 1 || source.Bounds.Height < 1)
            return null;

        try
        {
            var scaling = TopLevel.GetTopLevel(source)?.RenderScaling ?? 1;
            var width = Math.Max(1, (int)Math.Round(source.Bounds.Width * scaling));
            var height = Math.Max(1, (int)Math.Round(source.Bounds.Height * scaling));
            var bitmap = new RenderTargetBitmap(new PixelSize(width, height), new Vector(96 * scaling, 96 * scaling));
            bitmap.Render(source);
            return bitmap;
        }
        catch
        {
            return null;
        }
    }
}

public sealed class ConnectedAnimation
{
    private readonly ConnectedAnimationService _service;
    private readonly Control _source;
    private readonly Rect _sourceBounds;
    private readonly IImage? _snapshot;
    private readonly TimeSpan _duration;
    private readonly Easing _easing;
    private OverlayLayer? _overlay;
    private Image? _ghost;
    private DispatcherTimer? _timer;
    private Control? _destination;
    private IList<Control>? _coordinated;
    private bool _cleanedUp;

    internal ConnectedAnimation(
        ConnectedAnimationService service,
        string key,
        Control source,
        Rect sourceBounds,
        IImage? snapshot,
        TimeSpan duration,
        Easing easing)
    {
        _service = service;
        Key = key;
        _source = source;
        _sourceBounds = sourceBounds;
        _snapshot = snapshot;
        _duration = duration;
        _easing = easing;
    }

    public string Key { get; }

    public bool IsStarted { get; private set; }

    public event EventHandler? Completed;

    public bool TryStart(Control destination)
    {
        return TryStart(destination, null);
    }

    public bool TryStart(Control destination, IList<Control>? coordinatedElements)
    {
        if (IsStarted || destination is null || _sourceBounds.Width <= 0 || _sourceBounds.Height <= 0)
            return false;
        var topLevel = TopLevel.GetTopLevel(destination) ?? _service.TopLevel;
        var overlay = OverlayLayer.GetOverlayLayer(topLevel);
        if (overlay is null)
            return false;

        var destinationOrigin = destination.TranslatePoint(new Point(0, 0), overlay);
        if (destinationOrigin is null)
            return false;

        var destinationBounds = new Rect(destinationOrigin.Value, destination.Bounds.Size);
        var ghost = new Image
        {
            Source = _snapshot,
            Stretch = Stretch.Fill,
            IsHitTestVisible = false,
            Opacity = 0.95,
            Width = _sourceBounds.Width,
            Height = _sourceBounds.Height,
        };

        overlay.Children.Add(ghost);
        Position(ghost, _sourceBounds);
        _overlay = overlay;
        _ghost = ghost;
        _destination = destination;
        _coordinated = coordinatedElements;
        _source.Opacity = 0;
        destination.Opacity = 0;
        if (coordinatedElements is not null)
        {
            foreach (var element in coordinatedElements)
                element.Opacity = 0;
        }
        IsStarted = true;

        var clock = Stopwatch.StartNew();
        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, (_, _) =>
        {
            var progress = _duration <= TimeSpan.Zero
                ? 1
                : Math.Clamp(clock.Elapsed.TotalMilliseconds / _duration.TotalMilliseconds, 0, 1);
            var eased = _easing.Ease(progress);
            var rect = Interpolate(_sourceBounds, destinationBounds, eased);
            Position(ghost, rect);
            ghost.Opacity = 1 - Math.Pow(progress, 3);
            destination.Opacity = Math.Clamp(progress * 1.4, 0, 1);
            if (coordinatedElements is not null)
            {
                foreach (var element in coordinatedElements)
                    element.Opacity = Math.Clamp(progress * 1.4, 0, 1);
            }

            if (progress < 1)
                return;

            _timer?.Stop();
            _timer = null;
            Cleanup();
            Completed?.Invoke(this, EventArgs.Empty);
        });
        _timer.Start();
        return true;
    }

    public void Cancel()
    {
        if (_cleanedUp)
            return;
        _timer?.Stop();
        _timer = null;
        Cleanup();
    }

    private void Cleanup()
    {
        if (_cleanedUp)
            return;

        _cleanedUp = true;
        if (_overlay is not null && _ghost is not null)
            _overlay.Children.Remove(_ghost);
        _source.Opacity = 1;
        if (_destination is not null)
            _destination.Opacity = 1;
        if (_coordinated is not null)
        {
            foreach (var element in _coordinated)
                element.Opacity = 1;
        }
        (_snapshot as IDisposable)?.Dispose();
        _service.Remove(Key);
    }

    private static void Position(Control control, Rect bounds)
    {
        control.Width = bounds.Width;
        control.Height = bounds.Height;
        Canvas.SetLeft(control, bounds.X);
        Canvas.SetTop(control, bounds.Y);
    }

    private static Rect Interpolate(Rect from, Rect to, double progress)
    {
        return new Rect(
            from.X + (to.X - from.X) * progress,
            from.Y + (to.Y - from.Y) * progress,
            from.Width + (to.Width - from.Width) * progress,
            from.Height + (to.Height - from.Height) * progress);
    }
}
