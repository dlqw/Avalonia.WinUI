using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;
using W = WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.Tests;

public sealed class ScrollViewerTests : IDisposable
{
    private readonly Window _window = new() { Width = 620, Height = 480 };
    private readonly Border _area = new() { Width = 650, Height = 480, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    private readonly W.ScrollViewer _view = new() { Width = 300, Height = 200 };
    private W.ScrollContentPresenter Presenter => _view.GetVisualDescendants().OfType<W.ScrollContentPresenter>().Single();

    public ScrollViewerTests()
    {
        _view.Content = _area;
        _window.Content = _view;
    }

    private void Show()
    {
        _window.Show();
        Flush();
    }

    private void Flush()
    {
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
    }

    public void Dispose() => _window.Close();

    [AvaloniaFact]
    public void InitialModesAndDisabledAxisMatchNative()
    {
        Assert.Equal(W.ScrollMode.Enabled, _view.HorizontalScrollMode);
        Assert.Equal(W.ZoomMode.Enabled, _view.ZoomMode);
        Assert.Equal(W.SnapPointsType.Optional, _view.ZoomSnapPointsType);
        Assert.True(_view.IsHorizontalRailEnabled && _view.IsVerticalScrollChainingEnabled);
        Show();
        Assert.Same(_view, Presenter.ScrollOwner);
        Assert.False(Presenter.CanHorizontallyScroll);
        Assert.True(Presenter.CanVerticallyScroll);
        Assert.Equal((300d, 480d), (_view.ExtentWidth, _view.ExtentHeight));
        Assert.Equal((300d, 200d), (_view.ViewportWidth, _view.ViewportHeight));
        Assert.Equal((0d, 280d), (_view.ScrollableWidth, _view.ScrollableHeight));
        Assert.Equal(W.Visibility.Collapsed, _view.ComputedHorizontalScrollBarVisibility);
        Assert.Equal(W.Visibility.Visible, _view.ComputedVerticalScrollBarVisibility);
        Assert.False(_view.ChangeView(0, 0, 1, true));
        Assert.False(_view.ChangeView(null, null, null));
        Assert.False(_view.ChangeView(50, null, null));
        Assert.True(_view.ChangeView(120, 85, null, true));
        Flush();
        Assert.Equal((0d, 85d), (_view.HorizontalOffset, _view.VerticalOffset));
        _view.ZoomToFactor(2);
        Flush();
        Assert.Equal((600d, 960d), (_view.ExtentWidth, _view.ExtentHeight));
        Assert.Equal((300d, 760d), (_view.ScrollableWidth, _view.ScrollableHeight));
        Assert.Equal(85, _view.VerticalOffset);
        _view.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
        Flush();
        Assert.Equal(1300, _view.ExtentWidth);
        Assert.Equal(W.Visibility.Visible, _view.ComputedHorizontalScrollBarVisibility);
    }

    [AvaloniaFact]
    public void HeaderTransformsStayOnTheirOwnAxesAndIncludeCornerInExtent()
    {
        var top = new Border { Width = 650, Height = 36 };
        var left = new Border { Width = 60, Height = 480 };
        var corner = new Border { Width = 60, Height = 36 };
        _view.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
        _view.TopHeader = top;
        _view.LeftHeader = left;
        _view.TopLeftHeader = corner;
        Show();
        Point At(Control control) => control.TranslatePoint(default, _view)!.Value;
        Assert.Equal((710d, 516d), (_view.ExtentWidth, _view.ExtentHeight));
        Assert.Equal(new Point(60,36), At(_area));
        Assert.True(_view.ChangeView(50,75,null,true));
        Flush();
        Assert.Equal(new Point(10,-39), At(_area));
        Assert.Equal(new Point(0,-39), At(left));
        Assert.Equal(new Point(10,0), At(top));
        Assert.Equal(default, At(corner));
        _view.ChangeView(90,80,2,true);
        Flush();
        Assert.Equal((1420d,1032d), (_view.ExtentWidth, _view.ExtentHeight));
        Assert.Equal(new Point(30,-8), At(_area));
        Assert.Equal(new Point(0,-8), At(left));
        Assert.Equal(new Point(30,0), At(top));
        Assert.Equal(default, At(corner));
        _view.TopLeftHeader = _view.TopHeader = _view.LeftHeader = null;
        Flush();
        Assert.Equal((1300d,960d), (_view.ExtentWidth, _view.ExtentHeight));
    }

    [AvaloniaFact]
    public void ChangeViewAnnouncesTargetThenCommitsAndIgnoresGestureModeForApplicationCalls()
    {
        _view.HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden;
        _view.HorizontalScrollMode = W.ScrollMode.Disabled;
        _view.ZoomMode = W.ZoomMode.Disabled;
        Show();
        var events = new List<string>();
        _view.ViewChanging += (_, e) => events.Add($"next {e.NextView.HorizontalOffset} {e.FinalView.VerticalOffset} {e.IsInertial}");
        _view.ViewChanged += (_, e) => events.Add($"changed {_view.HorizontalOffset} {_view.VerticalOffset} {e.IsIntermediate}");
        _view.ChangeView(120,85,null,true);
        Assert.Equal(0,_view.VerticalOffset);
        Assert.Equal("next 120 85 False", Assert.Single(events));
        Flush();
        Assert.Equal(new[]{"next 120 85 False","changed 120 85 False"},events);
        _view.ChangeView(3000,5000,2,true);
        Flush();
        Assert.Equal((1000d,760d), (_view.HorizontalOffset, _view.VerticalOffset));
        _view.ChangeView(-50,-20,-1,true);
        Flush();
        Assert.Equal(.1f, _view.ZoomFactor);
        Assert.Equal((0d,0d), (_view.HorizontalOffset, _view.VerticalOffset));
        Assert.False(_view.ChangeView(null, double.NaN, null));
    }

    [AvaloniaFact]
    public void PresenterCommandsAndMakeVisibleUseTheZoomedCoordinateSpace()
    {
        _view.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
        Show();
        Presenter.LineDown();
        Presenter.LineRight();
        Flush();
        Assert.Equal((16d,16d),(Presenter.HorizontalOffset,Presenter.VerticalOffset));
        Presenter.MouseWheelRight();
        Presenter.MouseWheelDown();
        Flush();
        Assert.Equal((64d,64d),(Presenter.HorizontalOffset,Presenter.VerticalOffset));
        Presenter.PageRight();
        Presenter.PageDown();
        Flush();
        Assert.Equal((350d,264d),(Presenter.HorizontalOffset,Presenter.VerticalOffset));
        _view.ChangeView(0,0,2,true);
        Flush();
        Assert.Equal(1300,Presenter.ExtentWidth);
        var rect=Presenter.MakeVisible(_area, new Rect(190,120,20,20));
        Flush();
        Assert.Equal(new Rect(260,160,40,40), rect);
        Assert.Equal((120d,80d),(_view.HorizontalOffset,_view.VerticalOffset));
    }

    [AvaloniaFact]
    public void AttachedSettingsAndZoomStopsControlTheSharedHost()
    {
        W.ScrollViewer.SetHorizontalScrollBarVisibility(_view, ScrollBarVisibility.Auto);
        W.ScrollViewer.SetZoomMode(_view, W.ZoomMode.Disabled);
        W.ScrollViewer.SetIsHorizontalRailEnabled(_view, false);
        W.ScrollViewer.SetIsVerticalScrollChainingEnabled(_view, false);
        _view.ZoomSnapPoints.AddRange(new[]{1f,2f});
        Show();
        var host = _view.GetVisualDescendants().OfType<W.ScrollPresenter>().Single();
        Assert.Equal(W.ScrollingChainMode.Never, host.VerticalScrollChainMode);
        Assert.Equal(W.ScrollingRailMode.Disabled, host.HorizontalScrollRailMode);
        Assert.Equal(W.ScrollViewZoomMode.Disabled, host.ZoomMode);
        _view.ZoomToFactor(1.81f);
        Flush();
        Assert.Equal(1.81f, _view.ZoomFactor);
        _view.ZoomSnapPointsType = W.SnapPointsType.Mandatory;
        _view.ZoomToFactor(1.8f);
        Flush();
        Assert.Equal(2, _view.ZoomFactor);
        _view.ZoomToFactor(1.2f);
        Flush();
        Assert.Equal(1, _view.ZoomFactor);
    }

    [AvaloniaFact]
    public void WheelAndKeyboardMoveTheViewAndLeaveTheFocusOnTheViewer()
    {
        Show();
        Assert.True(_view.Focus());
        _window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
        _window.KeyReleaseQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
        Flush();
        Assert.Equal(16, _view.VerticalOffset);
        var pt = _view.TranslatePoint(new Point(15,15),_window)!.Value;
        _window.MouseMove(pt);
        _window.MouseWheel(pt, new Vector(0,-1));
        Flush();
        Assert.Equal(64,_view.VerticalOffset);
        Assert.True(_view.IsFocused);
    }
    [AvaloniaFact]
    public void PinchPreservesThePointUnderTheGestureAndRaisesOneCompletion()
    {
        _view.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
        _view.IsZoomInertiaEnabled = false;
        Show();
        var host = _view.GetVisualDescendants().OfType<W.ScrollPresenter>().Single();
        var states = new List<string>();
        _view.DirectManipulationStarted += (_, _) => states.Add("start");
        _view.ViewChanged += (_, e) => states.Add(e.IsIntermediate ? "move" : "end");
        _view.DirectManipulationCompleted += (_, _) => states.Add("complete");
        host.RaiseEvent(new PinchEventArgs(1.25, new Point(80,60)));
        host.RaiseEvent(new PinchEventArgs(2, new Point(80,60)));
        host.RaiseEvent(new PinchEndedEventArgs());
        Flush();
        Assert.Equal(2, _view.ZoomFactor);
        Assert.Equal((80d,60d), (_view.HorizontalOffset,_view.VerticalOffset));
        Assert.Equal(new[] { "start","move","move","end","complete" }, states);
        Assert.Equal(W.ScrollingInteractionState.Idle, host.State);
    }

    [AvaloniaFact]
    public void SingleZoomSnapUsesGestureOriginAndPreservesCenterInBothDirections()
    {
        _view.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
        _view.IsZoomInertiaEnabled = false;
        _view.ZoomSnapPoints.AddRange(new[] { 1f, 2f, 3f, 4f });
        _view.ZoomSnapPointsType = W.SnapPointsType.MandatorySingle;
        Show();
        var host = _view.GetVisualDescendants().OfType<W.ScrollPresenter>().Single();
        void Pinch(double scale)
        {
            host.RaiseEvent(new PinchEventArgs(scale, new Point(80,60)));
            host.RaiseEvent(new PinchEndedEventArgs());
            Flush();
        }
        Pinch(3.5);
        Assert.Equal(2, _view.ZoomFactor);
        Assert.Equal(80, _view.HorizontalOffset, 3);
        Assert.Equal(60, _view.VerticalOffset, 3);
        Pinch(.8);
        Assert.Equal(1, _view.ZoomFactor);
        Assert.Equal((0d, 0d), (_view.HorizontalOffset, _view.VerticalOffset));
        _view.ZoomToFactor(3.9f);
        Flush();
        Assert.Equal(4, _view.ZoomFactor);
    }

    [AvaloniaFact]
    public void IrregularRowSnapPointsFollowItemLayout()
    {
        var rows = new StackPanel();
        for (var i = 0; i < 12; i++) rows.Children.Add(new Border { Height = i % 2 == 0 ? 40 : 60 });
        _view.Content = rows;
        _view.VerticalSnapPointsType = W.SnapPointsType.Mandatory;
        Show();
        _view.ScrollToVerticalOffset(128);
        Flush();
        Assert.Equal(140, _view.VerticalOffset);
        _view.ScrollToVerticalOffset(175);
        Flush();
        Assert.Equal(200, _view.VerticalOffset);
    }

    [AvaloniaFact]
    public void WheelZoomClampsTheDisabledAxisAndCompletesAfterTheLastWheelEvent()
    {
        Show();
        var pt = _view.TranslatePoint(new Point(80,50),_window)!.Value;
        _window.MouseMove(pt);
        _window.MouseWheel(pt, new Vector(0,1),RawInputModifiers.Control);
        Flush();
        Assert.Equal(1.12f,_view.ZoomFactor,3);
        Assert.Equal(0,_view.HorizontalOffset);
        Assert.Equal(6,_view.VerticalOffset,3);
        _view.ChangeView(null,140,null,true);
        Flush();
        Assert.Equal(140,_view.VerticalOffset,3);
        _window.Content = null;
        Flush();
        Assert.Null(_view.GetVisualRoot());
    }

    [AvaloniaFact]
    public void PrependingRowsKeepsRegisteredAnchorInPlace()
    {
        var rows = new StackPanel();
        for (var i = 0; i < 24; i++) rows.Children.Add(new Border { Height = 40 });
        _view.Content = rows;
        var anchor = rows.Children[6];
        _view.RegisterAnchorCandidate(anchor);
        _view.RegisterAnchorCandidate(rows.Children[7]);
        _view.AnchorRequested += (_,e) =>
        {
            if (e.AnchorCandidates.Contains(anchor)) e.Anchor = anchor;
        };
        Show();
        _view.ScrollToVerticalOffset(240);
        Flush();
        Assert.Same(anchor, _view.CurrentAnchor);
        var at = anchor.TranslatePoint(default, _view);
        rows.Children.Insert(0,new Border { Height = 64 });
        Flush();
        Assert.Equal(304, _view.VerticalOffset);
        Assert.Equal(at, anchor.TranslatePoint(default, _view));
        _view.UnregisterAnchorCandidate(anchor);
        Assert.NotSame(anchor, _view.CurrentAnchor);
    }

    [AvaloniaFact]
    public void ApplyingPendingViewAfterLoadPreservesOffsetsAndUpdatesReadOnlyProperties()
    {
        var offsets = new List<double>();
        _view.PropertyChanged += (_,e) =>
        {
            if (e.Property == W.ScrollViewer.VerticalOffsetProperty) offsets.Add(_view.VerticalOffset);
        };
        Assert.True(_view.ChangeView(null,120,2,true));
        Show();
        Flush();
        Assert.Equal(2,_view.ZoomFactor);
        Assert.Equal(120,_view.VerticalOffset);
        Assert.Equal(120,Assert.Single(offsets));
        _view.ChangeView(null,260,null,true);
        _view.ChangeView(null,420,null,true);
        Flush();
        Assert.Equal(420,_view.VerticalOffset);
        Assert.Equal(new[] { 120d, 420d }, offsets);
    }
}
