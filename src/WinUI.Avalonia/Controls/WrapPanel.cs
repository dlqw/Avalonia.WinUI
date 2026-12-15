using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace WinUI.Avalonia.Controls;

public enum WrapPanelItemsStretch { None, Last }

/// <summary>Wraps visible children, with separate spacing within and between lines.</summary>
public class WrapPanel : global::Avalonia.Controls.WrapPanel
{
    public static readonly StyledProperty<Thickness> PaddingProperty =
        AvaloniaProperty.Register<WrapPanel, Thickness>(nameof(Padding));
    public static readonly StyledProperty<WrapPanelItemsStretch> ItemsStretchProperty =
        AvaloniaProperty.Register<WrapPanel, WrapPanelItemsStretch>(nameof(ItemsStretch));

    static WrapPanel() => AffectsMeasure<WrapPanel>(PaddingProperty, ItemsStretchProperty);

    public Thickness Padding
    {
        get => GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    public WrapPanelItemsStretch ItemsStretch
    {
        get => GetValue(ItemsStretchProperty);
        set => SetValue(ItemsStretchProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var space = availableSize.Deflate(Padding);
        var constraint = new Size(double.IsNaN(ItemWidth) ? space.Width : ItemWidth,
            double.IsNaN(ItemHeight) ? space.Height : ItemHeight);
        foreach (var child in Children) child.Measure(constraint);
        return LayoutLines(space, false).Inflate(Padding);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        LayoutLines(finalSize.Deflate(Padding), true);
        return finalSize;
    }

    private Size LayoutLines(Size space, bool arrange)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        var limit = horizontal ? space.Width : space.Height;
        double lineLength = 0, thickness = 0, longest = 0, offset = 0;
        var first = -1;
        var last = -1;

        Size Cell(Control child)
        {
            var width = double.IsNaN(ItemWidth) ? child.DesiredSize.Width : ItemWidth;
            var height = double.IsNaN(ItemHeight) ? child.DesiredSize.Height : ItemHeight;
            return horizontal ? new Size(width, height) : new Size(height, width);
        }

        void FinishLine(bool final)
        {
            if (first < 0) return;
            var stretch = final && ItemsStretch == WrapPanelItemsStretch.Last && double.IsFinite(limit);
            if (arrange)
            {
                var pos = 0d;
                for (var i = first; i <= last; i++)
                {
                    var child = Children[i];
                    if (!child.IsVisible) continue;
                    var length = i == last && stretch ? Math.Max(0, limit - pos) : Cell(child).Width;
                    var bounds = horizontal
                        ? new Rect(Padding.Left + pos, Padding.Top + offset, length, thickness)
                        : new Rect(Padding.Left + offset, Padding.Top + pos, thickness, length);
                    child.Arrange(bounds);
                    pos += length + ItemSpacing;
                }
            }
            longest = Math.Max(longest, stretch ? limit : lineLength);
            offset += thickness + (final ? 0 : LineSpacing);
            thickness = lineLength = 0;
            first = -1;
        }

        for (var i = 0; i < Children.Count; i++)
        {
            var child = Children[i];
            if (!child.IsVisible) continue;
            var cell = Cell(child);
            if (first >= 0 && lineLength + ItemSpacing + cell.Width > limit) FinishLine(false);
            if (first < 0) first = i;
            else lineLength += ItemSpacing;
            last = i;
            lineLength += cell.Width;
            thickness = Math.Max(thickness, cell.Height);
        }
        FinishLine(true);
        return horizontal ? new Size(longest, offset) : new Size(offset, longest);
    }
}
