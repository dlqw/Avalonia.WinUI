using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace WinUI.Avalonia.Controls;

public enum ItemsUpdatingScrollMode
{
    KeepItemsInView,
    KeepScrollOffset,
    KeepLastItemInView
}

public enum GroupHeaderPlacement { Top, Left }
public enum PanelScrollingDirection { None, Forward, Backward }

public class ItemsStackPanel : VirtualizingItemsPanel
{
    public static readonly StyledProperty<ItemsUpdatingScrollMode> ItemsUpdatingScrollModeProperty =
        AvaloniaProperty.Register<ItemsStackPanel, ItemsUpdatingScrollMode>(nameof(ItemsUpdatingScrollMode));

    public ItemsUpdatingScrollMode ItemsUpdatingScrollMode
    {
        get => GetValue(ItemsUpdatingScrollModeProperty);
        set => SetValue(ItemsUpdatingScrollModeProperty, value);
    }
}

public class ItemsWrapGrid : VirtualizingItemsPanel
{
    public static readonly StyledProperty<int> MaximumRowsOrColumnsProperty =
        AvaloniaProperty.Register<ItemsWrapGrid, int>(nameof(MaximumRowsOrColumns), -1);

    public static readonly StyledProperty<double> ItemWidthProperty = WrapPanel.ItemWidthProperty.AddOwner<ItemsWrapGrid>();
    public static readonly StyledProperty<double> ItemHeightProperty = WrapPanel.ItemHeightProperty.AddOwner<ItemsWrapGrid>();

    public int MaximumRowsOrColumns
    {
        get => GetValue(MaximumRowsOrColumnsProperty);
        set => SetValue(MaximumRowsOrColumnsProperty, value);
    }

    public double ItemWidth
    {
        get => GetValue(ItemWidthProperty);
        set => SetValue(ItemWidthProperty, value);
    }

    public double ItemHeight
    {
        get => GetValue(ItemHeightProperty);
        set => SetValue(ItemHeightProperty, value);
    }

    static ItemsWrapGrid() => AffectsMeasure<ItemsWrapGrid>(MaximumRowsOrColumnsProperty, ItemWidthProperty, ItemHeightProperty);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemWidthProperty || change.Property == ItemHeightProperty ||
            change.Property == MaximumRowsOrColumnsProperty) ResetLayout();
    }
}

/// <summary>
/// Non virtualizing grouped grid panel. Group header containers span the full
/// row while their items wrap into tile lines, which reproduces the grouped
/// GridView surface used by SemanticZoom.
/// </summary>
public class GroupedWrapPanel : Panel
{
    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : double.PositiveInfinity;
        var x = 0.0;
        var y = 0.0;
        var lineHeight = 0.0;
        var maxWidth = 0.0;

        foreach (var child in Children)
        {
            if (child is GroupItem)
            {
                if (x > 0)
                {
                    y += lineHeight;
                    x = 0;
                    lineHeight = 0;
                }
                child.Measure(new Size(width, double.PositiveInfinity));
                y += child.DesiredSize.Height;
                maxWidth = Math.Max(maxWidth, child.DesiredSize.Width);
                continue;
            }

            child.Measure(new Size(width, double.PositiveInfinity));
            var childWidth = child.DesiredSize.Width;
            var childHeight = child.DesiredSize.Height;
            if (x > 0 && double.IsFinite(width) && x + childWidth > width)
            {
                y += lineHeight;
                x = 0;
                lineHeight = 0;
            }
            x += childWidth;
            lineHeight = Math.Max(lineHeight, childHeight);
            maxWidth = Math.Max(maxWidth, x);
        }

        return new Size(
            double.IsFinite(availableSize.Width) ? availableSize.Width : maxWidth,
            y + lineHeight);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var width = double.IsFinite(finalSize.Width) ? finalSize.Width : double.PositiveInfinity;
        var x = 0.0;
        var y = 0.0;
        var lineHeight = 0.0;

        foreach (var child in Children)
        {
            if (child is GroupItem)
            {
                if (x > 0)
                {
                    y += lineHeight;
                    x = 0;
                    lineHeight = 0;
                }
                child.Arrange(new Rect(0, y, finalSize.Width, child.DesiredSize.Height));
                y += child.DesiredSize.Height;
                continue;
            }

            var childWidth = child.DesiredSize.Width;
            var childHeight = child.DesiredSize.Height;
            if (x > 0 && double.IsFinite(width) && x + childWidth > width)
            {
                y += lineHeight;
                x = 0;
                lineHeight = 0;
            }
            child.Arrange(new Rect(x, y, childWidth, childHeight));
            x += childWidth;
            lineHeight = Math.Max(lineHeight, childHeight);
        }

        return finalSize;
    }
}
