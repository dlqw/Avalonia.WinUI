using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Metadata;

namespace WinUI.Avalonia.Controls;

/// <summary>Hosts ordinary children in a replaceable layout inside a themed border.</summary>
public sealed class LayoutPanel : Border
{
    private readonly RepeaterPanel _panel = new();
    public LayoutPanel() => Child = _panel;

    public static readonly StyledProperty<Layout?> LayoutProperty =
        RepeaterPanel.LayoutProperty.AddOwner<LayoutPanel>();
    public Layout? Layout { get => GetValue(LayoutProperty); set => SetValue(LayoutProperty, value); }

    [Content]
    public global::Avalonia.Controls.Controls Children => _panel.Children;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == LayoutProperty) _panel.Layout = Layout;
    }
}

public class WrapGrid : Panel
{
    public static readonly StyledProperty<double> ItemWidthProperty =
        AvaloniaProperty.Register<WrapGrid, double>(nameof(ItemWidth), double.NaN);
    public double ItemWidth { get => GetValue(ItemWidthProperty); set => SetValue(ItemWidthProperty, value); }

    public static readonly StyledProperty<double> ItemHeightProperty =
        AvaloniaProperty.Register<WrapGrid, double>(nameof(ItemHeight), double.NaN);
    public double ItemHeight { get => GetValue(ItemHeightProperty); set => SetValue(ItemHeightProperty, value); }

    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<WrapGrid, Orientation>(nameof(Orientation), Orientation.Vertical);
    public Orientation Orientation { get => GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }

    public static readonly StyledProperty<HorizontalAlignment> HorizontalChildrenAlignmentProperty =
        AvaloniaProperty.Register<WrapGrid, HorizontalAlignment>(nameof(HorizontalChildrenAlignment), HorizontalAlignment.Left);
    public HorizontalAlignment HorizontalChildrenAlignment { get => GetValue(HorizontalChildrenAlignmentProperty); set => SetValue(HorizontalChildrenAlignmentProperty, value); }

    public static readonly StyledProperty<VerticalAlignment> VerticalChildrenAlignmentProperty =
        AvaloniaProperty.Register<WrapGrid, VerticalAlignment>(nameof(VerticalChildrenAlignment), VerticalAlignment.Top);
    public VerticalAlignment VerticalChildrenAlignment { get => GetValue(VerticalChildrenAlignmentProperty); set => SetValue(VerticalChildrenAlignmentProperty, value); }

    public static readonly StyledProperty<int> MaximumRowsOrColumnsProperty =
        AvaloniaProperty.Register<WrapGrid, int>(nameof(MaximumRowsOrColumns), -1);
    public int MaximumRowsOrColumns { get => GetValue(MaximumRowsOrColumnsProperty); set => SetValue(MaximumRowsOrColumnsProperty, value); }

    private Size _cell;

    static WrapGrid()
    {
        AffectsMeasure<WrapGrid>(ItemWidthProperty, ItemHeightProperty, MaximumRowsOrColumnsProperty, OrientationProperty);
        AffectsArrange<WrapGrid>(HorizontalChildrenAlignmentProperty, VerticalChildrenAlignmentProperty);
    }

    private (int Columns, int Rows) GridSize(Size size, int count)
    {
        if (count == 0) return default;
        var horizontal = Orientation == Orientation.Horizontal;
        var span = horizontal ? size.Width : size.Height;
        var unit = horizontal ? _cell.Width : _cell.Height;
        var slots = double.IsFinite(span) && unit > 0 ? Math.Max(1, (int)Math.Min(count, Math.Floor(span / unit))) : count;
        if (MaximumRowsOrColumns > 0) slots = Math.Min(MaximumRowsOrColumns, slots);
        var lines = (count - 1) / slots + 1;
        return horizontal ? (slots, lines) : (lines, slots);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var children = Children.Where(child => child.IsVisible).ToArray();
        if (children.Length == 0) return default;
        children[0].Measure(availableSize);
        _cell = new Size(double.IsFinite(ItemWidth) ? Math.Max(0, ItemWidth) : children[0].DesiredSize.Width,
            double.IsFinite(ItemHeight) ? Math.Max(0, ItemHeight) : children[0].DesiredSize.Height);
        foreach (var child in children) child.Measure(_cell);
        var (cols, rows) = GridSize(availableSize, children.Length);
        return new Size(cols * _cell.Width, rows * _cell.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var children = Children.Where(child => child.IsVisible).ToArray();
        if (children.Length == 0) return finalSize;
        var (cols, rows) = GridSize(finalSize, children.Length);
        var surplusX = Math.Max(0, finalSize.Width - _cell.Width * cols);
        var surplusY = Math.Max(0, finalSize.Height - _cell.Height * rows);
        var x = HorizontalChildrenAlignment switch
        {
            HorizontalAlignment.Center => surplusX / 2, HorizontalAlignment.Right => surplusX, _ => 0
        };
        var y = VerticalChildrenAlignment switch
        {
            VerticalAlignment.Center => surplusY / 2, VerticalAlignment.Bottom => surplusY, _ => 0
        };
        var cellWidth = _cell.Width + (HorizontalChildrenAlignment == HorizontalAlignment.Stretch ? surplusX / cols : 0);
        var cellHeight = _cell.Height + (VerticalChildrenAlignment == VerticalAlignment.Stretch ? surplusY / rows : 0);
        for (var i = 0; i < children.Length; i++)
        {
            var col = Orientation == Orientation.Horizontal ? i % cols : i / rows;
            var row = Orientation == Orientation.Horizontal ? i / cols : i % rows;
            children[i].Arrange(new Rect(x + col * cellWidth, y + row * cellHeight, cellWidth, cellHeight));
        }
        return finalSize;
    }
}
