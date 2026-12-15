using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace WinUI.Avalonia.Controls;

public abstract class Layout
{
    internal event EventHandler? Invalidated;

    protected void InvalidateLayout() => Invalidated?.Invoke(this, EventArgs.Empty);

    public abstract Size Measure(Size availableSize, IReadOnlyList<Control> children);

    public abstract void Arrange(Size finalSize, IReadOnlyList<Control> children);
}

public class StackLayout : Layout
{
    private bool _virtualization = true;
    public bool IsVirtualizationEnabled
    {
        get => _virtualization;
        set { if (_virtualization != value) { _virtualization = value; InvalidateLayout(); } }
    }

    private Orientation _orientation = Orientation.Vertical;
    private double _spacing;

    public Orientation Orientation
    {
        get => _orientation;
        set
        {
            if (_orientation == value)
                return;
            _orientation = value;
            InvalidateLayout();
        }
    }

    public double Spacing
    {
        get => _spacing;
        set
        {
            if (Math.Abs(_spacing - value) < 0.0001)
                return;
            _spacing = value;
            InvalidateLayout();
        }
    }

    public override Size Measure(Size availableSize, IReadOnlyList<Control> children)
    {
        var width = 0.0;
        var height = 0.0;
        foreach (var child in children)
        {
            var constraint = Orientation == Orientation.Vertical
                ? new Size(availableSize.Width, double.PositiveInfinity)
                : new Size(double.PositiveInfinity, availableSize.Height);
            child.Measure(constraint);
            if (Orientation == Orientation.Vertical)
            {
                width = Math.Max(width, child.DesiredSize.Width);
                height += child.DesiredSize.Height;
            }
            else
            {
                width += child.DesiredSize.Width;
                height = Math.Max(height, child.DesiredSize.Height);
            }
        }
        var count = Math.Max(0, children.Count - 1);
        return Orientation == Orientation.Vertical
            ? new Size(width, height + count * Spacing)
            : new Size(width + count * Spacing, height);
    }

    public override void Arrange(Size finalSize, IReadOnlyList<Control> children)
    {
        var offset = 0.0;
        foreach (var child in children)
        {
            var size = child.DesiredSize;
            if (Orientation == Orientation.Vertical)
            {
                child.Arrange(new Rect(0, offset, finalSize.Width, size.Height));
                offset += size.Height + Spacing;
            }
            else
            {
                child.Arrange(new Rect(offset, 0, size.Width, finalSize.Height));
                offset += size.Width + Spacing;
            }
        }
    }
}

public class WrapLayout : Layout
{
    private double _itemWidth;
    private double _itemHeight;
    private double _horizontalSpacing = 8;
    private double _verticalSpacing = 8;

    public double ItemWidth
    {
        get => _itemWidth;
        set { if (Math.Abs(_itemWidth - value) > 0.0001) { _itemWidth = value; InvalidateLayout(); } }
    }

    public double ItemHeight
    {
        get => _itemHeight;
        set { if (Math.Abs(_itemHeight - value) > 0.0001) { _itemHeight = value; InvalidateLayout(); } }
    }

    public double HorizontalSpacing
    {
        get => _horizontalSpacing;
        set { if (Math.Abs(_horizontalSpacing - value) > 0.0001) { _horizontalSpacing = value; InvalidateLayout(); } }
    }

    public double VerticalSpacing
    {
        get => _verticalSpacing;
        set { if (Math.Abs(_verticalSpacing - value) > 0.0001) { _verticalSpacing = value; InvalidateLayout(); } }
    }

    public override Size Measure(Size availableSize, IReadOnlyList<Control> children)
    {
        var width = 0.0;
        var height = 0.0;
        var rowWidth = 0.0;
        var rowHeight = 0.0;
        var maxWidth = double.IsFinite(availableSize.Width) ? availableSize.Width : double.PositiveInfinity;
        foreach (var child in children)
        {
            var itemWidth = ItemWidth > 0 ? ItemWidth : availableSize.Width;
            var itemHeight = ItemHeight > 0 ? ItemHeight : double.PositiveInfinity;
            child.Measure(new Size(itemWidth, itemHeight));
            var w = ItemWidth > 0 ? ItemWidth : child.DesiredSize.Width;
            var h = ItemHeight > 0 ? ItemHeight : child.DesiredSize.Height;
            if (rowWidth > 0 && double.IsFinite(maxWidth) && rowWidth + HorizontalSpacing + w > maxWidth)
            {
                width = Math.Max(width, rowWidth);
                height += rowHeight + VerticalSpacing;
                rowWidth = 0;
                rowHeight = 0;
            }
            if (rowWidth > 0)
                rowWidth += HorizontalSpacing;
            rowWidth += w;
            rowHeight = Math.Max(rowHeight, h);
        }
        width = Math.Max(width, rowWidth);
        height += rowHeight;
        return new Size(width, height);
    }

    public override void Arrange(Size finalSize, IReadOnlyList<Control> children)
    {
        var x = 0.0;
        var y = 0.0;
        var rowHeight = 0.0;
        var maxWidth = finalSize.Width;
        foreach (var child in children)
        {
            var w = ItemWidth > 0 ? ItemWidth : child.DesiredSize.Width;
            var h = ItemHeight > 0 ? ItemHeight : child.DesiredSize.Height;
            if (x > 0 && x + w > maxWidth)
            {
                x = 0;
                y += rowHeight + VerticalSpacing;
                rowHeight = 0;
            }
            child.Arrange(new Rect(x, y, w, h));
            x += w + HorizontalSpacing;
            rowHeight = Math.Max(rowHeight, h);
        }
    }
}

public enum UniformGridLayoutItemsJustification { Start, Center, End, SpaceAround, SpaceBetween, SpaceEvenly }

public enum UniformGridLayoutItemsStretch
{
    None,
    Fill,
    Uniform
}

public class LinedFlowLayout : UniformGridLayout
{
    private double _lineHeight;
    private double _lineSpacing = 8;
    private double _minItemSpacing = 8;

    public double LineHeight
    {
        get => _lineHeight;
        set
        {
            if (Math.Abs(_lineHeight - value) < 0.0001)
                return;
            _lineHeight = Math.Max(0, value);
            InvalidateLayout();
        }
    }

    public double LineSpacing
    {
        get => _lineSpacing;
        set
        {
            if (Math.Abs(_lineSpacing - value) < 0.0001)
                return;
            _lineSpacing = Math.Max(0, value);
            InvalidateLayout();
        }
    }

    public double MinItemSpacing
    {
        get => _minItemSpacing;
        set
        {
            if (Math.Abs(_minItemSpacing - value) < 0.0001)
                return;
            _minItemSpacing = Math.Max(0, value);
            InvalidateLayout();
        }
    }

    public override Size Measure(Size availableSize, IReadOnlyList<Control> children)
    {
        if (children.Count == 0)
            return default;

        var lineHeight = LineHeight > 0 ? LineHeight : 200;
        foreach (var child in children)
            child.Measure(new Size(double.PositiveInfinity, lineHeight));

        var lines = BuildLines(availableSize.Width, children, out var totalWidth);
        var height = lines.Count * lineHeight + Math.Max(0, lines.Count - 1) * LineSpacing;
        return new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : totalWidth, height);
    }

    public override void Arrange(Size finalSize, IReadOnlyList<Control> children)
    {
        if (children.Count == 0)
            return;

        var lineHeight = LineHeight > 0 ? LineHeight : 200;
        var lines = BuildLines(finalSize.Width, children, out _);
        var y = 0.0;
        foreach (var line in lines)
        {
            var widths = GetLineWidths(line, finalSize.Width, children);
            var x = 0.0;
            for (var i = 0; i < line.Count; i++)
            {
                var index = line[i];
                var width = widths[i];
                children[index].Measure(new Size(width, lineHeight));
                children[index].Arrange(new Rect(x, y, width, lineHeight));
                x += width + MinItemSpacing;
            }
            y += lineHeight + LineSpacing;
        }
    }

    private List<List<int>> BuildLines(double width, IReadOnlyList<Control> children, out double totalWidth)
    {
        var lines = new List<List<int>>();
        var current = new List<int>();
        var x = 0.0;
        totalWidth = 0;
        for (var i = 0; i < children.Count; i++)
        {
            var childWidth = Math.Max(1, children[i].DesiredSize.Width);
            if (current.Count > 0 && double.IsFinite(width) && x + childWidth > width)
            {
                lines.Add(current);
                current = new List<int>();
                x = 0;
            }
            current.Add(i);
            x += childWidth + MinItemSpacing;
            totalWidth = Math.Max(totalWidth, x - MinItemSpacing);
        }
        if (current.Count > 0)
            lines.Add(current);
        return lines;
    }

    private double[] GetLineWidths(List<int> line, double availableWidth, IReadOnlyList<Control> children)
    {
        var widths = new double[line.Count];
        var natural = 0.0;
        for (var i = 0; i < line.Count; i++)
        {
            widths[i] = Math.Max(1, children[line[i]].DesiredSize.Width);
            natural += widths[i];
        }

        if (line.Count == 0 || !double.IsFinite(availableWidth) || availableWidth <= 0)
            return widths;

        var spacing = Math.Max(0, line.Count - 1) * MinItemSpacing;
        var target = Math.Max(0, availableWidth - spacing);
        if (ItemsStretch == UniformGridLayoutItemsStretch.None || natural <= 0)
            return widths;

        var scale = target / natural;
        for (var i = 0; i < widths.Length; i++)
            widths[i] *= scale;
        return widths;
    }

}

public class UniformGridLayout : Layout
{
    private double _minItemWidth;
    private double _minItemHeight;
    private double _horizontalSpacing;
    private double _verticalSpacing;
    private int _maximumRowsOrColumns = -1;

    public double MinRowSpacing
    {
        get => VerticalSpacing;
        set => VerticalSpacing = value;
    }

    public double MinColumnSpacing
    {
        get => HorizontalSpacing;
        set => HorizontalSpacing = value;
    }

    private UniformGridLayoutItemsStretch _stretch;
    private UniformGridLayoutItemsJustification _justification;
    private Orientation _orientation = Orientation.Horizontal;

    public UniformGridLayoutItemsStretch ItemsStretch
    {
        get => _stretch;
        set { if (_stretch != value) { _stretch = value; InvalidateLayout(); } }
    }

    public UniformGridLayoutItemsJustification ItemsJustification
    {
        get => _justification;
        set { if (_justification != value) { _justification = value; InvalidateLayout(); } }
    }

    public Orientation Orientation
    {
        get => _orientation;
        set { if (_orientation != value) { _orientation = value; InvalidateLayout(); } }
    }

    public double MinItemWidth
    {
        get => _minItemWidth;
        set { if (Math.Abs(_minItemWidth - value) > 0.0001) { _minItemWidth = value; InvalidateLayout(); } }
    }

    public double MinItemHeight
    {
        get => _minItemHeight;
        set { if (Math.Abs(_minItemHeight - value) > 0.0001) { _minItemHeight = value; InvalidateLayout(); } }
    }

    public double HorizontalSpacing
    {
        get => _horizontalSpacing;
        set { if (Math.Abs(_horizontalSpacing - value) > 0.0001) { _horizontalSpacing = value; InvalidateLayout(); } }
    }

    public double VerticalSpacing
    {
        get => _verticalSpacing;
        set { if (Math.Abs(_verticalSpacing - value) > 0.0001) { _verticalSpacing = value; InvalidateLayout(); } }
    }

    public int MaximumRowsOrColumns
    {
        get => _maximumRowsOrColumns;
        set { if (_maximumRowsOrColumns != value) { _maximumRowsOrColumns = value; InvalidateLayout(); } }
    }

    internal bool UsesNaturalSize => !(MinItemWidth > 0 && MinItemHeight > 0);

    internal Size MeasureFirst(Control first, Size available)
    {
        first.Measure(new Size(MinItemWidth > 0 ? MinItemWidth : available.Width,
                               MinItemHeight > 0 ? MinItemHeight : available.Height));
        return first.DesiredSize;
    }

    internal readonly record struct Metrics(int Slots, int Count, double Length, double Depth,
        double Gap, double RowGap, double Available, double Required, double Cross,
        UniformGridLayoutItemsJustification Justification)
    {
        public Rect Cell(int index, bool horizontal)
        {
            int column = index % Slots;
            int occupied = Math.Min(Slots, Count - index + column);
            double extra = Math.Max(0, Available - occupied * Length - (occupied - 1) * Gap);
            // Justify each line independently, including the last partially filled line.
            double offset = Justification switch
            {
                UniformGridLayoutItemsJustification.Center => extra / 2,
                UniformGridLayoutItemsJustification.End => extra,
                UniformGridLayoutItemsJustification.SpaceAround => (column + .5) * extra / occupied,
                UniformGridLayoutItemsJustification.SpaceBetween when occupied > 1 => column * extra / (occupied - 1),
                UniformGridLayoutItemsJustification.SpaceEvenly => (column + 1d) * extra / (occupied + 1d),
                _ => 0
            };
            double x = offset + column * (Length + Gap);
            double y = index / Slots * (Depth + RowGap);
            return horizontal ? new Rect(x, y, Length, Depth) : new Rect(y, x, Depth, Length);
        }
    }

    internal Metrics Calculate(Size size, int count, Size natural)
    {
        if (count == 0) return default;
        var horizontal = Orientation == Orientation.Horizontal;
        var available = horizontal ? size.Width : size.Height;
        double width = MinItemWidth > 0 ? MinItemWidth : natural.Width;
        double height = MinItemHeight > 0 ? MinItemHeight : natural.Height;
        var length = Math.Max(1, horizontal ? width : height);
        var depth = Math.Max(1, horizontal ? height : width);
        var gap = Math.Max(0, horizontal ? HorizontalSpacing : VerticalSpacing);
        var rowGap = Math.Max(0, horizontal ? VerticalSpacing : HorizontalSpacing);
        // Stretch uses the number of cells that fit, even if the data contains fewer items.
        var slots = double.IsFinite(available)
            ? (int)Math.Clamp(Math.Floor((available + gap) / (length + gap)), 1, int.MaxValue) : count;
        if (MaximumRowsOrColumns >= 0) slots = Math.Min(slots, Math.Max(1, MaximumRowsOrColumns));
        if (double.IsFinite(available) && ItemsStretch != UniformGridLayoutItemsStretch.None)
        {
            var filled = Math.Max(length, (available - gap * (slots - 1)) / slots);
            if (ItemsStretch == UniformGridLayoutItemsStretch.Uniform) depth *= filled / length;
            length = filled;
        }
        var rows = (count - 1) / slots + 1;
        var occupied = Math.Min(slots, count);
        var required = length * occupied + gap * (occupied - 1);
        if (!double.IsFinite(available)) available = required;
        return new(slots, count, length, depth, gap, rowGap, available, required,
            rows * depth + (rows - 1) * rowGap, ItemsJustification);
    }

    // A single layout instance can be shared by several independent LayoutPanels.
    private sealed class NaturalSize { public Size Value; }
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, NaturalSize> _firstSizes = new();

    public override Size Measure(Size availableSize, IReadOnlyList<Control> children)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        Size natural = default;
        if (UsesNaturalSize && children.Count > 0)
        {
            natural = MeasureFirst(children[0], availableSize);
            _firstSizes.GetOrCreateValue(children[0]).Value = natural;
        }
        var metrics = Calculate(availableSize, children.Count, natural);
        var cell = horizontal ? new Size(metrics.Length, metrics.Depth) : new Size(metrics.Depth, metrics.Length);
        foreach (var child in children) child.Measure(cell);
        return horizontal ? new Size(metrics.Required, metrics.Cross) : new Size(metrics.Cross, metrics.Required);
    }

    public override void Arrange(Size finalSize, IReadOnlyList<Control> children)
    {
        var natural = children.Count > 0 && _firstSizes.TryGetValue(children[0], out var first) ? first.Value : default;
        var m = Calculate(finalSize, children.Count, natural);
        for (var i = 0; i < children.Count; i++)
            children[i].Arrange(m.Cell(i, Orientation == Orientation.Horizontal));
    }
}
