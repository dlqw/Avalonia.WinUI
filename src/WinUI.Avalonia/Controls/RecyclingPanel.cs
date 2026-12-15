using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;

namespace WinUI.Avalonia.Controls;

/// <summary>Shares item generation, recycling and index remapping between virtualized layouts.</summary>
public abstract class RecyclingPanel : VirtualizingPanel
{
    private protected sealed record Cell(Control Element, object? Key, bool Generated);
    private protected SortedDictionary<int, Cell> Cells { get; } = new();
    private readonly Dictionary<Control, int> _indexes = new();
    private readonly Dictionary<object, Stack<Control>> _pool = new();
    private protected Rect? ViewportBounds { get; private set; }
    private protected int RequestedIndex { get; private set; } = -1;
    private protected virtual bool AllowReuse => true;

    protected RecyclingPanel()
    {
        EffectiveViewportChanged += (_, args) =>
        {
            if (ViewportBounds == args.EffectiveViewport) return;
            var previous = ViewportBounds;
            ViewportBounds = args.EffectiveViewport;
            OnViewportChanged(previous, args.EffectiveViewport);
            InvalidateMeasure();
        };
    }

    private protected virtual void OnViewportChanged(Rect? previous, Rect current) { }

    protected override void OnItemsControlChanged(ItemsControl? oldValue)
    {
        if (oldValue != null)
        {
            foreach (var cell in Cells.Values)
                if (cell.Generated) oldValue.ItemContainerGenerator.ClearItemContainer(cell.Element);
            Cells.Clear();
            _indexes.Clear();
            _pool.Clear();
            ViewportBounds = null;
            RequestedIndex = -1;
        }
        base.OnItemsControlChanged(oldValue);
    }

    private protected virtual bool RetainContainer(int index, Control element) => false;

    private protected void RecycleOutside(int start, int end)
    {
        foreach (var (index, cell) in Cells.ToArray())
        {
            if ((index < start || index >= end) && index != RequestedIndex && !cell.Element.IsKeyboardFocusWithin &&
                !RetainContainer(index, cell.Element))
                Recycle(index);
        }
    }

    private protected Control Realize(int index)
    {
        if (Cells.TryGetValue(index, out var realized)) return realized.Element;
        var generator = ItemContainerGenerator!;
        var item = Items[index];
        var generated = generator.NeedsContainer(item, index, out var key);
        var container = !generated ? (Control)item! :
            AllowReuse && key != null && _pool.TryGetValue(key, out var pool) && pool.TryPop(out var retained)
                ? retained : generator.CreateContainer(item, index, key);
        generator.PrepareItemContainer(container, item, index);
        _indexes[container] = index;
        Cells.Add(index, new(container, key, generated));
        AddInternalChild(container);
        generator.ItemContainerPrepared(container, item, index);
        return container;
    }

    private void Recycle(int index)
    {
        var cell = Cells[index];
        if (cell.Generated) ItemContainerGenerator!.ClearItemContainer(cell.Element);
        _indexes.Remove(cell.Element);
        Cells.Remove(index);
        RemoveInternalChild(cell.Element);
        if (!AllowReuse || !cell.Generated || cell.Key == null) return;
        if (!_pool.TryGetValue(cell.Key, out var pool)) _pool.Add(cell.Key, pool = new());
        if (pool.Count < 128) pool.Push(cell.Element);
    }

    protected override void OnItemsChanged(IReadOnlyList<object?> items, NotifyCollectionChangedEventArgs e)
    {
        RequestedIndex = -1;
        var changed = new List<(int Old, int New, Cell Cell)>();
        foreach (var (old, cell) in Cells.ToArray())
        {
            int next = NewIndex(old, e);
            if (next < 0 || next >= items.Count) Recycle(old);
            else if (next != old)
            {
                Cells.Remove(old);
                changed.Add((old, next, cell));
            }
        }
        foreach (var (_, index, cell) in changed)
        {
            Cells.Add(index, cell);
            _indexes[cell.Element] = index;
        }
        foreach (var (old, index, cell) in changed)
            ItemContainerGenerator!.ItemContainerIndexChanged(cell.Element, old, index);
        InvalidateMeasure();
    }

    internal static int NewIndex(int old, NotifyCollectionChangedEventArgs change)
    {
        int removed = change.OldItems?.Count ?? 0;
        int added = change.NewItems?.Count ?? 0;
        if (change.Action == NotifyCollectionChangedAction.Reset) return -1;
        if (old >= change.OldStartingIndex && old < change.OldStartingIndex + removed)
            return change.Action == NotifyCollectionChangedAction.Move
                ? change.NewStartingIndex + old - change.OldStartingIndex : -1;
        var next = old;
        if (removed > 0 && old >= change.OldStartingIndex + removed) next -= removed;
        if (added > 0 && next >= change.NewStartingIndex) next += added;
        return next;
    }

    protected override Control? ContainerFromIndex(int index) =>
        Cells.TryGetValue(index, out var cell) ? cell.Element : null;
    protected override int IndexFromContainer(Control container) => _indexes.GetValueOrDefault(container, -1);
    protected override IEnumerable<Control> GetRealizedContainers() => Cells.Values.Select(cell => cell.Element);

    protected override Control? ScrollIntoView(int index)
    {
        if (index < 0 || index >= Items.Count) return null;
        RequestedIndex = index;
        try
        {
            var element = Realize(index);
            InvalidateMeasure();
            UpdateLayout();
            // A distant jump may replace estimated heights above the target. Keep the
            // requested container alive until its measured position has settled.
            var visited = new HashSet<Rect>();
            while (RequestedIndex == index && visited.Add(element.Bounds))
            {
                var target = new Rect(element.Bounds.Size).Inflate(element.Margin);
                element.BringIntoView(target);
                UpdateLayout();
            }
            return element;
        }
        finally
        {
            RequestedIndex = -1;
            InvalidateMeasure();
        }
    }
}
