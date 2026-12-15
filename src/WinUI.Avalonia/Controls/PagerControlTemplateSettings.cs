using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;

namespace WinUI.Avalonia.Controls;

public sealed class PagerControlTemplateSettings : AvaloniaObject
{
    private readonly PageList _pages = new();
    internal ObservableCollection<Control> Elements { get; } = new();

    public PagerControlTemplateSettings() => NumberPanelItems = new ReadOnlyObservableCollection<Control>(Elements);

    public IReadOnlyList<int> Pages => _pages;
    public ReadOnlyObservableCollection<Control> NumberPanelItems { get; }

    internal void UpdatePages(int count, int selectedIndex)
    {
        // Entering infinite mode preserves existing entries, with at least 100 choices.
        if (count < 0)
        {
            long batch = ((long)selectedIndex / 100 + 1) * 100;
            count = Math.Max(_pages.Count, (int)Math.Min(int.MaxValue, batch));
        }
        _pages.Reset(count);
    }
}

// IList lets the ComboBox index and virtualize the range without materializing millions of boxes.
internal sealed class PageList : IReadOnlyList<int>, IList, INotifyCollectionChanged, INotifyPropertyChanged
{
    public event NotifyCollectionChangedEventHandler? CollectionChanged;
    public event PropertyChangedEventHandler? PropertyChanged;
    public int Count { get; private set; }
    public int this[int index] => (uint)index < Count ? index + 1 : throw new ArgumentOutOfRangeException(nameof(index));

    public void Reset(int count)
    {
        if (count == Count) return;
        Count = count;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Count)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        CollectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    public IEnumerator<int> GetEnumerator()
    {
        for (int n = 0; n < Count; n++) yield return n + 1;
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    object? IList.this[int index] { get => this[index]; set => throw new NotSupportedException(); }
    int IList.IndexOf(object? value) => value is int page && page > 0 && page <= Count ? page - 1 : -1;
    bool IList.Contains(object? value) => ((IList)this).IndexOf(value) >= 0;
    void ICollection.CopyTo(Array array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);
        if (index < 0 || index > array.Length - Count) throw new ArgumentOutOfRangeException(nameof(index));
        for (int i = 0; i < Count; i++) array.SetValue(i + 1, index + i);
    }

    object ICollection.SyncRoot => this;
    bool ICollection.IsSynchronized => false;
    bool IList.IsReadOnly => true;
    bool IList.IsFixedSize => true;
    int IList.Add(object? value) => throw new NotSupportedException();
    void IList.Insert(int index, object? value) => throw new NotSupportedException();
    void IList.Remove(object? value) => throw new NotSupportedException();
    void IList.RemoveAt(int index) => throw new NotSupportedException();
    void IList.Clear() => throw new NotSupportedException();
}
