using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public partial class NavigationView
{
    private bool _changingPane;
    private bool _building;
    private bool _selectionApplied;
    private bool _wasOpen;
    private readonly HashSet<NavigationViewItem> _restoreExpansion = new();
    private readonly List<NavigationViewItemBase> _roots = new();

    private IEnumerable<NavigationViewItemBase> Containers()
    {
        foreach (var root in _roots)
            foreach (var item in Descendants(root)) yield return item;
    }

    private static IEnumerable<NavigationViewItemBase> Descendants(NavigationViewItemBase item)
    {
        yield return item;
        if (item is not NavigationViewItem parent) yield break;
        foreach (var child in parent.ChildContainers)
            foreach (var nested in Descendants(child)) yield return nested;
    }

    public object? MenuItemFromContainer(AvaloniaObject container) =>
        container is NavigationViewItemBase item && item.Owner == this
            ? item is NavigationViewItem nav ? SelectionValue(nav) : item
            : null;

    public NavigationViewItemBase? ContainerFromMenuItem(object? item)
    {
        if (item == null) return null;
        foreach (var container in Containers())
            if (ReferenceEquals(container, item) ||
                container is NavigationViewItem nav && Equals(nav.DataItem, item)) return container;
        return null;
    }

    public void Expand(NavigationViewItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Owner != this || !item.HasChildren) return;
        if (!IsPaneOpen && EffectiveDisplayMode == NavigationViewPaneDisplayMode.LeftMinimal)
            SetCurrentValue(IsPaneOpenProperty, true);
        item.SetCurrentValue(NavigationViewItem.IsExpandedProperty, true);
    }

    public void Collapse(NavigationViewItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _restoreExpansion.Remove(item);
        if (item.Owner == this) item.SetCurrentValue(NavigationViewItem.IsExpandedProperty, false);
    }

    internal void OnExpansionChanged(NavigationViewItem item)
    {
        if (item.IsExpanded)
            Expanding?.Invoke(this, new NavigationViewItemExpandingEventArgs(item));
        else
            Collapsed?.Invoke(this, new NavigationViewItemCollapsedEventArgs(item));
    }

    internal void OnChildrenRebuilt()
    {
        if (_building || _menuPanel == null) return;
        _restoreExpansion.RemoveWhere(item => item.Owner != this);
        ApplyLayout();
        ReconcileSelection();
    }

    internal void OnContainerSelection(NavigationViewItem item)
    {
        if (_building || _applyingSelection) return;
        if (item.IsSelected) SetCurrentValue(SelectedItemProperty, SelectionValue(item));
        else if (Equals(SelectionValue(item), SelectedItem)) SetCurrentValue(SelectedItemProperty, null);
    }

    private void ReconcileSelection()
    {
        if (_selectionApplied && SelectedItem != null && ContainerFromMenuItem(SelectedItem) == null &&
            !Containers().OfType<NavigationViewItem>().Any(c => c.DataItem == null && Equals(c.Content, SelectedItem)))
            SetCurrentValue(SelectedItemProperty, null);
        else ApplySelection(raiseEvent: false);
    }

    private void UpdateDisplayMode()
    {
        var mode = EffectiveDisplayMode switch
        {
            NavigationViewPaneDisplayMode.Left => NavigationViewDisplayMode.Expanded,
            NavigationViewPaneDisplayMode.LeftCompact => NavigationViewDisplayMode.Compact,
            _ => NavigationViewDisplayMode.Minimal
        };
        if (DisplayMode == mode) return;
        DisplayMode = mode;
        DisplayModeChanged?.Invoke(this, new NavigationViewDisplayModeChangedEventArgs(mode));
    }

    private void ChangePane()
    {
        if (_changingPane) return;
        _changingPane = true;
        try
        {
            var opening = IsPaneOpen;
            if (opening)
            {
                PaneOpening?.Invoke(this, EventArgs.Empty);
                if (IsPaneOpen)
                {
                    foreach (var item in _restoreExpansion.ToArray())
                        if (item.Owner == this && item.HasChildren) item.SetCurrentValue(NavigationViewItem.IsExpandedProperty, true);
                    _restoreExpansion.Clear();
                }
            }
            else
            {
                var closing = new NavigationViewPaneClosingEventArgs();
                PaneClosing?.Invoke(this, closing);
                if (closing.Cancel && IsPaneVisible) SetCurrentValue(IsPaneOpenProperty, true);
                if (!IsPaneOpen)
                {
                    foreach (var item in Containers().OfType<NavigationViewItem>().Where(i => i.IsExpanded).ToArray())
                    {
                        _restoreExpansion.Add(item);
                        item.SetCurrentValue(NavigationViewItem.IsExpandedProperty, false);
                    }
                }
            }
            ApplyLayout();
            if (opening != IsPaneOpen) return;
        }
        finally { _changingPane = false; }
        if (IsPaneOpen) PaneOpened?.Invoke(this, EventArgs.Empty);
        else PaneClosed?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateSettings()
    {
        var top = EffectiveDisplayMode == NavigationViewPaneDisplayMode.Top;
        var visible = IsPaneVisible;
        var settings = TemplateSettings;
        settings.OpenPaneLength = OpenPaneLength;
        settings.PaneToggleButtonWidth = CompactPaneLength;
        settings.SmallerPaneToggleButtonWidth = Math.Max(0, CompactPaneLength - 8);
        settings.SingleSelectionFollowsFocus = SelectionFollowsFocus == NavigationViewSelectionFollowsFocus.Enabled;
        settings.TopPaneVisibility = top && visible ? Visibility.Visible : Visibility.Collapsed;
        settings.LeftPaneVisibility = !top && visible ? Visibility.Visible : Visibility.Collapsed;
        settings.PaneToggleButtonVisibility = !top && IsPaneToggleButtonVisible ? Visibility.Visible : Visibility.Collapsed;
        settings.BackButtonVisibility = IsBackButtonVisible == NavigationViewBackButtonVisible.Visible ? Visibility.Visible : Visibility.Collapsed;
        settings.OverflowButtonVisibility = _topOverflowButton?.IsVisible == true ? Visibility.Visible : Visibility.Collapsed;
        var padding = 0d;
        if (IsTitleBarAutoPaddingEnabled && TopLevel.GetTopLevel(this) is Window { ExtendClientAreaToDecorationsHint: true } window &&
            this.TranslatePoint(default, window) is { } origin)
            padding = Math.Max(0, Math.Max(window.ExtendClientAreaTitleBarHeightHint, window.WindowDecorationMargin.Top) - Math.Max(0, origin.Y));
        settings.TopPadding = padding;
        if (_root != null) _root.Margin = new Thickness(0, padding, 0, 0);
    }

    public bool TryShoulderNavigate(bool forward)
    {
        if (ShoulderNavigationEnabled == NavigationViewShoulderNavigationEnabled.Never ||
            (ShoulderNavigationEnabled == NavigationViewShoulderNavigationEnabled.WhenSelectionFollowsFocus &&
             SelectionFollowsFocus != NavigationViewSelectionFollowsFocus.Enabled)) return false;
        var items = EnumerateMenuItems().Where(item => item.IsEffectivelyEnabled && item.SelectsOnInvoked && !item.IsSettingsItem).ToArray();
        if (items.Length == 0) return false;
        var index = Array.FindIndex(items, item => item.IsSelected || item.IsChildSelected);
        var next = index == -1 ? (forward ? 0 : items.Length - 1) : index + (forward ? 1 : -1);
        if ((uint)next >= (uint)items.Length) return false;
        SetCurrentValue(SelectedItemProperty, SelectionValue(items[next]));
        if (items[next].IsEffectivelyVisible) items[next].Focus(NavigationMethod.Directional);
        return true;
    }
}
