using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public partial class TabView
{
    public static readonly StyledProperty<IDataTemplate?> TabStripHeaderTemplateProperty =
        AvaloniaProperty.Register<TabView, IDataTemplate?>(nameof(TabStripHeaderTemplate));
    public static readonly StyledProperty<IDataTemplate?> TabStripFooterTemplateProperty =
        AvaloniaProperty.Register<TabView, IDataTemplate?>(nameof(TabStripFooterTemplate));
    public static readonly StyledProperty<IDataTemplateSelector?> TabItemTemplateSelectorProperty =
        AvaloniaProperty.Register<TabView, IDataTemplateSelector?>(nameof(TabItemTemplateSelector));
    public static readonly StyledProperty<bool> CanDragTabsProperty =
        AvaloniaProperty.Register<TabView, bool>(nameof(CanDragTabs));
    public static readonly StyledProperty<bool> AllowDropTabsProperty =
        AvaloniaProperty.Register<TabView, bool>(nameof(AllowDropTabs), true);
    public static readonly DirectProperty<TabView, TabViewItem?> SelectedTabProperty =
        AvaloniaProperty.RegisterDirect<TabView, TabViewItem?>(nameof(SelectedTab), view => view.SelectedTab);

    public IDataTemplate? TabStripHeaderTemplate
    {
        get => GetValue(TabStripHeaderTemplateProperty);
        set => SetValue(TabStripHeaderTemplateProperty, value);
    }

    public IDataTemplate? TabStripFooterTemplate
    {
        get => GetValue(TabStripFooterTemplateProperty);
        set => SetValue(TabStripFooterTemplateProperty, value);
    }

    public IDataTemplateSelector? TabItemTemplateSelector
    {
        get => GetValue(TabItemTemplateSelectorProperty);
        set => SetValue(TabItemTemplateSelectorProperty, value);
    }

    public bool CanDragTabs
    {
        get => GetValue(CanDragTabsProperty);
        set => SetValue(CanDragTabsProperty, value);
    }

    public bool AllowDropTabs
    {
        get => GetValue(AllowDropTabsProperty);
        set => SetValue(AllowDropTabsProperty, value);
    }

    private TabViewItem? _selectedTab;
    public TabViewItem? SelectedTab => _selectedTab;

    private void UpdateSelectedTab()
    {
        var tab = SelectedItem as TabViewItem ?? (SelectedIndex < 0 ? null : ContainerFromIndex(SelectedIndex) as TabViewItem);
        if (!SetAndRaise(SelectedTabProperty, ref _selectedTab, tab)) return;
        tab?.BringIntoView();
    }

    public event EventHandler<TabViewTabDragStartingEventArgs>? TabDragStarting;
    public event EventHandler<TabViewTabDragCompletedEventArgs>? TabDragCompleted;
    public event EventHandler<TabViewStripDragEventArgs>? TabStripDragOver;
    public event EventHandler<TabViewStripDragEventArgs>? TabStripDrop;
    public event EventHandler<TabViewTabTearOutWindowRequestedEventArgs>? TabTearOutWindowRequested;
    public event EventHandler<TabViewTabTearOutRequestedEventArgs>? TabTearOutRequested;
    public event EventHandler<TabViewExternalTornOutTabsDroppingEventArgs>? ExternalTornOutTabsDropping;
    public event EventHandler<TabViewExternalTornOutTabsDroppedEventArgs>? ExternalTornOutTabsDropped;

    private IList? MutableItems => (ItemsSource == null ? Items : ItemsSource as IList) is
        { IsReadOnly: false, IsFixedSize: false } list ? list : null;

    private TabViewItem? _pressedTab;
    private TabViewItem? _dropTarget;
    private Point _dragStart;
    private IPointer? _pointer;
    private TabViewTabDragStartingEventArgs? _drag;

    private void OnTabPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_pointer != null || e.Source is not Visual source) return;
        var item = source.FindAncestorOfType<TabViewItem>(includeSelf: true);
        if (item?.ParentTabView != this || source.FindAncestorOfType<Button>(includeSelf: true) != null) return;
        var properties = e.GetCurrentPoint(this).Properties;
        if (properties.IsMiddleButtonPressed && item.IsClosable)
        {
            CloseTab(item);
            e.Handled = true;
            return;
        }
        if (!properties.IsLeftButtonPressed || (!CanReorderTabs && !CanDragTabs && !CanTearOutTabs)) return;
        _pressedTab = item;
        _pointer = e.Pointer;
        _dragStart = e.GetPosition(this);
    }

    private void OnTabPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_pressedTab is not { } tab || _pointer != e.Pointer) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            CancelDrag();
            return;
        }
        var position = e.GetPosition(this);
        if (_drag == null)
        {
            var diff = position - _dragStart;
            if (Math.Abs(diff.X) + Math.Abs(diff.Y) < 8) return;
            var drag = new TabViewTabDragStartingEventArgs(ItemFromContainer(tab) ?? tab, tab);
            if (CanDragTabs) TabDragStarting?.Invoke(this, drag);
            if (drag.Cancel || tab.ParentTabView != this)
            {
                CancelDrag();
                return;
            }
            _drag = drag;
            tab.Classes.Add("dragging");
            e.Pointer.Capture(this);
        }
        var (target, index) = FindTarget(position);
        var drop = target?.DragOver(this, _drag, index);
        var next = drop == null || drop.DragEffects == DragDropEffects.None ? null : target?.ContainerFromIndex(index) as TabViewItem;
        if (_dropTarget != next)
        {
            _dropTarget?.Classes.Remove("dropTarget");
            _dropTarget = next;
            _dropTarget?.Classes.Add("dropTarget");
        }
        tab.Classes.Set("tearingOut", target == null && CanTearOutTabs);
        e.Handled = true;
    }

    private (TabView? Target, int Index) FindTarget(Point position)
    {
        var root = TopLevel.GetTopLevel(this);
        if (root == null || this.TranslatePoint(position, root) is not { } local) return (null, -1);
        var screen = root.PointToScreen(local);
        if (!new Rect(root.Bounds.Size).Contains(local) &&
            Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            foreach (var window in desktop.Windows.Reverse())
            {
                if (!window.IsVisible || window == root) continue;
                var p = window.PointToClient(screen);
                if (!new Rect(window.Bounds.Size).Contains(p)) continue;
                root = window;
                local = p;
                break;
            }
        }
        var target = root.GetVisualAt(local)?.FindAncestorOfType<TabView>(includeSelf: true);
        if (target?._stripScroll is not { } strip || root.TranslatePoint(local, strip) is not { } hit ||
            !new Rect(strip.Bounds.Size).Inflate(4).Contains(hit)) return (null, -1);
        for (int i = 0; i < target.ItemCount; i++)
        {
            if (target.ContainerFromIndex(i) is not TabViewItem current) continue;
            var center = current.TranslatePoint(new Rect(current.Bounds.Size).Center, strip);
            if (center != null && (target.FlowDirection == global::Avalonia.Media.FlowDirection.RightToLeft
                ? hit.X > center.Value.X : hit.X < center.Value.X)) return (target, i);
        }
        return (target, target.ItemCount);
    }

    private TabViewStripDragEventArgs? DragOver(TabView source, TabViewTabDragStartingEventArgs drag, int index)
    {
        if (!AllowDropTabs || (source == this ? !CanReorderTabs : !source.CanDragTabs && !source.CanTearOutTabs)) return null;
        var args = new TabViewStripDragEventArgs(source, drag, index);
        TabStripDragOver?.Invoke(this, args);
        return args;
    }

    private void OnTabPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_pointer != e.Pointer) return;
        var drag = _drag;
        var position = e.GetPosition(this);
        ClearDrag();
        if (drag == null) return;
        e.Handled = true;
        var result = DragDropEffects.None;
        try
        {
            var (target, index) = FindTarget(position);
            if (target == null)
            {
                if (!new Rect(Bounds.Size).Contains(position) && (CanDragTabs || CanTearOutTabs))
                    result = DropOutside(drag, position);
                return;
            }
            var drop = target.DragOver(this, drag, index);
            if (drop == null || drop.DragEffects == DragDropEffects.None) return;
            target.TabStripDrop?.Invoke(target, drop);
            if (drop.Handled) result = drop.DragEffects;
            else if (drop.DragEffects.HasFlag(DragDropEffects.Move) && MoveTab(drag.Tab, target, index))
                result = DragDropEffects.Move;
        }
        finally { NotifyCompleted(drag, result); }
    }

    public bool MoveTab(TabViewItem tab, TabView target, int dropIndex)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (!target.AllowDropTabs || tab.ParentTabView != this ||
            (target == this ? !CanReorderTabs : !CanDragTabs && !CanTearOutTabs)) return false;
        var start = IndexFromContainer(tab);
        if (start < 0 || MutableItems is not { } source || target.MutableItems is not { } destination ||
            source[start] is not { } item || (source == destination && this != target)) return false;
        if (target != this && destination.GetType().GetInterfaces().Any(t =>
            t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IList<>) &&
            !t.GetGenericArguments()[0].IsInstanceOfType(item))) return false;
        dropIndex = Math.Clamp(dropIndex, 0, destination.Count);
        var external = target != this && CanTearOutTabs;
        if (external)
        {
            var dropping = new TabViewExternalTornOutTabsDroppingEventArgs(item, tab, dropIndex)
                { AllowDrop = target.CanTearOutTabs };
            target.ExternalTornOutTabsDropping?.Invoke(target, dropping);
            if (!dropping.AllowDrop || tab.ParentTabView != this || target.MutableItems != destination ||
                MutableItems != source || IndexFromContainer(tab) != start || dropIndex > destination.Count) return false;
        }
        if (target == this && dropIndex > start) dropIndex--;
        if (target == this && dropIndex == start) return false;

        source.RemoveAt(start);
        try { destination.Insert(dropIndex, item); }
        catch
        {
            if (!destination.Contains(item)) source.Insert(start, item);
            throw;
        }
        target.SetCurrentValue(SelectedIndexProperty, dropIndex);
        if (external)
            target.ExternalTornOutTabsDropped?.Invoke(target, new(item, tab, dropIndex));
        return true;
    }

    private DragDropEffects DropOutside(TabViewTabDragStartingEventArgs drag, Point position)
    {
        if (CanTearOutTabs && TabTearOutWindowRequested != null)
        {
            var request = new TabViewTabTearOutWindowRequestedEventArgs(drag.Item, drag.Tab, this.PointToScreen(position));
            TabTearOutWindowRequested.Invoke(this, request);
            if (request.NewWindowId == null) return DragDropEffects.None;
            TabTearOutRequested?.Invoke(this, new(drag.Item, drag.Tab, request.NewWindowId));
            return IndexFromContainer(drag.Tab) < 0 ? DragDropEffects.Move : DragDropEffects.None;
        }

        var args = new TabViewTabDroppedOutsideEventArgs(drag.Tab, position) { RoutedEvent = TabDroppedOutsideEvent };
        RaiseEvent(args);
        if (!args.Handled) return DragDropEffects.None;
        if (IndexFromContainer(drag.Tab) >= 0) RemoveTab(drag.Tab);
        return DragDropEffects.Move;
    }

    private void NotifyCompleted(TabViewTabDragStartingEventArgs drag, DragDropEffects result)
    {
        if (CanDragTabs) TabDragCompleted?.Invoke(this, new(drag.Item, drag.Tab, result));
    }

    private void ClearDrag()
    {
        _dropTarget?.Classes.Remove("dropTarget");
        _pressedTab?.Classes.Remove("dragging");
        _pressedTab?.Classes.Remove("tearingOut");
        var pointer = _pointer;
        _drag = null;
        _dropTarget = null;
        _pressedTab = null;
        _pointer = null;
        if (pointer?.Captured == this) pointer.Capture(null);
    }

    private void CancelDrag()
    {
        var drag = _drag;
        ClearDrag();
        if (drag != null) NotifyCompleted(drag, DragDropEffects.None);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (_pointer == e.Pointer && e.Pointer.Captured != this) CancelDrag();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        CancelDrag();
        base.OnDetachedFromVisualTree(e);
    }
}
