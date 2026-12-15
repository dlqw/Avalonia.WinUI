using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public partial class ScrollContentPresenter : global::Avalonia.Controls.Presenters.ScrollContentPresenter
{
    public static readonly StyledProperty<object?> ScrollOwnerProperty =
        AvaloniaProperty.Register<ScrollContentPresenter, object?>(nameof(ScrollOwner));
    public static readonly StyledProperty<bool> SizesContentToTemplatedParentProperty =
        AvaloniaProperty.Register<ScrollContentPresenter, bool>(nameof(SizesContentToTemplatedParent));
    public static readonly StyledProperty<bool> CanContentRenderOutsideBoundsProperty =
        AvaloniaProperty.Register<ScrollContentPresenter, bool>(nameof(CanContentRenderOutsideBounds));

    public object? ScrollOwner
    {
        get => GetValue(ScrollOwnerProperty) ?? (TemplatedParent as ScrollPresenter)?.ViewerOwner ?? TemplatedParent;
        set => SetValue(ScrollOwnerProperty, value);
    }

    public bool SizesContentToTemplatedParent
    {
        get => GetValue(SizesContentToTemplatedParentProperty);
        set => SetValue(SizesContentToTemplatedParentProperty, value);
    }

    public bool CanContentRenderOutsideBounds
    {
        get => GetValue(CanContentRenderOutsideBoundsProperty);
        set => SetValue(CanContentRenderOutsideBoundsProperty, value);
    }

    public double ExtentWidth => (ScrollOwner as ScrollViewer)?.ExtentWidth ?? Extent.Width;
    public double ExtentHeight => (ScrollOwner as ScrollViewer)?.ExtentHeight ?? Extent.Height;
    public double ViewportWidth => (ScrollOwner as ScrollViewer)?.ViewportWidth ?? Viewport.Width;
    public double ViewportHeight => (ScrollOwner as ScrollViewer)?.ViewportHeight ?? Viewport.Height;
    public double HorizontalOffset => (ScrollOwner as ScrollViewer)?.HorizontalOffset ?? Offset.X;
    public double VerticalOffset => (ScrollOwner as ScrollViewer)?.VerticalOffset ?? Offset.Y;

    public void LineUp() => SetVerticalOffset(VerticalOffset - 16);
    public void LineDown() => SetVerticalOffset(VerticalOffset + 16);
    public void LineLeft() => SetHorizontalOffset(HorizontalOffset - 16);
    public void LineRight() => SetHorizontalOffset(HorizontalOffset + 16);
    public void MouseWheelUp() => SetVerticalOffset(VerticalOffset - 48);
    public void MouseWheelDown() => SetVerticalOffset(VerticalOffset + 48);
    public void MouseWheelLeft() => SetHorizontalOffset(HorizontalOffset - 48);
    public void MouseWheelRight() => SetHorizontalOffset(HorizontalOffset + 48);
    public void PageUp() => SetVerticalOffset(VerticalOffset - ViewportHeight);
    public void PageDown() => SetVerticalOffset(VerticalOffset + ViewportHeight);
    public void PageLeft() => SetHorizontalOffset(HorizontalOffset - ViewportWidth);
    public void PageRight() => SetHorizontalOffset(HorizontalOffset + ViewportWidth);

    public void SetHorizontalOffset(double offset)
    {
        if (ScrollOwner is ScrollViewer viewer) viewer.ScrollToHorizontalOffset(offset);
        else if (CanHorizontallyScroll) SetCurrentValue(OffsetProperty, new Vector(offset, Offset.Y));
    }

    public void SetVerticalOffset(double offset)
    {
        if (ScrollOwner is ScrollViewer viewer) viewer.ScrollToVerticalOffset(offset);
        else if (CanVerticallyScroll) SetCurrentValue(OffsetProperty, new Vector(Offset.X, offset));
    }

    public Rect MakeVisible(Visual visual, Rect rectangle)
    {
        ArgumentNullException.ThrowIfNull(visual);
        if (!this.IsVisualAncestorOf(visual)) return default;
        Visual viewport = ScrollOwner as ScrollViewer ?? (Visual)this;
        if (visual.TransformToVisual(viewport) is not { } transform) return default;
        var box = rectangle.TransformToAABB(transform);
        static double Shift(double start, double end, double span) =>
            start < 0 ? start : end > span ? Math.Min(start, end - span) : 0;
        var delta = new Vector(CanHorizontallyScroll ? Shift(box.Left, box.Right, ViewportWidth) : 0,
            CanVerticallyScroll ? Shift(box.Top, box.Bottom, ViewportHeight) : 0);
        if (ScrollOwner is ScrollViewer owner)
            owner.ChangeView(HorizontalOffset + delta.X, VerticalOffset + delta.Y, null, true);
        else
            SetCurrentValue(OffsetProperty, Offset + delta);
        return box.Translate(-delta).Intersect(new Rect(0, 0, ViewportWidth, ViewportHeight));
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SizesContentToTemplatedParentProperty) InvalidateMeasure();
        if (change.Property == CanContentRenderOutsideBoundsProperty)
            SetCurrentValue(ClipToBoundsProperty, !CanContentRenderOutsideBounds);
    }

    private IDisposable? _maxWidth;
    private IDisposable? _maxHeight;
    private double _width = double.PositiveInfinity;
    private double _height = double.PositiveInfinity;
    private Control? _limited;

    protected override Type StyleKeyOverride => typeof(global::Avalonia.Controls.Presenters.ScrollContentPresenter);

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        if (TemplatedParent is ScrollPresenter owner) owner.HandleWheel(e);
        else base.OnPointerWheelChanged(e);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (TemplatedParent is ScrollPresenter owner)
        {
            var orientation = owner.ContentOrientation;
            var child = Content as Control;
            var width = child != null && double.IsNaN(child.Width) &&
                orientation is ScrollingContentOrientation.Vertical or ScrollingContentOrientation.None
                ? availableSize.Width : double.PositiveInfinity;
            var height = child != null && double.IsNaN(child.Height) &&
                orientation is ScrollingContentOrientation.Horizontal or ScrollingContentOrientation.None
                ? availableSize.Height : double.PositiveInfinity;
            if (_limited != child || _width != width || _height != height)
            {
                RestoreLimits();
                _limited = child;
                _width = width;
                _height = height;
                if (child != null && width < child.MaxWidth)
                    _maxWidth = child.SetValue(MaxWidthProperty, width, BindingPriority.Style);
                if (child != null && height < child.MaxHeight)
                    _maxHeight = child.SetValue(MaxHeightProperty, height, BindingPriority.Style);
            }
        }
        if (SizesContentToTemplatedParent && TemplatedParent is Control parent)
        {
            var size = parent.Bounds.Size;
            if (size.Width > 0 && size.Height > 0) availableSize = availableSize.Constrain(size);
        }
        return base.MeasureOverride(availableSize);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        RestoreLimits();
        base.OnDetachedFromVisualTree(e);
    }

    private void RestoreLimits()
    {
        _maxWidth?.Dispose();
        _maxHeight?.Dispose();
        _maxWidth = _maxHeight = null;
        _limited = null;
    }
}

