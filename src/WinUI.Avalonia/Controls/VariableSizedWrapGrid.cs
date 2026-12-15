using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using System;
using System.Collections.Generic;

namespace WinUI.Avalonia.Controls;

/// <summary>
/// A wrapping grid whose children can occupy multiple rows and columns through
/// the WinUI VariableSizedWrapGrid.RowSpan and ColumnSpan attached properties.
/// </summary>
public class VariableSizedWrapGrid : Panel
{
    public static readonly StyledProperty<double> ItemWidthProperty =
        AvaloniaProperty.Register<VariableSizedWrapGrid, double>(nameof(ItemWidth), double.NaN, validate: v => double.IsNaN(v) || double.IsFinite(v) && v >= 0);

    public static readonly StyledProperty<double> ItemHeightProperty =
        AvaloniaProperty.Register<VariableSizedWrapGrid, double>(nameof(ItemHeight), double.NaN, validate: v => double.IsNaN(v) || double.IsFinite(v) && v >= 0);

    public static readonly StyledProperty<int> MaximumRowsOrColumnsProperty =
        AvaloniaProperty.Register<VariableSizedWrapGrid, int>(nameof(MaximumRowsOrColumns), -1);

    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<VariableSizedWrapGrid, Orientation>(nameof(Orientation), Orientation.Vertical);

    public static readonly AttachedProperty<int> RowSpanProperty =
        AvaloniaProperty.RegisterAttached<VariableSizedWrapGrid, Control, int>("RowSpan", 1);

    public static readonly AttachedProperty<int> ColumnSpanProperty =
        AvaloniaProperty.RegisterAttached<VariableSizedWrapGrid, Control, int>("ColumnSpan", 1);

    public static readonly StyledProperty<HorizontalAlignment> HorizontalChildrenAlignmentProperty =
        AvaloniaProperty.Register<VariableSizedWrapGrid, HorizontalAlignment>(nameof(HorizontalChildrenAlignment), HorizontalAlignment.Left);
    public static readonly StyledProperty<VerticalAlignment> VerticalChildrenAlignmentProperty =
        AvaloniaProperty.Register<VariableSizedWrapGrid, VerticalAlignment>(nameof(VerticalChildrenAlignment), VerticalAlignment.Top);

    private readonly List<Tile> _tiles = new();
    private Size _unit;
    private Size _extent;

    public HorizontalAlignment HorizontalChildrenAlignment
    {
        get => GetValue(HorizontalChildrenAlignmentProperty);
        set => SetValue(HorizontalChildrenAlignmentProperty, value);
    }

    public VerticalAlignment VerticalChildrenAlignment
    {
        get => GetValue(VerticalChildrenAlignmentProperty);
        set => SetValue(VerticalChildrenAlignmentProperty, value);
    }

    static VariableSizedWrapGrid()
    {
        AffectsMeasure<VariableSizedWrapGrid>(ItemWidthProperty, ItemHeightProperty,
            MaximumRowsOrColumnsProperty, OrientationProperty, HorizontalChildrenAlignmentProperty, VerticalChildrenAlignmentProperty);
        AffectsParentMeasure<VariableSizedWrapGrid>(RowSpanProperty, ColumnSpanProperty);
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

    public int MaximumRowsOrColumns
    {
        get => GetValue(MaximumRowsOrColumnsProperty);
        set => SetValue(MaximumRowsOrColumnsProperty, value);
    }

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public static int GetRowSpan(Control control) => control.GetValue(RowSpanProperty);

    public static void SetRowSpan(Control control, int value) => control.SetValue(RowSpanProperty, value);

    public static int GetColumnSpan(Control control) => control.GetValue(ColumnSpanProperty);

    public static void SetColumnSpan(Control control, int value) => control.SetValue(ColumnSpanProperty, value);

    protected override Size MeasureOverride(Size availableSize)
    {
        _tiles.Clear();
        _extent = default;
        if (Children.Count == 0) return default;

        var first = Children[0];
        first.Measure(new Size(double.IsNaN(ItemWidth) ? availableSize.Width : ItemWidth * Math.Max(1, GetColumnSpan(first)),
            double.IsNaN(ItemHeight) ? availableSize.Height : ItemHeight * Math.Max(1, GetRowSpan(first))));
        _unit = new Size(double.IsNaN(ItemWidth) ? first.DesiredSize.Width : ItemWidth,
            double.IsNaN(ItemHeight) ? first.DesiredSize.Height : ItemHeight);
        var horizontal = Orientation == Orientation.Horizontal;
        var limit = Capacity(horizontal ? availableSize.Width : availableSize.Height,
            horizontal ? _unit.Width : _unit.Height);
        if (MaximumRowsOrColumns > 0) limit = Math.Min(limit, MaximumRowsOrColumns);
        var lines = Capacity(horizontal ? availableSize.Height : availableSize.Width,
            horizontal ? _unit.Height : _unit.Width);
        var active = new List<Tile>();
        long cursor = 0, line = 0, used = 0, depth = 0;

        // Scan in reading order. Keep only rectangles that intersect this line.
        // A large span costs one rectangle, independent of how many cells it covers.
        foreach (var child in Children)
        {
            var columns = Math.Max(1, GetColumnSpan(child));
            var rows = Math.Max(1, GetRowSpan(child));
            var length = Math.Min(horizontal ? columns : rows, limit);
            var height = Math.Min(horizontal ? rows : columns, lines);
            if (child != first) child.Measure(new Size(_unit.Width * columns, _unit.Height * rows));

            var startedAtLine = line;
            while (line + height <= lines)
            {
                if (cursor + length > limit)
                {
                    if (line != startedAtLine && active.Count != 0)
                        line = active.Min(tile => tile.Line + tile.Height);
                    else line++;
                    cursor = 0;
                    active.RemoveAll(tile => tile.Line + tile.Height <= line);
                    continue;
                }
                long next = cursor;
                foreach (var other in active)
                    if (other.Start < cursor + length && other.Start + other.Length > cursor)
                        next = Math.Max(next, other.Start + other.Length);
                if (next == cursor) break;
                cursor = next;
            }

            if (line + height > lines) break;
            var tile = new Tile(cursor, line, length, height, horizontal ? columns : rows);
            _tiles.Add(tile);
            if (height > 1) active.Add(tile);
            cursor += length;
            used = Math.Max(used, cursor);
            depth = Math.Max(depth, line + height);
        }

        _extent = horizontal ? new Size(used, depth) : new Size(depth, used);
        return new Size(_extent.Width * _unit.Width, _extent.Height * _unit.Height);
    }

    private static long Capacity(double available, double unit) =>
        unit == 0 || !double.IsFinite(available) ? long.MaxValue / 2 :
            (long)Math.Clamp(Math.Floor(available / unit + 1e-9), 1, long.MaxValue / 2);

    protected override Size ArrangeOverride(Size finalSize)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        var extraX = Math.Max(0, finalSize.Width - _extent.Width * _unit.Width);
        var extraY = Math.Max(0, finalSize.Height - _extent.Height * _unit.Height);
        var left = HorizontalChildrenAlignment switch
        {
            HorizontalAlignment.Center => extraX / 2,
            HorizontalAlignment.Right => extraX,
            _ => 0
        };
        var top = VerticalChildrenAlignment switch
        {
            VerticalAlignment.Center => extraY / 2,
            VerticalAlignment.Bottom => extraY,
            _ => 0
        };
        var gapX = HorizontalChildrenAlignment == HorizontalAlignment.Stretch ? extraX / (_extent.Width + 1) : 0;
        var gapY = VerticalChildrenAlignment == VerticalAlignment.Stretch ? extraY / (_extent.Height + 1) : 0;

        for (var i = 0; i < Children.Count; i++)
        {
            if (i >= _tiles.Count)
            {
                Children[i].Arrange(default);
                continue;
            }

            var tile = _tiles[i];
            var column = horizontal ? tile.Start : tile.Line;
            var row = horizontal ? tile.Line : tile.Start;
            var width = (horizontal ? tile.Length : tile.Height) * _unit.Width;
            var height = (horizontal ? tile.Height : tile.Length) * _unit.Height;
            if (tile.Requested > tile.Length)
            {
                if (horizontal) width = Math.Min(tile.Requested * _unit.Width, finalSize.Width);
                else height = Math.Min(tile.Requested * _unit.Height, finalSize.Height);
            }
            Children[i].Arrange(new Rect(left + column * _unit.Width + (column + 1) * gapX,
                top + row * _unit.Height + (row + 1) * gapY, width, height));
        }

        return finalSize;
    }

    private readonly record struct Tile(long Start, long Line, long Length, long Height, int Requested);
}
