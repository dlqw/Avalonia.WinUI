using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using Avalonia.Collections;
using Avalonia.Utilities;

namespace WinUI.Avalonia.Controls;

public enum SortDirection { None, Ascending, Descending }
public delegate bool TableViewPredicate(object item);
public delegate object? TableViewKeySelector(object item);
public delegate string TableViewIdentitySelector(object key);
public interface ITableViewSortComparer : IComparer { }

/// <summary>Describes a projection without reordering or mutating the caller's collection.</summary>
public sealed class TableViewSource : IWeakEventSubscriber<NotifyCollectionChangedEventArgs>,
    IWeakEventSubscriber<PropertyChangedEventArgs>
{
    internal sealed record Order(string? Path, TableViewKeySelector? Selector, IComparer? Comparer,
        SortDirection Direction, bool BeforeGroup);
    private readonly List<Order> _orders = [];
    private readonly HashSet<INotifyPropertyChanged> _observed = new(ReferenceEqualityComparer.Instance);
    private bool _live;
    private DataGridCollectionView? _view;
    internal IEnumerable Items { get; }
    internal TableViewPredicate? Predicate { get; private set; }
    internal TableViewKeySelector? GroupKey { get; private set; }
    internal TableViewIdentitySelector? GroupIdentity { get; private set; }
    internal TableViewKeySelector? RowKey { get; private set; }
    internal TableViewKeySelector? ParentKey { get; private set; }
    internal IReadOnlyList<Order> Orders => _orders;
    internal sealed class Change(bool sorted) : EventArgs
    {
        public bool Sorted { get; } = sorted;
    }

    private event EventHandler<Change>? Changed;
    internal static readonly WeakEvent<TableViewSource, Change> ProjectionChanged =
        WeakEvent.Register<TableViewSource, Change>((source, handler) => source.Changed += handler,
            (source, handler) => source.Changed -= handler);

    public TableViewSource(IEnumerable items)
    {
        ArgumentNullException.ThrowIfNull(items);
        Items = items;
        if (items is INotifyCollectionChanged observable)
            WeakEvents.CollectionChanged.Subscribe(observable, this);
    }

    public static TableViewSource From(IEnumerable items) => new(items);

    // Existing applications can still use the Avalonia DataGrid view directly.
    public DataGridCollectionView View => _view ??= new(Items);

    public bool IsLiveShaping
    {
        get => _live;
        set
        {
            if (_live == value) return;
            _live = value;
            ObserveItems();
            Notify();
        }
    }

    private void ObserveItems()
    {
        foreach (var item in _observed)
            WeakEvents.ThreadSafePropertyChanged.Unsubscribe(item, this);
        _observed.Clear();
        if (!_live) return;
        foreach (var item in Items.OfType<INotifyPropertyChanged>())
            if (_observed.Add(item))
                WeakEvents.ThreadSafePropertyChanged.Subscribe(item, this);
    }

    void IWeakEventSubscriber<NotifyCollectionChangedEventArgs>.OnEvent(object? sender, WeakEvent ev,
        NotifyCollectionChangedEventArgs e)
    {
        if (_live) ObserveItems();
        Notify();
    }

    void IWeakEventSubscriber<PropertyChangedEventArgs>.OnEvent(object? sender, WeakEvent ev, PropertyChangedEventArgs e)
        => Notify();

    public TableViewSource Filter(TableViewPredicate predicate)
    {
        Predicate = predicate ?? throw new ArgumentNullException(nameof(predicate));
        return Notify();
    }

    public TableViewSource ClearFilter()
    {
        Predicate = null;
        return Notify();
    }

    public TableViewSource GroupBy(TableViewKeySelector? keySelector)
        => keySelector is null ? ClearGroupBy() : GroupBy(keySelector, DefaultIdentity);

    public TableViewSource GroupBy(TableViewKeySelector keySelector, TableViewIdentitySelector groupIdentitySelector)
    {
        ArgumentNullException.ThrowIfNull(keySelector);
        ArgumentNullException.ThrowIfNull(groupIdentitySelector);
        // Validate before replacing an active grouping. An invalid key must leave it intact.
        foreach (var item in Items.Cast<object>()) Identify(keySelector(item), groupIdentitySelector);
        GroupKey = keySelector;
        GroupIdentity = groupIdentitySelector;
        return Notify();
    }

    internal static string Identify(object? key, TableViewIdentitySelector identify)
    {
        if (key is null or "") throw new ArgumentException("Group keys must not be null or empty.");
        var id = identify(key);
        return !string.IsNullOrEmpty(id) ? id : throw new ArgumentException("Group identities must not be empty.");
    }

    private static string DefaultIdentity(object key) => key is string or int or long or Guid or bool or Enum
        ? key.GetType().FullName + "/" + Convert.ToString(key, CultureInfo.InvariantCulture)
        : throw new ArgumentException("Provide a group identity selector for complex group keys.");

    public TableViewSource ClearGroupBy()
    {
        GroupKey = null;
        GroupIdentity = null;
        for (var i = 0; i < _orders.Count; i++) _orders[i] = _orders[i] with { BeforeGroup = true };
        _view?.GroupDescriptions.Clear();
        return Notify();
    }

    public TableViewSource ParentBy(TableViewKeySelector keySelector, TableViewKeySelector parentKeySelector)
    {
        ArgumentNullException.ThrowIfNull(keySelector);
        ArgumentNullException.ThrowIfNull(parentKeySelector);
        RowKey = keySelector;
        ParentKey = parentKeySelector;
        return Notify();
    }

    public TableViewSource ClearParentBy()
    {
        RowKey = ParentKey = null;
        return Notify();
    }

    public TableViewSource Sort(string sortMemberPath, SortDirection direction)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sortMemberPath);
        return ChangeSort(new(sortMemberPath, null, null, direction, GroupKey is null));
    }

    public TableViewSource Sort(TableViewKeySelector keySelector, SortDirection direction)
    {
        ArgumentNullException.ThrowIfNull(keySelector);
        return ChangeSort(new(null, keySelector, null, direction, GroupKey is null));
    }

    private TableViewSource ChangeSort(Order order)
    {
        var index = _orders.FindIndex(o => order.Path is not null ? o.Path == order.Path : o.Selector == order.Selector);
        if (index >= 0)
        {
            if (order.Direction == SortDirection.None) _orders.RemoveAt(index);
            else _orders[index] = order with { BeforeGroup = _orders[index].BeforeGroup };
        }
        else if (order.Direction != SortDirection.None) _orders.Add(order);
        return Notify(true);
    }

    internal void ReplaceSort(TableViewColumn? column, SortDirection direction)
    {
        _orders.Clear();
        if (column is not null && direction != SortDirection.None)
            _orders.Add(new(column.Path, null, column.CustomSortComparer, direction, GroupKey is null));
        Notify(true);
    }

    public TableViewSource ClearSort()
    {
        _orders.Clear();
        return Notify(true);
    }

    private TableViewSource Notify(bool sort = false)
    {
        Changed?.Invoke(this, new Change(sort));
        return this;
    }

    internal static object? Read(object? item, string? path)
    {
        if (string.IsNullOrEmpty(path) || path == ".") return item;
        foreach (var part in path.Split('.'))
        {
            if (item is null) break;
            item = item is IDictionary dictionary ? dictionary[part] :
                TypeDescriptor.GetProperties(item)[part]?.GetValue(item);
        }
        return item;
    }

    internal IEnumerable<object> Ordered(IEnumerable<object> items, bool groupOrder)
    {
        IOrderedEnumerable<object>? result = null;
        foreach (var order in _orders)
        {
            if (GroupKey is not null && order.BeforeGroup != groupOrder) continue;
            object? Select(object item) => order.Comparer is not null ? item :
                order.Selector is not null ? order.Selector(item) : Read(item, order.Path);
            var comparer = Comparer<object?>.Create((a, b) =>
                (order.Comparer ?? Comparer.Default).Compare(a, b));
            var ascending = order.Direction == SortDirection.Ascending;
            result = result is null
                ? ascending ? items.OrderBy(Select, comparer) : items.OrderByDescending(Select, comparer)
                : ascending ? result.ThenBy(Select, comparer) : result.ThenByDescending(Select, comparer);
        }
        return result ?? items;
    }
}

public static class TableViewSourceExtensions
{
    public static TableViewSource GroupBy(this TableViewSource source, string? property)
    {
        if (string.IsNullOrWhiteSpace(property)) return source.ClearGroupBy();
        source.GroupBy(item => TableViewSource.Read(item, property));
        using (source.View.DeferRefresh())
        {
            source.View.GroupDescriptions.Clear();
            source.View.GroupDescriptions.Add(new DataGridPathGroupDescription(property));
        }
        return source;
    }
}
