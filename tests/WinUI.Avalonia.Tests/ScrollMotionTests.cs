using Avalonia;
using Avalonia.Input;
using Avalonia.Headless;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class ScrollMotionTests : IDisposable
{
    private readonly ScrollView _view = new()
    {
        Width = 300, Height = 200,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
        VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        ZoomMode = ScrollViewZoomMode.Enabled,
        Content = new Border { Width = 1200, Height = 1600 }
    };
    private readonly Window _window;
    private static readonly ScrollingScrollOptions Immediate = new(ScrollingAnimationMode.Disabled);

    public ScrollMotionTests()
    {
        _window = new Window { Width = 600, Height = 480, Content = _view };
        _window.Show();
        _window.UpdateLayout();
    }

    public void Dispose() => _window.Close();

    [AvaloniaFact]
    public void SnapsResolveRelativeToViewportAndCanBeIgnored()
    {
        Assert.Equal(new Size(300, 200), _view.Viewport);
        _view.HorizontalSnapPoints.Add(new ScrollSnapPoint(400, ScrollSnapPointsAlignment.Center));
        _view.VerticalSnapPoints.Add(new RepeatedScrollSnapPoint(50, 100, 0, 920, ScrollSnapPointsAlignment.Far));
        var completed = new List<int>();
        _view.ScrollCompleted += (_, e) => completed.Add(e.CorrelationId);
        int first = _view.ScrollTo(170, 387, Immediate);
        Assert.Equal(new Vector(250, 350), _view.Offset);
        int second = _view.ScrollBy(55, 47, new(ScrollingAnimationMode.Disabled, ScrollingSnapPointsMode.Ignore));
        Assert.Equal(new Vector(305, 397), _view.Offset);
        int third = _view.ScrollTo(710, 1300, Immediate);
        Assert.Equal(new Vector(250, 650), _view.Offset);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new[] { first, second, third }, completed);
    }

    [AvaloniaFact]
    public void ZoomUsesFocalPositionAndScaledScrollRange()
    {
        _view.ScrollTo(300, 400, Immediate);
        _view.ZoomSnapPoints.Add(new RepeatedZoomSnapPoint(1, 0.5, 0.5, 4));
        var completed = new List<int>();
        _view.ZoomCompleted += (_, e) => completed.Add(e.CorrelationId);
        int id = _view.ZoomTo(2.13, new Point(80, 110), new(ScrollingAnimationMode.Disabled));
        Assert.Equal(2, _view.ZoomFactor);
        Assert.Equal(new Vector(340, 455), _view.Offset);
        Assert.Equal(2100, _view.ScrollableWidth);
        Assert.Equal(3000, _view.ScrollableHeight);
        _view.ScrollTo(2100, 3000, Immediate);
        Assert.Equal(2100, _view.HorizontalOffset);
        Assert.Equal(3000, _view.VerticalOffset);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(id, Assert.Single(completed));
        _view.ZoomMode = ScrollViewZoomMode.Disabled;
        Assert.Equal(2, _view.ZoomFactor);
        var programmatic = _view.ZoomBy(1, null, new(ScrollingAnimationMode.Disabled));
        Assert.True(programmatic > id);
        Assert.Equal(3, _view.ZoomFactor);
    }

    [AvaloniaFact]
    public void ReplacementAndDetachmentSettlePendingMotions()
    {
        var states = new List<ScrollingInteractionState>();
        _view.StateChanged += (_, _) => states.Add(_view.State);
        var old = _view.ScrollToAsync(400, 100, TimeSpan.FromSeconds(8));
        Assert.False(old.IsCompleted);
        _view.AddScrollVelocity(new Vector(100, 600));
        Assert.True(old.IsCompletedSuccessfully);
        Assert.Equal(ScrollingInteractionState.Inertia, _view.State);
        var next = _view.ScrollByAsync(100, 500, TimeSpan.FromSeconds(8));
        _window.Content = null;
        Assert.True(next.IsCompletedSuccessfully);
        Assert.Equal(ScrollingInteractionState.Idle, _view.State);
        Assert.Contains(ScrollingInteractionState.Animation, states);
        Assert.Throws<ArgumentOutOfRangeException>(() => new RepeatedScrollSnapPoint(0, 0, 0, 100));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ZoomSnapPoint(double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => _view.AddZoomVelocity(1, null, 2));
    }

    [AvaloniaFact]
    public void CustomDurationAndHorizontalControllerChangeThePresenter()
    {
        var bar = new AnnotatedScrollBar();
        _view.HorizontalScrollController = bar.ScrollController;
        Assert.True(bar.ScrollController.CanScroll);
        _view.ScrollAnimationStarting += (_, args) => args.Duration = TimeSpan.Zero;
        _view.ScrollTo(640, 480);
        Assert.Equal(new Vector(640, 480), _view.Offset);
        _view.HorizontalScrollMode = ScrollMode.Disabled;
        Assert.False(bar.ScrollController.CanScroll);
    }

    private void Layout()
    {
        for (var i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
            _window.UpdateLayout();
        }
    }

    [AvaloniaFact]
    public async Task DisabledGesturesAllowProgrammaticCommandsInZoomedCoordinates()
    {
        _view.ZoomMode = ScrollViewZoomMode.Disabled;
        _view.HorizontalScrollMode = ScrollMode.Disabled;
        var starts = new List<(int Id, double X, double Y, double Scale)>();
        _view.ScrollStarting += (_, e) => starts.Add((e.CorrelationId, e.HorizontalOffset, e.VerticalOffset, e.ZoomFactor));
        _view.ZoomStarting += (_, e) => starts.Add((e.CorrelationId, e.HorizontalOffset, e.VerticalOffset, e.ZoomFactor));
        int zoom = _view.ZoomTo(2, default(Point), new(ScrollingAnimationMode.Disabled));
        int scroll = _view.ScrollTo(240, 360, Immediate);
        Assert.Equal([(zoom, 0d, 0d, 2d), (scroll, 240d, 360d, 2d)], starts);
        Assert.Equal(new Vector(120, 180), _view.Offset);
        await _view.ScrollByAsync(60, 100, ScrollViewAnimationMode.Teleportation);
        Assert.Equal(new Vector(150, 230), _view.Offset);
        Assert.True(_view.ChangeView(120, null, null));
        Assert.Equal(new Vector(60, 230), _view.Offset);
        _view.Content = new Border { Width = 50, Height = 40 };
        Layout();
        Assert.Equal(ScrollMode.Disabled, _view.ComputedVerticalScrollMode);
        Assert.Equal(0, _view.ScrollableWidth);
        Assert.Equal(default, _view.Offset);
    }

    [AvaloniaFact]
    public void MouseWheelHonorsIgnoredKindsShiftControlAndDisabledAxes()
    {
        ((Border)_view.Content!).Background = global::Avalonia.Media.Brushes.Orange;
        Layout();
        var at = _view.TranslatePoint(new Point(120, 60), _window)!.Value;
        void Wheel(RawInputModifiers modifiers = RawInputModifiers.None) =>
            _window.MouseWheel(at, new Vector(0, -1), modifiers);
        _view.IgnoredInputKinds = ScrollingInputKinds.MouseWheel;
        Wheel();
        Assert.Equal(default, _view.Offset);
        _view.IgnoredInputKinds = ScrollingInputKinds.None;
        Wheel();
        Assert.Equal(48, _view.VerticalOffset);
        Wheel(RawInputModifiers.Shift);
        Assert.Equal(48, _view.HorizontalOffset);
        _view.VerticalScrollMode = ScrollMode.Disabled;
        Wheel();
        Assert.Equal(48, _view.VerticalOffset);
        Wheel(RawInputModifiers.Control);
        Assert.True(_view.ZoomFactor < 1);
    }

    [AvaloniaFact]
    public void NestedWheelChainsAtBoundaryAndCanBeContained()
    {
        var inner = new ScrollView
        {
            Width = 200, Height = 120,
            Content = new Border { Width = 190, Height = 500, Background = global::Avalonia.Media.Brushes.Orange }
        };
        _view.Content = new StackPanel { Height = 800, Children = { inner } };
        Layout();
        var at = inner.TranslatePoint(new Point(80, 60), _window)!.Value;
        void Wheel() => _window.MouseWheel(at, new Vector(0, -1), RawInputModifiers.None);
        Wheel();
        Assert.True(inner.VerticalOffset > 0);
        Assert.Equal(0, _view.VerticalOffset);
        inner.ScrollTo(0, inner.ScrollableHeight, Immediate);
        inner.VerticalScrollChainMode = ScrollingChainMode.Never;
        Wheel();
        Assert.Equal(0, _view.VerticalOffset);
        inner.VerticalScrollChainMode = ScrollingChainMode.Auto;
        Wheel();
        Assert.True(_view.VerticalOffset > 0);
    }

    [AvaloniaFact]
    public void AnchorPreservesScreenPositionAndBringRequestCanBeCancelled()
    {
        var items = new StackPanel();
        for (int i = 0; i < 20; i++) items.Children.Add(new Border { Height = 40 });
        _view.Content = items;
        _view.ZoomMode = ScrollViewZoomMode.Disabled;
        Layout();
        _view.ScrollTo(0, 200, Immediate);
        var selected = items.Children[5];
        _view.RegisterAnchorCandidate(selected);
        Layout();
        Assert.Same(selected, _view.CurrentAnchor);
        var start = selected.TranslatePoint(default, _view);
        items.Children.Insert(0, new Border { Height = 64 });
        Layout();
        Assert.Equal(start, selected.TranslatePoint(default, _view));
        Assert.Equal(264, _view.VerticalOffset);
        _view.UnregisterAnchorCandidate(selected);
        var ids = new List<int>();
        bool cancel = true;
        _view.BringingIntoView += (_, e) =>
        {
            ids.Add(e.CorrelationId);
            e.Cancel = cancel;
        };
        items.Children[^1].BringIntoView();
        Layout();
        Assert.Equal(264, _view.VerticalOffset);
        cancel = false;
        items.Children[^1].BringIntoView();
        Layout();
        Assert.Equal(_view.ScrollableHeight, _view.VerticalOffset);
        Assert.Equal(2, ids.Distinct().Count());
    }
}
