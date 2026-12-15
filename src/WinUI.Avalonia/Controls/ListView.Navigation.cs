using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public enum ScrollIntoViewAlignment { Default, Leading }

public partial class ListViewBase
{
    public SemanticZoom? SemanticZoomOwner { get; set; }
    public bool IsActiveView { get; set; } = true;
    public bool IsZoomedInView { get; set; }
    public void InitializeViewChange() => PseudoClasses.Set(":changingview", true);
    public void CompleteViewChange() => PseudoClasses.Set(":changingview", false);

    public void StartViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination)
    {
        var container = source.Item != null ? ContainerFromItem(source.Item) : ContainerFromIndex(SelectedIndex);
        container ??= GetRealizedContainers().FirstOrDefault(c =>
            c.TranslatePoint(default, this) is { } p && p.Y + c.Bounds.Height > 0);
        if (container == null) return;
        source.Item ??= ItemFromContainer(container);
        source.Bounds = new Rect(container.TranslatePoint(default, this) ?? default, container.Bounds.Size);
        destination.Item ??= source.Item is ListViewGroupHeader header ? header.Group : source.Item;
    }

    public void StartViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination) => MakeVisible(destination);
    public void CompleteViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination) => IsActiveView = false;
    public void CompleteViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination)
    {
        IsActiveView = true;
        MakeVisible(destination);
    }

    public void MakeVisible(SemanticZoomLocation item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Item == null) return;
        var target = Items.Contains(item.Item) ? item.Item :
            Items.OfType<ListViewGroupHeader>().FirstOrDefault(h => Equals(h.Group, item.Item) || Equals(h.Key, item.Item));
        if (target != null) ScrollIntoView(target, ScrollIntoViewAlignment.Leading);
    }

    public void ScrollIntoView(object item, ScrollIntoViewAlignment alignment)
    {
        base.ScrollIntoView(item);
        if (alignment != ScrollIntoViewAlignment.Leading) return;
        Dispatcher.UIThread.Post(() =>
        {
            if (_scrollViewer == null || ContainerFromItem(item) is not { } container ||
                container.TranslatePoint(default, _scrollViewer) is not { } position) return;
            var offset = _scrollViewer.Offset;
            bool horizontal = ItemsPanelRoot is VirtualizingItemsPanel { Vertical: false };
            _scrollViewer.Offset = horizontal ? offset.WithX(offset.X + position.X) : offset.WithY(offset.Y + position.Y);
        }, DispatcherPriority.Loaded);
    }

    private Control? AnimationTarget(object item, string? elementName)
    {
        var container = ContainerFromItem(item);
        if (string.IsNullOrEmpty(elementName)) return container;
        return container?.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Name == elementName);
    }

    public ConnectedAnimation? PrepareConnectedAnimation(string key, object item, string? elementName = null)
    {
        var target = AnimationTarget(item, elementName);
        return target == null ? null : ConnectedAnimationService.GetForCurrentView(this)?.PrepareToAnimate(key, target);
    }

    public async Task<bool> TryStartConnectedAnimationAsync(ConnectedAnimation animation, object item, string? elementName = null)
    {
        ArgumentNullException.ThrowIfNull(animation);
        if (!Items.Contains(item) || !this.IsAttachedToVisualTree()) return false;
        base.ScrollIntoView(item);
        await Dispatcher.UIThread.InvokeAsync(UpdateLayout, DispatcherPriority.Loaded);
        return AnimationTarget(item, elementName) is { } target && animation.TryStart(target);
    }
}
