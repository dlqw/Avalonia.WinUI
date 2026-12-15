using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;
using AvScrollViewer = Avalonia.Controls.ScrollViewer;

namespace WinUI.Avalonia.Controls.Primitives;

/// <summary>Exposes logical item offsets on the stacking axis and pixel offsets on the cross axis.</summary>
public abstract class OrientedVirtualizingPanel : VirtualizingItemsPanel, IScrollSnapPointsInfo
{
    private object? _owner;
    private bool? _horizontal, _vertical;
    private int _snapCount;
    private double _snapExtent;
    private Orientation _snapAxis;
    private bool _regularX, _regularY;
    private double _extentWidth, _extentHeight, _viewportWidth, _viewportHeight, _offsetX, _offsetY;

    public static readonly DirectProperty<OrientedVirtualizingPanel, double> ExtentWidthProperty =
        AvaloniaProperty.RegisterDirect<OrientedVirtualizingPanel, double>(nameof(ExtentWidth), p => p.ExtentWidth);
    public static readonly DirectProperty<OrientedVirtualizingPanel, double> ExtentHeightProperty =
        AvaloniaProperty.RegisterDirect<OrientedVirtualizingPanel, double>(nameof(ExtentHeight), p => p.ExtentHeight);
    public static readonly DirectProperty<OrientedVirtualizingPanel, double> ViewportWidthProperty =
        AvaloniaProperty.RegisterDirect<OrientedVirtualizingPanel, double>(nameof(ViewportWidth), p => p.ViewportWidth);
    public static readonly DirectProperty<OrientedVirtualizingPanel, double> ViewportHeightProperty =
        AvaloniaProperty.RegisterDirect<OrientedVirtualizingPanel, double>(nameof(ViewportHeight), p => p.ViewportHeight);
    public static readonly DirectProperty<OrientedVirtualizingPanel, double> HorizontalOffsetProperty =
        AvaloniaProperty.RegisterDirect<OrientedVirtualizingPanel, double>(nameof(HorizontalOffset), p => p.HorizontalOffset);
    public static readonly DirectProperty<OrientedVirtualizingPanel, double> VerticalOffsetProperty =
        AvaloniaProperty.RegisterDirect<OrientedVirtualizingPanel, double>(nameof(VerticalOffset), p => p.VerticalOffset);

    public double ExtentWidth => _extentWidth;
    public double ExtentHeight => _extentHeight;
    public double ViewportWidth => _viewportWidth;
    public double ViewportHeight => _viewportHeight;
    public double HorizontalOffset => _offsetX;
    public double VerticalOffset => _offsetY;

    public object? ScrollOwner
    {
        get => _owner ?? (this is CarouselPanel ? Viewer : this.FindAncestorOfType<ItemsPresenter>() as object ?? Viewer);
        set => _owner = value;
    }

    private AvScrollViewer? ScrollHost => _owner as AvScrollViewer ?? Viewer;

    public bool CanHorizontallyScroll
    {
        get => _horizontal ?? ScrollHost is { HorizontalScrollBarVisibility: not ScrollBarVisibility.Disabled };
        set => _horizontal = value;
    }

    public bool CanVerticallyScroll
    {
        get => _vertical ?? ScrollHost is { VerticalScrollBarVisibility: not ScrollBarVisibility.Disabled };
        set => _vertical = value;
    }

    public bool AreHorizontalSnapPointsRegular
    {
        get => _regularX;
        set
        {
            if (_regularX == value) return;
            _regularX = value;
            NotifyPoints(Orientation.Horizontal);
        }
    }

    public bool AreVerticalSnapPointsRegular
    {
        get => _regularY;
        set
        {
            if (_regularY == value) return;
            _regularY = value;
            NotifyPoints(Orientation.Vertical);
        }
    }

    public event EventHandler<RoutedEventArgs>? HorizontalSnapPointsChanged;
    public event EventHandler<RoutedEventArgs>? VerticalSnapPointsChanged;

    private void NotifyPoints(Orientation orientation)
    {
        if (orientation == Orientation.Horizontal) HorizontalSnapPointsChanged?.Invoke(this, new RoutedEventArgs());
        else VerticalSnapPointsChanged?.Invoke(this, new RoutedEventArgs());
    }

    private static double Alignment(SnapPointsAlignment alignment) =>
        alignment switch { SnapPointsAlignment.Center => .5, SnapPointsAlignment.Far => 1, _ => 0 };

    public double GetRegularSnapPoints(Orientation orientation, SnapPointsAlignment alignment, out double offset)
    {
        var step = orientation == Orientation && Items.Count > 0 ? LayoutMap.Step : 0;
        offset = step * Alignment(alignment);
        return step;
    }

    public IReadOnlyList<double> GetIrregularSnapPoints(Orientation orientation, SnapPointsAlignment alignment)
    {
        if (orientation != Orientation || LayoutMap.Length <= 0) return Array.Empty<double>();
        var result = new double[Items.Count];
        var factor = Alignment(alignment);
        for (int i = 0; i < result.Length; i++)
        {
            var rect = LayoutMap.BoundsAt(i);
            result[i] = LayoutMap.Start(rect) + LayoutMap.Main(rect.Size) * factor;
        }
        return result;
    }

    private double ToLogical(double pixels)
    {
        if (pixels <= 0 || Items.Count == 0 || LayoutMap.Length <= 0) return 0;
        if (pixels >= LayoutMap.Length) return Items.Count;
        var (index, _) = LayoutMap.Range(pixels, pixels + 1);
        if (index >= Items.Count) return Items.Count;
        var rect = LayoutMap.BoundsAt(index);
        var size = LayoutMap.Main(rect.Size);
        return index + (size > 0 ? Math.Clamp((pixels - LayoutMap.Start(rect)) / size, 0, 1) : 0);
    }

    private double ToPixels(double position)
    {
        if (position <= 0 || Items.Count == 0 || LayoutMap.Length <= 0) return 0;
        if (position >= Items.Count) return LayoutMap.Length;
        int index = (int)position;
        var rect = LayoutMap.BoundsAt(index);
        return LayoutMap.Start(rect) + (position - index) * LayoutMap.Main(rect.Size);
    }

    private protected override void OnLayoutReady()
    {
        base.OnLayoutReady();
        var visible = ViewportBounds ?? new Rect(Bounds.Size);
        double first = ToLogical(LayoutMap.Start(visible));
        double length = ToLogical(LayoutMap.End(visible)) - first;
        double cross = LayoutMap.Cross(visible.Size);
        var offset = ScrollHost?.Offset ?? default;
        SetAndRaise(ExtentWidthProperty, ref _extentWidth, Vertical ? Bounds.Width : Items.Count);
        SetAndRaise(ExtentHeightProperty, ref _extentHeight, Vertical ? Items.Count : Bounds.Height);
        SetAndRaise(ViewportWidthProperty, ref _viewportWidth, Vertical ? cross : length);
        SetAndRaise(ViewportHeightProperty, ref _viewportHeight, Vertical ? length : cross);
        SetAndRaise(HorizontalOffsetProperty, ref _offsetX, Vertical ? offset.X : first);
        SetAndRaise(VerticalOffsetProperty, ref _offsetY, Vertical ? first : offset.Y);
        if (_snapAxis == Orientation && _snapCount == Items.Count && _snapExtent == LayoutMap.Length) return;
        var oldAxis = _snapAxis;
        _snapCount = Items.Count;
        _snapExtent = LayoutMap.Length;
        _snapAxis = Orientation;
        if (oldAxis != Orientation) NotifyPoints(oldAxis);
        NotifyPoints(Orientation);
    }

    public void SetHorizontalOffset(double offset)
    {
        if (!CanHorizontallyScroll || !double.IsFinite(offset) || ScrollHost is not { } viewer) return;
        viewer.SetCurrentValue(AvScrollViewer.OffsetProperty, viewer.Offset.WithX(Vertical ? offset : ToPixels(offset)));
    }

    public void SetVerticalOffset(double offset)
    {
        if (!CanVerticallyScroll || !double.IsFinite(offset) || ScrollHost is not { } viewer) return;
        viewer.SetCurrentValue(AvScrollViewer.OffsetProperty, viewer.Offset.WithY(Vertical ? ToPixels(offset) : offset));
    }

    private void Move(double dx, double dy)
    {
        if (ScrollHost is not { } viewer) return;
        var delta = new Vector(CanHorizontallyScroll ? dx : 0, CanVerticallyScroll ? dy : 0);
        viewer.SetCurrentValue(AvScrollViewer.OffsetProperty, viewer.Offset + delta);
    }

    public void LineUp() => Move(0, -16);
    public void LineDown() => Move(0, 16);
    public void LineLeft() => Move(-16, 0);
    public void LineRight() => Move(16, 0);
    public void MouseWheelUp() => Move(0, -48);
    public void MouseWheelDown() => Move(0, 48);
    public void MouseWheelLeft() => Move(-48, 0);
    public void MouseWheelRight() => Move(48, 0);
    public void PageUp() => Move(0, -ScrollHost?.Viewport.Height ?? 0);
    public void PageDown() => Move(0, ScrollHost?.Viewport.Height ?? 0);
    public void PageLeft() => Move(-ScrollHost?.Viewport.Width ?? 0, 0);
    public void PageRight() => Move(ScrollHost?.Viewport.Width ?? 0, 0);

    public Rect MakeVisible(Control element, Rect rectangle)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (!this.IsVisualAncestorOf(element) || ScrollHost is not { } viewer) return default;
        element.BringIntoView(rectangle);
        UpdateLayout();
        var transform = element.TransformToVisual(viewer);
        return transform == null ? default :
            rectangle.TransformToAABB(transform.Value).Intersect(new Rect(viewer.Viewport));
    }

    public void GetInsertionIndexes(Point position, out int first, out int second)
    {
        var scroll = ViewportBounds is { } rect ? LayoutMap.Start(rect) : 0;
        var distance = scroll + (Vertical ? position.Y : position.X);
        second = Math.Clamp((int)Math.Floor(ToLogical(distance) + .5), 0, Items.Count);
        first = second - 1;
    }
}

/// <summary>Virtualizes the vertical drop-down list of a ComboBox.</summary>
public sealed class CarouselPanel : OrientedVirtualizingPanel
{
    static CarouselPanel() => CacheLengthProperty.OverrideDefaultValue<CarouselPanel>(2);
}
