using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace WinUI.Avalonia.Controls;

public enum ZoomMode { Disabled, Enabled }
public enum SnapPointsType { None, Optional, Mandatory, OptionalSingle, MandatorySingle }

public partial class ScrollViewer
{
    public static readonly AttachedProperty<bool> IsHorizontalRailEnabledProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, Control, bool>(nameof(IsHorizontalRailEnabled), true);
    public static bool GetIsHorizontalRailEnabled(Control target) => target.GetValue(IsHorizontalRailEnabledProperty);
    public static void SetIsHorizontalRailEnabled(Control target, bool value) => target.SetValue(IsHorizontalRailEnabledProperty, value);
    public bool IsHorizontalRailEnabled
    {
        get => GetValue(IsHorizontalRailEnabledProperty);
        set => SetValue(IsHorizontalRailEnabledProperty, value);
    }

    public static readonly AttachedProperty<bool> IsVerticalRailEnabledProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, Control, bool>(nameof(IsVerticalRailEnabled), true);
    public static bool GetIsVerticalRailEnabled(Control target) => target.GetValue(IsVerticalRailEnabledProperty);
    public static void SetIsVerticalRailEnabled(Control target, bool value) => target.SetValue(IsVerticalRailEnabledProperty, value);
    public bool IsVerticalRailEnabled
    {
        get => GetValue(IsVerticalRailEnabledProperty);
        set => SetValue(IsVerticalRailEnabledProperty, value);
    }

    public static readonly AttachedProperty<bool> IsHorizontalScrollChainingEnabledProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, Control, bool>(nameof(IsHorizontalScrollChainingEnabled), true);
    public static bool GetIsHorizontalScrollChainingEnabled(Control target) => target.GetValue(IsHorizontalScrollChainingEnabledProperty);
    public static void SetIsHorizontalScrollChainingEnabled(Control target, bool value) => target.SetValue(IsHorizontalScrollChainingEnabledProperty, value);
    public bool IsHorizontalScrollChainingEnabled
    {
        get => GetValue(IsHorizontalScrollChainingEnabledProperty);
        set => SetValue(IsHorizontalScrollChainingEnabledProperty, value);
    }

    public static readonly AttachedProperty<bool> IsVerticalScrollChainingEnabledProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, Control, bool>(nameof(IsVerticalScrollChainingEnabled), true);
    public static bool GetIsVerticalScrollChainingEnabled(Control target) => target.GetValue(IsVerticalScrollChainingEnabledProperty);
    public static void SetIsVerticalScrollChainingEnabled(Control target, bool value) => target.SetValue(IsVerticalScrollChainingEnabledProperty, value);
    public bool IsVerticalScrollChainingEnabled
    {
        get => GetValue(IsVerticalScrollChainingEnabledProperty);
        set => SetValue(IsVerticalScrollChainingEnabledProperty, value);
    }

    public static readonly AttachedProperty<bool> IsZoomChainingEnabledProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, Control, bool>(nameof(IsZoomChainingEnabled), true);
    public static bool GetIsZoomChainingEnabled(Control target) => target.GetValue(IsZoomChainingEnabledProperty);
    public static void SetIsZoomChainingEnabled(Control target, bool value) => target.SetValue(IsZoomChainingEnabledProperty, value);
    public bool IsZoomChainingEnabled
    {
        get => GetValue(IsZoomChainingEnabledProperty);
        set => SetValue(IsZoomChainingEnabledProperty, value);
    }

    public static readonly AttachedProperty<bool> IsScrollInertiaEnabledProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, Control, bool>(nameof(IsScrollInertiaEnabled), true);
    public static bool GetIsScrollInertiaEnabled(Control target) => target.GetValue(IsScrollInertiaEnabledProperty);
    public static void SetIsScrollInertiaEnabled(Control target, bool value) => target.SetValue(IsScrollInertiaEnabledProperty, value);
    public bool IsScrollInertiaEnabled
    {
        get => GetValue(IsScrollInertiaEnabledProperty);
        set => SetValue(IsScrollInertiaEnabledProperty, value);
    }

    public static readonly AttachedProperty<bool> IsZoomInertiaEnabledProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, Control, bool>(nameof(IsZoomInertiaEnabled), true);
    public static bool GetIsZoomInertiaEnabled(Control target) => target.GetValue(IsZoomInertiaEnabledProperty);
    public static void SetIsZoomInertiaEnabled(Control target, bool value) => target.SetValue(IsZoomInertiaEnabledProperty, value);
    public bool IsZoomInertiaEnabled
    {
        get => GetValue(IsZoomInertiaEnabledProperty);
        set => SetValue(IsZoomInertiaEnabledProperty, value);
    }

    public static readonly AttachedProperty<bool> BringIntoViewOnFocusChangeProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, Control, bool>(nameof(BringIntoViewOnFocusChange), true);
    public static bool GetBringIntoViewOnFocusChange(Control target) => target.GetValue(BringIntoViewOnFocusChangeProperty);
    public static void SetBringIntoViewOnFocusChange(Control target, bool value) => target.SetValue(BringIntoViewOnFocusChangeProperty, value);
    public bool BringIntoViewOnFocusChange
    {
        get => GetValue(BringIntoViewOnFocusChangeProperty);
        set => SetValue(BringIntoViewOnFocusChangeProperty, value);
    }

    public static readonly AttachedProperty<bool> CanContentRenderOutsideBoundsProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, Control, bool>(nameof(CanContentRenderOutsideBounds), false);
    public static bool GetCanContentRenderOutsideBounds(Control target) => target.GetValue(CanContentRenderOutsideBoundsProperty);
    public static void SetCanContentRenderOutsideBounds(Control target, bool value) => target.SetValue(CanContentRenderOutsideBoundsProperty, value);
    public bool CanContentRenderOutsideBounds
    {
        get => GetValue(CanContentRenderOutsideBoundsProperty);
        set => SetValue(CanContentRenderOutsideBoundsProperty, value);
    }

    public static readonly AttachedProperty<bool> IsDeferredScrollingEnabledProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, Control, bool>(nameof(IsDeferredScrollingEnabled), false);
    public static bool GetIsDeferredScrollingEnabled(Control target) => target.GetValue(IsDeferredScrollingEnabledProperty);
    public static void SetIsDeferredScrollingEnabled(Control target, bool value) => target.SetValue(IsDeferredScrollingEnabledProperty, value);
    public bool IsDeferredScrollingEnabled
    {
        get => GetValue(IsDeferredScrollingEnabledProperty);
        set => SetValue(IsDeferredScrollingEnabledProperty, value);
    }

    public static readonly AttachedProperty<ScrollMode> HorizontalScrollModeProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, Control, ScrollMode>(nameof(HorizontalScrollMode), ScrollMode.Enabled);
    public static ScrollMode GetHorizontalScrollMode(Control target) => target.GetValue(HorizontalScrollModeProperty);
    public static void SetHorizontalScrollMode(Control target, ScrollMode value) => target.SetValue(HorizontalScrollModeProperty, value);
    public ScrollMode HorizontalScrollMode
    {
        get => GetValue(HorizontalScrollModeProperty);
        set => SetValue(HorizontalScrollModeProperty, value);
    }

    public static readonly AttachedProperty<ScrollMode> VerticalScrollModeProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, Control, ScrollMode>(nameof(VerticalScrollMode), ScrollMode.Enabled);
    public static ScrollMode GetVerticalScrollMode(Control target) => target.GetValue(VerticalScrollModeProperty);
    public static void SetVerticalScrollMode(Control target, ScrollMode value) => target.SetValue(VerticalScrollModeProperty, value);
    public ScrollMode VerticalScrollMode
    {
        get => GetValue(VerticalScrollModeProperty);
        set => SetValue(VerticalScrollModeProperty, value);
    }

    public static readonly AttachedProperty<ZoomMode> ZoomModeProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, Control, ZoomMode>(nameof(ZoomMode), ZoomMode.Enabled);
    public static ZoomMode GetZoomMode(Control target) => target.GetValue(ZoomModeProperty);
    public static void SetZoomMode(Control target, ZoomMode value) => target.SetValue(ZoomModeProperty, value);
    public ZoomMode ZoomMode
    {
        get => GetValue(ZoomModeProperty);
        set => SetValue(ZoomModeProperty, value);
    }

    public static readonly AttachedProperty<ScrollBarVisibility> HorizontalScrollBarVisibilityProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, Control, ScrollBarVisibility>(nameof(HorizontalScrollBarVisibility), ScrollBarVisibility.Disabled);
    public static ScrollBarVisibility GetHorizontalScrollBarVisibility(Control target) => target.GetValue(HorizontalScrollBarVisibilityProperty);
    public static void SetHorizontalScrollBarVisibility(Control target, ScrollBarVisibility value) => target.SetValue(HorizontalScrollBarVisibilityProperty, value);
    public ScrollBarVisibility HorizontalScrollBarVisibility
    {
        get => GetValue(HorizontalScrollBarVisibilityProperty);
        set => SetValue(HorizontalScrollBarVisibilityProperty, value);
    }

    public static readonly AttachedProperty<ScrollBarVisibility> VerticalScrollBarVisibilityProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, Control, ScrollBarVisibility>(nameof(VerticalScrollBarVisibility), ScrollBarVisibility.Visible);
    public static ScrollBarVisibility GetVerticalScrollBarVisibility(Control target) => target.GetValue(VerticalScrollBarVisibilityProperty);
    public static void SetVerticalScrollBarVisibility(Control target, ScrollBarVisibility value) => target.SetValue(VerticalScrollBarVisibilityProperty, value);
    public ScrollBarVisibility VerticalScrollBarVisibility
    {
        get => GetValue(VerticalScrollBarVisibilityProperty);
        set => SetValue(VerticalScrollBarVisibilityProperty, value);
    }

    public static readonly StyledProperty<Control?> TopHeaderProperty =
        AvaloniaProperty.Register<ScrollViewer, Control?>(nameof(TopHeader), null);
    public Control? TopHeader
    {
        get => GetValue(TopHeaderProperty);
        set => SetValue(TopHeaderProperty, value);
    }

    public static readonly StyledProperty<Control?> LeftHeaderProperty =
        AvaloniaProperty.Register<ScrollViewer, Control?>(nameof(LeftHeader), null);
    public Control? LeftHeader
    {
        get => GetValue(LeftHeaderProperty);
        set => SetValue(LeftHeaderProperty, value);
    }

    public static readonly StyledProperty<Control?> TopLeftHeaderProperty =
        AvaloniaProperty.Register<ScrollViewer, Control?>(nameof(TopLeftHeader), null);
    public Control? TopLeftHeader
    {
        get => GetValue(TopLeftHeaderProperty);
        set => SetValue(TopLeftHeaderProperty, value);
    }

    public static readonly StyledProperty<double> HorizontalAnchorRatioProperty =
        AvaloniaProperty.Register<ScrollViewer, double>(nameof(HorizontalAnchorRatio), 0, validate: value => value is >= 0 and <= 1);
    public double HorizontalAnchorRatio
    {
        get => GetValue(HorizontalAnchorRatioProperty);
        set => SetValue(HorizontalAnchorRatioProperty, value);
    }

    public static readonly StyledProperty<double> VerticalAnchorRatioProperty =
        AvaloniaProperty.Register<ScrollViewer, double>(nameof(VerticalAnchorRatio), 0, validate: value => value is >= 0 and <= 1);
    public double VerticalAnchorRatio
    {
        get => GetValue(VerticalAnchorRatioProperty);
        set => SetValue(VerticalAnchorRatioProperty, value);
    }

    public static readonly StyledProperty<float> MinZoomFactorProperty =
        AvaloniaProperty.Register<ScrollViewer, float>(nameof(MinZoomFactor), 0.1f, validate: value => float.IsFinite(value) && value > 0);
    public float MinZoomFactor
    {
        get => GetValue(MinZoomFactorProperty);
        set => SetValue(MinZoomFactorProperty, value);
    }

    public static readonly StyledProperty<float> MaxZoomFactorProperty =
        AvaloniaProperty.Register<ScrollViewer, float>(nameof(MaxZoomFactor), 10f, validate: value => float.IsFinite(value) && value > 0);
    public float MaxZoomFactor
    {
        get => GetValue(MaxZoomFactorProperty);
        set => SetValue(MaxZoomFactorProperty, value);
    }

    public static readonly StyledProperty<bool> ReduceViewportForCoreInputViewOcclusionsProperty =
        AvaloniaProperty.Register<ScrollViewer, bool>(nameof(ReduceViewportForCoreInputViewOcclusions), false);
    public bool ReduceViewportForCoreInputViewOcclusions
    {
        get => GetValue(ReduceViewportForCoreInputViewOcclusionsProperty);
        set => SetValue(ReduceViewportForCoreInputViewOcclusionsProperty, value);
    }

    public static readonly StyledProperty<bool> AllowAutoHideProperty =
        AvaloniaProperty.Register<ScrollViewer, bool>(nameof(AllowAutoHide), true);
    public bool AllowAutoHide
    {
        get => GetValue(AllowAutoHideProperty);
        set => SetValue(AllowAutoHideProperty, value);
    }

    public static readonly StyledProperty<SnapPointsType> HorizontalSnapPointsTypeProperty =
        AvaloniaProperty.Register<ScrollViewer, SnapPointsType>(nameof(HorizontalSnapPointsType), SnapPointsType.Optional);
    public SnapPointsType HorizontalSnapPointsType
    {
        get => GetValue(HorizontalSnapPointsTypeProperty);
        set => SetValue(HorizontalSnapPointsTypeProperty, value);
    }

    public static readonly StyledProperty<SnapPointsType> VerticalSnapPointsTypeProperty =
        AvaloniaProperty.Register<ScrollViewer, SnapPointsType>(nameof(VerticalSnapPointsType), SnapPointsType.Optional);
    public SnapPointsType VerticalSnapPointsType
    {
        get => GetValue(VerticalSnapPointsTypeProperty);
        set => SetValue(VerticalSnapPointsTypeProperty, value);
    }

    public static readonly StyledProperty<SnapPointsType> ZoomSnapPointsTypeProperty =
        AvaloniaProperty.Register<ScrollViewer, SnapPointsType>(nameof(ZoomSnapPointsType), SnapPointsType.Optional);
    public SnapPointsType ZoomSnapPointsType
    {
        get => GetValue(ZoomSnapPointsTypeProperty);
        set => SetValue(ZoomSnapPointsTypeProperty, value);
    }

    public static readonly StyledProperty<SnapPointsAlignment> HorizontalSnapPointsAlignmentProperty =
        AvaloniaProperty.Register<ScrollViewer, SnapPointsAlignment>(nameof(HorizontalSnapPointsAlignment), SnapPointsAlignment.Near);
    public SnapPointsAlignment HorizontalSnapPointsAlignment
    {
        get => GetValue(HorizontalSnapPointsAlignmentProperty);
        set => SetValue(HorizontalSnapPointsAlignmentProperty, value);
    }

    public static readonly StyledProperty<SnapPointsAlignment> VerticalSnapPointsAlignmentProperty =
        AvaloniaProperty.Register<ScrollViewer, SnapPointsAlignment>(nameof(VerticalSnapPointsAlignment), SnapPointsAlignment.Near);
    public SnapPointsAlignment VerticalSnapPointsAlignment
    {
        get => GetValue(VerticalSnapPointsAlignmentProperty);
        set => SetValue(VerticalSnapPointsAlignmentProperty, value);
    }

    private static readonly AvaloniaProperty[] OwnerSettings =
    [
        IsHorizontalRailEnabledProperty,
        IsVerticalRailEnabledProperty,
        IsHorizontalScrollChainingEnabledProperty,
        IsVerticalScrollChainingEnabledProperty,
        IsZoomChainingEnabledProperty,
        IsScrollInertiaEnabledProperty,
        IsZoomInertiaEnabledProperty,
        BringIntoViewOnFocusChangeProperty,
        CanContentRenderOutsideBoundsProperty,
        IsDeferredScrollingEnabledProperty,
        HorizontalScrollModeProperty,
        VerticalScrollModeProperty,
        ZoomModeProperty,
        HorizontalScrollBarVisibilityProperty,
        VerticalScrollBarVisibilityProperty
    ];

    public static readonly DirectProperty<ScrollViewer, double> ExtentWidthProperty =
        AvaloniaProperty.RegisterDirect<ScrollViewer, double>(nameof(ExtentWidth), owner => owner.ExtentWidth);
    private double _extentWidth;
    public double ExtentWidth
    {
        get => _extentWidth;
        private set => SetAndRaise(ExtentWidthProperty, ref _extentWidth, value);
    }

    public static readonly DirectProperty<ScrollViewer, double> ExtentHeightProperty =
        AvaloniaProperty.RegisterDirect<ScrollViewer, double>(nameof(ExtentHeight), owner => owner.ExtentHeight);
    private double _extentHeight;
    public double ExtentHeight
    {
        get => _extentHeight;
        private set => SetAndRaise(ExtentHeightProperty, ref _extentHeight, value);
    }

    public static readonly DirectProperty<ScrollViewer, double> ViewportWidthProperty =
        AvaloniaProperty.RegisterDirect<ScrollViewer, double>(nameof(ViewportWidth), owner => owner.ViewportWidth);
    private double _viewportWidth;
    public double ViewportWidth
    {
        get => _viewportWidth;
        private set => SetAndRaise(ViewportWidthProperty, ref _viewportWidth, value);
    }

    public static readonly DirectProperty<ScrollViewer, double> ViewportHeightProperty =
        AvaloniaProperty.RegisterDirect<ScrollViewer, double>(nameof(ViewportHeight), owner => owner.ViewportHeight);
    private double _viewportHeight;
    public double ViewportHeight
    {
        get => _viewportHeight;
        private set => SetAndRaise(ViewportHeightProperty, ref _viewportHeight, value);
    }

    public static readonly DirectProperty<ScrollViewer, double> HorizontalOffsetProperty =
        AvaloniaProperty.RegisterDirect<ScrollViewer, double>(nameof(HorizontalOffset), owner => owner.HorizontalOffset);
    private double _horizontalOffset;
    public double HorizontalOffset
    {
        get => _horizontalOffset;
        private set => SetAndRaise(HorizontalOffsetProperty, ref _horizontalOffset, value);
    }

    public static readonly DirectProperty<ScrollViewer, double> VerticalOffsetProperty =
        AvaloniaProperty.RegisterDirect<ScrollViewer, double>(nameof(VerticalOffset), owner => owner.VerticalOffset);
    private double _verticalOffset;
    public double VerticalOffset
    {
        get => _verticalOffset;
        private set => SetAndRaise(VerticalOffsetProperty, ref _verticalOffset, value);
    }

    public static readonly DirectProperty<ScrollViewer, double> ScrollableWidthProperty =
        AvaloniaProperty.RegisterDirect<ScrollViewer, double>(nameof(ScrollableWidth), owner => owner.ScrollableWidth);
    private double _scrollableWidth;
    public double ScrollableWidth
    {
        get => _scrollableWidth;
        private set => SetAndRaise(ScrollableWidthProperty, ref _scrollableWidth, value);
    }

    public static readonly DirectProperty<ScrollViewer, double> ScrollableHeightProperty =
        AvaloniaProperty.RegisterDirect<ScrollViewer, double>(nameof(ScrollableHeight), owner => owner.ScrollableHeight);
    private double _scrollableHeight;
    public double ScrollableHeight
    {
        get => _scrollableHeight;
        private set => SetAndRaise(ScrollableHeightProperty, ref _scrollableHeight, value);
    }

    public static readonly DirectProperty<ScrollViewer, float> ZoomFactorProperty =
        AvaloniaProperty.RegisterDirect<ScrollViewer, float>(nameof(ZoomFactor), owner => owner.ZoomFactor);
    private float _zoomFactor = 1;
    public float ZoomFactor
    {
        get => _zoomFactor;
        private set => SetAndRaise(ZoomFactorProperty, ref _zoomFactor, value);
    }

    public static readonly DirectProperty<ScrollViewer, Visibility> ComputedHorizontalScrollBarVisibilityProperty =
        AvaloniaProperty.RegisterDirect<ScrollViewer, Visibility>(nameof(ComputedHorizontalScrollBarVisibility), owner => owner.ComputedHorizontalScrollBarVisibility);
    private Visibility _computedHorizontalScrollBarVisibility;
    public Visibility ComputedHorizontalScrollBarVisibility
    {
        get => _computedHorizontalScrollBarVisibility;
        private set => SetAndRaise(ComputedHorizontalScrollBarVisibilityProperty, ref _computedHorizontalScrollBarVisibility, value);
    }

    public static readonly DirectProperty<ScrollViewer, Visibility> ComputedVerticalScrollBarVisibilityProperty =
        AvaloniaProperty.RegisterDirect<ScrollViewer, Visibility>(nameof(ComputedVerticalScrollBarVisibility), owner => owner.ComputedVerticalScrollBarVisibility);
    private Visibility _computedVerticalScrollBarVisibility;
    public Visibility ComputedVerticalScrollBarVisibility
    {
        get => _computedVerticalScrollBarVisibility;
        private set => SetAndRaise(ComputedVerticalScrollBarVisibilityProperty, ref _computedVerticalScrollBarVisibility, value);
    }
}
