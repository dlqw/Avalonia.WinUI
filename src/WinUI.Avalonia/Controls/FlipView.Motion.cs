using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Threading;

namespace WinUI.Avalonia.Controls;

public partial class FlipView
{
    private bool _touchNavigation;
    private int _shownIndex = -1;
    private PageSlide? _incoming;
    private PageSlide? _outgoing;
    private IDisposable? _hitTestLayer;
    private DispatcherTimer? _motion;

    private void ShowSelection()
    {
        int previous = _shownIndex;
        int current = SelectedIndex;
        _shownIndex = current;

        bool vertical = Orientation == Orientation.Vertical;
        double length = vertical ? Bounds.Height : Bounds.Width;
        bool forwards = current > previous;
        if (IsLooping && ItemCount > 2 && Math.Abs(current - previous) == ItemCount - 1)
            forwards = !forwards;
        double distance = forwards ? length : -length;
        // On reversal the old outgoing page becomes the incoming page at its current position.
        double start = _outgoing != null && ContainerFromIndex(current) == _outgoing.Element
            ? _outgoing.Offset : distance;
        double oldPosition = _incoming?.Offset ?? 0;
        StopMotion();
        UpdateContainerVisibility();

        if (previous < 0 || current < 0 || previous == current || length <= 0 ||
            !_touchNavigation && !UseTouchAnimationsForAllNavigation ||
            !ItemCollectionTransitionProvider.AnimationsEnabled() ||
            ContainerFromIndex(previous) is not { } from || ContainerFromIndex(current) is not { } to) return;

        from.IsVisible = true;
        _hitTestLayer = from.SetValue(IsHitTestVisibleProperty, false, BindingPriority.Animation);
        _outgoing = new PageSlide(from, oldPosition, -distance, vertical);
        _incoming = new PageSlide(to, start, 0, vertical);
        long origin = Stopwatch.GetTimestamp();
        _motion = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _motion.Tick += (_, _) =>
        {
            double progress = Math.Min(1, Stopwatch.GetElapsedTime(origin).TotalMilliseconds / 340);
            double eased = progress * progress * (3 - 2 * progress);
            _incoming?.Move(eased);
            _outgoing?.Move(eased);
            if (progress >= 1) StopMotion();
        };
        _motion.Start();
    }

    private void StopMotion()
    {
        _motion?.Stop();
        _motion = null;
        if (_outgoing != null)
        {
            _outgoing.Dispose();
            if (IndexFromContainer(_outgoing.Element) != SelectedIndex)
                _outgoing.Element.IsVisible = false;
            _outgoing = null;
        }
        _incoming?.Dispose();
        _incoming = null;
        _hitTestLayer?.Dispose();
        _hitTestLayer = null;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopMotion();
        base.OnDetachedFromVisualTree(e);
    }
}
