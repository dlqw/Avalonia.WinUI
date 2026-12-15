using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Input;

namespace WinUI.Avalonia.Controls;

public sealed class TreeViewNode : AvaloniaObject
{
    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<TreeViewNode, object?>(nameof(Content));
    public static readonly StyledProperty<bool> IsExpandedProperty =
        AvaloniaProperty.Register<TreeViewNode, bool>(nameof(IsExpanded));
    public static readonly StyledProperty<bool> HasUnrealizedChildrenProperty =
        AvaloniaProperty.Register<TreeViewNode, bool>(nameof(HasUnrealizedChildren));
    public static readonly DirectProperty<TreeViewNode, int> DepthProperty =
        AvaloniaProperty.RegisterDirect<TreeViewNode, int>(nameof(Depth), n => n.Depth);
    public static readonly DirectProperty<TreeViewNode, TreeViewNode?> ParentProperty =
        AvaloniaProperty.RegisterDirect<TreeViewNode, TreeViewNode?>(nameof(Parent), n => n.Parent);
    public static readonly DirectProperty<TreeViewNode, bool> HasChildrenProperty =
        AvaloniaProperty.RegisterDirect<TreeViewNode, bool>(nameof(HasChildren), n => n.HasChildren);

    private TreeViewNode? _parent;
    private int _depth = -1;
    private bool _hasChildren;
    internal bool IsProjection { get; init; }
    internal object Item => IsProjection ? Content! : this;
    internal TreeView? Owner { get; private set; }

    public TreeViewNode() => Children = new ChildCollection(this);
    internal TreeViewNode(TreeView owner) : this() => Owner = owner;

    public int Depth => _depth;
    public TreeViewNode? Parent => _parent;
    public bool HasChildren => _hasChildren;
    public ObservableCollection<TreeViewNode> Children { get; }

    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    public bool IsExpanded
    {
        get => GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    public bool HasUnrealizedChildren
    {
        get => GetValue(HasUnrealizedChildrenProperty);
        set => SetValue(HasUnrealizedChildrenProperty, value);
    }

    public override string ToString() => Content?.ToString() ?? string.Empty;

    private void Attach(TreeViewNode? parent)
    {
        Owner = parent?.Owner;
        SetAndRaise(ParentProperty, ref _parent, parent);
        SetAndRaise(DepthProperty, ref _depth, parent == null ? -1 : parent.Depth + 1);
        foreach (var child in Children) child.Attach(this);
    }

    private void UpdateChildren() =>
        SetAndRaise(HasChildrenProperty, ref _hasChildren, Children.Count > 0 || HasUnrealizedChildren);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == HasUnrealizedChildrenProperty) UpdateChildren();
        if (change.Property == IsExpandedProperty) Owner?.OnNodeExpansionChanged(this);
    }

    private sealed class ChildCollection(TreeViewNode parent) : ObservableCollection<TreeViewNode>
    {
        private void Validate(TreeViewNode node)
        {
            ArgumentNullException.ThrowIfNull(node);
            for (var current = parent; current != null; current = current.Parent)
                if (ReferenceEquals(current, node))
                    throw new InvalidOperationException("A node cannot contain itself or its ancestors.");
            if (node.Parent != null || node.Owner != null)
                throw new InvalidOperationException("Detach the node from its previous parent before inserting it.");
            if (parent.Depth == -1 && !node.IsProjection) parent.Owner?.EnsureNodeSource();
        }

        protected override void InsertItem(int index, TreeViewNode item)
        {
            parent.Owner?.CheckChildrenWritable(parent);
            CheckReentrancy();
            Validate(item);
            item.Attach(parent);
            try { base.InsertItem(index, item); }
            finally
            {
                if (item.Parent == parent && !Contains(item)) item.Attach(null);
                parent.UpdateChildren();
                if (item.Parent == parent) parent.Owner?.OnNodeInserted(parent, item);
            }
        }

        protected override void SetItem(int index, TreeViewNode item)
        {
            parent.Owner?.CheckChildrenWritable(parent);
            CheckReentrancy();
            var old = this[index];
            if (ReferenceEquals(old, item)) return;
            Validate(item);
            old.Attach(null);
            item.Attach(parent);
            try { base.SetItem(index, item); }
            finally
            {
                parent.Owner?.OnNodesRemoved(parent, [old]);
                if (item.Parent == parent) parent.Owner?.OnNodeInserted(parent, item);
            }
        }

        protected override void MoveItem(int oldIndex, int newIndex)
        {
            parent.Owner?.CheckChildrenWritable(parent);
            base.MoveItem(oldIndex, newIndex);
        }

        protected override void RemoveItem(int index)
        {
            parent.Owner?.CheckChildrenWritable(parent);
            CheckReentrancy();
            var old = this[index];
            old.Attach(null);
            try { base.RemoveItem(index); }
            finally
            {
                parent.UpdateChildren();
                parent.Owner?.OnNodesRemoved(parent, [old]);
            }
        }

        protected override void ClearItems()
        {
            parent.Owner?.CheckChildrenWritable(parent);
            CheckReentrancy();
            var old = this.ToArray();
            foreach (var item in old) item.Attach(null);
            try { base.ClearItems(); }
            finally
            {
                parent.UpdateChildren();
                parent.Owner?.OnNodesRemoved(parent, old);
            }
        }
    }
}

public sealed class TreeViewExpandingEventArgs(TreeViewNode node) : EventArgs
{
    public TreeViewNode Node { get; } = node;
    public object? Item => Node.Content;
}

public sealed class TreeViewCollapsedEventArgs(TreeViewNode node) : EventArgs
{
    public TreeViewNode Node { get; } = node;
    public object? Item => Node.Content;
}

public sealed class TreeViewItemInvokedEventArgs(object item) : EventArgs
{
    public object InvokedItem { get; } = item;
    public bool Handled { get; set; }
}

public sealed class TreeViewDragItemsStartingEventArgs(IReadOnlyList<object> items) : EventArgs
{
    public IReadOnlyList<object> Items { get; } = items;
    public DataTransfer Data { get; } = new();
    public bool Cancel { get; set; }
}

public sealed class TreeViewDragItemsCompletedEventArgs(IReadOnlyList<object> items,
    DragDropEffects result, object? parent) : EventArgs
{
    public IReadOnlyList<object> Items { get; } = items;
    public DragDropEffects DropResult { get; } = result;
    public object? NewParentItem { get; } = parent;
}

