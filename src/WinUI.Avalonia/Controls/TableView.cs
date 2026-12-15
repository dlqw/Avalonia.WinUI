using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.Utilities;

namespace WinUI.Avalonia.Controls;

public partial class TableView : UserControl, IWeakEventSubscriber<TableViewSource.Change>,
    IWeakEventSubscriber<AvaloniaPropertyChangedEventArgs>
{
    private readonly TableViewRows _rows;
    private readonly TableViewCellsPanel _header;
    private readonly ScrollBar _horizontal = new() { Orientation = Orientation.Horizontal, IsVisible = false };
    private readonly ContentControl _empty = new()
    {
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
    };
    private readonly List<TableViewColumn> _auto = [];
    private readonly HashSet<TableViewColumn> _watched = [];
    private readonly Dictionary<string, TableViewGroupInfo> _groups = [];
    private readonly HashSet<object> _collapsed = [];
    private TableViewSource? _source;
    private List<Entry> _display = [];
    private bool _changing;
    private bool _applyingSort;
    private TableViewColumn? _sortTarget;
    private sealed record Entry(object Item, int Level = 0, object? Key = null, bool Expandable = false);
    public ObservableCollection<TableViewColumn> Columns { get; } = [];
    public event EventHandler<TableViewBeginningEditEventArgs>? BeginningEdit;
    public event EventHandler<TableViewCellEditEndingEventArgs>? CellEditEnding;
    public event EventHandler<SelectionChangedEventArgs>? SelectionChanged;
    public event EventHandler<TableViewSortingEventArgs>? Sorting;
    public event EventHandler<TableViewSortedEventArgs>? Sorted;

    public TableView()
    {
        _rows = new TableViewRows(this);
        _header = new TableViewCellsPanel(this);
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), ClipToBounds = true };
        Grid.SetRow(_rows, 1);
        Grid.SetRow(_empty, 1);
        Grid.SetRow(_horizontal, 2);
        root.Children.Add(_header);
        root.Children.Add(_rows);
        root.Children.Add(_empty);
        root.Children.Add(_horizontal);
        Content = root;
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Stretch;
        Columns.CollectionChanged += (_, _) => ColumnsChanged();
        _rows.SelectionChanged += RowsSelectionChanged;
        _horizontal.PropertyChanged += (_, e) =>
        {
            if (e.Property == RangeBase.ValueProperty) PositionCells();
        };
        AddHandler(KeyDownEvent, OnTableKey, RoutingStrategies.Tunnel);
        AddHandler(PointerWheelChangedEvent, OnTableWheel, RoutingStrategies.Tunnel);
        SizeChanged += (_, _) => MeasureColumns();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (_rows is null) return;
        var property = change.Property;
        if (property == ItemsSourceProperty)
        {
            EndEdit(false, true);
            if (_source is not null) TableViewSource.ProjectionChanged.Unsubscribe(_source, this);
            _source = ItemsSource switch
            {
                null => null,
                TableViewSource source => source,
                IEnumerable items => new TableViewSource(items),
                _ => throw new ArgumentException("ItemsSource must be an enumerable collection or a TableViewSource.")
            };
            if (_source is not null) TableViewSource.ProjectionChanged.Subscribe(_source, this);
            _collapsed.Clear();
            _groups.Clear();
            _auto.Clear();
            DeselectAll();
            Rebuild();
        }
        else if (property == SelectionModeProperty && SelectionMode == TableViewSelectionMode.None)
            DeselectAll();
        else if (property == IsReadOnlyProperty && IsReadOnly)
            EndEdit(false, true);
        else if (property == ColumnWidthProperty || property == AutoGenerateColumnsProperty)
        {
            _auto.Clear();
            Rebuild();
        }
        else if (property == EmptyTemplateProperty)
            UpdateEmpty();
        else if (property == RowHeightProperty || property == DensityProperty || property == RowBackgroundProperty ||
                 property == AlternatingRowBackgroundProperty || property == ColumnHeaderStyleProperty ||
                 property == GridLinesVisibilityProperty || property == HeadersVisibilityProperty ||
                 property == FrozenColumnCountProperty || property == CanUserResizeColumnsProperty ||
                 property == CanUserSortColumnsProperty || property == GroupHeaderTemplateProperty)
            RefreshVisuals();
    }

    private void ColumnsChanged()
    {
        foreach (var column in _watched) WeakEvents.AvaloniaPropertyChanged.Unsubscribe(column, this);
        _watched.Clear();
        foreach (var column in Columns)
            if (_watched.Add(column)) WeakEvents.AvaloniaPropertyChanged.Subscribe(column, this);
        EnsureColumns();
        UpdateIndicators();
        RefreshVisuals();
    }

    void IWeakEventSubscriber<AvaloniaPropertyChangedEventArgs>.OnEvent(object? sender, WeakEvent ev, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == TableViewColumn.ActualWidthProperty || e.Property == TableViewColumn.SortDirectionProperty) return;
        if (e.Property == TableViewColumn.WidthProperty || e.Property == TableViewColumn.MinWidthProperty ||
            e.Property == TableViewColumn.MaxWidthProperty || e.Property == TableViewColumn.FrozenEdgeProperty)
            MeasureColumns();
        else RefreshVisuals();
    }

    private void EnsureColumns()
    {
        if (Columns.Count > 0 || !AutoGenerateColumns || _auto.Count != 0) return;
        var item = _display.FirstOrDefault(r => r.Item is not TableViewGroupInfo)?.Item;
        if (item is null) return;
        var width = ColumnWidth.IsStar ? new GridLength(ColumnWidth.Value, GridUnitType.Star) :
            ColumnWidth.IsAbsolute ? new GridLength(ColumnWidth.Value) : GridLength.Auto;
        if (item is string || item.GetType().IsPrimitive)
            _auto.Add(new TableViewTextColumn { Header = "Value", Width = width, Binding = new Binding("."), IsReadOnly = true });
        else
            foreach (PropertyDescriptor property in TypeDescriptor.GetProperties(item))
                if (property.IsBrowsable)
                    _auto.Add(new TableViewTextColumn
                    {
                        Header = property.DisplayName, Binding = new Binding(property.Name),
                        Width = width, IsReadOnly = property.IsReadOnly
                    });
    }

    private IEnumerable<TableViewColumn> EffectiveColumns => Columns.Count > 0 ? Columns :
        AutoGenerateColumns ? _auto : Enumerable.Empty<TableViewColumn>();

    void IWeakEventSubscriber<TableViewSource.Change>.OnEvent(object? sender, WeakEvent ev, TableViewSource.Change change)
    {
        if (!ReferenceEquals(sender, _source)) return;
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => ((IWeakEventSubscriber<TableViewSource.Change>)this).OnEvent(sender, ev, change));
            return;
        }
        if (_endingEdit) return;
        Rebuild();
        if (change.Sorted)
        {
            var active = EffectiveColumns.FirstOrDefault(c => c.SortDirection != SortDirection.None);
            Sorted?.Invoke(this, new(active, active?.SortDirection ?? SortDirection.None));
        }
    }

    private void UpdateIndicators()
    {
        var first = _source?.Orders.FirstOrDefault();
        var match = _sortTarget ?? (first?.Path is null ? null :
            EffectiveColumns.FirstOrDefault(c => c.Path == first.Path));
        foreach (var column in EffectiveColumns)
            column.SortDirection = column == match ? first?.Direction ?? SortDirection.None : SortDirection.None;
    }

    private void Rebuild()
    {
        var rows = new List<Entry>();
        var source = _source;
        if (source is not null)
        {
            var items = source.Items.Cast<object>().Where(item => item is not null && source.Predicate?.Invoke(item) != false);
            if (source.GroupKey is { } getKey)
            {
                var live = new HashSet<string>();
                var grouped = source.Ordered(items, true).Select(item => (item, key: getKey(item)))
                    .GroupBy(pair => TableViewSource.Identify(pair.key, source.GroupIdentity!));
                foreach (var group in grouped)
                {
                    live.Add(group.Key);
                    if (!_groups.TryGetValue(group.Key, out var info))
                        _groups[group.Key] = info = new TableViewGroupInfo();
                    info.Update(group.First().key!, group.Count());
                    rows.Add(new(info));
                    if (info.IsExpanded) AddRows(source, group.Select(pair => pair.item), rows);
                }
                foreach (var key in _groups.Keys.Except(live).ToArray()) _groups.Remove(key);
            }
            else
            {
                _groups.Clear();
                AddRows(source, items, rows);
            }
        }
        if (_edit is not null) EndEdit(false, true);
        var previous = SelectedItem;
        _display = rows;
        EnsureColumns();
        UpdateIndicators();
        _changing = true;
        try
        {
            _rows.ItemsSource = rows.Select(entry => entry.Item).ToList();
            _rows.SelectedIndex = previous is null ? -1 : rows.FindIndex(row => ReferenceEquals(row.Item, previous) || previous.GetType().IsValueType && Equals(row.Item, previous));
        }
        finally { _changing = false; }
        PublishSelection();
        UpdateEmpty();
        RefreshVisuals();
    }

    private void AddRows(TableViewSource source, IEnumerable<object> items, List<Entry> result)
    {
        var ordered = source.Ordered(items, false);
        if (source.RowKey is not { } getKey || source.ParentKey is not { } getParent)
        {
            foreach (var item in ordered) result.Add(new(item));
            return;
        }

        // Keep sibling order stable. Traverse iteratively to allow very deep hierarchies.
        var nodes = ordered.Select(item => (Item: item, Key: getKey(item) ??
            throw new ArgumentException("Row keys cannot be null."), Parent: getParent(item))).ToList();
        var byId = nodes.ToDictionary(node => node.Key);
        var children = nodes.ToLookup(node => node.Parent);
        var visited = 0;
        var pending = new Stack<(object Key, int Level, bool Visible)>();
        foreach (var root in nodes.Where(n => n.Parent is null || !byId.ContainsKey(n.Parent)).Reverse())
            pending.Push((root.Key, 0, true));
        while (pending.TryPop(out var next))
        {
            var node = byId[next.Key];
            visited++;
            var expandable = children.Contains(node.Key);
            if (next.Visible) result.Add(new(node.Item, next.Level, node.Key, expandable));
            var visible = next.Visible && !_collapsed.Contains(node.Key);
            foreach (var child in children[node.Key].Reverse()) pending.Push((child.Key, next.Level + 1, visible));
        }
        if (visited != nodes.Count)
            throw new ArgumentException("Parent keys must form an acyclic hierarchy.");
    }

    private void UpdateEmpty()
    {
        _empty.ContentTemplate = EmptyTemplate;
        _empty.Content = _display.Count == 0 && EmptyTemplate is not null ? DataContext ?? new object() : null;
        _empty.IsVisible = _empty.Content is not null;
    }

    public void ExpandAllGroups() => SetGroups(true);
    public void CollapseAllGroups() => SetGroups(false);
    private void SetGroups(bool expanded)
    {
        if (_groups.Count == 0) return;
        foreach (var group in _groups.Values) group.IsExpanded = expanded;
        Rebuild();
    }

    public void ExpandAllRows()
    {
        if (_collapsed.Count == 0) return;
        _collapsed.Clear();
        Rebuild();
    }

    public void CollapseAllRows()
    {
        if (_source?.ParentKey is not { } getParent) return;
        foreach (var item in _source.Items.Cast<object>())
            if (getParent(item) is { } parent) _collapsed.Add(parent);
        Rebuild();
    }

    public bool SortByColumn(TableViewColumn column, SortDirection direction)
    {
        ArgumentNullException.ThrowIfNull(column);
        if (!EffectiveColumns.Contains(column) || !column.Sortable) return false;
        return ApplySort(direction == SortDirection.None ? null : column, direction);
    }

    public bool ClearSort() => ApplySort(null, SortDirection.None);

    private bool ApplySort(TableViewColumn? column, SortDirection direction)
    {
        if (_source is null || _applyingSort || IsEditing && !CommitEdit()) return false;
        _applyingSort = true;
        try
        {
            var args = new TableViewSortingEventArgs(column, direction);
            Sorting?.Invoke(this, args);
            if (args.Cancel || _source is null) return false;
            _sortTarget = column;
            _source.ReplaceSort(column, direction);
            return true;
        }
        finally { _sortTarget = null; _applyingSort = false; }
    }

    public bool ToggleSortDirection(TableViewColumn column)
    {
        var descending = column.SortCycle is TableViewSortCycle.DescendingAscending or TableViewSortCycle.DescendingAscendingNone;
        var first = descending ? SortDirection.Descending : SortDirection.Ascending;
        var second = descending ? SortDirection.Ascending : SortDirection.Descending;
        var allowNone = column.SortCycle is TableViewSortCycle.AscendingDescendingNone or TableViewSortCycle.DescendingAscendingNone;
        var next = column.SortDirection == first ? second :
            column.SortDirection == second && allowNone ? SortDirection.None : first;
        return SortByColumn(column, next);
    }

    public void Select(int index)
    {
        if (SelectionMode == TableViewSelectionMode.None || index < 0 || index >= _display.Count ||
            _display[index].Item is TableViewGroupInfo) return;
        _rows.SelectedIndex = index;
    }

    public bool IsSelected(int index) => index >= 0 && SelectedIndex == index;
    public void Deselect(int index) { if (IsSelected(index)) DeselectAll(); }
    public void DeselectAll() => _rows.SelectedIndex = -1;

    private void RowsSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.Source != _rows) return;
        e.Handled = true;
        if (_changing) return;
        if (_rows.SelectedIndex >= 0 && (SelectionMode == TableViewSelectionMode.None || _rows.SelectedItem is TableViewGroupInfo))
        {
            _changing = true;
            try { _rows.SelectedIndex = SelectionMode == TableViewSelectionMode.None ? -1 : SelectedIndex; }
            finally { _changing = false; }
        }
        PublishSelection();
    }

    private void PublishSelection()
    {
        var old = SelectedItem;
        SelectedIndex = _rows.SelectedIndex;
        SelectedItem = _rows.SelectedItem;
        if (ReferenceEquals(old, SelectedItem)) return;
        SelectionChanged?.Invoke(this, new SelectionChangedEventArgs(SelectingItemsControl.SelectionChangedEvent,
            old is null ? Array.Empty<object>() : new[] { old },
            SelectedItem is null ? Array.Empty<object>() : new[] { SelectedItem }) { Source = this });
    }
}
