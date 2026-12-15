using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public sealed class AnchorRequestedEventArgs(IReadOnlyList<Control> candidates) : EventArgs
{
    public IReadOnlyList<Control> AnchorCandidates { get; } = candidates;
    public Control? Anchor { get; set; }
}

public partial class ScrollViewer : ContentControl, IScrollAnchorProvider
{
    private ScrollPresenter? _host;
    private ScrollViewerSurface? _surface;
    private readonly HashSet<Control> _anchors = [];
    private readonly List<IDisposable> _ownerBindings = [];
    private IInputPane? _inputPane;
    private bool _manipulating => _gestureStart != null;

    private event EventHandler<AnchorRequestedEventArgs>? _anchorRequested;
    public event EventHandler<AnchorRequestedEventArgs>? AnchorRequested
    {
        add
        {
            if (_anchorRequested == null && value != null && _host != null)
                _host.AnchorRequested += RequestAnchor;
            _anchorRequested += value;
        }
        remove
        {
            _anchorRequested -= value;
            if (_anchorRequested == null && _host != null) _host.AnchorRequested -= RequestAnchor;
        }
    }
    public event EventHandler? DirectManipulationStarted;
    public event EventHandler? DirectManipulationCompleted;
    public Control? CurrentAnchor => _host?.CurrentAnchor;
    public bool IsExpanded => _host?.IsExpanded == true;

    public void RegisterAnchorCandidate(Control element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (_anchors.Add(element)) _host?.RegisterAnchorCandidate(element);
    }

    public void UnregisterAnchorCandidate(Control element)
    {
        if (_anchors.Remove(element)) _host?.UnregisterAnchorCandidate(element);
    }

    public void InvalidateScrollInfo()
    {
        _surface?.InvalidateMeasure();
        _host?.InvalidateMeasure();
        InvalidateMeasure();
    }

    private void RequestAnchor(object? sender, ScrollingAnchorRequestedEventArgs e)
    {
        if (_anchorRequested is null) return;
        var request = new AnchorRequestedEventArgs(e.AnchorCandidates);
        _anchorRequested(this, request);
        e.AnchorElement = request.Anchor;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_host is { } old)
        {
            old.AnchorRequested -= RequestAnchor;
            old.ViewChanged -= HostViewChanged;
            old.StateChanged -= OnHostState;
            old.PropertyChanged -= HostPropertyChanged;
            old.ViewerOwner = null;
            foreach (var item in _anchors) old.UnregisterAnchorCandidate(item);
        }
        base.OnApplyTemplate(e);
        _surface = e.NameScope.Find<ScrollViewerSurface>("PART_Surface");
        _host = e.NameScope.Find<ScrollPresenter>("PART_Viewport");
        if (_host is not { } host) return;
        host.ViewerOwner = this;
        ConfigureHost();
        host.ZoomToFactor(ZoomFactor);
        if (_anchorRequested != null) host.AnchorRequested += RequestAnchor;
        host.ViewChanged += HostViewChanged;
        host.StateChanged += OnHostState;
        host.PropertyChanged += HostPropertyChanged;
        foreach (var item in _anchors) host.RegisterAnchorCandidate(item);
        if (HorizontalOffset != 0 || VerticalOffset != 0)
            _queued ??= new(HorizontalOffset, VerticalOffset, ZoomFactor, true);
        UpdateOcclusion();
    }

    private void HostPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ScrollPresenter.OffsetProperty && _host != null)
            _surface?.UpdateOffsets(_host.Offset);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var p = change.Property;
        if (p == MinZoomFactorProperty && MaxZoomFactor < MinZoomFactor)
            SetCurrentValue(MaxZoomFactorProperty, MinZoomFactor);
        if (p == MaxZoomFactorProperty && MinZoomFactor > MaxZoomFactor)
            SetCurrentValue(MinZoomFactorProperty, MaxZoomFactor);
        if (p == ReduceViewportForCoreInputViewOcclusionsProperty) UpdateOcclusion();
        if (p == HorizontalScrollBarVisibilityProperty || p == VerticalScrollBarVisibilityProperty)
            InvalidateScrollInfo();
        if (p == MinZoomFactorProperty || p == MaxZoomFactorProperty || p == AllowAutoHideProperty ||
            p == HorizontalAnchorRatioProperty || p == VerticalAnchorRatioProperty || OwnerSettings.Contains(p))
            ConfigureHost();
    }

    private void ConfigureHost()
    {
        if (_host is not { } host) return;
        host.MinZoomFactor = MinZoomFactor;
        host.MaxZoomFactor = MaxZoomFactor;
        host.ZoomMode = ZoomMode == ZoomMode.Enabled ? ScrollViewZoomMode.Enabled : ScrollViewZoomMode.Disabled;
        host.HorizontalScrollBarVisibility = HorizontalScrollBarVisibility;
        host.VerticalScrollBarVisibility = VerticalScrollBarVisibility;
        host.HorizontalScrollMode = HorizontalScrollBarVisibility == ScrollBarVisibility.Disabled ? ScrollMode.Disabled : HorizontalScrollMode;
        host.VerticalScrollMode = VerticalScrollBarVisibility == ScrollBarVisibility.Disabled ? ScrollMode.Disabled : VerticalScrollMode;
        ConfigureAnchoring();
        host.HorizontalScrollRailMode = Rail(IsHorizontalRailEnabled);
        host.VerticalScrollRailMode = Rail(IsVerticalRailEnabled);
        host.HorizontalScrollChainMode = Chain(IsHorizontalScrollChainingEnabled);
        host.VerticalScrollChainMode = Chain(IsVerticalScrollChainingEnabled);
        host.ZoomChainMode = Chain(IsZoomChainingEnabled);
        host.CanContentRenderOutsideBounds = CanContentRenderOutsideBounds;
        host.BringIntoViewOnFocusChange = BringIntoViewOnFocusChange;
        host.IsScrollInertiaEnabled = IsScrollInertiaEnabled;
        host.IsDeferredScrollingEnabled = IsDeferredScrollingEnabled;
        host.AllowAutoHide = AllowAutoHide;
        static ScrollingChainMode Chain(bool enabled) => enabled ? ScrollingChainMode.Auto : ScrollingChainMode.Never;
        static ScrollingRailMode Rail(bool enabled) => enabled ? ScrollingRailMode.Enabled : ScrollingRailMode.Disabled;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (TemplatedParent is Control parent)
            foreach (var property in OwnerSettings)
                _ownerBindings.Add(Bind(property, parent.GetObservable(property), BindingPriority.Template));
        _inputPane = TopLevel.GetTopLevel(this)?.InputPane;
        if (_inputPane != null) _inputPane.StateChanged += OnInputPaneChanged;
        LayoutUpdated += AfterLayout;
        UpdateOcclusion();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        LayoutUpdated -= AfterLayout;
        if (_inputPane != null) _inputPane.StateChanged -= OnInputPaneChanged;
        _inputPane = null;
        foreach (var binding in _ownerBindings) binding.Dispose();
        _ownerBindings.Clear();
        CancelTransition();
        _queued = null;
        EndManipulation();
        base.OnDetachedFromVisualTree(e);
    }

    private void OnInputPaneChanged(object? sender, InputPaneStateEventArgs e) => UpdateOcclusion(e.EndRect);

    private void UpdateOcclusion(Rect? pane = null)
    {
        if (_host == null) return;
        double bottom = 0;
        if (ReduceViewportForCoreInputViewOcclusions && (pane ?? _inputPane?.OccludedRect) is { Height: > 0 } rect &&
            TopLevel.GetTopLevel(this) is { } top && this.TranslatePoint(default, top) is { } origin)
        {
            var intersection = rect.Intersect(new Rect(origin, Bounds.Size));
            if (intersection.Width > 0 && intersection.Bottom >= origin.Y + Bounds.Height - 1)
                bottom = intersection.Height;
        }
        _host.Margin = new Thickness(0, 0, 0, bottom);
    }

    private void AfterLayout(object? sender, EventArgs args)
    {
        if (_host is not { } host) return;
        if (ReduceViewportForCoreInputViewOcclusions) UpdateOcclusion();
        _surface?.UpdateViewport(host.Bounds.Size);
        // At fractional DPI, arranged positions are rounded independently of Offset.
        // Cancel the actual displacement so the frozen corner never drifts by a pixel.
        if (_surface?.TranslatePoint(default, host) is { } origin)
            _surface.UpdateOffsets(-(Vector)origin / host.ZoomFactor);
        if (!_applying) Synchronize(host.State != ScrollingInteractionState.Idle || _animation != null);
        if (_queued != null && host.Bounds.Width > 0 && host.Bounds.Height > 0)
            Dispatcher.UIThread.Post(FlushRequest, DispatcherPriority.Loaded);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || _host is not { } host || e.KeyModifiers.HasFlag(KeyModifiers.Alt)) return;
        bool horizontal = host.ComputedHorizontalScrollMode == ScrollMode.Enabled;
        bool vertical = host.ComputedVerticalScrollMode == ScrollMode.Enabled;
        var delta = e.Key switch
        {
            Key.Up when vertical => new Vector(0,-16),
            Key.Down when vertical => new Vector(0,16),
            Key.Left when horizontal => new Vector(-16,0),
            Key.Right when horizontal => new Vector(16,0),
            Key.PageDown when vertical => new Vector(0,ViewportHeight),
            Key.PageUp when vertical => new Vector(0,-ViewportHeight),
            Key.Home when vertical => new Vector(0,-VerticalOffset),
            Key.End when vertical => new Vector(0,ScrollableHeight-VerticalOffset),
            _ => default
        };
        if (delta != default)
            e.Handled = ChangeView(HorizontalOffset + delta.X, VerticalOffset + delta.Y, null, true);
    }
}

