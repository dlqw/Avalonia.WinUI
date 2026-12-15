using System.Collections;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace WinUI.Avalonia.Controls;

public delegate void TypedEventHandler<in TSender, in TArgs>(TSender sender, TArgs args);

public sealed class SelectionModelSelectionChangedEventArgs : EventArgs
{
    internal SelectionModelSelectionChangedEventArgs() { }
}

public sealed class SelectionModelChildrenRequestedEventArgs : EventArgs
{
    private object? _source;
    private IndexPath? _path;

    internal SelectionModelChildrenRequestedEventArgs(object? source, IndexPath path)
    {
        _source = source;
        _path = path;
    }

    public object? Source => _path == null ? throw Expired() : _source;
    public IndexPath SourceIndex => _path ?? throw Expired();
    private object? _children;
    internal bool Handled { get; private set; }
    public object? Children
    {
        get => _children;
        set { Handled = true; _children = value; }
    }

    internal void Complete()
    {
        _source = null;
        _path = null;
        _children = null;
    }

    private static Exception Expired() => new ExternalException("The children request has completed.");
}

/// <summary>Maintains single or multiple selection over flat or nested observable collections.</summary>
public partial class SelectionModel : INotifyPropertyChanged
{
    private Node _root;
    private bool _single;
    private IndexPath? _anchor;
    private IReadOnlyList<IndexPath>? _indices;
    private IReadOnlyList<object?>? _items;
    private int _version;

    public SelectionModel() => _root = new(this, null, 0, null);

    public event PropertyChangedEventHandler? PropertyChanged;
    public event TypedEventHandler<SelectionModel, SelectionModelSelectionChangedEventArgs>? SelectionChanged;
    public event TypedEventHandler<SelectionModel, SelectionModelChildrenRequestedEventArgs>? ChildrenRequested;

    protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new(name));

    public object? Source
    {
        get => _root.Source;
        set
        {
            var next = new Node(this, null, 0, value);
            _root.Detach();
            _root = next;
            Changed(null);
            OnPropertyChanged(nameof(Source));
        }
    }

    public bool SingleSelect
    {
        get => _single;
        set
        {
            if (_single == value) return;
            _single = value;
            if (_single && SelectedIndices.Count > 1)
                SetOnly(SelectedIndices[0]);
            OnPropertyChanged(nameof(SingleSelect));
        }
    }

    public IndexPath? AnchorIndex
    {
        get => _anchor;
        set
        {
            if (Equals(_anchor, value)) return;
            if (value != null) Parent(value, true);
            _anchor = value;
            OnPropertyChanged(nameof(AnchorIndex));
        }
    }

    public IndexPath? SelectedIndex
    {
        get => SelectedIndices.Count == 0 ? null : SelectedIndices[0];
        set
        {
            if (value == null) ClearSelection();
            else if (IsSelectedAt(value) != true) SetOnly(value);
        }
    }

    public object? SelectedItem => SelectedItems.Count == 0 ? null : SelectedItems[0];

    public IReadOnlyList<IndexPath> SelectedIndices =>
        _indices ??= new View<IndexPath>(this, static (segment, i) => segment.Parent.Append(i));

    public IReadOnlyList<object?> SelectedItems => Source == null ? Array.Empty<object?>() :
        _items ??= new View<object?>(this, static (segment, i) => segment.GetItem(i));

    public void SetAnchorIndex(int index) => AnchorIndex = IndexPath.CreateFrom(index);
    public void SetAnchorIndex(int groupIndex, int itemIndex) => AnchorIndex = IndexPath.CreateFrom(groupIndex, itemIndex);

    public bool? IsSelected(int index) => _root.State(index);
    public bool? IsSelected(int groupIndex, int itemIndex) =>
        _root.Group(groupIndex, false) is { } group ? group.State(itemIndex) : false;

    public bool? IsSelectedAt(IndexPath index)
    {
        ArgumentNullException.ThrowIfNull(index);
        if (index.GetSize() == 0) return _root.State();
        var node = Parent(index, false);
        return node == null ? false : node.State(index.GetAt(index.GetSize() - 1));
    }

    public void Select(int index) => SelectAt(IndexPath.CreateFrom(index));
    public void Select(int groupIndex, int itemIndex) => SelectAt(IndexPath.CreateFrom(groupIndex, itemIndex));
    public void SelectAt(IndexPath index) => Set(index, true);
    public void Deselect(int index) => DeselectAt(IndexPath.CreateFrom(index));
    public void Deselect(int groupIndex, int itemIndex) => DeselectAt(IndexPath.CreateFrom(groupIndex, itemIndex));
    public void DeselectAt(IndexPath index) => Set(index, false);

    public void SelectRangeFromAnchor(int index) => FlatRange(index, true);
    public void DeselectRangeFromAnchor(int index) => FlatRange(index, false);
    public void SelectRangeFromAnchor(int endGroupIndex, int endItemIndex) =>
        SelectRangeFromAnchorTo(IndexPath.CreateFrom(endGroupIndex, endItemIndex));
    public void DeselectRangeFromAnchor(int endGroupIndex, int endItemIndex) =>
        DeselectRangeFromAnchorTo(IndexPath.CreateFrom(endGroupIndex, endItemIndex));
    public void SelectRangeFromAnchorTo(IndexPath index) => SelectRange(AnchorIndex ?? IndexPath.CreateFrom(0), index);
    public void DeselectRangeFromAnchorTo(IndexPath index) => DeselectRange(AnchorIndex ?? IndexPath.CreateFrom(0), index);
    public void SelectRange(IndexPath start, IndexPath end) => Range(start, end, true);
    public void DeselectRange(IndexPath start, IndexPath end) => Range(start, end, false);

    public void SelectAll()
    {
        if (_root.Size > 0 && _root.SetDescendants(null, null, 0, true)) Changed();
    }

    public void SelectAllFlat()
    {
        if (_root.Size > 0 && _root.Set(0, _root.Size - 1, true)) Changed();
    }

    public void ClearSelection()
    {
        bool changed = _root.HasSelection;
        _root.Clear();
        if (changed) Changed(null);
        else AnchorIndex = null;
    }

    private void Set(IndexPath path, bool select)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (path.GetSize() == 0 || IsSelectedAt(path) == select) return;
        if (select && _single)
        {
            SetOnly(path);
            return;
        }
        var node = Parent(path, true);
        int index = path.GetAt(path.GetSize() - 1);
        if (node?.Set(index, index, select) != true) return;
        Changed(path);
    }

    private void SetOnly(IndexPath path)
    {
        if (path.GetSize() == 0) return;
        var node = Parent(path, true);
        int index = path.GetAt(path.GetSize() - 1);
        if (node?.Valid(index) != true) return;
        _root.ClearSelectedRanges();
        node.Set(index, index, true);
        Changed(path);
    }

    private void FlatRange(int index, bool select)
    {
        int first = AnchorIndex is { } anchor && anchor.GetSize() > 0 ? anchor.GetAt(0) : 0;
        if (_root.Set(first, index, select)) Changed();
    }

    private void Range(IndexPath start, IndexPath end, bool select)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(end);
        if (start.GetSize() == 0 || end.GetSize() == 0) return;
        int order = start.CompareTo(end);
        if (order == 0) { Set(start, select); return; }
        if (order > 0) (start, end) = (end, start);
        if (_root.SetDescendants(start, end, 0, select)) Changed();
    }

    private Node? Parent(IndexPath path, bool realize)
    {
        Node? current = _root;
        for (int i = 0; current != null && i < path.GetSize() - 1; i++)
            current = current.Group(path.GetAt(i), realize);
        return current;
    }

    private bool HasResolver => ChildrenRequested != null;

    private object? GetChildren(object? item, IndexPath index)
    {
        var defaultSource = item is IEnumerable and not string ? item : null;
        if (ChildrenRequested is not { } handler) return defaultSource;
        var args = new SelectionModelChildrenRequestedEventArgs(item, index);
        try
        {
            handler(this, args);
            return args.Handled ? args.Children : defaultSource;
        }
        finally { args.Complete(); }
    }

    private bool IsFlatSource(object source)
    {
        if (ChildrenRequested != null) return false;
        foreach (var contract in source.GetType().GetInterfaces())
        {
            if (!contract.IsGenericType || contract.GetGenericTypeDefinition() != typeof(IEnumerable<>)) continue;
            var element = contract.GenericTypeArguments[0];
            if (element == typeof(string) || element.IsSealed && !typeof(IEnumerable).IsAssignableFrom(element))
                return true;
        }
        return false;
    }

    private void RemapAnchor(IndexPath parent, Func<int, int> remap, bool selectionChanged)
    {
        var next = _anchor;
        int depth = parent.GetSize();
        if (next != null && next.StartsWith(parent) && next.GetSize() > depth)
        {
            int index = remap(next.GetAt(depth));
            next = index < 0 ? null : next.Replace(depth, index);
        }
        if (selectionChanged) Changed(next);
        else AnchorIndex = next;
    }

    private void Changed() => Changed(_anchor);

    private void Changed(IndexPath? anchor)
    {
        _version++;
        _indices = null;
        _items = null;
        // An AnchorIndex binding may read the selection synchronously.
        AnchorIndex = anchor;
        SelectionChanged?.Invoke(this, new());
        OnPropertyChanged(nameof(SelectedIndex));
        OnPropertyChanged(nameof(SelectedIndices));
        if (Source == null) return;
        OnPropertyChanged(nameof(SelectedItem));
        OnPropertyChanged(nameof(SelectedItems));
    }
}
