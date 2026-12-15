using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using Xunit;
using Operation = WinUI.Avalonia.Controls.ItemCollectionTransitionOperation;
using Trigger = WinUI.Avalonia.Controls.ItemCollectionTransitionTriggers;
using SourceView = WinUI.Avalonia.Controls.ItemsSourceView;

namespace WinUI.Avalonia.Tests;

public sealed class CollectionTransitionTests : IDisposable
{
    private readonly Window _window = new() { Width = 480, Height = 350 };
    private readonly ObservableCollection<string> _data = new() { "one", "two", "three" };

    private sealed class Provider : ItemCollectionTransitionProvider
    {
        public Func<ItemCollectionTransition, bool> Accept { get; set; } = _ => true;
        public List<ItemCollectionTransition> Started { get; } = [];
        public bool Start { get; set; } = true;
        public List<ItemCollectionTransitionCompletedEventArgs> Completed { get; } = [];
        public Provider() => TransitionCompleted += (_, args) => Completed.Add(args);
        protected override bool ShouldAnimateCore(ItemCollectionTransition transition) => Accept(transition);
        protected override void StartTransitions(IList<ItemCollectionTransition> transitions)
        {
            Started.AddRange(transitions);
            if (!Start) return;
            foreach (var transition in transitions)
            {
                var progress = transition.Start();
                Assert.Same(progress, transition.Start());
                Assert.Same(transition, progress.Transition);
                progress.Complete();
            }
        }
    }

    private ItemsControl Show(bool useItemsView = false)
    {
        ItemsControl control = useItemsView ? new ItemsView() : new ItemsRepeater();
        control.ItemsSource = _data;
        control.ItemTemplate = new FuncDataTemplate<string>((item, _) =>
            new Border { Height = 50, Background = Brushes.CornflowerBlue, Child = new TextBlock { Text = item } });
        _window.Content = control;
        _window.Show();
        Pump();
        return control;
    }

    private void Pump()
    {
        for (int i = 0; i < 3; i++)
        {
            _window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }

    public void Dispose() => _window.Close();

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void BatchContainsRemovedInsertedAndShiftedElements(bool itemsView)
    {
        var view = Show(itemsView);
        var provider = new Provider();
        if (view is ItemsView items) items.ItemTransitionProvider = provider;
        else ((ItemsRepeater)view).ItemTransitionProvider = provider;
        var old = view.ContainerFromIndex(0)!.Bounds;
        _data.RemoveAt(1);
        _data.Insert(0, "zero");
        Assert.Empty(provider.Completed);
        Pump();
        var added = Assert.Single(provider.Completed, e => e.Transition.Operation == Operation.Add);
        Assert.Equal(Trigger.CollectionChangeAdd, added.Transition.Triggers);
        Assert.Same(view.ContainerFromIndex(0), added.Element);
        var removed = Assert.Single(provider.Completed, e => e.Transition.Operation == Operation.Remove);
        Assert.Equal(Trigger.CollectionChangeRemove, removed.Transition.Triggers);
        var moved = Assert.Single(provider.Completed, e => e.Transition.Operation == Operation.Move);
        Assert.Equal(Trigger.CollectionChangeAdd | Trigger.CollectionChangeRemove, moved.Transition.Triggers);
        Assert.Equal(old, moved.Transition.OldBounds);
        Assert.Equal(view.ContainerFromIndex(1)!.Bounds, moved.Transition.NewBounds);
        Assert.True(moved.Transition.NewBounds.Y > old.Y);
    }

    [AvaloniaFact]
    public void SkippedAndUnstartedTransitionsCompleteAndCanBeQueuedAgain()
    {
        var repeater = (ItemsRepeater)Show();
        var provider = new Provider { Accept = _ => false };
        repeater.ItemTransitionProvider = provider;
        _data.Add("four");
        Pump();
        var added = Assert.Single(provider.Completed, e => e.Transition.Operation == Operation.Add);
        Assert.False(added.Transition.HasStarted);
        Assert.Empty(provider.Started);
        var other = new Provider { Start = false };
        other.QueueTransition(added.Transition);
        Assert.Empty(other.Completed);
        Pump();
        Assert.Same(added.Transition, Assert.Single(other.Completed).Transition);
        Assert.False(added.Transition.HasStarted);
        var progress = added.Transition.Start();
        Assert.True(added.Transition.HasStarted);
        Assert.Same(added.Element, progress.Element);
        int before = provider.Completed.Count;
        progress.Complete();
        Assert.Equal(before + 1, provider.Completed.Count);
    }

    [AvaloniaFact]
    public async Task LinedProviderReleasesRemovedVisualAndRestoresLocalValues()
    {
        var repeater = (ItemsRepeater)Show();
        var provider = new LinedFlowLayoutItemCollectionTransitionProvider();
        var completed = new List<ItemCollectionTransition>();
        provider.TransitionCompleted += (_, e) => completed.Add(e.Transition);
        repeater.ItemTransitionProvider = provider;
        var first = repeater.ContainerFromIndex(0)!;
        var original = new ScaleTransform(1, 1);
        first.RenderTransform = original;
        first.Opacity = .7;
        var layer = AdornerLayer.GetAdornerLayer(repeater)!;
        int before = layer.Children.Count;
        _data.RemoveAt(1);
        _data.Insert(0, "zero");
        Pump();
        bool animated = first.RenderTransform is TransformGroup;
        Assert.Equal(ItemCollectionTransitionProvider.AnimationsEnabled(), animated);
        if (animated) Assert.True(layer.Children.Count > before);
        await Task.Delay(430);
        Pump();
        Assert.Equal(before, layer.Children.Count);
        Assert.Same(original, first.RenderTransform);
        Assert.Equal(.7, first.Opacity);
        Assert.Contains(completed, t => t.Operation == Operation.Remove);
        Assert.Contains(completed, t => t.Operation == Operation.Add);
        Assert.Contains(completed, t => t.Operation == Operation.Move);
        Assert.All(completed, transition => Assert.Equal(animated, transition.HasStarted));
        Assert.All(repeater.GetRealizedContainers(), row => Assert.Null(row.Clip));
    }

    [AvaloniaFact]
    public void KeyMappingFollowsTheActiveSourceAndViewForwardsChanges()
    {
        var keyed = new Keys { "A", "B", "C" };
        var view = new SourceView(keyed);
        Assert.True(view.HasKeyIndexMapping);
        Assert.Equal("B", view.KeyFromIndex(1));
        Assert.Equal(2, view.IndexFromKey("C"));
        int changes = 0;
        view.CollectionChanged += (_, _) => changes++;
        keyed.Move(0, 2);
        Assert.Equal("A", view.GetAt(2));
        Assert.Equal(1, changes);
        var repeater = new ItemsRepeater { ItemsSource = keyed };
        Assert.Equal(2, repeater.ItemsSourceView.IndexFromKey("A"));
        repeater.ItemsSource = _data;
        Assert.False(repeater.ItemsSourceView.HasKeyIndexMapping);
        Assert.Throws<NotImplementedException>(() => repeater.ItemsSourceView.KeyFromIndex(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => view.GetAt(view.Count));
    }

    private sealed class Keys : ObservableCollection<string>, IKeyIndexMapping
    {
        public string KeyFromIndex(int index) => this[index];
        public int IndexFromKey(string key) => IndexOf(key);
    }
}
