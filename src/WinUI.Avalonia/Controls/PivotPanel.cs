using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public class PivotHeaderPanel : StackPanel
{
    public PivotHeaderPanel() => Orientation = Orientation.Horizontal;
}

/// <summary>Arranges pages one viewport apart with a regular snap point at each page center.</summary>
public class PivotPanel : Panel, IScrollSnapPointsInfo
{
    private double _pageWidth;
    private double _extent;

    public bool AreHorizontalSnapPointsRegular => true;
    public bool AreVerticalSnapPointsRegular => true;
    bool IScrollSnapPointsInfo.AreHorizontalSnapPointsRegular { get => true; set => RequireRegular(value); }
    bool IScrollSnapPointsInfo.AreVerticalSnapPointsRegular { get => true; set => RequireRegular(value); }
    private static void RequireRegular(bool value)
    {
        if (!value) throw new NotSupportedException("Pivot pages have a uniform width.");
    }

    public event EventHandler<RoutedEventArgs>? HorizontalSnapPointsChanged;
    public event EventHandler<RoutedEventArgs>? VerticalSnapPointsChanged;

    public double GetRegularSnapPoints(Orientation orientation, SnapPointsAlignment alignment, out double offset)
    {
        offset = _pageWidth / 2;
        return _pageWidth;
    }

    public IReadOnlyList<double> GetIrregularSnapPoints(Orientation orientation, SnapPointsAlignment alignment) =>
        throw new NotSupportedException("PivotPanel exposes regular snap points only.");

    protected override Size MeasureOverride(Size availableSize)
    {
        var viewport = this.GetVisualAncestors().OfType<global::Avalonia.Controls.ScrollViewer>().FirstOrDefault();
        double width = availableSize.Width;
        if (double.IsInfinity(width) && viewport is { Viewport.Width: > 0 }) width = viewport.Viewport.Width;
        double maxWidth = 0, height = 0;
        foreach (var child in Children)
        {
            child.Measure(new Size(width, availableSize.Height));
            maxWidth = Math.Max(maxWidth, child.DesiredSize.Width);
            height = Math.Max(height, child.DesiredSize.Height);
        }
        double page = double.IsFinite(width) ? width : maxWidth;
        return new Size(Children.Count > 1 ? page * Children.Count : maxWidth, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double width = finalSize.Width;
        if (Parent is global::Avalonia.Controls.ScrollViewer viewer && viewer.Viewport.Width > 0)
            width = viewer.Viewport.Width;
        double extent = width * Children.Count;
        if (_pageWidth != width || _extent != extent)
        {
            _pageWidth = width;
            _extent = extent;
            HorizontalSnapPointsChanged?.Invoke(this, new RoutedEventArgs());
            VerticalSnapPointsChanged?.Invoke(this, new RoutedEventArgs());
        }
        for (int i = 0; i < Children.Count; i++)
            Children[i].Arrange(new Rect(i * width, 0, width, finalSize.Height));
        return finalSize;
    }
}
