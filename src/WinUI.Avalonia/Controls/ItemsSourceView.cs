using System.Collections;
using System.Collections.Specialized;
using Avalonia.Controls;
using Avalonia.Utilities;
using SourceView = Avalonia.Controls.ItemsSourceView;

namespace WinUI.Avalonia.Controls;

public interface IKeyIndexMapping
{
    string KeyFromIndex(int index);
    int IndexFromKey(string key);
}

/// <summary>A live indexed projection of an items source, optionally backed by stable keys.</summary>
public class ItemsSourceView : IReadOnlyList<object?>, INotifyCollectionChanged,
    IWeakEventSubscriber<NotifyCollectionChangedEventArgs>
{
    private readonly ItemsControl? _owner;
    private readonly SourceView _items;
    private readonly IKeyIndexMapping? _mapping;

    public ItemsSourceView(object source)
    {
        if (source is not IEnumerable values)
            throw new ArgumentException("An enumerable items source is required.", nameof(source));
        _items = SourceView.GetOrCreate(values);
        _mapping = source as IKeyIndexMapping;
        WeakEvents.CollectionChanged.Subscribe(_items, this);
    }

    internal ItemsSourceView(ItemsControl owner)
    {
        _owner = owner;
        _items = owner.Items;
        WeakEvents.CollectionChanged.Subscribe(_items, this);
    }

    public event NotifyCollectionChangedEventHandler? CollectionChanged;
    public int Count => _items.Count;
    public object? this[int index] => (uint)index < (uint)Count ? GetAt(index) : null;

    public object? GetAt(int index) => (uint)index < (uint)Count
        ? _items.GetAt(index) : throw new ArgumentOutOfRangeException(nameof(index));

    public int IndexOf(object? item) => _items.IndexOf(item);
    private IKeyIndexMapping? Mapping => _owner?.ItemsSource as IKeyIndexMapping ?? _mapping;
    public bool HasKeyIndexMapping => Mapping != null;
    public string KeyFromIndex(int index) => (Mapping ?? throw UnsupportedKeys()).KeyFromIndex(index);
    public int IndexFromKey(string key) => (Mapping ?? throw UnsupportedKeys()).IndexFromKey(key);
    private static NotImplementedException UnsupportedKeys() =>
        new("The items source does not implement IKeyIndexMapping.");

    void IWeakEventSubscriber<NotifyCollectionChangedEventArgs>.OnEvent(
        object? sender, WeakEvent ev, NotifyCollectionChangedEventArgs e) => CollectionChanged?.Invoke(this, e);

    public IEnumerator<object?> GetEnumerator() => _items.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
