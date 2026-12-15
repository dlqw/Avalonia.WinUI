using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public sealed class ChoosingItemContainerEventArgs(object? item, int index) : EventArgs
{
    public int ItemIndex { get; } = index;
    public object? Item { get; } = item;
    public ListViewItem? ItemContainer { get; set; }
    public bool IsContainerPrepared { get; set; }
}

public sealed class ChoosingGroupHeaderContainerEventArgs(object group, int index) : EventArgs
{
    public int GroupIndex { get; } = index;
    public object Group { get; } = group;
    public ListViewBaseHeaderItem? GroupHeaderContainer { get; set; }
}

public sealed class ContainerContentChangingEventArgs : EventArgs
{
    private Action<uint, EventHandler<ContainerContentChangingEventArgs>>? _schedule;

    internal ContainerContentChangingEventArgs(ListViewItem container, object? item, int index, uint phase, bool recycle,
        Action<uint, EventHandler<ContainerContentChangingEventArgs>>? schedule)
    {
        ItemContainer = container;
        Item = item;
        ItemIndex = index;
        Phase = phase;
        InRecycleQueue = recycle;
        _schedule = schedule;
    }

    public ListViewItem ItemContainer { get; }
    public object? Item { get; }
    public int ItemIndex { get; }
    public bool InRecycleQueue { get; }
    public uint Phase { get; }
    public bool Handled { get; set; }

    public void RegisterUpdateCallback(EventHandler<ContainerContentChangingEventArgs> callback) =>
        RegisterUpdateCallback(checked(Phase + 1), callback);

    public void RegisterUpdateCallback(uint callbackPhase, EventHandler<ContainerContentChangingEventArgs> callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        if (callbackPhase <= Phase) throw new ArgumentOutOfRangeException(nameof(callbackPhase));
        if (_schedule == null) throw new InvalidOperationException("Register a phase while preparing a live item.");
        _schedule(callbackPhase, callback);
    }

    internal void Complete() => _schedule = null;
}

public partial class ListViewBase
{
    public event EventHandler<ChoosingItemContainerEventArgs>? ChoosingItemContainer;
    public event EventHandler<ChoosingGroupHeaderContainerEventArgs>? ChoosingGroupHeaderContainer;
    public event EventHandler<ContainerContentChangingEventArgs>? ContainerContentChanging;

    private sealed record Preparation(ListViewItem Row, object? Data, int Index);
    private sealed record PhaseWork(Preparation Preparation, EventHandler<ContainerContentChangingEventArgs> Callback);
    private readonly Dictionary<ListViewItem, Preparation> _prepared = new();
    private readonly PriorityQueue<PhaseWork, (uint Phase, long Order)> _updates = new();
    private readonly HashSet<ListViewItem> _customContainers = new();
    private TimeSpan _updateDuration = TimeSpan.FromMilliseconds(8);
    private bool _updateScheduled;
    private long _order;

    public void SetDesiredContainerUpdateDuration(TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(duration));
        _updateDuration = duration;
    }

    protected virtual ListViewItem CreateDefaultItem() => new ListViewItem();

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey)
    {
        if (item is ListViewGroupHeader header)
        {
            if (ChoosingGroupHeaderContainer != null)
            {
                var args = new ChoosingGroupHeaderContainerEventArgs(header.Group, Items.Take(index).OfType<ListViewGroupHeader>().Count());
                ChoosingGroupHeaderContainer(this, args);
                if (args.GroupHeaderContainer != null) return args.GroupHeaderContainer;
            }
            return this is GridView ? new GridViewHeaderItem() : new ListViewHeaderItem();
        }
        if (ChoosingItemContainer != null)
        {
            var args = new ChoosingItemContainerEventArgs(item, index);
            ChoosingItemContainer(this, args);
            if (args.ItemContainer != null)
            {
                if (args.IsContainerPrepared) _customContainers.Add(args.ItemContainer);
                return args.ItemContainer;
            }
        }
        return CreateDefaultItem();
    }

    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        if (item is ListViewGroupHeader header && container is ContentControl content)
        {
            content.Content = HeaderContent(header);
            content.ContentTemplate = GroupStyle?.HeaderTemplate;
            return;
        }
        bool custom = container is ListViewItem customItem && _customContainers.Remove(customItem);
        if (container is ListViewItem row && ContainerContentChanging != null)
        {
            var state = _prepared[row] = new(row, item, index);
            var args = RunPhase(state, index, 0, ContainerContentChanging);
            custom |= args.Handled;
        }
        if (custom) return;
        base.PrepareContainerForItemOverride(container, item, index);
        if (ItemContainerStyle is { } style && !container.Styles.Contains(style))
            container.Styles.Add(style);
        if (ItemTemplateSelector is { } selector && container is ContentControl templated)
            templated.ContentTemplate = selector.SelectTemplate(item, container);
    }

    protected override void ClearContainerForItemOverride(Control container)
    {
        if (container is ListViewItem row)
        {
            // The outgoing typed template must not run against a cleared data item.
            row.ClearValue(ContentControl.ContentTemplateProperty);
            row.CancelPress();
            row.Classes.Remove("placeholder");
            if (_prepared.Remove(row, out var state))
                ContainerContentChanging?.Invoke(this, new(row, state.Data, state.Index, 0, true, null));
        }
        if (ItemContainerStyle != null) container.Styles.Remove(ItemContainerStyle);
        base.ClearContainerForItemOverride(container);
    }

    private ContainerContentChangingEventArgs RunPhase(Preparation state, int index, uint phase,
        EventHandler<ContainerContentChangingEventArgs> callback)
    {
        var args = new ContainerContentChangingEventArgs(state.Row, state.Data, index, phase, false,
            (priority, next) =>
            {
                if (phase == 0 && ShowsScrollingPlaceholders && state.Row.Content == null)
                    state.Row.Classes.Set("placeholder", true);
                _updates.Enqueue(new(state, next), (priority, ++_order));
                ScheduleUpdate();
            });
        try
        {
            callback(this, args);
            return args;
        }
        finally { args.Complete(); }
    }

    private void ScheduleUpdate()
    {
        if (_updateScheduled) return;
        _updateScheduled = true;
        Dispatcher.UIThread.Post(UpdateContainers, DispatcherPriority.Background);
    }

    private void UpdateContainers()
    {
        var start = Stopwatch.GetTimestamp();
        try
        {
            while (_updates.TryDequeue(out var update, out var priority))
            {
                var state = update.Preparation;
                var row = state.Row;
                // A scheduled phase may outlive the association between a row and its data.
                if (_prepared.TryGetValue(row, out var current) && ReferenceEquals(state, current))
                {
                    int index = IndexFromContainer(row);
                    row.Classes.Remove("placeholder");
                    if (index >= 0 && Equals(Items[index], state.Data) && this.IsAttachedToVisualTree())
                        RunPhase(state, index, priority.Phase, update.Callback);
                }
                if (Stopwatch.GetElapsedTime(start) >= _updateDuration) break;
            }
        }
        finally
        {
            _updateScheduled = false;
            if (_updates.Count > 0) ScheduleUpdate();
        }
    }
}
