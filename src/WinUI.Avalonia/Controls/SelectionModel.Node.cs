using System.Collections;
using System.Collections.Specialized;
using Avalonia.Utilities;

namespace WinUI.Avalonia.Controls;

public partial class SelectionModel
{
    private sealed class Node : IWeakEventSubscriber<NotifyCollectionChangedEventArgs>
    {
        private readonly SelectionModel _model;
        private readonly Node? _parent;
        private readonly object? _source;
        private readonly INotifyCollectionChanged? _observable;
        private readonly SortedDictionary<int, Node> _groups = [];
        private readonly SelectionRanges _selected = new();
        private readonly HashSet<int> _leaves = [];
        private IReadOnlyList<object?>? _snapshot;
        private int _index;
        private int _size;
        private bool _detached;

        public Node(SelectionModel model, Node? parent, int index, object? source)
        {
            _model = model;
            _parent = parent;
            _index = index;
            _source = source;
            _size = ReadSize();
            _observable = source as INotifyCollectionChanged;
            if (_observable != null) WeakEvents.CollectionChanged.Subscribe(_observable, this);
        }

        public object? Source => _source;
        public IndexPath Path => _parent == null ? IndexPath.Root : _parent.Path.Append(_index);
        public int Size => _size;
        public int SelectedCount => _selected.Count + _groups.Values.Sum(node => node.SelectedCount);
        public bool HasSelection => _selected.Count > 0 || _groups.Values.Any(node => node.HasSelection);

        private int ReadSize() => _source switch
        {
            null => 0,
            IList list => list.Count,
            IReadOnlyList<object?> items => items.Count,
            IEnumerable items when items is not string => (_snapshot = items.Cast<object?>().ToArray()).Count,
            _ => throw new ArgumentException("Selection sources must be collections.", nameof(Source))
        };

        private object? Item(int index) => _source switch
        {
            IList list => list[index],
            IReadOnlyList<object?> items => items[index],
            _ => _snapshot?[index]
        };

        public bool Valid(int index) => index >= 0 && (_source == null || index < Size);

        public Node? Group(int index, bool realize)
        {
            if (_groups.TryGetValue(index, out var child)) return child;
            if (!realize || !Valid(index) || _source == null || _leaves.Contains(index)) return null;
            object? item = Item(index);
            if (!_model.HasResolver && item is not IEnumerable or string) return null;
            object? source = _model.GetChildren(item, Path.Append(index));
            if (source is null)
            {
                if (_model.HasResolver) _leaves.Add(index);
                return null;
            }
            for (Node? node = this; node != null; node = node._parent)
                if (ReferenceEquals(node.Source, source))
                    throw new InvalidOperationException("A selection group cannot contain its own source.");
            return _groups[index] = new Node(_model, this, index, source);
        }

        public bool? State(int index) => _groups.TryGetValue(index, out var group)
            ? group.State() : _selected.Contains(index);

        // Null describes a mixture of selected and unselected descendants.
        public bool? State()
        {
            int selected = _selected.Count;
            foreach (var (index, child) in _groups)
            {
                var state = child.State();
                if (state == null) return null;
                if (_selected.Contains(index)) selected--;
                if (state.Value) selected++;
            }
            if (selected == 0) return false;
            return selected == Size ? true : null;
        }

        public bool Set(int first, int last, bool select)
        {
            if (!Valid(first) || !Valid(last)) return false;
            return _selected.Set(Math.Min(first, last), Math.Max(first, last), select);
        }

        public bool SetDescendants(IndexPath? start, IndexPath? end, int depth, bool select)
        {
            int first = start?.GetAt(depth) ?? 0;
            int last = end?.GetAt(depth) ?? Size - 1;
            if (_source != null && last >= Size)
            {
                last = Size - 1;
                end = null;
            }
            if (first > last || !Valid(first) || !Valid(last)) return false;
            if (_source == null || _model.IsFlatSource(_source))
                return Set(first, last, select);

            // WinUI resolves siblings in reverse order before visiting each branch
            // in document order. Only retain nodes for groups, never per-leaf frames.
            for (int i = last; i >= first; --i) Group(i, true);
            bool changed = false;
            int flatStart = first;
            foreach (var (i, group) in _groups)
            {
                if (i < first) continue;
                if (i > last) break;
                if (flatStart < i) changed |= Set(flatStart, i - 1, select);
                var lower = i == first && start?.GetSize() > depth + 1 ? start : null;
                var upper = i == last && end?.GetSize() > depth + 1 ? end : null;
                changed |= group.SetDescendants(lower, upper, depth + 1, select);
                flatStart = i + 1;
            }
            if (flatStart <= last) changed |= Set(flatStart, last, select);
            return changed;
        }

        public void Collect(List<Segment> segments)
        {
            if (_selected.Count != 0) segments.Add(new Segment(this, Path, _selected));
            foreach (var child in _groups.Values) child.Collect(segments);
        }

        public void ClearSelectedRanges()
        {
            _selected.Clear();
            foreach (var child in _groups.Values) child.ClearSelectedRanges();
        }

        public void Clear()
        {
            _selected.Clear();
            foreach (var child in _groups.Values) child.Detach();
            _groups.Clear();
            _leaves.Clear();
        }

        public void Detach()
        {
            _detached = true;
            if (_observable != null) WeakEvents.CollectionChanged.Unsubscribe(_observable, this);
            Clear();
        }

        public void OnEvent(object? sender, WeakEvent ev, NotifyCollectionChangedEventArgs e)
        {
            if (_detached) return;
            var path = Path;
            bool? before = State();
            int oldSize = _size;
            _size = ReadSize();
            int removed = e.OldItems?.Count ?? 0;
            int added = e.NewItems?.Count ?? 0;
            int first = removed != 0 ? e.OldStartingIndex : e.NewStartingIndex;
            int target = e.NewStartingIndex;
            bool move = e.Action == NotifyCollectionChangedAction.Move;

            if (e.Action == NotifyCollectionChangedAction.Reset || first < 0 ||
                (move && target < 0) || oldSize - removed + added != _size)
            {
                bool hadSelection = HasSelection;
                Clear();
                _model.RemapAnchor(path, _ => -1, hadSelection);
                return;
            }

            int Remap(int index)
            {
                if (move)
                {
                    if (index >= first && index < first + removed) return target + (index - first);
                    if (index >= first + removed) index -= removed;
                    return index >= target ? index + added : index;
                }
                if (index < first) return index;
                return index < first + removed ? -1 : index + added - removed;
            }

            bool changed = move
                ? _selected.Move(first, target, removed)
                : _selected.Splice(first, removed, added);

            if (_leaves.Count > 0)
            {
                var previous = _leaves.ToArray();
                _leaves.Clear();
                foreach (int index in previous)
                {
                    int next = Remap(index);
                    if (next >= 0) _leaves.Add(next);
                }
            }

            if (_groups.Count > 0)
            {
                var previous = _groups.ToArray();
                _groups.Clear();
                foreach (var (index, group) in previous)
                {
                    int next = Remap(index);
                    if (index != next && group.HasSelection) changed = true;
                    if (next < 0) group.Detach();
                    else
                    {
                        group._index = next;
                        _groups.Add(next, group);
                    }
                }
            }

            _model.RemapAnchor(path, Remap, changed || before != State());
        }

        internal sealed record Segment(Node Owner, IndexPath Parent, SelectionRanges Selected)
        {
            public object? GetItem(int index) => Owner.Item(index);
        }
    }
}
