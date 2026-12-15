using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

/// <summary>All four cells share a single zoom transform. Headers cancel scrolling on their fixed axes.</summary>
internal sealed class ScrollViewerSurface : Panel
{
    private readonly TranslateTransform _left = new();
    private readonly TranslateTransform _top = new();
    private readonly TranslateTransform _corner = new();
    private double _leftWidth;
    private double _topHeight;
    private Size _contentSize;
    private Size _viewport;

    internal Size NaturalSize => new(_contentSize.Width + _leftWidth, _contentSize.Height + _topHeight);
    internal Vector HeaderSize => new(_leftWidth, _topHeight);
    internal Control? Body => Children.Count > 0 ? (Children[0] as ContentPresenter)?.Child : null;

    internal void UpdateViewport(Size viewport)
    {
        if (viewport == _viewport) return;
        _viewport = viewport;
        if (TemplatedParent is ScrollViewer viewer &&
            (viewer.HorizontalScrollBarVisibility == ScrollBarVisibility.Disabled ||
             viewer.VerticalScrollBarVisibility == ScrollBarVisibility.Disabled))
            InvalidateMeasure();
    }

    internal void UpdateOffsets(Vector offset)
    {
        _left.X = _corner.X = offset.X;
        _top.Y = _corner.Y = offset.Y;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Children.Count != 4 || TemplatedParent is not ScrollViewer viewer)
            return base.MeasureOverride(availableSize);
        for (int i = 1; i < 4; ++i) Children[i].Measure(Size.Infinity);
        _leftWidth = Math.Max(Children[1].DesiredSize.Width, Children[3].DesiredSize.Width);
        _topHeight = Math.Max(Children[2].DesiredSize.Height, Children[3].DesiredSize.Height);

        // LayoutTransformControl measures in inverse zoom coordinates. A disabled axis
        // wraps at the unscaled window edge, so zooming must not reflow its paragraphs.
        bool wrapX = viewer.HorizontalScrollBarVisibility == ScrollBarVisibility.Disabled;
        bool wrapY = viewer.VerticalScrollBarVisibility == ScrollBarVisibility.Disabled;
        double width = wrapX ? Math.Max(0, (_viewport.Width > 0 ? _viewport.Width : availableSize.Width) - _leftWidth) : double.PositiveInfinity;
        double height = wrapY ? Math.Max(0, (_viewport.Height > 0 ? _viewport.Height : availableSize.Height) - _topHeight) : double.PositiveInfinity;
        Children[0].Measure(new Size(width, height));
        _contentSize = Children[0].DesiredSize;
        return NaturalSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Children.Count != 4) return base.ArrangeOverride(finalSize);
        var width = Math.Max(_contentSize.Width, finalSize.Width - _leftWidth);
        var height = Math.Max(_contentSize.Height, finalSize.Height - _topHeight);
        Children[0].Arrange(new Rect(_leftWidth, _topHeight, width, height));
        Children[1].Arrange(new Rect(0, _topHeight, _leftWidth, height));
        Children[2].Arrange(new Rect(_leftWidth, 0, width, _topHeight));
        Children[3].Arrange(new Rect(0, 0, _leftWidth, _topHeight));
        Children[1].RenderTransform = _left;
        Children[2].RenderTransform = _top;
        Children[3].RenderTransform = _corner;
        return finalSize;
    }
}

