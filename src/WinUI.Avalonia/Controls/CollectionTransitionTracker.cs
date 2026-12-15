using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Operation = WinUI.Avalonia.Controls.ItemCollectionTransitionOperation;
using Trigger = WinUI.Avalonia.Controls.ItemCollectionTransitionTriggers;

namespace WinUI.Avalonia.Controls;

/// <summary>Track only realized rows. Remap the previous layout by index before containers are recycled.</summary>
internal sealed class CollectionTransitionTracker : IDisposable
{
    private readonly record struct Row(Control Element, Rect Bounds);
    private readonly ItemsControl _owner;
    private readonly ItemCollectionTransitionProvider _provider;
    private Dictionary<int, Row> _rows = [];
    private Trigger _triggers;
    private bool _dirty = true;
    private bool _initial;

    public CollectionTransitionTracker(ItemsControl owner, ItemCollectionTransitionProvider provider)
    {
        _owner = owner;
        _provider = provider;
        owner.Items.CollectionChanged += CollectionChanged;
        owner.ContainerPrepared += Prepared;
        owner.ContainerClearing += Clearing;
        owner.LayoutUpdated += LayoutUpdated;
        owner.DetachedFromVisualTree += Detached;
        if (owner.IsAttachedToVisualTree() && owner.IsArrangeValid && owner.ItemsPanelRoot != null)
            Capture(false);
        else
            _initial = true;
    }

    public void Dispose()
    {
        _owner.Items.CollectionChanged -= CollectionChanged;
        _owner.ContainerPrepared -= Prepared;
        _owner.ContainerClearing -= Clearing;
        _owner.LayoutUpdated -= LayoutUpdated;
        _owner.DetachedFromVisualTree -= Detached;
        ForgetRows();
    }

    private void ForgetRows()
    {
        foreach (var row in _rows.Values) row.Element.PropertyChanged -= BoundsChanged;
        _rows.Clear();
        _triggers = 0;
    }

    private void Detached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        ForgetRows();
        _dirty = _initial = true;
    }

    private void Prepared(object? sender, ContainerPreparedEventArgs e) => _dirty = true;
    private void Clearing(object? sender, ContainerClearingEventArgs e) => _dirty = true;

    private void BoundsChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Visual.BoundsProperty) _dirty = true;
    }

    private void CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        _dirty = true;
        bool reset = e.Action == NotifyCollectionChangedAction.Reset;
        bool move = e.Action == NotifyCollectionChangedAction.Move;
        int oldCount = e.OldItems?.Count ?? 0;
        int newCount = e.NewItems?.Count ?? 0;
        int oldIndex = e.OldStartingIndex, newIndex = e.NewStartingIndex;
        if (oldCount > 0 && oldIndex < 0 || newCount > 0 && newIndex < 0) reset = true;
        if (reset) _triggers |= Trigger.CollectionChangeReset;
        else if (!move)
        {
            if (oldCount > 0) _triggers |= Trigger.CollectionChangeRemove;
            if (newCount > 0) _triggers |= Trigger.CollectionChangeAdd;
        }

        var remapped = new Dictionary<int, Row>(_rows.Count);
        foreach (var (index, row) in _rows)
        {
            bool inOldBlock = index >= oldIndex && index - oldIndex < oldCount;
            if (reset || inOldBlock && !move)
            {
                row.Element.PropertyChanged -= BoundsChanged;
                var reason = reset ? Trigger.CollectionChangeReset : Trigger.CollectionChangeRemove;
                var removal = _provider is LinedFlowLayoutItemCollectionTransitionProvider &&
                    ItemCollectionTransitionProvider.AnimationsEnabled()
                    ? RemovalVisual.Capture(_owner, row.Element) : null;
                _provider.QueueTransition(new(_provider, row.Element, Operation.Remove, reason) { Removal = removal });
                continue;
            }

            int next = index;
            if (move && inOldBlock) next = newIndex + (index - oldIndex);
            else
            {
                if (index >= oldIndex + oldCount) next -= oldCount;
                if (next >= newIndex) next += newCount;
            }
            remapped[next] = row;
        }
        _rows = remapped;
    }

    private void LayoutUpdated(object? sender, EventArgs e)
    {
        if (_dirty && _owner.IsArrangeValid && _owner.ItemsPanelRoot != null) Capture(true);
    }

    private void Capture(bool animate)
    {
        _dirty = false;
        var next = new Dictionary<int, Row>();
        var trigger = _triggers == 0 ? Trigger.LayoutTransition : _triggers;
        foreach (var element in _owner.GetRealizedContainers())
        {
            int index = _owner.IndexFromContainer(element);
            if (index < 0 || !element.IsVisible) continue;
            var bounds = element.Bounds;
            next[index] = new(element, bounds);
            if (!animate) continue;
            if (_rows.TryGetValue(index, out var previous))
            {
                if (bounds != previous.Bounds && bounds.Width > 0 && bounds.Height > 0)
                    _provider.QueueTransition(new(_provider, element, Operation.Move, trigger, previous.Bounds, bounds));
            }
            else if (_initial || (_triggers & (Trigger.CollectionChangeAdd | Trigger.CollectionChangeReset)) != 0)
            {
                // Newly realized rows during an ordinary scroll have no collection transition.
                var reason = trigger & ~Trigger.CollectionChangeRemove;
                _provider.QueueTransition(new(_provider, element, Operation.Add, reason));
            }
        }
        ForgetRows();
        _rows = next;
        foreach (var row in _rows.Values) row.Element.PropertyChanged += BoundsChanged;
        _initial = false;
    }
}

/// <summary>Keep the removed item's painted surface independent of the recycled container.</summary>
internal sealed class RemovalVisual : IDisposable
{
    private readonly Canvas _overlay = new() { IsHitTestVisible = false };
    private readonly RenderTargetBitmap _snapshot;
    private readonly AdornerLayer _layer;
    public Image Image { get; }

    private RemovalVisual(ItemsControl owner, AdornerLayer layer, RenderTargetBitmap snapshot, Rect rect)
    {
        _snapshot = snapshot;
        _layer = layer;
        Image = new Image { Source = snapshot, Width = rect.Width, Height = rect.Height };
        Canvas.SetLeft(Image, rect.X);
        Canvas.SetTop(Image, rect.Y);
        _overlay.Children.Add(Image);
        AdornerLayer.SetAdornedElement(_overlay, owner);
        AdornerLayer.SetIsClipEnabled(_overlay, true);
        layer.Children.Add(_overlay);
    }

    public static RemovalVisual? Capture(ItemsControl owner, Control row)
    {
        if (AdornerLayer.GetAdornerLayer(owner) is not { } layer ||
            row.TranslatePoint(default, owner) is not { } origin ||
            TopLevel.GetTopLevel(owner) is not { } top) return null;
        var rect = new Rect(origin, row.Bounds.Size);
        if (!rect.Intersects(new Rect(owner.Bounds.Size)) || rect.Width <= 0 || rect.Height <= 0) return null;
        var scale = top.RenderScaling;
        var pixels = PixelSize.FromSize(rect.Size, scale);
        var snapshot = new RenderTargetBitmap(pixels, new Vector(96 * scale, 96 * scale));
        try
        {
            snapshot.Render(row);
            return new RemovalVisual(owner, layer, snapshot, rect);
        }
        catch
        {
            snapshot.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        if (!_layer.Children.Remove(_overlay)) return;
        Image.Source = null;
        _snapshot.Dispose();
    }
}
