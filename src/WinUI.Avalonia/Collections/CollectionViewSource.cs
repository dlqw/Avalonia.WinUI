using Avalonia;
using Avalonia.Utilities;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using System;
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Reflection;

namespace WinUI.Avalonia.Controls;

/// <summary>
/// WinUI style grouping facade. The view flattens grouped source objects into
/// header tokens followed by their items so a ListView can present groups with
/// ordinary containers while keeping selection on leaf items.
/// </summary>
public sealed class CollectionViewSource : AvaloniaObject, IWeakEventSubscriber<NotifyCollectionChangedEventArgs>
{
    public static readonly StyledProperty<IEnumerable?> SourceProperty =
        AvaloniaProperty.Register<CollectionViewSource, IEnumerable?>(nameof(Source));

    public static readonly StyledProperty<bool> IsSourceGroupedProperty =
        AvaloniaProperty.Register<CollectionViewSource, bool>(nameof(IsSourceGrouped));

    public static readonly StyledProperty<string?> ItemsPathProperty =
        AvaloniaProperty.Register<CollectionViewSource, string?>(nameof(ItemsPath), "Items");

    private readonly HashSet<INotifyCollectionChanged> _tracked = new(ReferenceEqualityComparer.Instance);

    public CollectionViewSource()
    {
        View = new ObservableCollection<object>();
        CollectionGroups = new ObservableCollection<CollectionViewGroup>();
    }

    public IEnumerable? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public bool IsSourceGrouped
    {
        get => GetValue(IsSourceGroupedProperty);
        set => SetValue(IsSourceGroupedProperty, value);
    }

    public string? ItemsPath
    {
        get => GetValue(ItemsPathProperty);
        set => SetValue(ItemsPathProperty, value);
    }

    public ObservableCollection<object> View { get; }

    public ObservableCollection<CollectionViewGroup> CollectionGroups { get; }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SourceProperty || change.Property == IsSourceGroupedProperty || change.Property == ItemsPathProperty)
            Rebuild();
    }

    void IWeakEventSubscriber<NotifyCollectionChangedEventArgs>.OnEvent(object? sender, WeakEvent ev,
        NotifyCollectionChangedEventArgs e) => Rebuild();

    private void Observe(IEnumerable? source)
    {
        if (source is INotifyCollectionChanged changes && _tracked.Add(changes))
            WeakEvents.CollectionChanged.Subscribe(changes, this);
    }

    private void Rebuild()
    {
        foreach (var source in _tracked) WeakEvents.CollectionChanged.Unsubscribe(source, this);
        _tracked.Clear();
        Observe(Source);
        var rows = new List<object>();
        CollectionGroups.Clear();
        if (Source is not null && !IsSourceGrouped)
            rows.AddRange(Source.Cast<object>());
        else if (Source is not null)
        {
            foreach (var group in Source)
            {
                var key = ReadMember(group, "Key");
                var items = ReadPath(group, ItemsPath) as IEnumerable ??
                            ReadMember(group, "Items") as IEnumerable ?? group as IEnumerable;
                if (items is null) continue;
                Observe(items);
                var groupView = new CollectionViewGroup(group, key, items.Cast<object>().ToArray());
                CollectionGroups.Add(groupView);
                rows.Add(new ListViewGroupHeader(key, group));
                rows.AddRange(groupView.Items);
            }
        }

        // Keep unaffected containers and their selection when a nested collection changes.
        int prefix = 0, suffix = 0;
        var shared = Math.Min(View.Count, rows.Count);
        while (prefix < shared && SameEntry(View[prefix], rows[prefix])) prefix++;
        while (suffix < shared - prefix && SameEntry(View[View.Count - 1 - suffix], rows[rows.Count - 1 - suffix])) suffix++;
        for (var i = View.Count - suffix - 1; i >= prefix; i--) View.RemoveAt(i);
        for (var i = prefix; i < rows.Count - suffix; i++) View.Insert(i, rows[i]);
    }

    private static bool SameEntry(object? a, object? b) =>
        ReferenceEquals(a, b) || (a is ListViewGroupHeader first && b is ListViewGroupHeader second &&
            ReferenceEquals(first.Group, second.Group) && Equals(first.Key, second.Key));

    private static object? ReadPath(object? instance, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;
        var current = instance;
        foreach (var part in path.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            current = ReadMember(current, part);
            if (current is null)
                return null;
        }
        return current;
    }

    private static object? ReadMember(object? instance, string name)
    {
        if (instance is null)
            return null;
        var type = instance.GetType();
        var property = type.GetProperty(name,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
        if (property is not null)
            return property.GetValue(instance);
        var field = type.GetField(name,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
        return field?.GetValue(instance);
    }
}

internal sealed record ListViewGroupHeader(object? Key, object Group);

public sealed class CollectionViewGroup
{
    public CollectionViewGroup(object group, object? key, IReadOnlyList<object> items)
    {
        Group = group;
        Key = key;
        Items = items;
    }

    public object Group { get; }

    public object? Key { get; }

    public IReadOnlyList<object> Items { get; }

    public IReadOnlyList<object> GroupItems => Items;
}

/// <summary>
/// WinUI GroupStyle equivalent, limited to the header template used by the
/// grouped ListView sample.
/// </summary>
public sealed class GroupStyle : AvaloniaObject
{
    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<GroupStyle, IDataTemplate?>(nameof(HeaderTemplate));

    public IDataTemplate? HeaderTemplate
    {
        get => GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }
}
