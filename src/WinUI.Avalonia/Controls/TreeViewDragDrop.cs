using BaseRow = Avalonia.Controls.TreeViewItem;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using System;
using System.Collections;
using System.Runtime.CompilerServices;

namespace WinUI.Avalonia.Controls;

public enum TreeViewDropMode
{
    Before,
    After,
    Inside,
}

/// <summary>
/// Attached reorder behavior for Avalonia TreeView. The behavior moves realized
/// tree rows, supports before, after and inside drops, and refuses
/// drops into a dragged item's own subtree.
/// </summary>
public static class TreeViewDragDrop
{
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<TreeView, bool>("IsEnabled", typeof(TreeViewDragDrop));

    private static readonly ConditionalWeakTable<TreeView, DragState> States = new();

    public static bool GetIsEnabled(TreeView treeView) => treeView.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(TreeView treeView, bool value) => treeView.SetValue(IsEnabledProperty, value);

    static TreeViewDragDrop()
    {
        IsEnabledProperty.Changed.AddClassHandler<TreeView>(OnIsEnabledChanged);
    }

    private static void OnIsEnabledChanged(TreeView treeView, AvaloniaPropertyChangedEventArgs args)
    {
        if (GetIsEnabled(treeView))
        {
            treeView.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
            treeView.AddHandler(InputElement.PointerMovedEvent, OnPointerMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
            treeView.AddHandler(InputElement.PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
            treeView.AddHandler(InputElement.PointerCaptureLostEvent, OnCaptureLost);
            treeView.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
            treeView.DetachedFromVisualTree += OnDetached;
            States.Add(treeView, new DragState());
        }
        else
        {
            treeView.RemoveHandler(InputElement.PointerPressedEvent, OnPointerPressed);
            treeView.RemoveHandler(InputElement.PointerMovedEvent, OnPointerMoved);
            treeView.RemoveHandler(InputElement.PointerReleasedEvent, OnPointerReleased);
            treeView.RemoveHandler(InputElement.PointerCaptureLostEvent, OnCaptureLost);
            treeView.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
            treeView.DetachedFromVisualTree -= OnDetached;
            Cancel(treeView);
            States.Remove(treeView);
        }
    }

    private static void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not TreeView treeView || !States.TryGetValue(treeView, out var state))
            return;
        if (!e.GetCurrentPoint(treeView).Properties.IsLeftButtonPressed)
            return;
        if (FindAncestor<Button>(e.Source as Control) is not null)
            return;

        var item = FindItem(e.Source as Control);
        if (item is null)
            return;

        state.Pointer = e.Pointer;
        state.Item = item;
        state.Sources = treeView.GetDragSources(item);
        state.Start = e.GetPosition(treeView);
        state.Armed = true;
        state.Dragging = false;
    }

    private static void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (sender is not TreeView treeView || !States.TryGetValue(treeView, out var state) || !state.Armed)
            return;
        if (state.Item is null || state.Pointer != e.Pointer) return;
        if (!e.GetCurrentPoint(treeView).Properties.IsLeftButtonPressed)
        {
            Cancel(treeView);
            return;
        }

        var position = e.GetPosition(treeView);
        if (!state.Dragging)
        {
            var delta = position - state.Start;
            if (Math.Abs(delta.X) + Math.Abs(delta.Y) < 8)
                return;

            treeView.CancelInvocation();
            var items = state.Sources.Select(s => s.Item).ToArray();
            if (items.Length == 0) { Reset(state); return; }
            treeView.RestoreDragSelection(state.Sources);
            if (!treeView.StartDrag(items) || state.Item == null)
            {
                Reset(state);
                return;
            }
            state.Values = items;
            state.Dragging = true;
            foreach (var source in state.Sources) source.Row?.Classes.Set("treeDragging", true);
            if (state.Item is TreeViewItem row) row.TreeViewItemTemplateSettings.DragItemsCount = items.Length;
            e.Pointer.Capture(treeView);
        }

        var target = treeView.AllowDrop && treeView.CanReorderItems ? FindItem(treeView.InputHitTest(position) as Control) : null;
        if (target is null || !CanTarget(treeView, state.Sources, target))
        {
            ClearTarget(state);
            return;
        }

        var mode = GetDropMode(treeView, target, position);
        if (mode is null)
        {
            ClearTarget(state);
            return;
        }

        if (state.Target == target && state.Mode == mode)
            return;

        ClearTarget(state);
        state.Target = target;
        state.Mode = mode.Value;
        target.Classes.Set("treeDropTarget", true);
        ShowIndicator(treeView, target, mode.Value);
        e.Handled = true;
    }

    private static void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (sender is not TreeView tree || !States.TryGetValue(tree, out var state) || state.Pointer != e.Pointer)
            return;

        var sources = state.Sources;
        var target = state.Target;
        var mode = state.Mode;
        var value = state.Values;
        Reset(state);
        if (value == null) return;
        e.Handled = true;
        object? parent = null;
        var moved = target != null && Move(tree, sources, target, mode, out parent);
        tree.EndDrag(value, moved, moved ? parent : null);
    }

    private static void Reset(DragState state)
    {
        var pointer = state.Pointer;
        var dragging = state.Dragging;
        foreach (var source in state.Sources) source.Row?.Classes.Remove("treeDragging");
        if (state.Item is TreeViewItem row) row.TreeViewItemTemplateSettings.DragItemsCount = 0;
        ClearTarget(state);
        state.Pointer = null;
        state.Item = null;
        state.Values = null;
        state.Sources = [];
        state.Armed = false;
        state.Dragging = false;
        if (dragging && pointer?.Captured is TreeView) pointer.Capture(null);
    }

    private static void Cancel(TreeView tree)
    {
        if (!States.TryGetValue(tree, out var state)) return;
        var value = state.Values;
        Reset(state);
        if (value != null) tree.EndDrag(value, false, null);
    }

    private static void OnCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (sender is TreeView tree && States.TryGetValue(tree, out var state) &&
            state.Pointer == e.Pointer && e.Pointer.Captured != tree) Cancel(tree);
    }

    private static void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || sender is not TreeView tree ||
            !States.TryGetValue(tree, out var state) || !state.Armed) return;
        Cancel(tree);
        e.Handled = true;
    }

    private static void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is TreeView tree) Cancel(tree);
    }

    private static IList? Mutable(ItemsControl owner) =>
        (owner.ItemsSource == null ? owner.Items : owner.ItemsSource as IList)
            is { IsReadOnly: false, IsFixedSize: false } items ? items : null;

    private sealed record Entry(IList List, int Index, object Item);

    private static bool Move(TreeView tree, TreeView.DragSource[] sources, BaseRow target,
        TreeViewDropMode mode, out object? parent)
    {
        parent = null;
        if (!tree.CanReorderItems || !tree.AllowDrop || !CanTarget(tree, sources, target)) return false;
        var to = mode == TreeViewDropMode.Inside ? target : ItemsControl.ItemsControlFromItemContainer(target);
        if (to == null || Mutable(to) is not { } destination) return false;
        var index = mode == TreeViewDropMode.Inside ? destination.Count : to.IndexFromContainer(target);
        if (index < 0) return false;
        if (mode == TreeViewDropMode.After) index++;
        if (to is BaseRow newParent)
        {
            parent = tree.TreeItemFromContainer(newParent);
            if (newParent.ItemsSource == null && !ReferenceEquals(parent, newParent)) return false;
        }

        var entries = new List<Entry>();
        foreach (var source in sources)
        {
            var list = source.Node != null ? tree.ListForNode(source.Node) :
                source.Row != null && ItemsControl.ItemsControlFromItemContainer(source.Row) is { } owner
                    ? Mutable(owner) : null;
            if (list is not { IsReadOnly: false, IsFixedSize: false }) return false;
            var start = source.Node?.Parent?.Children.IndexOf(source.Node) ?? list.IndexOf(source.Item);
            if (start < 0 || start >= list.Count || !Equals(list[start], source.Item)) return false;
            if (destination.GetType().GetInterfaces().Any(i => i.IsGenericType &&
                i.GetGenericTypeDefinition() == typeof(IList<>) &&
                !i.GetGenericArguments()[0].IsInstanceOfType(source.Item))) return false;
            entries.Add(new(list, start, source.Item));
        }
        index -= entries.Count(e => e.List == destination && e.Index < index);
        if (entries.Select((e, i) => e.List == destination && e.Index == index + i).All(same => same)) return false;

        var committed = false;
        tree.Transfer(sources, () =>
        {
            var removed = new Stack<Entry>();
            int inserted = 0;
            try
            {
                foreach (var entry in entries.OrderByDescending(e => e.Index))
                {
                    int count = entry.List.Count;
                    try { entry.List.RemoveAt(entry.Index); }
                    finally { if (entry.List.Count == count - 1) removed.Push(entry); }
                }
                foreach (var entry in entries)
                {
                    int count = destination.Count;
                    try { destination.Insert(index + inserted, entry.Item); }
                    finally { if (destination.Count == count + 1) inserted++; }
                }
                committed = true;
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or NotSupportedException)
            {
                // A custom collection may enforce further restrictions on insertion.
            }
            finally
            {
                if (!committed)
                {
                    while (inserted > 0) destination.RemoveAt(index + --inserted);
                    while (removed.TryPop(out var entry)) entry.List.Insert(entry.Index, entry.Item);
                }
            }
        });
        if (committed && mode == TreeViewDropMode.Inside) target.SetCurrentValue(BaseRow.IsExpandedProperty, true);
        return committed;
    }

    private static bool CanTarget(TreeView tree, TreeView.DragSource[] sources, BaseRow target)
    {
        if (target.FindAncestorOfType<TreeView>() != tree) return false;
        for (var node = tree.NodeFromContainer(target); node != null; node = node.Parent)
            if (sources.Any(s => s.Node == node)) return false;
        return !sources.Any(s => s.Row != null && IsInSubtree(s.Row, target));
    }

    private static Control Header(BaseRow item) =>
        item.GetVisualDescendants().OfType<Border>().FirstOrDefault(b =>
            b.Name == "PART_LayoutRoot" && b.TemplatedParent == item) as Control ?? item;

    private static TreeViewDropMode? GetDropMode(TreeView treeView, BaseRow target, Point position)
    {
        var header = Header(target);
        var origin = header.TranslatePoint(new Point(0, 0), treeView);
        if (origin is null || header.Bounds.Height <= 0)
            return null;

        var relative = position.Y - origin.Value.Y;
        if (relative < header.Bounds.Height * 0.25)
            return TreeViewDropMode.Before;
        if (relative > header.Bounds.Height * 0.75)
            return TreeViewDropMode.After;
        return TreeViewDropMode.Inside;
    }

    private static void ShowIndicator(TreeView treeView, BaseRow target, TreeViewDropMode mode)
    {
        var accent = treeView.TryFindResource("AccentFillColorDefaultBrush", out var value) && value is IBrush brush
            ? brush
            : Brushes.DodgerBlue;

        var indicator = new Border
        {
            IsHitTestVisible = false,
            BorderBrush = accent,
            BorderThickness = mode == TreeViewDropMode.Inside
                ? new Thickness(1)
                : new Thickness(0, 0, 0, 2),
            Background = mode == TreeViewDropMode.Inside
                ? new SolidColorBrush(Colors.Transparent)
                : null,
            CornerRadius = new CornerRadius(4),
            VerticalAlignment = mode == TreeViewDropMode.Before
                ? VerticalAlignment.Top
                : mode == TreeViewDropMode.After
                    ? VerticalAlignment.Bottom
                    : VerticalAlignment.Stretch,
            Height = mode == TreeViewDropMode.Inside ? double.NaN : 2,
            Margin = mode == TreeViewDropMode.Inside
                ? new Thickness(-4, -2, -4, -2)
                : new Thickness(0),
        };
        AdornerLayer.SetAdorner(Header(target), indicator);
    }

    private static void ClearTarget(DragState state)
    {
        if (state.Target is not null)
        {
            state.Target.Classes.Set("treeDropTarget", false);
            AdornerLayer.SetAdorner(Header(state.Target), null);
        }
        state.Target = null;
    }

    private static BaseRow? FindItem(Control? control)
    {
        while (control is not null)
        {
            if (control is BaseRow item)
                return item;
            control = control.GetVisualParent() as Control;
        }
        return null;
    }

    private static T? FindAncestor<T>(Control? control) where T : Control
    {
        while (control is not null)
        {
            if (control is T match)
                return match;
            control = control.GetVisualParent() as Control;
        }
        return null;
    }

    private static bool IsInSubtree(BaseRow ancestor, BaseRow candidate)
    {
        if (ancestor == candidate)
            return true;

        foreach (var item in candidate.GetVisualAncestors())
        {
            if (item == ancestor)
                return true;
        }
        return false;
    }

    private sealed class DragState
    {
        public BaseRow? Item { get; set; }

        public BaseRow? Target { get; set; }

        public Point Start { get; set; }

        public bool Armed { get; set; }

        public bool Dragging { get; set; }

        public TreeViewDropMode Mode { get; set; }

        public IPointer? Pointer { get; set; }
        public object[]? Values { get; set; }
        public TreeView.DragSource[] Sources { get; set; } = [];
    }
}
