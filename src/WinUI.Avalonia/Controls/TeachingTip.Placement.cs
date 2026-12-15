using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Layout;
using Avalonia.VisualTree;
using Mode = WinUI.Avalonia.Controls.TeachingTipPlacementMode;

namespace WinUI.Avalonia.Controls;

public partial class TeachingTip
{
    // WinUI reserves 8 DIP around the surface for the tail. Our extra 8 DIP contain the shadow.
    private const double ShadowGutter = 8;
    private const double CornerAnchor = 28.8 + ShadowGutter;
    private PlacementMode _side;

    private void ApplyPlacement()
    {
        if (_popup is null) return;
        _popup.ShouldUseOverlayLayer = ShouldConstrainToRootBounds;
        _popup.PlacementTarget = Target ?? (Control?)TopLevel.GetTopLevel(this) ?? this;
        _popup.Placement = PlacementMode.Custom;
        _popup.CustomPopupPlacementCallback = PositionPopup;
        if (_hero is not null)
        {
            var bottom = HeroContentPlacement == TeachingTipHeroContentPlacementMode.Bottom;
            Grid.SetRow(_hero, bottom ? 4 : 0);
            _hero.Margin = bottom ? new Thickness(0, 12, 0, 0) : new Thickness(0, 0, 0, 12);
        }
        if (_beak is not null)
            _beak.IsVisible = TailVisibility == TeachingTipTailVisibility.Visible ||
                (TailVisibility == TeachingTipTailVisibility.Auto && Target != null);
        if (_popup.Child is { } child && TopLevel.GetTopLevel(this) is { } root)
        {
            child.MaxHeight = ShouldConstrainToRootBounds ? root.ClientSize.Height : double.PositiveInfinity;
            child.MaxWidth = ShouldConstrainToRootBounds ? Math.Min(336, root.ClientSize.Width) : 336;
        }
        // The callback delegate compares equal when only the requested mode or margin changes.
        if (_popup.IsOpen)
        {
            _popup.PlacementRect = new Rect(_popup.PlacementTarget.Bounds.Size);
            _popup.PlacementRect = null;
        }
    }

    private static PlacementMode SideOf(Mode mode) => mode switch
    {
        Mode.Left or Mode.LeftTop or Mode.LeftBottom => PlacementMode.Left,
        Mode.Right or Mode.RightTop or Mode.RightBottom => PlacementMode.Right,
        Mode.Bottom or Mode.BottomLeft or Mode.BottomRight => PlacementMode.Bottom,
        _ => PlacementMode.Top
    };

    private Point TargetOffset(Mode mode, Size size, Size target)
    {
        var margin = PlacementMargin;
        var x = target.Width / 2 - (mode switch
        {
            Mode.TopRight or Mode.BottomRight => CornerAnchor,
            Mode.TopLeft or Mode.BottomLeft => size.Width - CornerAnchor,
            _ => size.Width / 2
        });
        var y = target.Height / 2 - (mode switch
        {
            Mode.LeftBottom or Mode.RightBottom => CornerAnchor,
            Mode.LeftTop or Mode.RightTop => size.Height - CornerAnchor,
            _ => size.Height / 2
        });
        return SideOf(mode) switch
        {
            PlacementMode.Bottom => new(x, target.Height + margin.Bottom - ShadowGutter),
            PlacementMode.Left => new(-size.Width - margin.Left + ShadowGutter, y),
            PlacementMode.Right => new(target.Width + margin.Right - ShadowGutter, y),
            _ => new(x, (mode == Mode.Center ? target.Height / 2 : 0) - size.Height - margin.Top + ShadowGutter)
        };
    }

    private Point WindowOffset(Mode mode, Size size, Size window)
    {
        const double inset = 24 - ShadowGutter;
        var margin = PlacementMargin;
        var x = mode switch
        {
            Mode.Left or Mode.LeftTop or Mode.LeftBottom or Mode.TopLeft or Mode.BottomLeft => inset + margin.Left,
            Mode.Right or Mode.RightTop or Mode.RightBottom or Mode.TopRight or Mode.BottomRight =>
                window.Width - size.Width - inset - margin.Right,
            _ => (window.Width - size.Width) / 2
        };
        var y = mode switch
        {
            Mode.Top or Mode.TopLeft or Mode.TopRight or Mode.LeftTop or Mode.RightTop => inset + margin.Top,
            Mode.Center or Mode.Left or Mode.Right => (window.Height - size.Height) / 2,
            _ => window.Height - size.Height - inset - margin.Bottom
        };
        return new Point(x, y);
    }

    private void PositionPopup(CustomPopupPlacement placement)
    {
        var mode = PreferredPlacement;
        if (mode == Mode.Auto) mode = Target == null ? Mode.Bottom : Mode.Top;
        var size = placement.PopupSize;
        var target = placement.Target.Bounds.Size;
        // Avalonia supplies the translated anchor rectangle in top-level coordinates.
        placement.Anchor = PopupAnchor.TopLeft;
        placement.Gravity = PopupGravity.BottomRight;
        placement.ConstraintAdjustment = PopupPositionerConstraintAdjustment.SlideX | PopupPositionerConstraintAdjustment.SlideY;
        if (Target == null)
        {
            placement.Offset = WindowOffset(mode, size, target);
        }
        else
        {
            var offset = TargetOffset(mode, size, target);
            if (ShouldConstrainToRootBounds && TopLevel.GetTopLevel(this) is { } root &&
                placement.Target.TranslatePoint(default, root) is { } origin)
            {
                double Overflow(Point candidate)
                {
                    var rect = new Rect(origin + candidate, size).Deflate(ShadowGutter);
                    return Math.Max(0, -rect.Left) + Math.Max(0, -rect.Top) +
                        Math.Max(0, rect.Right - root.ClientSize.Width) + Math.Max(0, rect.Bottom - root.ClientSize.Height);
                }
                var loss = Overflow(offset);
                if (loss > 0)
                {
                    var opposite = SideOf(mode) switch
                    {
                        PlacementMode.Top => Mode.Bottom, PlacementMode.Bottom => Mode.Top,
                        PlacementMode.Left => Mode.Right, _ => Mode.Left
                    };
                    var (near, far) = SideOf(mode) switch
                    {
                        PlacementMode.Top => (Mode.TopRight, Mode.TopLeft),
                        PlacementMode.Bottom => (Mode.BottomRight, Mode.BottomLeft),
                        PlacementMode.Left => (Mode.LeftTop, Mode.LeftBottom),
                        _ => (Mode.RightTop, Mode.RightBottom)
                    };
                    ReadOnlySpan<Mode> alternatives = [near, far, opposite, Mode.Top, Mode.Bottom, Mode.Left, Mode.Right,
                        Mode.TopRight, Mode.TopLeft, Mode.BottomRight, Mode.BottomLeft, Mode.LeftTop, Mode.LeftBottom,
                        Mode.RightTop, Mode.RightBottom];
                    foreach (var alternative in alternatives)
                    {
                        var candidate = TargetOffset(alternative, size, target);
                        var next = Overflow(candidate);
                        if (next >= loss) continue;
                        (mode, offset, loss) = (alternative, candidate, next);
                        if (loss == 0) break;
                    }
                }
            }
            placement.Offset = offset;
        }
        _side = SideOf(mode);
        UpdateTail(_side);
    }

    private void OnPopupLayoutUpdated(object? sender, EventArgs e)
    {
        if (_popup is not { IsOpen: true, Child: { } child } || _beak == null ||
            child.Bounds.Width < 72 || child.Bounds.Height < 72) return;
        var size = child.Bounds.Size;
        var anchor = new Rect(size).Center;
        if (Target is { } target && target.IsAttachedToVisualTree() && child.IsAttachedToVisualTree())
        {
            var center = new Rect(target.Bounds.Size).Center;
            anchor = target.TranslatePoint(center, child) ?? child.PointToClient(target.PointToScreen(center));
        }

        var horizontal = _side is PlacementMode.Left or PlacementMode.Right;
        var x = horizontal ? 0 : Math.Clamp(anchor.X, 36, size.Width - 36) - size.Width / 2;
        var y = horizontal ? Math.Clamp(anchor.Y, 36, size.Height - 36) - size.Height / 2 : 0;
        _beak.Margin = new Thickness(9 + x, 9 + y, 9 - x, 9 - y);
        var split = _side == PlacementMode.Bottom && _beak.IsVisible;
        TemplateSettings.TopLeftHighlightMargin = split
            ? new Thickness(7, 0, size.Width / 2 - x - 9, 0)
            : new Thickness(_side == PlacementMode.Right ? 6 : 7, 1, 7, 0);
        TemplateSettings.TopRightHighlightMargin = split ? new Thickness(size.Width / 2 + x - 9, 0, 7, 0) : default;
    }
    private void UpdateTail(PlacementMode placement)
    {
        PseudoClasses.Set(":top", placement == PlacementMode.Top);
        PseudoClasses.Set(":bottom", placement == PlacementMode.Bottom);
        PseudoClasses.Set(":left", placement == PlacementMode.Left);
        PseudoClasses.Set(":right", placement == PlacementMode.Right);
        if (_beak is null) return;
        _beak.HorizontalAlignment = placement switch
        {
            PlacementMode.Left => HorizontalAlignment.Right,
            PlacementMode.Right => HorizontalAlignment.Left,
            _ => HorizontalAlignment.Center
        };
        _beak.VerticalAlignment = placement switch
        {
            PlacementMode.Top => VerticalAlignment.Bottom,
            PlacementMode.Bottom => VerticalAlignment.Top,
            _ => VerticalAlignment.Center
        };
        _beak.BorderThickness = placement switch
        {
            PlacementMode.Top => new Thickness(0, 0, 1, 1),
            PlacementMode.Left => new Thickness(0, 1, 1, 0),
            PlacementMode.Right => new Thickness(1, 0, 0, 1),
            _ => new Thickness(1, 1, 0, 0)
        };
    }

}
