namespace WinUI.Avalonia.Controls;

/// <summary>
/// A sorted set of disjoint, inclusive ranges. Long arithmetic permits a one-item
/// selection at int.MaxValue even when the model has no data source.
/// </summary>
internal sealed class SelectionRanges
{
    private readonly record struct Span(int First, int Last)
    {
        public long Length => (long)Last - First + 1;
    }

    private readonly List<Span> _spans = [];
    public int Count { get; private set; }

    private int LowerBound(long value)
    {
        int lo = 0, hi = _spans.Count;
        while (lo < hi)
        {
            int mid = lo + (hi - lo) / 2;
            if (_spans[mid].Last < value) lo = mid + 1;
            else hi = mid;
        }
        return lo;
    }

    public bool Contains(int index)
    {
        int i = LowerBound(index);
        return i < _spans.Count && _spans[i].First <= index;
    }

    public int At(int position)
    {
        if ((uint)position >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(position));
        foreach (var span in _spans)
        {
            if (position < span.Length) return span.First + position;
            position -= (int)span.Length;
        }
        throw new InvalidOperationException();
    }

    public IEnumerable<int> Indices()
    {
        foreach (var span in _spans)
            for (long i = span.First; i <= span.Last; i++) yield return (int)i;
    }

    public bool Set(int first, int last, bool selected)
    {
        if (first > last) return false;
        int start = LowerBound((long)first - (selected ? 1 : 0));
        int end = start;
        long removed = 0;
        while (end < _spans.Count && _spans[end].First <= (long)last + (selected ? 1 : 0))
            removed += _spans[end++].Length;

        if (selected)
        {
            if (start < end)
            {
                first = Math.Min(first, _spans[start].First);
                last = Math.Max(last, _spans[end - 1].Last);
            }
            var combined = new Span(first, last);
            if (combined.Length == removed) return false;
            Count = checked((int)(Count - removed + combined.Length));
            _spans.RemoveRange(start, end - start);
            _spans.Insert(start, combined);
        }
        else
        {
            if (start == end) return false;
            int left = _spans[start].First, right = _spans[end - 1].Last;
            _spans.RemoveRange(start, end - start);
            Count -= (int)removed;
            if (left < first)
            {
                _spans.Insert(start++, new(left, first - 1));
                Count += first - left;
            }
            if (right > last)
            {
                _spans.Insert(start, new(last + 1, right));
                Count += right - last;
            }
        }
        return true;
    }

    // Move the selected coordinates, leaving new items unselected even when
    // they are inserted inside a selected interval.
    public bool Splice(int start, int removed, int added)
    {
        int cut = start + removed;
        bool changed = removed > 0 && Set(start, cut - 1, false);
        if (removed == added) return changed;
        int next = LowerBound(cut);
        if (next >= _spans.Count) return changed;
        if (_spans[next].First < cut)
        {
            var range = _spans[next];
            _spans[next++] = new(range.First, cut - 1);
            _spans.Insert(next, new(cut, range.Last));
        }
        int delta = added - removed;
        for (int i = next; i < _spans.Count; i++)
        {
            var range = _spans[i];
            _spans[i] = new(range.First + delta, range.Last + delta);
        }
        if (next > 0 && _spans[next - 1].Last + 1 == _spans[next].First)
        {
            _spans[next - 1] = new(_spans[next - 1].First, _spans[next].Last);
            _spans.RemoveAt(next);
        }
        return true;
    }

    public bool Move(int from, int to, int count)
    {
        if (from == to || count == 0) return false;
        var moved = _spans.Where(span => span.First < from + count && span.Last >= from)
            .Select(span => new Span(to + Math.Max(span.First - from, 0),
                to + Math.Min(span.Last - from, count - 1))).ToArray();
        bool affected = _spans.Any(span => span.First < Math.Max(from, to) + count && span.Last >= Math.Min(from, to));
        if (!affected) return false;
        Splice(from, count, 0);
        Splice(to, 0, count);
        foreach (var span in moved) Set(span.First, span.Last, true);
        return true;
    }

    public void Clear()
    {
        Count = 0;
        _spans.Clear();
    }
}
