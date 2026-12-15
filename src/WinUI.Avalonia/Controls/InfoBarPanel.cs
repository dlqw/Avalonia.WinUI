using Avalonia;
using Avalonia.Controls;

namespace WinUI.Avalonia.Controls;

/// <summary>Arranges a notification in a line when it fits, or as a single column.</summary>
public sealed class InfoBarPanel : Panel
{
    public static readonly StyledProperty<Thickness> HorizontalOrientationPaddingProperty =
        AvaloniaProperty.Register<InfoBarPanel, Thickness>(nameof(HorizontalOrientationPadding));
    public static readonly StyledProperty<Thickness> VerticalOrientationPaddingProperty =
        AvaloniaProperty.Register<InfoBarPanel, Thickness>(nameof(VerticalOrientationPadding));
    public static readonly AttachedProperty<Thickness> HorizontalOrientationMarginProperty =
        AvaloniaProperty.RegisterAttached<InfoBarPanel, Control, Thickness>("HorizontalOrientationMargin");
    public static readonly AttachedProperty<Thickness> VerticalOrientationMarginProperty =
        AvaloniaProperty.RegisterAttached<InfoBarPanel, Control, Thickness>("VerticalOrientationMargin");

    static InfoBarPanel()
    {
        AffectsMeasure<InfoBarPanel>(HorizontalOrientationPaddingProperty, VerticalOrientationPaddingProperty);
        AffectsParentMeasure<InfoBarPanel>(HorizontalOrientationMarginProperty, VerticalOrientationMarginProperty);
    }

    public Thickness HorizontalOrientationPadding
    {
        get => GetValue(HorizontalOrientationPaddingProperty);
        set => SetValue(HorizontalOrientationPaddingProperty, value);
    }

    public Thickness VerticalOrientationPadding
    {
        get => GetValue(VerticalOrientationPaddingProperty);
        set => SetValue(VerticalOrientationPaddingProperty, value);
    }

    public static Thickness GetHorizontalOrientationMargin(Control child) => child.GetValue(HorizontalOrientationMarginProperty);
    public static void SetHorizontalOrientationMargin(Control child, Thickness value) => child.SetValue(HorizontalOrientationMarginProperty, value);
    public static Thickness GetVerticalOrientationMargin(Control child) => child.GetValue(VerticalOrientationMarginProperty);
    public static void SetVerticalOrientationMargin(Control child, Thickness value) => child.SetValue(VerticalOrientationMarginProperty, value);

    private bool _vertical;

    protected override Size MeasureOverride(Size availableSize)
    {
        var natural = Layout(availableSize, vertical: false, arrange: false);
        _vertical = natural.Width > availableSize.Width;
        return _vertical ? Layout(availableSize, vertical: true, arrange: false) : natural;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Layout(finalSize, _vertical, arrange: true);
        return finalSize;
    }

    private Size Layout(Size available, bool vertical, bool arrange)
    {
        var padding = vertical ? VerticalOrientationPadding : HorizontalOrientationPadding;
        double x = padding.Left, y = padding.Top, width = 0, height = 0;
        var first = true;
        foreach (var child in Children)
        {
            if (!child.IsVisible) continue;
            var margin = vertical ? GetVerticalOrientationMargin(child) : GetHorizontalOrientationMargin(child);
            var left = first && !vertical ? 0 : margin.Left;
            var top = first && vertical ? 0 : margin.Top;
            var limit = Math.Max(0, available.Width - padding.Left - padding.Right - left - margin.Right);
            if (!arrange) child.Measure(new Size(vertical ? limit : double.PositiveInfinity, double.PositiveInfinity));
            var size = child.DesiredSize;
            if (size.Width <= 0 || size.Height <= 0) continue;
            if (arrange) child.Arrange(new Rect(x + left, y + top, vertical ? limit : size.Width, size.Height));
            width = Math.Max(width, x + left + size.Width + margin.Right);
            height = Math.Max(height, y + top + size.Height + margin.Bottom);
            if (vertical) y += top + size.Height + margin.Bottom;
            else x += left + size.Width + margin.Right;
            first = false;
        }
        return first ? default : new Size(width + padding.Right, height + padding.Bottom);
    }
}

public sealed class InfoBarOpenedEventArgs : EventArgs;

public class InfoBarTemplateSettings : AvaloniaObject
{
    public static readonly DirectProperty<InfoBarTemplateSettings, IconElement?> IconElementProperty =
        AvaloniaProperty.RegisterDirect<InfoBarTemplateSettings, IconElement?>(nameof(IconElement), s => s.IconElement);
    private IconElement? _icon;

    public IconElement? IconElement
    {
        get => _icon;
        internal set => SetAndRaise(IconElementProperty, ref _icon, value);
    }
}

public sealed class InfoBadgeTemplateSettings : InfoBarTemplateSettings
{
    public static readonly DirectProperty<InfoBadgeTemplateSettings, CornerRadius> InfoBadgeCornerRadiusProperty =
        AvaloniaProperty.RegisterDirect<InfoBadgeTemplateSettings, CornerRadius>(nameof(InfoBadgeCornerRadius), s => s.InfoBadgeCornerRadius);
    private CornerRadius _radius = new(2);

    public CornerRadius InfoBadgeCornerRadius
    {
        get => _radius;
        internal set => SetAndRaise(InfoBadgeCornerRadiusProperty, ref _radius, value);
    }
}
