using System.Collections;
using System.Runtime.InteropServices;

namespace WinUI.Avalonia.Controls;

public partial class SelectionModel
{
    // Store the selected spans, not a copy of each item or a path per row.
    // A view is invalidated as soon as the selection tree changes.
    private sealed class View<T> : IReadOnlyList<T>
    {
        private readonly SelectionModel _owner;
        private readonly int _version;
        private readonly Func<Node.Segment, int, T> _project;
        private readonly List<Node.Segment> _segments = [];

        public View(SelectionModel owner, Func<Node.Segment, int, T> project)
        {
            _owner = owner;
            _version = owner._version;
            _project = project;
            owner._root.Collect(_segments);
            Count = _segments.Sum(segment => segment.Selected.Count);
        }

        public int Count { get; }

        public T this[int index]
        {
            get
            {
                Validate();
                if ((uint)index >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
                foreach (var segment in _segments)
                {
                    if (index < segment.Selected.Count)
                        return _project(segment, segment.Selected.At(index));
                    index -= segment.Selected.Count;
                }
                throw new InvalidOperationException();
            }
        }

        public IEnumerator<T> GetEnumerator()
        {
            Validate();
            foreach (var segment in _segments)
                foreach (int index in segment.Selected.Indices())
                {
                    Validate();
                    yield return _project(segment, index);
                    Validate();
                }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private void Validate()
        {
            if (_owner._version != _version)
                throw new ExternalException("The selection has changed. Read the current view from the model.");
        }
    }
}
