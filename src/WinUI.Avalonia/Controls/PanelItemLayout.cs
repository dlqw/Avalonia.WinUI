using Avalonia;

namespace WinUI.Avalonia.Controls;

/// <summary>
/// Stores positions along the scrolling axis. Unmeasured rows use the first row's size.
/// Only deviations need entries in the sparse Fenwick tree.
/// </summary>
internal sealed class PanelItemLayout
{
    private sealed class Section(int header, int end)
    {
        public readonly int Header = header;
        public readonly int End = end;
        public int Start => Header + 1;
        public int Slots;
        public double ItemOrigin, CrossOrigin, Breadth;
        public Rect HeaderBounds;
    }

    private readonly List<Section> _sections = [];
    private readonly Dictionary<int, double> _deltas = [];
    private readonly Dictionary<int, double> _prefix = [];
    private readonly Dictionary<int, Size> _headers = [];
    private Size _defaultHeader = new(80, 40);
    private int _count;
    private bool _stack;
    private double _step, _breadth;
    public bool Vertical { get; private set; }
    public double Length { get; private set; }
    public double Step => _step;
    public bool IsUniform => _sections.Count == 1 && _sections[0].Header < 0 && _deltas.Count == 0;

    public void Reset(int count, IReadOnlyList<int> headers, bool vertical, bool stack)
    {
        _count = count;
        Vertical = vertical;
        _stack = stack;
        _sections.Clear();
        _headers.Clear();
        _deltas.Clear();
        _prefix.Clear();
        _defaultHeader = new(80, 40);
        Length = 0;
        var start = -1;
        foreach (var index in headers)
        {
            if (index != 0) _sections.Add(new Section(start, index));
            start = index;
        }
        _sections.Add(new Section(start, count));
    }

    public void Configure(double availableBreadth, Size itemSize, int limit, Thickness padding, GroupHeaderPlacement placement)
    {
        _step = Math.Max(1, Main(itemSize));
        _breadth = Math.Max(1, Cross(itemSize));
        double cursor = 0;
        bool inline = Vertical == (placement == GroupHeaderPlacement.Top);
        foreach (var section in _sections)
        {
            var pad = section.Header >= 0 ? padding : default;
            var alongStart = Vertical ? pad.Top : pad.Left;
            var alongEnd = Vertical ? pad.Bottom : pad.Right;
            var acrossStart = Vertical ? pad.Left : pad.Top;
            var acrossEnd = Vertical ? pad.Right : pad.Bottom;
            var span = Math.Max(0, availableBreadth - acrossStart - acrossEnd);
            cursor += alongStart;
            double inset = 0;
            var rowOrigin = cursor;
            if (section.Header >= 0)
            {
                var size = _headers.GetValueOrDefault(section.Header, _defaultHeader);
                inset = inline ? 0 : Math.Min(Cross(size), span);
                section.HeaderBounds = RectAt(cursor, acrossStart, Main(size), inline ? span : inset);
                if (inline) rowOrigin += Main(size);
            }
            section.CrossOrigin = acrossStart + inset;
            section.ItemOrigin = rowOrigin;
            section.Breadth = span - inset;
            var count = section.End - section.Start;
            var slots = Math.Clamp(Math.Floor((section.Breadth + 1e-6) / _breadth), 1, Math.Max(1, count));
            section.Slots = _stack ? 1 : Math.Min((int)slots, limit > 0 ? limit : int.MaxValue);
            var length = _stack ? Distance(section.Start, section.End) : Math.Ceiling(count / (double)section.Slots) * _step;
            cursor = rowOrigin + length;
            if (section.Header >= 0 && !inline)
                cursor = Math.Max(cursor, Vertical ? section.HeaderBounds.Bottom : section.HeaderBounds.Right);
            cursor += alongEnd;
        }
        Length = cursor;
    }

    public bool Record(int index, Size desired)
    {
        var section = Find(index);
        if (index == section.Header)
        {
            if (_headers.TryGetValue(index, out var old) && old == desired) return false;
            if (_headers.Count == 0) _defaultHeader = desired;
            _headers[index] = desired;
            return true;
        }
        if (!_stack) return false;
        double delta = Main(desired) - _step;
        double change = delta - _deltas.GetValueOrDefault(index);
        if (Math.Abs(change) < 1e-6) return false;
        if (delta == 0) _deltas.Remove(index);
        else _deltas[index] = delta;
        for (int n = index + 1; n > 0 && n <= _count; n += n & -n)
            _prefix[n] = _prefix.GetValueOrDefault(n) + change;
        return true;
    }

    private double Prefix(int n)
    {
        double delta = 0;
        while (n > 0)
        {
            delta += _prefix.GetValueOrDefault(n);
            n &= n - 1;
        }
        return delta;
    }

    private double Distance(int start, int end) =>
        _step * (end - start) + (_deltas.Count == 0 ? 0 : Prefix(end) - Prefix(start));

    private Section Find(int index)
    {
        int lo = 0, hi = _sections.Count - 1;
        while (lo < hi)
        {
            var mid = lo + (hi - lo) / 2;
            if (index >= _sections[mid].End) lo = mid + 1;
            else hi = mid;
        }
        return _sections[lo];
    }

    public double Main(Size size) => Vertical ? size.Height : size.Width;
    public double Cross(Size size) => Vertical ? size.Width : size.Height;
    public double Start(Rect rect) => Vertical ? rect.Top : rect.Left;
    public double End(Rect rect) => Vertical ? rect.Bottom : rect.Right;
    public Size SizeOf(double along, double across) => Vertical ? new Size(across, along) : new Size(along, across);

    private Rect RectAt(double along, double across, double length, double breadth) =>
        Vertical ? new Rect(across, along, breadth, length) : new Rect(along, across, length, breadth);

    public int SlotsAt(int index) => Find(index).Slots;
    public int HeaderAt(int index) => Find(index).Header;
    public double BreadthAt(int index) => Find(index).Breadth;

    public Rect BoundsAt(int index)
    {
        var group = Find(index);
        if (group.Header == index) return group.HeaderBounds;
        if (_stack)
            return RectAt(group.ItemOrigin + Distance(group.Start, index), group.CrossOrigin,
                _step + _deltas.GetValueOrDefault(index), group.Breadth);
        var row = Math.DivRem(index - group.Start, group.Slots, out var column);
        return RectAt(group.ItemOrigin + row * _step, group.CrossOrigin + column * _breadth, _step, _breadth);
    }

    // A trailing edge on the viewport boundary is excluded. All items on a grid line
    // have the same origin, so the lower bound always lands on the first column.
    public (int First, int End) Range(double start, double end)
    {
        if (end <= start) return (0, 0);
        int low = 0, high = _count;
        while (low < high)
        {
            var mid = low + (high - low) / 2;
            if (End(BoundsAt(mid)) <= start) low = mid + 1;
            else high = mid;
        }
        var first = low;
        high = _count;
        while (low < high)
        {
            var mid = low + (high - low) / 2;
            if (Start(BoundsAt(mid)) < end) low = mid + 1;
            else high = mid;
        }
        return (first, low);
    }
}
