using System.Collections;
using Avalonia.Controls;
using BaseRow = Avalonia.Controls.TreeViewItem;

namespace WinUI.Avalonia.Controls;

public partial class TreeView
{
    internal sealed record DragSource(object Item, TreeViewNode? Node, BaseRow? Row);

    internal DragSource[] GetDragSources(BaseRow row)
    {
        if (!_rows.TryGetValue(row, out var state)) return [];
        if (SelectionMode != TreeViewSelectionMode.Multiple || !SelectedItems.Contains(state.Value))
            return [new(state.Value, state.Node, row)];

        // Moving a selected parent already moves its descendants.
        var selected = SelectedNodes.ToHashSet();
        var result = new List<DragSource>();
        foreach (var node in RootNodes.SelectMany(Branch))
        {
            if (!selected.Contains(node) || node.Parent != null && selected.Contains(node.Parent)) continue;
            result.Add(new(node.Item, node, ContainerFromNode(node)));
        }
        foreach (var (container, info) in _rows)
            if (info.Node == null && SelectedItems.Contains(info.Value))
                result.Add(new(info.Value, null, container));
        return result.ToArray();
    }

    internal IList? ListForNode(TreeViewNode node)
    {
        if (node.Owner != this || node.Parent == null) return null;
        if (!node.IsProjection) return node.Parent.Children;
        if (node.Parent == _root) return ItemsSource as IList;
        return _branches.TryGetValue(node.Parent, out var branch) ? branch.Items as IList : null;
    }

    private HashSet<TreeViewNode>? _transferring;

    internal void RestoreDragSelection(DragSource[] sources)
    {
        if (SelectionMode == TreeViewSelectionMode.None) return;
        if (SelectionMode == TreeViewSelectionMode.Single)
        {
            SelectedItem = sources[0].Item;
            return;
        }
        SyncSelection(() =>
        {
            SelectedItems.Clear();
            foreach (var source in sources)
            {
                if (source.Node is { } node)
                {
                    if (node.Owner == this) SelectBranch(node, true);
                }
                else SelectedItems.Add(source.Item);
            }
        });
    }

    internal void Transfer(DragSource[] sources, Action move)
    {
        var parents = sources.Select(s => s.Node?.Parent).Distinct().ToArray();
        _transferring = sources.Select(s => s.Node).OfType<TreeViewNode>().Where(n => n.IsProjection).ToHashSet();
        try { SyncSelection(move); }
        finally
        {
            foreach (var node in _transferring)
                if (node.Owner != this) ReleaseBranch(node);
            _transferring = null;
            RestoreDragSelection(sources);
            if (SelectionMode == TreeViewSelectionMode.Multiple)
                SyncSelection(() =>
                {
                    foreach (var parent in parents) UpdateAncestors(parent);
                });
        }
    }
}

