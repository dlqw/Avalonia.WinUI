using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public partial class SplitView
{
    private DispatcherTimer? _motion;
    private TopLevel? _dismissRoot;
    private WeakReference<Control>? _previousFocus;
    private double _fraction;
    private readonly TranslateTransform _slide = new();

    private void StopMotion()
    {
        _motion?.Stop();
        _motion = null;
    }

    private void SyncLayout()
    {
        var interrupted = _motion != null;
        StopMotion();
        UpdateState();
        PositionPane(IsPaneOpen ? 1 : 0);
        if (interrupted) NotifyCompleted();
    }

    private void UpdateState()
    {
        var modal = IsPaneOpen && IsOverlay;
        PseudoClasses.Set(":open", IsPaneOpen);
        PseudoClasses.Set(":compact", IsCompact);
        PseudoClasses.Set(":overlay", IsOverlay);
        PseudoClasses.Set(":right", PanePlacement == SplitViewPanePlacement.Right);
        PseudoClasses.Set(":dim", LightDismissOverlayMode == LightDismissOverlayMode.On);
        if (_pane != null)
        {
            _pane.Width = OpenPaneLength;
            _pane.HorizontalAlignment = PanePlacement == SplitViewPanePlacement.Left
                ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            _pane.RenderTransform = _slide;
            KeyboardNavigation.SetTabNavigation(_pane, modal ? KeyboardNavigationMode.Cycle : KeyboardNavigationMode.Continue);
        }
        if (_dismiss != null) _dismiss.IsHitTestVisible = modal;
        WatchDismissal(modal && this.IsAttachedToVisualTree() ? TopLevel.GetTopLevel(this) : null);
    }

    private void PositionPane(double fraction)
    {
        _fraction = fraction;
        var right = PanePlacement == SplitViewPanePlacement.Right;
        var closed = IsCompact ? CompactPaneLength : 0;
        var exposed = closed + (OpenPaneLength - closed) * fraction;
        var reserved = IsOverlay ? closed : exposed;
        if (_body != null)
            _body.Margin = right ? new Thickness(0, 0, reserved, 0) : new Thickness(reserved, 0, 0, 0);
        if (_pane != null)
        {
            // Retain the measured width while compact. The visible edge is also the
            // hit-test region, so hidden labels cannot intercept clicks on the body.
            _pane.IsVisible = exposed > 0;
            var width = IsCompact ? Math.Min(exposed, OpenPaneLength) : OpenPaneLength;
            SetPaneClip(new Rect(right ? OpenPaneLength - width : 0, 0, width, Bounds.Height));
            _slide.X = IsCompact ? 0 : (right ? 1 : -1) * (OpenPaneLength - exposed);
        }
        if (_dismiss != null)
        {
            _dismiss.IsVisible = IsOverlay && fraction > 0;
            _dismiss.Opacity = fraction;
        }
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var result = base.ArrangeOverride(finalSize);
        if (_pane?.Clip is RectangleGeometry clip) SetPaneClip(clip.Rect.WithHeight(result.Height));
        return result;
    }

    private void SetPaneClip(Rect rect)
    {
        // The compositor snapshots the geometry for hit testing. Mutating an existing
        // geometry can leave the closed rail's hit region on an expanded pane.
        if (_pane != null && (_pane.Clip as RectangleGeometry)?.Rect != rect)
            _pane.Clip = new RectangleGeometry(rect);
    }

    private void Transition(bool opening)
    {
        StopMotion();
        UpdateState();
        if (!opening) RestoreFocus();
        var end = opening ? 1d : 0d;
        var from = _fraction;
        if (_pane == null || !this.IsAttachedToVisualTree() || !IsEffectivelyVisible ||
            !ItemCollectionTransitionProvider.AnimationsEnabled() || from == end)
        {
            PositionPane(end);
            NotifyCompleted();
            return;
        }

        var start = Stopwatch.GetTimestamp();
        var duration = (opening ? 200 : 100) * Math.Abs(end - from);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _motion = timer;
        timer.Tick += (_, _) =>
        {
            if (_motion != timer) return;
            var t = Math.Min(1, Stopwatch.GetElapsedTime(start).TotalMilliseconds / duration);
            var eased = opening ? 1 - Math.Pow(1 - t, 3) : t * t;
            PositionPane(from + (end - from) * eased);
            if (t < 1 || _motion != timer) return;
            StopMotion();
            NotifyCompleted();
        };
        timer.Start();
    }

    private void NotifyCompleted()
    {
        if (IsPaneOpen)
        {
            if (IsOverlay && _pane is { IsVisible: true } && !_pane.IsKeyboardFocusWithin &&
                TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is Control current)
            {
                var first = _pane.GetVisualDescendants().OfType<Control>()
                    .FirstOrDefault(c => c.Focusable && c.IsTabStop && c.IsEffectivelyVisible && c.IsEffectivelyEnabled);
                if (first?.Focus() == true) _previousFocus = new(current);
            }
            PaneOpened?.Invoke(this, EventArgs.Empty);
        }
        else PaneClosed?.Invoke(this, EventArgs.Empty);
    }

    private void RestoreFocus()
    {
        if (_pane?.IsKeyboardFocusWithin == true && _previousFocus?.TryGetTarget(out var target) == true &&
            TopLevel.GetTopLevel(target) == TopLevel.GetTopLevel(this))
            target.Focus();
        _previousFocus = null;
    }

    private void WatchDismissal(TopLevel? root)
    {
        if (root == _dismissRoot) return;
        if (_dismissRoot != null)
        {
            _dismissRoot.BackRequested -= OnBack;
            _dismissRoot.KeyDown -= OnDismissKey;
        }
        _dismissRoot = root;
        if (root != null)
        {
            root.BackRequested += OnBack;
            root.KeyDown += OnDismissKey;
        }
    }

    private void OnDismiss(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed) return;
        e.Handled = true;
        RequestClose();
    }

    private void OnBack(object? sender, RoutedEventArgs e)
    {
        if (e.Handled) return;
        e.Handled = true;
        RequestClose();
    }

    private void OnDismissKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) OnBack(sender, e);
    }
}
