using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives.PopupPositioning;

namespace WinUI.Avalonia.Controls.Primitives;

public enum FlyoutPlacementMode
{
    Top, Bottom, Left, Right, Full,
    TopEdgeAlignedLeft, TopEdgeAlignedRight, BottomEdgeAlignedLeft, BottomEdgeAlignedRight,
    LeftEdgeAlignedTop, LeftEdgeAlignedBottom, RightEdgeAlignedTop, RightEdgeAlignedBottom, Auto
}

public enum PopupPlacementMode
{
    Auto, Top, Bottom, Left, Right,
    TopEdgeAlignedLeft, TopEdgeAlignedRight, BottomEdgeAlignedLeft, BottomEdgeAlignedRight,
    LeftEdgeAlignedTop, LeftEdgeAlignedBottom, RightEdgeAlignedTop, RightEdgeAlignedBottom
}

public enum FlyoutShowMode { Auto, Standard, Transient, TransientWithDismissOnPointerMoveAway }

public sealed class FlyoutShowOptions
{
    public Rect? ExclusionRect { get; set; }
    public FlyoutPlacementMode Placement { get; set; } = FlyoutPlacementMode.Auto;
    public Point? Position { get; set; }
    public FlyoutShowMode ShowMode { get; set; } = FlyoutShowMode.Auto;
}

public sealed class FlyoutBaseClosingEventArgs : System.ComponentModel.CancelEventArgs { }

internal static class FlyoutPlacement
{
    internal static PlacementMode Map(FlyoutPlacementMode placement) => placement switch
    {
        FlyoutPlacementMode.Full => PlacementMode.Center,
        FlyoutPlacementMode.Auto => PlacementMode.Top,
        _ => Enum.Parse<PlacementMode>(placement.ToString())
    };

    internal static global::Avalonia.Controls.FlyoutShowMode Map(FlyoutShowMode mode) => mode switch
    {
        FlyoutShowMode.Transient => global::Avalonia.Controls.FlyoutShowMode.Transient,
        FlyoutShowMode.TransientWithDismissOnPointerMoveAway =>
            global::Avalonia.Controls.FlyoutShowMode.TransientWithDismissOnPointerMoveAway,
        _ => global::Avalonia.Controls.FlyoutShowMode.Standard
    };

    internal static (PopupAnchor, PopupGravity) Edges(PlacementMode mode) => mode switch
    {
        PlacementMode.Center => (PopupAnchor.None, PopupGravity.None),
        PlacementMode.Bottom => (PopupAnchor.Bottom, PopupGravity.Bottom),
        PlacementMode.Left => (PopupAnchor.Left, PopupGravity.Left),
        PlacementMode.Right => (PopupAnchor.Right, PopupGravity.Right),
        PlacementMode.BottomEdgeAlignedLeft => (PopupAnchor.BottomLeft, PopupGravity.BottomRight),
        PlacementMode.BottomEdgeAlignedRight => (PopupAnchor.BottomRight, PopupGravity.BottomLeft),
        PlacementMode.TopEdgeAlignedLeft => (PopupAnchor.TopLeft, PopupGravity.TopRight),
        PlacementMode.TopEdgeAlignedRight => (PopupAnchor.TopRight, PopupGravity.TopLeft),
        PlacementMode.RightEdgeAlignedTop => (PopupAnchor.TopRight, PopupGravity.BottomRight),
        PlacementMode.RightEdgeAlignedBottom => (PopupAnchor.BottomRight, PopupGravity.TopRight),
        PlacementMode.LeftEdgeAlignedTop => (PopupAnchor.TopLeft, PopupGravity.BottomLeft),
        PlacementMode.LeftEdgeAlignedBottom => (PopupAnchor.BottomLeft, PopupGravity.TopLeft),
        _ => (PopupAnchor.Top, PopupGravity.Top)
    };

    internal static Rect Anchor(Size targetSize, PlacementMode placement, Point? position, Rect? exclusion)
    {
        var vertical = placement is PlacementMode.Top or PlacementMode.TopEdgeAlignedLeft or PlacementMode.TopEdgeAlignedRight
            or PlacementMode.Bottom or PlacementMode.BottomEdgeAlignedLeft or PlacementMode.BottomEdgeAlignedRight;
        if (position is not { } point)
            return new Rect(targetSize).Inflate(vertical ? new Thickness(0, 4) : new Thickness(4, 0));
        if (exclusion is not { } area) return new Rect(point, default(Size));
        // Preserve the requested coordinate on the axis parallel to the chosen edge.
        return vertical
            ? new Rect(point.X, Math.Min(point.Y, area.Y), 0, Math.Max(point.Y, area.Bottom) - Math.Min(point.Y, area.Y))
            : new Rect(Math.Min(point.X, area.X), point.Y, Math.Max(point.X, area.Right) - Math.Min(point.X, area.X), 0);
    }
}
