using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using MenuFlyout = WinUI.Avalonia.Controls.MenuFlyout;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class NavigationTests : IDisposable
{
    private readonly Window _window = new() { Width = 1060, Height = 680 };
    private readonly NavigationView _nav = new() { PaneDisplayMode = NavigationViewPaneDisplayMode.Left };

    private void Show()
    {
        _window.Content = _nav;
        _window.Show();
        Layout();
    }

    private void Layout()
    {
        for (var i = 0; i < 5; i++)
        {
            Dispatcher.UIThread.RunJobs();
            _window.UpdateLayout();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }

    private T Part<T>(string name) where T : Control =>
        _nav.GetVisualDescendants().OfType<T>().Single(c => c.Name == "PART_" + name);
    private NavigationViewItem Container(object item) => Assert.IsType<NavigationViewItem>(_nav.ContainerFromMenuItem(item));

    [AvaloniaFact]
    public void FooterAndNestedDataStayInSyncWhenReplacedOrRemoved()
    {
        var children = new ObservableCollection<string> { "April", "May" };
        var footer = new ObservableCollection<string> { "Support" };
        var parent = new NavigationViewItem { Content = "Archive", MenuItemsSource = children };
        _nav.MenuItems.Add(parent);
        _nav.FooterMenuItemsSource = footer;
        _nav.SelectedItem = "May";
        Show();
        var settings = _nav.SettingsItem;
        Assert.True(Container("May").IsSelected && parent.IsChildSelected);
        var old = Container("May");
        children.Insert(0, "March");
        Assert.Null(_nav.MenuItemFromContainer(old));
        Assert.Equal("May", _nav.MenuItemFromContainer(Container("May")));
        _nav.SelectedItem = null;
        Assert.False(Container("May").IsSelected || parent.IsChildSelected);
        var first = Container("Support");
        first.IsSelected = true;
        Assert.Equal("Support", _nav.SelectedItem);
        footer.RemoveAt(0);
        Assert.Null(_nav.SelectedItem);
        Assert.Null(_nav.MenuItemFromContainer(first));
        _nav.FooterMenuItemsSource = new[] { "Contact" };
        var contact = Container("Contact");
        footer.Add("Old");
        Assert.Same(contact, Container("Contact"));
        Assert.Same(settings, _nav.SettingsItem);
        Assert.Null(_nav.ContainerFromMenuItem("Old"));
    }

    [AvaloniaTheory]
    [InlineData(NavigationViewPaneDisplayMode.Top)]
    [InlineData(NavigationViewPaneDisplayMode.LeftCompact)]
    public void CollapsedNavigationHostsChildDataOutsideTheStrip(NavigationViewPaneDisplayMode mode)
    {
        _nav.PaneDisplayMode = mode;
        var parent = new NavigationViewItem { Content = "Account", Icon = new SymbolIcon { Symbol = Symbol.Home } };
        parent.MenuItems.Add("Profile");
        _nav.MenuItems.Add(parent);
        Show();
        _nav.Expand(parent);
        Layout();
        var popup = parent.GetVisualDescendants().OfType<global::Avalonia.Controls.Primitives.Popup>()
            .Single(p => p.Name == "PART_ChildrenPopup" && p.TemplatedParent == parent);
        Assert.True(popup.IsOpen);
        var child = Container("Profile");
        Assert.True(child.IsEffectivelyVisible);
        Assert.True(child.Bounds.Width >= 150);
        child.Focus();
        _window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        _window.KeyReleaseQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Layout();
        Assert.False(parent.IsExpanded);
        _nav.Expand(parent);
        Layout();
        child.Focus();
        _window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        _window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Layout();
        Assert.Equal("Profile", _nav.SelectedItem);
        Assert.True(parent.IsChildSelected);
        Assert.False(popup.IsOpen);
        _nav.PaneDisplayMode = NavigationViewPaneDisplayMode.Left;
        _nav.Expand(parent);
        Layout();
        Assert.True(child.IsEffectivelyVisible);
        Assert.False(popup.IsOpen);
    }

    [AvaloniaFact]
    public void DeferredChildrenExpandOnceAndRetainAncestorSelection()
    {
        var parent = new NavigationViewItem { Content = "Account", HasUnrealizedChildren = true };
        _nav.MenuItems.Add(parent);
        Show();
        var calls = new List<string>();
        _nav.Expanding += (_, e) =>
        {
            Assert.Same(parent, e.ExpandingItemContainer);
            Assert.True(parent.IsExpanded);
            calls.Add("expand");
            if (!parent.HasUnrealizedChildren) return;
            parent.MenuItems.Add("Profile");
            parent.HasUnrealizedChildren = false;
        };
        _nav.Collapsed += (_, e) => { Assert.Same(parent, e.CollapsedItem); calls.Add("collapse"); };
        _nav.Expand(parent);
        _nav.Expand(parent);
        Layout();
        _nav.SelectedItem = "Profile";
        _nav.Collapse(parent);
        _nav.Collapse(parent);
        Assert.True(parent.IsChildSelected && Container("Profile").IsSelected);
        Assert.Equal(["expand", "collapse"], calls);
        _nav.Expand(parent);
        parent.MenuItems.Clear();
        Assert.False(parent.IsChildSelected);
        Assert.Null(_nav.SelectedItem);
    }

    [AvaloniaFact]
    public void ClosingCanBeCancelledAndVisibilityReclaimsTheContentArea()
    {
        Show();
        var events = new List<string>();
        _nav.PaneClosing += (_, e) => { events.Add("closing"); e.Cancel = events.Count == 1; };
        _nav.PaneClosed += (_, _) => events.Add("closed");
        _nav.PaneOpening += (_, _) => events.Add("opening");
        _nav.PaneOpened += (_, _) => events.Add("opened");
        _nav.IsPaneOpen = false;
        Assert.True(_nav.IsPaneOpen);
        _nav.IsPaneVisible = false;
        Layout();
        Assert.False(Part<Border>("Pane").IsVisible);
        Assert.Equal(default, Part<Border>("ContentGrid").Margin);
        _nav.IsPaneVisible = true;
        Assert.Equal(["closing", "closing", "closed", "opening", "opened"], events);
        Assert.True(_nav.IsPaneOpen);
        var modes = new List<NavigationViewDisplayMode>();
        _nav.DisplayModeChanged += (_, e) => modes.Add(e.DisplayMode);
        _nav.PaneDisplayMode = NavigationViewPaneDisplayMode.Top;
        _nav.PaneDisplayMode = NavigationViewPaneDisplayMode.LeftMinimal;
        _nav.PaneDisplayMode = NavigationViewPaneDisplayMode.LeftCompact;
        Assert.Equal([NavigationViewDisplayMode.Minimal, NavigationViewDisplayMode.Compact], modes);
        Assert.Equal(Visibility.Visible, _nav.TemplateSettings.LeftPaneVisibility);
    }

    [AvaloniaFact]
    public void TopOverflowIsStableAndRestoresEveryItemWhenResized()
    {
        _nav.PaneDisplayMode = NavigationViewPaneDisplayMode.Top;
        _nav.IsSettingsVisible = false;
        _nav.Width = 340;
        for (int i = 0; i < 6; i++)
            _nav.MenuItems.Add(new NavigationViewItem { Width = 120, Content = "Section " + i, Icon = new SymbolIcon { Symbol = Symbol.Folder } });
        Show();
        var more = Part<Button>("TopOverflowButton");
        var items = _nav.MenuItems.Cast<NavigationViewItem>().ToArray();
        for (var i = 0; i < 3; i++)
        {
            Assert.True(more.IsVisible);
            var flyout = Assert.IsType<MenuFlyout>(more.Flyout);
            Assert.Equal(Visibility.Visible, _nav.TemplateSettings.OverflowButtonVisibility);
            Assert.Equal(items.Count(c => !c.IsVisible), flyout.Items.Count);
            Assert.InRange(flyout.Items.Count, 1, 5);
            Layout();
            Assert.Same(flyout, more.Flyout);
            _nav.Width = 930;
            Layout();
            Assert.False(more.IsVisible);
            Assert.All(items, item => Assert.True(item.IsVisible));
            _nav.Width = 340;
            Layout();
        }
    }

    [AvaloniaFact]
    public void FocusAndShoulderNavigationRespectDisabledItems()
    {
        _nav.SelectionFollowsFocus = NavigationViewSelectionFollowsFocus.Enabled;
        _nav.MenuItemsSource = new[] { "First", "Second", "Third" };
        Show();
        Container("Second").IsEnabled = false;
        Container("First").Focus(NavigationMethod.Directional);
        Assert.Equal("First", _nav.SelectedItem);
        Assert.True(_nav.TryShoulderNavigate(true));
        Assert.Equal("Third", _nav.SelectedItem);
        Assert.False(_nav.TryShoulderNavigate(true));
        _nav.ShoulderNavigationEnabled = NavigationViewShoulderNavigationEnabled.Never;
        Assert.False(_nav.TryShoulderNavigate(false));
        Assert.Equal("Third", _nav.SelectedItem);
    }

    public void Dispose() => _window.Close();
}
