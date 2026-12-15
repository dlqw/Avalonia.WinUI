using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace WinUI.Avalonia.Controls;

public enum ItemCollectionTransitionOperation { Add, Remove, Move }

[Flags]
public enum ItemCollectionTransitionTriggers
{
    CollectionChangeAdd = 1,
    CollectionChangeRemove = 2,
    CollectionChangeReset = 4,
    LayoutTransition = 8
}

public sealed class ItemCollectionTransition
{
    private readonly ItemCollectionTransitionProvider _owner;
    private ItemCollectionTransitionProgress? _progress;

    internal ItemCollectionTransition(ItemCollectionTransitionProvider owner, Control element,
        ItemCollectionTransitionOperation operation, ItemCollectionTransitionTriggers triggers,
        Rect oldBounds = default, Rect newBounds = default)
    {
        _owner = owner;
        Element = element;
        Operation = operation;
        Triggers = triggers;
        OldBounds = oldBounds;
        NewBounds = newBounds;
    }

    internal Control Element { get; }
    internal RemovalVisual? Removal { get; init; }
    public ItemCollectionTransitionOperation Operation { get; }
    public ItemCollectionTransitionTriggers Triggers { get; }
    public Rect OldBounds { get; }
    public Rect NewBounds { get; }
    public bool HasStarted => _progress != null;
    public ItemCollectionTransitionProgress Start() => _progress ??= new(this);
    internal void Complete() => _owner.Complete(this);
}

public sealed class ItemCollectionTransitionProgress
{
    internal ItemCollectionTransitionProgress(ItemCollectionTransition transition) => Transition = transition;
    public ItemCollectionTransition Transition { get; }
    public Control Element => Transition.Element;
    public void Complete() => Transition.Complete();
}

public sealed class ItemCollectionTransitionCompletedEventArgs : EventArgs
{
    internal ItemCollectionTransitionCompletedEventArgs(ItemCollectionTransition transition) => Transition = transition;
    public ItemCollectionTransition Transition { get; }
    public Control Element => Transition.Element;
}

public abstract class ItemCollectionTransitionProvider
{
    private List<(ItemCollectionTransition Transition, bool Animate)>? _batch;

    public event TypedEventHandler<ItemCollectionTransitionProvider, ItemCollectionTransitionCompletedEventArgs>?
        TransitionCompleted;

    public bool ShouldAnimate(ItemCollectionTransition transition)
    {
        ArgumentNullException.ThrowIfNull(transition);
        return ShouldAnimateCore(transition);
    }

    public void QueueTransition(ItemCollectionTransition transition)
    {
        ArgumentNullException.ThrowIfNull(transition);
        Dispatcher.UIThread.VerifyAccess();
        bool animate = AnimationsEnabled() && ShouldAnimate(transition);
        if (_batch == null)
        {
            _batch = [];
            Dispatcher.UIThread.Post(Dispatch, DispatcherPriority.Render);
        }
        _batch.Add((transition, animate));
    }

    private void Dispatch()
    {
        // A handler may enqueue more transitions. Those belong to the next batch.
        var batch = _batch!;
        _batch = null;
        var accepted = batch.Where(entry => entry.Animate).Select(entry => entry.Transition).ToList();
        try
        {
            if (accepted.Count != 0) StartTransitions(accepted);
        }
        finally
        {
            foreach (var (transition, _) in batch)
                if (!transition.HasStarted) Complete(transition);
        }
    }

    protected abstract bool ShouldAnimateCore(ItemCollectionTransition transition);
    protected abstract void StartTransitions(IList<ItemCollectionTransition> transitions);

    internal void Complete(ItemCollectionTransition transition)
    {
        transition.Removal?.Dispose();
        TransitionCompleted?.Invoke(this, new(transition));
    }

    internal static bool AnimationsEnabled() => !OperatingSystem.IsWindows() ||
        !SystemParametersInfo(0x1042 /* SPI_GETCLIENTAREAANIMATION */, 0, out bool enabled, 0) || enabled;

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    private static extern bool SystemParametersInfo(uint action, uint parameter, out bool value, uint flags);
}
