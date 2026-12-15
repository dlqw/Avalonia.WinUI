using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using System;

namespace WinUI.Avalonia.Controls;

using AvaloniaScrollViewer = global::Avalonia.Controls.ScrollViewer;

public enum ScrollMode
{
    Disabled,
    Enabled,
    Auto
}

public enum ScrollViewAnimationMode
{
    Smooth,
    ConstantVelocity,
    Accordion,
    Teleportation
}

public enum ScrollViewZoomMode
{
    Disabled,
    Enabled
}

public sealed class ScrollViewViewChangedEventArgs : EventArgs
{
    public bool IsIntermediate { get; init; }
}

/// <summary>
/// WinUI ScrollPresenter host with programmatic scrolling. Besides the default smooth
/// spline it supports constant velocity, accordion and immediate teleportation.
/// </summary>
public partial class ScrollPresenter : AvaloniaScrollViewer
{
    public static readonly StyledProperty<ScrollMode> HorizontalScrollModeProperty =
        AvaloniaProperty.Register<ScrollPresenter, ScrollMode>(nameof(HorizontalScrollMode), ScrollMode.Auto);

    public static readonly StyledProperty<ScrollMode> VerticalScrollModeProperty =
        AvaloniaProperty.Register<ScrollPresenter, ScrollMode>(nameof(VerticalScrollMode), ScrollMode.Auto);

    public static readonly StyledProperty<ScrollBarVisibility> ComputedHorizontalScrollBarVisibilityProperty =
        AvaloniaProperty.Register<ScrollPresenter, ScrollBarVisibility>(
            nameof(ComputedHorizontalScrollBarVisibility), ScrollBarVisibility.Hidden);

    public static readonly StyledProperty<ScrollBarVisibility> ComputedVerticalScrollBarVisibilityProperty =
        AvaloniaProperty.Register<ScrollPresenter, ScrollBarVisibility>(
            nameof(ComputedVerticalScrollBarVisibility), ScrollBarVisibility.Hidden);

    public static readonly StyledProperty<ScrollViewZoomMode> ZoomModeProperty =
        AvaloniaProperty.Register<ScrollPresenter, ScrollViewZoomMode>(nameof(ZoomMode), ScrollViewZoomMode.Disabled);

    public static readonly StyledProperty<double> MinZoomFactorProperty =
        AvaloniaProperty.Register<ScrollPresenter, double>(nameof(MinZoomFactor), 0.1, validate: value => value > 0 && double.IsFinite(value));

    public static readonly StyledProperty<double> MaxZoomFactorProperty =
        AvaloniaProperty.Register<ScrollPresenter, double>(nameof(MaxZoomFactor), 10d, validate: value => value > 0 && double.IsFinite(value));

    public static readonly StyledProperty<double> ZoomFactorProperty =
        AvaloniaProperty.Register<ScrollPresenter, double>(nameof(ZoomFactor), 1d,
            coerce: (_, value) => double.IsFinite(value) ? Math.Max(double.Epsilon, value) : 1d);

    public static readonly StyledProperty<ITransform?> ZoomTransformProperty =
        AvaloniaProperty.Register<ScrollPresenter, ITransform?>(nameof(ZoomTransform));

    private static readonly ITransform IdentityTransform = new ScaleTransform(1, 1);

    private LayoutTransformControl? _zoomHost;
    public ScrollPresenter()
    {
        SetupInput();
        LayoutUpdated += OnContentLayout;
        ZoomTransform = IdentityTransform;
        ScrollChanged += (_, args) =>
        {
            if (args.ExtentDelta != default) ExtentChanged?.Invoke(this, EventArgs.Empty);
            UpdateComputedVisibility();
            ViewChanged?.Invoke(this, new ScrollViewViewChangedEventArgs { IsIntermediate = State != ScrollingInteractionState.Idle });
        };
    }

    public event EventHandler<ScrollViewViewChangedEventArgs>? ViewChanged;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _zoomHost = e.NameScope.Find<LayoutTransformControl>("PART_ZoomHost");
        ApplyZoom();
    }

    public ScrollMode HorizontalScrollMode
    {
        get => GetValue(HorizontalScrollModeProperty);
        set => SetValue(HorizontalScrollModeProperty, value);
    }

    public ScrollMode VerticalScrollMode
    {
        get => GetValue(VerticalScrollModeProperty);
        set => SetValue(VerticalScrollModeProperty, value);
    }

    public ScrollBarVisibility ComputedHorizontalScrollBarVisibility
    {
        get => GetValue(ComputedHorizontalScrollBarVisibilityProperty);
        private set => SetCurrentValue(ComputedHorizontalScrollBarVisibilityProperty, value);
    }

    public ScrollBarVisibility ComputedVerticalScrollBarVisibility
    {
        get => GetValue(ComputedVerticalScrollBarVisibilityProperty);
        private set => SetCurrentValue(ComputedVerticalScrollBarVisibilityProperty, value);
    }

    public ScrollViewZoomMode ZoomMode
    {
        get => GetValue(ZoomModeProperty);
        set => SetValue(ZoomModeProperty, value);
    }

    public double MinZoomFactor
    {
        get => GetValue(MinZoomFactorProperty);
        set => SetValue(MinZoomFactorProperty, value);
    }

    public double MaxZoomFactor
    {
        get => GetValue(MaxZoomFactorProperty);
        set => SetValue(MaxZoomFactorProperty, value);
    }

    public double ZoomFactor
    {
        get => GetValue(ZoomFactorProperty);
        set => SetValue(ZoomFactorProperty, value);
    }

    public ITransform? ZoomTransform
    {
        get => GetValue(ZoomTransformProperty);
        private set => SetValue(ZoomTransformProperty, value);
    }

    public bool ChangeView(double? horizontalOffset, double? verticalOffset, double? zoomFactor)
    {
        if (zoomFactor.HasValue && !double.IsFinite(zoomFactor.Value) ||
            horizontalOffset.HasValue && !double.IsFinite(horizontalOffset.Value) ||
            verticalOffset.HasValue && !double.IsFinite(verticalOffset.Value)) return false;
        StopAnimation();
        ApplyView(horizontalOffset, verticalOffset, zoomFactor);
        return true;
    }

    internal void ApplyView(double? horizontalOffset, double? verticalOffset, double? zoomFactor)
    {
        if (zoomFactor is { } value)
        {
            ZoomToFactor(value);
            UpdateLayout();
        }
        if (horizontalOffset is not null || verticalOffset is not null)
            SetCurrentValue(OffsetProperty, new Vector(horizontalOffset ?? HorizontalOffset, verticalOffset ?? VerticalOffset) / ZoomFactor);
    }

    public void ZoomToFactor(double zoomFactor) =>
        SetCurrentValue(ZoomFactorProperty, Math.Clamp(zoomFactor, MinZoomFactor, MaxZoomFactor));

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == VerticalScrollControllerProperty || change.Property == HorizontalScrollControllerProperty)
            ConnectController();
        if (change.Property == HorizontalScrollModeProperty) _horizontalBinding?.Refresh();
        if (change.Property == ContentProperty) ChangeBringHost(Content as Control);
        if (change.Property == ContentOrientationProperty) Presenter?.InvalidateMeasure();
        if (change.Property == CanContentRenderOutsideBoundsProperty)
            SetCurrentValue(ClipToBoundsProperty, !CanContentRenderOutsideBounds);
        if (change.Property == MinZoomFactorProperty && MaxZoomFactor < MinZoomFactor)
            SetCurrentValue(MaxZoomFactorProperty, MinZoomFactor);
        if (change.Property == MaxZoomFactorProperty && MinZoomFactor > MaxZoomFactor)
            SetCurrentValue(MinZoomFactorProperty, MaxZoomFactor);
        if (change.Property == VerticalScrollModeProperty) _verticalBinding?.Refresh();
        if (change.Property == HorizontalScrollModeProperty || change.Property == VerticalScrollModeProperty ||
            change.Property == HorizontalScrollBarVisibilityProperty ||
            change.Property == VerticalScrollBarVisibilityProperty)
            UpdateComputedVisibility();
        else if (change.Property == ZoomFactorProperty ||
                 change.Property == ZoomModeProperty ||
                 change.Property == MinZoomFactorProperty ||
                 change.Property == MaxZoomFactorProperty)
            ApplyZoom();
    }

    private void ApplyZoom()
    {
        var value = Math.Clamp(ZoomFactor, MinZoomFactor, MaxZoomFactor);
        if (value != ZoomFactor)
        {
            SetCurrentValue(ZoomFactorProperty, value);
            return;
        }
        ZoomTransform = value == 1 ? IdentityTransform : new ScaleTransform(value, value);
        if (_zoomHost is not null)
        {
            _zoomHost.LayoutTransform = ZoomTransform;
            _zoomHost.InvalidateMeasure();
        }
        InvalidateMeasure();
        UpdateComputedVisibility();
        ViewChanged?.Invoke(this, new ScrollViewViewChangedEventArgs { IsIntermediate = State != ScrollingInteractionState.Idle });
    }

    private void UpdateComputedVisibility()
    {
        UpdateComputedModes();
        ComputedHorizontalScrollBarVisibility = ComputeVisibility(
            HorizontalScrollBarVisibility,
            Extent.Width,
            Viewport.Width);
        ComputedVerticalScrollBarVisibility = ComputeVisibility(
            VerticalScrollBarVisibility,
            Extent.Height,
            Viewport.Height);
    }

    private static ScrollBarVisibility ComputeVisibility(
        ScrollBarVisibility requested,
        double extent,
        double viewport) => requested switch
    {
        ScrollBarVisibility.Visible => ScrollBarVisibility.Visible,
        ScrollBarVisibility.Disabled => ScrollBarVisibility.Disabled,
        ScrollBarVisibility.Hidden => ScrollBarVisibility.Hidden,
        _ => extent > viewport + 0.5 ? ScrollBarVisibility.Visible : ScrollBarVisibility.Hidden,
    };
}

public class ScrollView : ScrollPresenter
{
    // Avalonia's AvaloniaScrollViewer provides the scroll host and its presenter in one template.
    public ScrollPresenter ScrollPresenter => this;
}
