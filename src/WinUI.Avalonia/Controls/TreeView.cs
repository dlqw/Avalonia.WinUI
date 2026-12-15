using BaseRow = Avalonia.Controls.TreeViewItem;
using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Mode = Avalonia.Controls.SelectionMode;

namespace WinUI.Avalonia.Controls;

public enum TreeViewSelectionMode { None, Single, Multiple }

public partial class TreeView : global::Avalonia.Controls.TreeView
{
    public static readonly StyledProperty<IDataTemplateSelector?> ItemTemplateSelectorProperty =
        AvaloniaProperty.Register<TreeView, IDataTemplateSelector?>(nameof(ItemTemplateSelector));
    public static readonly StyledProperty<ControlTheme?> ItemContainerStyleProperty =
        AvaloniaProperty.Register<TreeView, ControlTheme?>(nameof(ItemContainerStyle));
    public static readonly StyledProperty<StyleSelector?> ItemContainerStyleSelectorProperty =
        AvaloniaProperty.Register<TreeView, StyleSelector?>(nameof(ItemContainerStyleSelector));
    public static readonly StyledProperty<bool> CanDragItemsProperty =
        AvaloniaProperty.Register<TreeView, bool>(nameof(CanDragItems), true);
    public static readonly StyledProperty<bool> CanReorderItemsProperty =
        AvaloniaProperty.Register<TreeView, bool>(nameof(CanReorderItems), true);
    public static readonly StyledProperty<bool> AllowDropProperty =
        AvaloniaProperty.Register<TreeView, bool>(nameof(AllowDrop));
    public new static readonly StyledProperty<TreeViewSelectionMode> SelectionModeProperty =
        AvaloniaProperty.Register<TreeView, TreeViewSelectionMode>(nameof(SelectionMode), TreeViewSelectionMode.Single);
    public static readonly DirectProperty<TreeView, TreeViewNode?> SelectedNodeProperty =
        AvaloniaProperty.RegisterDirect<TreeView, TreeViewNode?>(nameof(SelectedNode), t => t.SelectedNode,
            (t, value) => t.SelectedNode = value, defaultBindingMode: BindingMode.TwoWay);
    public static readonly AttachedProperty<bool?> CheckStateProperty =
        AvaloniaProperty.RegisterAttached<TreeView, BaseRow, bool?>("CheckState", false);

    public static bool? GetCheckState(BaseRow item) => item.GetValue(CheckStateProperty);
    public static void SetCheckState(BaseRow item, bool? value) => item.SetValue(CheckStateProperty, value);

    public static readonly StyledProperty<global::Avalonia.Animation.Transitions?> ItemContainerTransitionsProperty =
        AvaloniaProperty.Register<TreeView, global::Avalonia.Animation.Transitions?>(nameof(ItemContainerTransitions));
    public global::Avalonia.Animation.Transitions? ItemContainerTransitions
    {
        get => GetValue(ItemContainerTransitionsProperty);
        set => SetValue(ItemContainerTransitionsProperty, value);
    }

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) =>
        new TreeViewItem();

    private readonly TreeViewNode _root;
    private readonly Dictionary<BaseRow, Row> _rows = new();
    private sealed class Row(object value, TreeViewNode? node)
    {
        public object Value { get; } = value;
        public TreeViewNode? Node { get; } = node;
        public IDisposable? Header;
        public IDisposable? Expansion;
        public IDisposable? Unrealized;
        public IDisposable? Transitions;
        public IDisposable? Style;
        public IDisposable? Template;
    }

    public TreeView()
    {
        _root = new TreeViewNode(this);
        Items.CollectionChanged += (_, _) => RefreshRoots();
        ContainerPrepared += OnRowPrepared;
        ContainerClearing += OnRowClearing;
        AddHandler(Button.ClickEvent, OnCheckClick);
        AddHandler(PointerPressedEvent, OnRowPressed, RoutingStrategies.Tunnel, true);
        AddHandler(PointerReleasedEvent, OnRowReleased, RoutingStrategies.Tunnel, true);
        AddHandler(KeyDownEvent, OnRowKey, RoutingStrategies.Tunnel);
        SelectionChanged += OnTreeSelection;
        SelectedNodes.CollectionChanged += OnNodeSelection;
        TreeViewDragDrop.SetIsEnabled(this, CanDragItems);
    }

    public IDataTemplateSelector? ItemTemplateSelector
    {
        get => GetValue(ItemTemplateSelectorProperty);
        set => SetValue(ItemTemplateSelectorProperty, value);
    }

    public ControlTheme? ItemContainerStyle
    {
        get => GetValue(ItemContainerStyleProperty);
        set => SetValue(ItemContainerStyleProperty, value);
    }

    public StyleSelector? ItemContainerStyleSelector
    {
        get => GetValue(ItemContainerStyleSelectorProperty);
        set => SetValue(ItemContainerStyleSelectorProperty, value);
    }

    public bool CanDragItems
    {
        get => GetValue(CanDragItemsProperty);
        set => SetValue(CanDragItemsProperty, value);
    }

    public bool CanReorderItems
    {
        get => GetValue(CanReorderItemsProperty);
        set => SetValue(CanReorderItemsProperty, value);
    }

    public bool AllowDrop
    {
        get => GetValue(AllowDropProperty);
        set => SetValue(AllowDropProperty, value);
    }

    public new TreeViewSelectionMode SelectionMode
    {
        get => GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    public ObservableCollection<TreeViewNode> RootNodes => _root.Children;
    public event EventHandler<TreeViewExpandingEventArgs>? Expanding;
    public event EventHandler<TreeViewCollapsedEventArgs>? Collapsed;
    public event EventHandler<TreeViewItemInvokedEventArgs>? ItemInvoked;
    public event EventHandler<TreeViewDragItemsStartingEventArgs>? DragItemsStarting;
    public event EventHandler<TreeViewDragItemsCompletedEventArgs>? DragItemsCompleted;

    internal void EnsureNodeSource()
    {
        if (ItemsSource == RootNodes) return;
        if (ItemsSource != null || ItemCount != 0)
            throw new InvalidOperationException("RootNodes cannot be combined with Items or ItemsSource.");
        SetCurrentValue(ItemsSourceProperty, RootNodes);
    }

    public TreeViewNode? NodeFromContainer(Control container) =>
        container is BaseRow row && _rows.TryGetValue(row, out var state) ? state.Node : null;
    public BaseRow? ContainerFromNode(TreeViewNode node) =>
        node.Owner == this ? _rows.FirstOrDefault(pair => pair.Value.Node == node).Key : null;
    public new Control? ContainerFromItem(object item) => TreeContainerFromItem(item);
    public new object? ItemFromContainer(Control container) => TreeItemFromContainer(container);

    public void Expand(TreeViewNode node)
    {
        if (node.Owner == this && node.HasChildren) node.SetCurrentValue(TreeViewNode.IsExpandedProperty, true);
    }

    public void Collapse(TreeViewNode node)
    {
        if (node.Owner == this) node.SetCurrentValue(TreeViewNode.IsExpandedProperty, false);
    }

    internal void OnNodeExpansionChanged(TreeViewNode node)
    {
        if (node.IsExpanded) Expanding?.Invoke(this, new(node));
        else Collapsed?.Invoke(this, new(node));
    }

    internal bool StartDrag(IReadOnlyList<object> items)
    {
        var args = new TreeViewDragItemsStartingEventArgs(items);
        DragItemsStarting?.Invoke(this, args);
        return CanDragItems && !args.Cancel;
    }

    internal void EndDrag(IReadOnlyList<object> items, bool moved, object? parent) =>
        DragItemsCompleted?.Invoke(this, new(items, moved ? DragDropEffects.Move : DragDropEffects.None, parent));

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemsSourceProperty) RefreshRoots();
        if (change.Property == ItemTemplateProperty && _bound)
            foreach (var node in RootNodes.ToArray()) Rebind(node);
        if (change.Property == CanDragItemsProperty)
            TreeViewDragDrop.SetIsEnabled(this, CanDragItems);
        if (change.Property == SelectionModeProperty)
        {
            base.SelectionMode = SelectionMode == TreeViewSelectionMode.Multiple ? Mode.Multiple | Mode.Toggle : Mode.Single;
            if (SelectionMode == TreeViewSelectionMode.None) UnselectAll();
            else if (SelectionMode == TreeViewSelectionMode.Single && SelectedItems.Count > 1)
                SelectedItem = SelectedItems[0];
        }
        if (change.Property == ItemTemplateSelectorProperty || change.Property == ItemContainerStyleProperty ||
            change.Property == ItemContainerStyleSelectorProperty || change.Property == SelectionModeProperty ||
            change.Property == ItemContainerTransitionsProperty)
            foreach (var (container, state) in _rows.ToArray()) ApplyRow(container, state);
    }

    private void OnRowPrepared(object? sender, ContainerPreparedEventArgs args)
    {
        if (args.Container is BaseRow row && sender is ItemsControl parent) AttachRow(parent, row);
    }

    private void AttachRow(ItemsControl parent, BaseRow row)
    {
        if (parent.ItemFromContainer(row) is not { } item || _rows.ContainsKey(row)) return;
        var state = new Row(item, ResolveNode(parent, row, item));
        _rows.Add(row, state);
        row.ContainerPrepared += OnRowPrepared;
        row.ContainerClearing += OnRowClearing;
        if (state.Node is { } node && item != row)
        {
            if (!node.IsProjection) state.Header = row.Bind(BaseRow.HeaderProperty, node.GetObservable(TreeViewNode.ContentProperty));
            state.Expansion = row.Bind(BaseRow.IsExpandedProperty, new Binding(nameof(TreeViewNode.IsExpanded))
                { Source = node, Mode = BindingMode.TwoWay });
            if (row is TreeViewItem enhanced)
                state.Unrealized = enhanced.Bind(TreeViewItem.HasUnrealizedChildrenProperty,
                    node.GetObservable(TreeViewNode.HasUnrealizedChildrenProperty));
            node.PropertyChanged += OnNodeChanged;
            if (!node.IsProjection) row.ItemsSource = node.Children;
        }
        ApplyRow(row, state);
        foreach (var child in row.GetRealizedContainers().OfType<BaseRow>())
            AttachRow(row, child);
    }

    private void ApplyRow(BaseRow row, Row state)
    {
        row.Classes.Set("multi", SelectionMode == TreeViewSelectionMode.Multiple);
        row.Classes.Set("unrealized", state.Node?.HasUnrealizedChildren == true);
        state.Template?.Dispose();
        state.Style?.Dispose();
        state.Transitions?.Dispose();
        state.Transitions = ItemContainerTransitions == null ? null :
            row.SetValue(TransitionsProperty, ItemContainerTransitions, BindingPriority.Style);
        var style = ItemContainerStyleSelector?.SelectStyle(state.Value, row) ?? ItemContainerStyle;
        var template = ItemTemplateSelector?.SelectTemplate(state.Value, row);
        state.Template = template == null ? null : row.SetValue(BaseRow.HeaderTemplateProperty, template, BindingPriority.Template);
        state.Style = style == null ? null : row.SetValue(ThemeProperty, style, BindingPriority.Style);
        UpdateCheck(row, state);
    }

    private void OnNodeChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (sender is not TreeViewNode node || e.Property != TreeViewNode.HasUnrealizedChildrenProperty) return;
        ContainerFromNode(node)?.Classes.Set("unrealized", node.HasUnrealizedChildren);
    }

    private void OnRowClearing(object? sender, ContainerClearingEventArgs e)
    {
        if (e.Container is BaseRow row) DetachRow(row);
    }

    private void DetachRow(BaseRow row)
    {
        if (!_rows.Remove(row, out var state)) return;
        row.ContainerPrepared -= OnRowPrepared;
        row.ContainerClearing -= OnRowClearing;
        foreach (var child in row.GetRealizedContainers().OfType<BaseRow>().ToArray()) DetachRow(child);
        state.Transitions?.Dispose();
        state.Unrealized?.Dispose();
        state.Header?.Dispose();
        state.Expansion?.Dispose();
        state.Style?.Dispose();
        state.Template?.Dispose();
        if (state.Node != null)
        {
            state.Node.PropertyChanged -= OnNodeChanged;
            if (!state.Node.IsProjection) row.ItemsSource = null;
        }
        row.Classes.Remove("multi");
        row.Classes.Remove("unrealized");
        row.ClearValue(CheckStateProperty);
    }
}

