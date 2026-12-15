using BaseRow = Avalonia.Controls.TreeViewItem;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public partial class TreeView
{
    private bool _syncingSelection;
    private TreeViewNode? _selectedNode;
    public ObservableCollection<TreeViewNode> SelectedNodes { get; } = new();
    public TreeViewNode? SelectedNode
    {
        get => _selectedNode;
        set
        {
            if (value != null && value.Owner != this) return;
            if (value == null) UnselectAll();
            else SelectedItem = value.Item;
        }
    }

    private void OnNodeSelection(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_syncingSelection) return;
        var values = SelectedNodes.Where(n => n.Owner == this).Distinct().ToArray();
        SyncSelection(() =>
        {
            if (SelectionMode == TreeViewSelectionMode.Single)
                SelectedItem = values.LastOrDefault()?.Item;
            else
            {
                if (e.Action == NotifyCollectionChangedAction.Reset) UnselectAll();
                if (e.OldItems != null)
                    foreach (TreeViewNode n in e.OldItems) SelectBranch(n, false);
                if (e.NewItems != null)
                    foreach (TreeViewNode n in e.NewItems)
                        if (n.Owner == this) SelectBranch(n, true);
            }
        }, refreshNodes: false);
    }

    private void OnTreeSelection(object? sender, SelectionChangedEventArgs e)
    {
        if (_syncingSelection || e.Source != this) return;
        SyncSelection(() =>
        {
            if (SelectionMode == TreeViewSelectionMode.None) UnselectAll();
            if (SelectionMode != TreeViewSelectionMode.Multiple) return;
            foreach (var removed in e.RemovedItems.Cast<object>().Select(FindNode).OfType<TreeViewNode>()) SelectBranch(removed, false);
            foreach (var added in e.AddedItems.Cast<object>().Select(FindNode).OfType<TreeViewNode>()) SelectBranch(added, true);
        });
    }

    private static IEnumerable<TreeViewNode> Branch(TreeViewNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var leaf in Branch(child)) yield return leaf;
    }

    private void SelectBranch(TreeViewNode node, bool selected)
    {
        foreach (var n in Branch(node))
        {
            if (selected && !SelectedItems.Contains(n.Item)) SelectedItems.Add(n.Item);
            if (!selected) SelectedItems.Remove(n.Item);
        }
        UpdateAncestors(node.Parent);
    }

    private void UpdateAncestors(TreeViewNode? node)
    {
        for (var parent = node; parent is { Depth: >= 0 }; parent = parent.Parent)
        {
            if (parent.Children.Count == 0) continue;
            var all = parent.Children.All(n => SelectedItems.Contains(n.Item));
            if (all && !SelectedItems.Contains(parent.Item)) SelectedItems.Add(parent.Item);
            else if (!all) SelectedItems.Remove(parent.Item);
        }
    }

    internal void OnNodeInserted(TreeViewNode parent, TreeViewNode node)
    {
        if (SelectionMode == TreeViewSelectionMode.Multiple && SelectedItems.Contains(parent.Item))
            SyncSelection(() => SelectBranch(node, true));
    }

    internal void OnNodesRemoved(TreeViewNode parent, IEnumerable<TreeViewNode> removed)
    {
        var detached = removed.SelectMany(Branch).Where(n => n.Owner != this).ToArray();
        SyncSelection(() =>
        {
            foreach (var n in detached) SelectedItems.Remove(n.Item);
            if (SelectionMode == TreeViewSelectionMode.Multiple) UpdateAncestors(parent);
        });
    }

    private void SyncSelection(Action change, bool refreshNodes = true)
    {
        if (_syncingSelection) return;
        _syncingSelection = true;
        try
        {
            change();
            var current = SelectedItems.Cast<object>().Select(FindNode).OfType<TreeViewNode>().Where(n => n.Owner == this).ToArray();
            SetAndRaise(SelectedNodeProperty, ref _selectedNode, current.FirstOrDefault());
            if (refreshNodes) ApplySelectedNodes(current);
            else global::Avalonia.Threading.Dispatcher.UIThread.Post(RefreshNodeList);
            foreach (var (row, state) in _rows) UpdateCheck(row, state);
        }
        finally { _syncingSelection = false; }
    }

    private void RefreshNodeList() => SyncSelection(() => { });

    private void ApplySelectedNodes(TreeViewNode[] current)
    {
        if (SelectedNodes.SequenceEqual(current)) return;
        SelectedNodes.Clear();
        foreach (var n in current) SelectedNodes.Add(n);
    }

    private void UpdateCheck(BaseRow row, Row state)
    {
        if (SelectionMode != TreeViewSelectionMode.Multiple) return;
        bool? value = SelectedItems.Contains(state.Value);
        if (value == false && state.Node != null && Branch(state.Node).Any(n => SelectedItems.Contains(n.Item))) value = null;
        SetCheckState(row, value);
    }

    private void OnCheckClick(object? sender, RoutedEventArgs e)
    {
        if (e.Source is not CheckBox { Name: "PART_MultiSelect" } box ||
            box.TemplatedParent is not BaseRow row || !_rows.TryGetValue(row, out var state)) return;
        if (SelectedItems.Contains(state.Value)) SelectedItems.Remove(state.Value);
        else SelectedItems.Add(state.Value);
        e.Handled = true;
    }

    private (BaseRow? Row, IPointer? Pointer) _pressed;

    private void OnRowPressed(object? sender, PointerPressedEventArgs e)
    {
        _pressed = default;
        if (e.Source is Visual v && v.FindAncestorOfType<Button>(includeSelf: true) == null)
            _pressed = (v.FindAncestorOfType<BaseRow>(includeSelf: true), e.Pointer);
    }

    internal void CancelInvocation() => _pressed = default;

    private void OnRowReleased(object? sender, PointerReleasedEventArgs e)
    {
        var pressed = _pressed;
        CancelInvocation();
        if (pressed.Pointer != e.Pointer || e.InitialPressMouseButton != MouseButton.Left || e.Source is not Visual origin ||
            origin.FindAncestorOfType<Button>(includeSelf: true) != null ||
            origin.FindAncestorOfType<BaseRow>(includeSelf: true) is not { } row ||
            pressed.Row != row || !_rows.TryGetValue(row, out var state) || !row.IsEffectivelyEnabled) return;
        var args = new TreeViewItemInvokedEventArgs(state.Value);
        ItemInvoked?.Invoke(this, args);
        if (args.Handled) e.Handled = true;
    }

    private void OnRowKey(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.Source is not BaseRow row || !_rows.TryGetValue(row, out var state)) return;
        var args = new TreeViewItemInvokedEventArgs(state.Value);
        ItemInvoked?.Invoke(this, args);
        e.Handled = args.Handled;
    }
}

