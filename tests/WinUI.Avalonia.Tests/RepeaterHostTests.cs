using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class RepeaterHostTests : IDisposable
{
    private readonly Window _window = new() { Width = 400, Height = 200 };
    private readonly ObservableCollection<int> _items = new(Enumerable.Range(0, 800));
    private readonly W.ItemsRepeater _repeater;
    private readonly W.ItemsRepeaterScrollHost _host = new();

    public RepeaterHostTests()
    {
        _repeater = new W.ItemsRepeater
        {
            ItemsSource = _items,
            ItemTemplate = new FuncDataTemplate<int>((_, _) => new Border { Height = 40 })
        };
    }

    private W.ScrollViewer Mount()
    {
        _window.Content = _host;
        _window.Show();
        Layout();
        return Assert.IsType<W.ScrollViewer>(_host.ScrollViewer);
    }

    private void Layout()
    {
        for (var i = 0; i < 3; i++)
        {
            _window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnchorTracksScrollingAndChangesWithTheRequestedRatio(bool explicitViewer)
    {
        var supplied = new W.ScrollViewer();
        if (explicitViewer)
        {
            supplied.Content = _repeater;
            _host.ScrollViewer = supplied;
        }
        else _host.Content = _repeater;
        var viewer = Mount();
        if (explicitViewer) Assert.Same(supplied, viewer);
        Assert.Single(_host.GetVisualDescendants().OfType<W.ScrollViewer>());
        Assert.Equal(32000, viewer.ExtentHeight);
        Assert.Equal(200, viewer.ViewportHeight);
        Assert.NotNull(_host.CurrentAnchor);
        Assert.Same(_repeater.TryGetElement(0), _host.CurrentAnchor);
        viewer.ScrollToVerticalOffset(800);
        Layout();
        Assert.Equal(800, viewer.VerticalOffset);
        Assert.Same(_repeater.TryGetElement(20), _host.CurrentAnchor);
        _host.VerticalAnchorRatio = .5;
        Layout();
        Assert.Equal(800, viewer.VerticalOffset);
        Assert.Same(_repeater.TryGetElement(22), _host.CurrentAnchor);
        _host.VerticalAnchorRatio = 1;
        Layout();
        Assert.Same(_repeater.TryGetElement(24), _host.CurrentAnchor);
        Assert.Equal(0, viewer.VerticalAnchorRatio);
        Assert.InRange(_repeater.GetRealizedContainers().Count(), 5, 25);
    }

    [AvaloniaFact]
    public void PrependsDoNotScrollTheAnchorTwiceAndResetDropsIt()
    {
        _host.Content = _repeater;
        var viewer = Mount();
        viewer.ScrollToVerticalOffset(800);
        Layout();
        var anchor = _host.CurrentAnchor;
        Assert.NotNull(anchor);
        _items.Insert(0, -1);
        Layout();
        Assert.Equal(840, viewer.VerticalOffset);
        Assert.Same(anchor, _host.CurrentAnchor);
        _items.Clear();
        Layout();
        Assert.Null(_host.CurrentAnchor);
        Assert.Equal(0, viewer.VerticalOffset);
    }

    [AvaloniaFact]
    public void SwitchingViewerAndDetachingRemoveOldCandidates()
    {
        _host.Content = _repeater;
        var initial = Mount();
        Assert.NotNull(_host.CurrentAnchor);
        var next = new W.ScrollViewer { Content = new Border { Height = 1200 } };
        _host.ScrollViewer = next;
        Layout();
        Assert.Same(next, _host.ScrollViewer);
        Assert.Single(_host.GetVisualDescendants().OfType<W.ScrollViewer>());
        Assert.Null(_host.CurrentAnchor);
        Assert.Null(initial.CurrentAnchor);
        _host.Content = _repeater;
        Layout();
        Assert.NotSame(next, _host.ScrollViewer);
        Assert.NotNull(_host.CurrentAnchor);
        _window.Content = null;
        Layout();
        Assert.Null(_host.CurrentAnchor);
    }

    [AvaloniaFact]
    public void HorizontalGridUsesBothRatios()
    {
        _repeater.Layout = new W.UniformGridLayout
        {
            Orientation = Orientation.Vertical, MinItemWidth = 80, MinItemHeight = 40
        };
        _host.ScrollViewer = new W.ScrollViewer
        {
            Content = _repeater, HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
        };
        _host.HorizontalAnchorRatio = _host.VerticalAnchorRatio = .5;
        var viewer = Mount();
        Assert.True(viewer.ExtentWidth > 400);
        viewer.ScrollToHorizontalOffset(800);
        Layout();
        Assert.Equal(800, viewer.HorizontalOffset);
        Assert.NotNull(_host.CurrentAnchor);
        var point = _host.CurrentAnchor.TranslatePoint(new Point(40, 20), _host);
        Assert.Equal(new Point(200, 100), point);
    }

    [AvaloniaFact]
    public void DefaultGridMeasuresTheFirstTemplateAndRemeasuresAReplacement()
    {
        var layout = new W.UniformGridLayout();
        Assert.Equal(-1, layout.MaximumRowsOrColumns);
        Assert.Equal(W.UniformGridLayoutItemsStretch.None, layout.ItemsStretch);
        Assert.Equal(0, layout.MinColumnSpacing);
        Assert.Equal(0, layout.MinRowSpacing);
        _repeater.Layout = layout;
        _repeater.ItemTemplate = new FuncDataTemplate<int>((item, _) =>
            new Border { Width = item == -1 ? 100 : 80, Height = 40 });
        _host.Content = _repeater;
        var viewer = Mount();
        Assert.Equal(6400, viewer.ExtentHeight);
        Assert.Equal(40, _repeater.TryGetElement(5)!.Bounds.Top);
        _items[0] = -1;
        Layout();
        Assert.Equal(8000, viewer.ExtentHeight);
        Assert.Equal(40, _repeater.TryGetElement(4)!.Bounds.Top);
        viewer.ScrollToVerticalOffset(4000);
        Layout();
        Assert.Null(_repeater.TryGetElement(0));
        Assert.InRange(_repeater.GetRealizedContainers().Count(), 20, 85);
        layout.MaximumRowsOrColumns = 0;
        Layout();
        Assert.Equal(32000, viewer.ExtentHeight);
    }

    [AvaloniaFact]
    public void PartialGridDoesNotStretchTwoItemsToTheWholeLine()
    {
        var grid = new W.UniformGridLayout
        {
            MinItemWidth = 80, MinItemHeight = 40, MinColumnSpacing = 8,
            ItemsStretch = W.UniformGridLayoutItemsStretch.Fill
        };
        Control[] cells = [new Border(), new Border()];
        var size = new Size(416, 160);
        grid.Measure(size, cells);
        grid.Arrange(size, cells);
        Assert.Equal(98, cells[0].Bounds.Width);
        Assert.Equal(106, cells[1].Bounds.Left);
        grid.ItemsStretch = W.UniformGridLayoutItemsStretch.None;
        grid.ItemsJustification = W.UniformGridLayoutItemsJustification.Center;
        grid.Measure(size, cells);
        grid.Arrange(size, cells);
        Assert.Equal(124, cells[0].Bounds.Left);
        Assert.Equal(212, cells[1].Bounds.Left);
    }

    [AvaloniaFact]
    public void EntranceMotionDoesNotChangeScrollPositionOrReanchorOnAPartialPixel()
    {
        _host.Content = _repeater;
        var viewer = Mount();
        viewer.ScrollToVerticalOffset(800);
        Layout();
        var row = _host.CurrentAnchor!;
        foreach (var shift in new[] { 12d, 9.9, 3.3, .1, 0 })
        {
            row.RenderTransform = new global::Avalonia.Media.TranslateTransform(0, shift);
            row.InvalidateArrange();
            Layout();
            Assert.Equal(800, viewer.VerticalOffset);
            Assert.Same(row, _host.CurrentAnchor);
        }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void OffscreenAutoSizedRepeaterCanEnterTheViewportAndReturn(bool horizontal)
    {
        _repeater.Layout = new W.StackLayout { Orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical };
        _repeater.ItemTemplate = new FuncDataTemplate<int>((_, _) => new Border { Width = 80, Height = 40 });
        _repeater.HorizontalAlignment = HorizontalAlignment.Left;
        _repeater.VerticalAlignment = VerticalAlignment.Top;
        var spacer = new Border { Width = horizontal ? 1200 : 80, Height = horizontal ? 40 : 1200 };
        var stack = new StackPanel
        {
            Orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical,
            Children = { spacer, _repeater }
        };
        var outer = new ScrollViewer
        {
            HorizontalScrollBarVisibility = horizontal ? global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto :
                global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Content = stack
        };
        _window.Content = outer;
        _window.Show();
        Layout();
        var panel = Assert.IsType<W.ItemsStackPanel>(_repeater.ItemsPanelRoot);
        for (int pass = 0; pass < 2; pass++)
        {
            Assert.Equal(-1, panel.FirstVisibleIndex);
            Assert.True(_repeater.Bounds.Width > 0 && _repeater.Bounds.Height > 0);
            Assert.Empty(_repeater.GetRealizedContainers());
            outer.Offset = horizontal ? new Vector(1200, 0) : new Vector(0, 1200);
            Layout();
            Assert.Equal(0, panel.FirstVisibleIndex);
            Assert.NotNull(_repeater.TryGetElement(0));
            outer.Offset = default;
            Layout();
        }
    }

    public void Dispose() => _window.Close();
}
