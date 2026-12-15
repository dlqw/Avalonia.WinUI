using System.Collections;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Utilities;
using BaseRow = Avalonia.Controls.TreeViewItem;

namespace WinUI.Avalonia.Controls;

public partial class TreeView
{
    // Keep the model as the Avalonia item. Nodes carry hierarchy and expansion even
    // when no row exists (collapsed branches and regenerated containers).
    private readonly Dictionary<TreeViewNode, BranchSource> _branches = new();
    private readonly Dictionary<object, List<TreeViewNode>> _models = new(ReferenceEqualityComparer.Instance);
    private bool _projecting;
    private bool _bound;
    private bool IsBound => ItemsSource != null && !ReferenceEquals(ItemsSource, RootNodes);

    internal void CheckChildrenWritable(TreeViewNode parent)
    {
        if (!_projecting && (parent.IsProjection || parent == _root && _bound))
            throw new InvalidOperationException("Change the bound source collection instead of the generated nodes.");
    }

    private TreeViewNode? FindNode(object? item)
    {
        if (item == null) return null;
        if (!_bound) return item as TreeViewNode;
        if (_models.TryGetValue(item, out var nodes)) return nodes[0];
        return item.GetType().IsValueType
            ? _models.FirstOrDefault(pair => Equals(pair.Key, item)).Value?.FirstOrDefault() : null;
    }

    private TreeViewNode? ResolveNode(ItemsControl parent, BaseRow row, object item)
    {
        if (!IsBound) return item as TreeViewNode;
        var owner = parent is BaseRow p ? NodeFromContainer(p) : _root;
        if (owner == null) return null;
        var index = parent.IndexFromContainer(row);
        if (index < 0) return null;
        if (index >= owner.Children.Count || !SameItem(owner.Children[index].Content, item))
        {
            if (parent == this) RefreshRoots();
            else if (_branches.TryGetValue(owner, out var branch)) branch.Sync();
        }
        return owner.Children.ElementAtOrDefault(index);
    }

    private static bool SameItem(object? a, object? b) =>
        ReferenceEquals(a, b) || (a is ValueType && Equals(a, b));

    private void RefreshRoots()
    {
        if (_projecting || (!_bound && !IsBound)) return;
        if (!_bound && RootNodes.Count != 0) RootNodes.Clear();
        _bound = IsBound;
        SyncChildren(_root, _bound ? Items : null);
        if (SelectedItems.Count > 0) RefreshNodeList();
    }

    private void SyncChildren(TreeViewNode parent, IEnumerable? source)
    {
        var previous = _projecting;
        _projecting = true;
        try
        {
            var children = parent.Children;
            var i = 0;
            foreach (var item in source ?? Array.Empty<object>())
            {
                if (i < children.Count && SameItem(children[i].Content, item)) { i++; continue; }
                // A deletion should not emit a Move for every remaining sibling.
                if (i + 1 < children.Count && SameItem(children[i + 1].Content, item) &&
                    source is IList list && list.Count < children.Count && !list.Contains(children[i].Content))
                {
                    var removed = children[i];
                    children.RemoveAt(i);
                    if (_transferring?.Contains(removed) != true) ReleaseBranch(removed);
                    i++;
                    continue;
                }
                var match = i + 1;
                while (match < children.Count && !SameItem(children[match].Content, item)) match++;
                if (match < children.Count)
                {
                    children.Move(match, i++);
                    continue;
                }
                if (_transferring?.FirstOrDefault(n => n.Owner == null && SameItem(n.Content, item)) is { } moving)
                {
                    children.Insert(i++, moving);
                    continue;
                }
                var child = new TreeViewNode { Content = item, IsProjection = true };
                if (item != null)
                {
                    if (!_models.TryGetValue(item, out var nodes)) _models.Add(item, nodes = []);
                    nodes.Add(child);
                }
                children.Insert(i++, child);
                BindBranch(child);
            }
            while (children.Count > i)
            {
                var child = children[^1];
                children.RemoveAt(children.Count - 1);
                if (_transferring?.Contains(child) != true) ReleaseBranch(child);
            }
        }
        finally { _projecting = previous; }
    }

    private void BindBranch(TreeViewNode node)
    {
        if (node.Content == null) return;
        for (var p = node.Parent; p != null; p = p.Parent)
            if (ReferenceEquals(p.Content, node.Content)) return;
        if (ItemTemplate is not ITreeDataTemplate template || !template.Match(node.Content)) return;
        if (template.ItemsSelector(node.Content) is not { } binding) return;
        var branch = new BranchSource(this, node);
        _branches.Add(node, branch);
        branch.Connect(binding);
    }

    private void Rebind(TreeViewNode node)
    {
        if (_branches.Remove(node, out var old)) old.Dispose();
        var existing = node.Children.ToArray();
        BindBranch(node);
        if (!_branches.ContainsKey(node)) SyncChildren(node, null);
        foreach (var child in existing)
            if (child.Owner == this) Rebind(child);
    }

    private void ReleaseBranch(TreeViewNode node)
    {
        if (_branches.Remove(node, out var source)) source.Dispose();
        if (node.Content != null && _models.TryGetValue(node.Content, out var nodes))
        {
            nodes.Remove(node);
            if (nodes.Count == 0) _models.Remove(node.Content);
        }
        foreach (var child in node.Children) ReleaseBranch(child);
    }

    private sealed class BranchSource(TreeView tree, TreeViewNode node) :
        AvaloniaObject, IWeakEventSubscriber<NotifyCollectionChangedEventArgs>, IDisposable
    {
        private static readonly StyledProperty<IEnumerable?> ChildrenProperty =
            AvaloniaProperty.Register<BranchSource, IEnumerable?>("Children");
        private IDisposable? _subscription;
        private INotifyCollectionChanged? _changes;
        private bool _disposed;

        public void Connect(InstancedBinding binding) =>
            _subscription = Bind(ChildrenProperty, binding.Source);

        public IEnumerable? Items => GetValue(ChildrenProperty);

        public void Sync()
        {
            if (!_disposed && node.Owner == tree) tree.SyncChildren(node, GetValue(ChildrenProperty));
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (_disposed || change.Property != ChildrenProperty) return;
            if (_changes != null) WeakEvents.CollectionChanged.Unsubscribe(_changes, this);
            _changes = GetValue(ChildrenProperty) as INotifyCollectionChanged;
            if (_changes != null) WeakEvents.CollectionChanged.Subscribe(_changes, this);
            Sync();
        }

        public void OnEvent(object? sender, WeakEvent ev, NotifyCollectionChangedEventArgs e) => Sync();

        public void Dispose()
        {
            _disposed = true;
            if (_changes != null) WeakEvents.CollectionChanged.Unsubscribe(_changes, this);
            _subscription?.Dispose();
        }
    }
}

