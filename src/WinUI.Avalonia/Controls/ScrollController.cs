using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

using AvaloniaScrollViewer = global::Avalonia.Controls.ScrollViewer;

public sealed class ScrollControllerScrollToRequestedEventArgs(double offset) : EventArgs
{
    public double Offset { get; } = offset;
    public int CorrelationId { get; set; } = -1;
}

public interface IScrollController
{
    bool CanScroll { get; }
    bool IsScrollingWithMouse { get; }
    void SetValues(double minOffset, double maxOffset, double offset, double viewportLength);
    void SetIsScrollable(bool isScrollable);
    event EventHandler? CanScrollChanged;
    event EventHandler? IsScrollingWithMouseChanged;
    event EventHandler<ScrollControllerScrollToRequestedEventArgs>? ScrollToRequested;
}

internal sealed class AnnotatedScrollController(Action invalidate) : IScrollController
{
    private bool _scrollable = true;
    public double Minimum { get; private set; }
    public double Maximum { get; private set; }
    public double Offset { get; private set; }
    public double Viewport { get; private set; }
    public bool CanScroll => _scrollable && Maximum > Minimum;
    public bool IsScrollingWithMouse { get; private set; }

    public event EventHandler? CanScrollChanged;
    public event EventHandler? IsScrollingWithMouseChanged;
    public event EventHandler<ScrollControllerScrollToRequestedEventArgs>? ScrollToRequested;

    public void SetValues(double minOffset, double maxOffset, double offset, double viewportLength)
    {
        if (!double.IsFinite(minOffset) || !double.IsFinite(maxOffset) || maxOffset < minOffset)
            throw new ArgumentOutOfRangeException(nameof(maxOffset));
        if (viewportLength < 0 || !double.IsFinite(viewportLength))
            throw new ArgumentOutOfRangeException(nameof(viewportLength));
        if (!double.IsFinite(offset)) throw new ArgumentOutOfRangeException(nameof(offset));

        bool before = CanScroll;
        Minimum = minOffset;
        Maximum = maxOffset;
        Offset = Math.Clamp(offset, Minimum, Maximum);
        Viewport = viewportLength;
        if (before != CanScroll) CanScrollChanged?.Invoke(this, EventArgs.Empty);
        invalidate();
    }

    public void SetIsScrollable(bool isScrollable)
    {
        bool before = CanScroll;
        _scrollable = isScrollable;
        if (before != CanScroll) CanScrollChanged?.Invoke(this, EventArgs.Empty);
        invalidate();
    }

    internal void Drag(bool active)
    {
        if (active == IsScrollingWithMouse) return;
        IsScrollingWithMouse = active;
        IsScrollingWithMouseChanged?.Invoke(this, EventArgs.Empty);
    }

    internal void Request(double offset) => ScrollToRequested?.Invoke(this, new(offset));
}

internal sealed class ScrollControllerBinding : IDisposable
{
    private readonly AvaloniaScrollViewer _viewer;
    private readonly IScrollController _controller;
    private int _correlation;
    private readonly bool _horizontal;

    public ScrollControllerBinding(AvaloniaScrollViewer viewer, IScrollController controller, bool horizontal = false)
    {
        _horizontal = horizontal;
        _viewer = viewer;
        _controller = controller;
        _controller.ScrollToRequested += OnRequested;
        _viewer.ScrollChanged += OnScrollChanged;
        Refresh();
    }

    private void OnRequested(object? sender, ScrollControllerScrollToRequestedEventArgs e)
    {
        e.CorrelationId = ++_correlation;
        _viewer.SetCurrentValue(AvaloniaScrollViewer.OffsetProperty, _horizontal ? new Vector(e.Offset, _viewer.Offset.Y) : new Vector(_viewer.Offset.X, e.Offset));
        Refresh();
    }

    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e) => Refresh();

    internal void Refresh()
    {
        if (_horizontal)
        {
            _controller.SetValues(0, Math.Max(0, _viewer.Extent.Width - _viewer.Viewport.Width),
                _viewer.Offset.X, _viewer.Viewport.Width);
            _controller.SetIsScrollable(_viewer is not ScrollPresenter { HorizontalScrollMode: ScrollMode.Disabled });
            return;
        }
        _controller.SetValues(0, Math.Max(0, _viewer.Extent.Height - _viewer.Viewport.Height),
            _viewer.Offset.Y, _viewer.Viewport.Height);
        _controller.SetIsScrollable(_viewer is not ScrollPresenter { VerticalScrollMode: ScrollMode.Disabled });
    }

    public void Dispose()
    {
        _viewer.ScrollChanged -= OnScrollChanged;
        _controller.ScrollToRequested -= OnRequested;
    }
}

public partial class ScrollPresenter
{
    public static readonly StyledProperty<IScrollController?> HorizontalScrollControllerProperty =
        AvaloniaProperty.Register<ScrollPresenter, IScrollController?>(nameof(HorizontalScrollController));

    public IScrollController? HorizontalScrollController
    {
        get => GetValue(HorizontalScrollControllerProperty);
        set => SetValue(HorizontalScrollControllerProperty, value);
    }

    private ScrollControllerBinding? _horizontalBinding;
    public static readonly StyledProperty<IScrollController?> VerticalScrollControllerProperty =
        AvaloniaProperty.Register<ScrollPresenter, IScrollController?>(nameof(VerticalScrollController));

    public IScrollController? VerticalScrollController
    {
        get => GetValue(VerticalScrollControllerProperty);
        set => SetValue(VerticalScrollControllerProperty, value);
    }

    private ScrollControllerBinding? _verticalBinding;
    private void ConnectController()
    {
        _horizontalBinding?.Dispose();
        _horizontalBinding = this.IsAttachedToVisualTree() && HorizontalScrollController is { } horizontal
            ? new ScrollControllerBinding(this, horizontal, true) : null;
        _verticalBinding?.Dispose();
        _verticalBinding = this.IsAttachedToVisualTree() && VerticalScrollController is { } controller
            ? new ScrollControllerBinding(this, controller) : null;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ConnectController();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _verticalBinding?.Dispose();
        _verticalBinding = null;
        _horizontalBinding?.Dispose();
        _horizontalBinding = null;
        _settleTimer?.Stop();
        StopAnimation();
        base.OnDetachedFromVisualTree(e);
    }
}
