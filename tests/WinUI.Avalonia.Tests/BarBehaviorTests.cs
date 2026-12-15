using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class BarBehaviorTests
{
    private static void Pump(Window window)
    {
        for (int i = 0; i < 4; i++)
        {
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }

    private static void Click(Window window, Control button)
    {
        var p = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value;
        window.MouseMove(p);
        window.MouseDown(p, MouseButton.Left);
        window.MouseUp(p, MouseButton.Left);
        Pump(window);
    }

    [AvaloniaFact]
    public void OverflowClosesReopensAndExecutesTheOriginalButton()
    {
        var toggle = new AppBarToggleButton { Label = "Check" };
        var bar = new CommandBar { SecondaryCommands = { toggle } };
        var changes = new List<string>();
        bar.Opening += (_, _) => changes.Add("opening");
        bar.Opened += (_, _) => changes.Add("opened");
        bar.Closing += (_, _) => changes.Add("closing");
        bar.Closed += (_, _) => changes.Add("closed");
        var clicks = 0;
        toggle.Click += (_, _) => clicks++;
        var window = new Window { Width = 400, Height = 300, Content = new StackPanel { Children = { bar } } };
        window.Show();
        try
        {
            Pump(window);
            var more = bar.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");
            for (int i = 0; i < 3; i++)
            {
                Click(window, more);
                Assert.True(bar.IsOpen);
                Assert.True(toggle.IsInOverflow);
                Assert.IsType<CommandBarOverflowPresenter>(toggle.Parent);
                Assert.True(toggle.Focus());
                window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
                Pump(window);
                Assert.False(bar.IsOpen);
                Assert.Equal(i + 1, clicks);
                Assert.Equal(i % 2 == 0, toggle.IsChecked);
            }
            Assert.Equal(Enumerable.Repeat(new[] { "opening", "opened", "closing", "closed" }, 3).SelectMany(v => v), changes);
            bar.IsOpen = true;
            Pump(window);
            window.MouseDown(new Point(16, 270), MouseButton.Left);
            window.MouseUp(new Point(16, 270), MouseButton.Left);
            Assert.False(bar.IsOpen);
            bar.IsSticky = true;
            bar.IsOpen = true;
            Pump(window);
            window.MouseDown(new Point(16, 270), MouseButton.Left);
            window.MouseUp(new Point(16, 270), MouseButton.Left);
            Assert.True(bar.IsOpen);
            bar.IsOpen = false;
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void DynamicOverflowMovesGroupsAndRestoresCustomContent()
    {
        var first = new AppBarButton { Label = "First", Width = 80, DynamicOverflowOrder = 1 };
        var second = new AppBarElementContainer { Content = new Button { Content = "Other" }, Width = 80, DynamicOverflowOrder = 1 };
        var last = new AppBarButton { Label = "Last", Width = 80 };
        var bar = new CommandBar { DefaultLabelPosition = CommandBarDefaultLabelPosition.Right, Width = 185, PrimaryCommands = { first, second, last } };
        var actions = new List<CommandBarDynamicOverflowAction>();
        bar.DynamicOverflowItemsChanging += (_, e) => actions.Add(e.Action);
        var window = new Window { Width = 440, Height = 320, Content = new StackPanel { Children = { bar } } };
        window.Show();
        try
        {
            Pump(window);
            Assert.Equal(new Control[] { first, second }, bar.OverflowCommands);
            Assert.False(last.IsInOverflow);
            bar.IsOpen = true;
            Pump(window);
            Assert.IsType<CommandBarOverflowPresenter>(second.Parent);
            bar.Width = 240;
            Pump(window);
            Assert.Empty(bar.OverflowCommands);
            Assert.False(first.IsInOverflow);
            Assert.IsType<Border>(second.Parent);
            Assert.True(second.IsEffectivelyEnabled);
            Assert.Equal([CommandBarDynamicOverflowAction.AddingToOverflow, CommandBarDynamicOverflowAction.RemovingFromOverflow], actions);
            bar.IsDynamicOverflowEnabled = false;
            bar.Width = 140;
            Pump(window);
            Assert.Empty(bar.OverflowCommands);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void LabelsStayInsideTheTrackAndDraggingCanBeCanceled()
    {
        var bar = new AnnotatedScrollBar { SmallChange = 16 };
        foreach (var pos in new[] { 0d, 5, 40, 395, 400, 800 })
            bar.Labels.Add(new AnnotatedScrollBarLabel($"At {pos}", pos));
        var viewer = new ScrollView
        {
            Height = 200, Content = new Border { Height = 1000 },
            VerticalScrollController = bar.ScrollController,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden
        };
        Grid.SetColumn(bar, 1);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { viewer, bar } };
        var window = new Window { Width = 480, Height = 200, Content = grid };
        window.Show();
        try
        {
            Pump(window);
            Assert.True(bar.ScrollController.CanScroll);
            var labels = bar.Children.OfType<ContentControl>().Where(c => c.Content is string && c.Opacity == 1).ToList();
            Assert.Equal(["At 0", "At 400", "At 800"], labels.Select(item => item.Content));
            Assert.All(labels, label => Assert.True(label.Bounds.Y >= 0 && label.Bounds.Bottom <= bar.Bounds.Height));
            double preview = -1;
            bar.DetailLabelRequested += (_, e) => { preview = e.ScrollOffset; e.Content = "Preview"; };
            var center = bar.TranslatePoint(new Point(12, 100), window)!.Value;
            window.MouseMove(center);
            Pump(window);
            Assert.Equal(400, preview, 1);
            bool cancel = true;
            bar.Scrolling += (_, e) => e.Cancel = cancel;
            window.MouseDown(center, MouseButton.Left);
            Assert.True(bar.ScrollController.IsScrollingWithMouse);
            Assert.Equal(0, viewer.Offset.Y);
            cancel = false;
            var end = center + new Vector(0, 66);
            window.MouseMove(end, RawInputModifiers.LeftMouseButton);
            window.MouseUp(end, MouseButton.Left);
            Pump(window);
            Assert.False(bar.ScrollController.IsScrollingWithMouse);
            Assert.Equal(800, viewer.Offset.Y);
            window.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.None);
            Assert.Equal(784, viewer.Offset.Y);
            viewer.VerticalScrollController = null;
            window.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.None);
            Assert.Equal(784, viewer.Offset.Y);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void SemanticZoomReturnsToRequestedSectionAndReleasesHiddenFocus()
    {
        var hub = new Hub { DefaultSectionIndex = 1 };
        for (int i = 0; i < 5; i++)
            hub.Sections.Add(new HubSection { Header = $"Index {i}", Content = new Button { Content = "Open" },
                Width = 225, Height = 120, IsHeaderInteractive = true });
        var index = new Button { Content = "Go to section" };
        var zoom = new SemanticZoom { ZoomedInView = hub, ZoomedOutView = index };
        var window = new Window { Width = 300, Height = 200, Content = zoom };
        var removed = new List<HubSection>();
        hub.SectionsInViewChanged += (_, args) => removed.AddRange(args.RemovedSections);
        hub.SectionHeaderClick += (_, _) => zoom.ChangeView(false);
        window.Show();
        try
        {
            Pump(window);
            Assert.Same(hub.Sections[1], hub.SectionsInView.First());
            Assert.Same(zoom, hub.SemanticZoomOwner);
            Assert.False(index.IsEffectivelyEnabled);
            var header = hub.Sections[1].GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_HeaderButton");
            Click(window, header);
            Assert.False(zoom.IsZoomedInViewActive);
            Assert.False(header.IsEffectivelyEnabled);
            Assert.True(index.Focus());
            zoom.ChangeView(true, new SemanticZoomLocation { Item = "Index 3" });
            Pump(window);
            Assert.Same(hub.Sections[3], hub.SectionsInView.First());
            Assert.Contains(hub.Sections[1], removed);
            Assert.True(hub.IsActiveView);
            hub.Orientation = global::Avalonia.Layout.Orientation.Vertical;
            hub.DefaultSectionIndex = 2;
            Pump(window);
            Assert.Same(hub.Sections[2], hub.SectionsInView.First());
            hub.Sections[2].Header = "Edited";
            Assert.Equal("Edited", hub.SectionHeaders[2]);
            hub.Sections.RemoveAt(2);
            Pump(window);
            Assert.Equal("Index 3", hub.SectionHeaders[2]);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void MinimalAppBarExpandsAndDismissesWithoutHidingContentPermanently()
    {
        var button = new Button { Content = "Action" };
        var bar = new AppBar { ClosedDisplayMode = AppBarClosedDisplayMode.Minimal, Content = button,
            LightDismissOverlayMode = LightDismissOverlayMode.On };
        var window = new Window { Width = 360, Height = 240, Content = new StackPanel { Children = { bar } } };
        window.Show();
        try
        {
            Pump(window);
            var commandHost = bar.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PART_Commands");
            Assert.False(commandHost.IsVisible);
            var more = bar.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");
            Click(window, more);
            Assert.True(commandHost.IsVisible);
            Assert.True(button.IsEffectivelyVisible && button.IsAttachedToVisualTree());
            Assert.True(bar.IsOpen);
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Pump(window);
            Assert.False(bar.IsOpen);
            bar.ClosedDisplayMode = AppBarClosedDisplayMode.Hidden;
            Pump(window);
            Assert.Equal(0, bar.Bounds.Height);
            bar.IsOpen = true;
            Pump(window);
            Assert.True(commandHost.IsVisible);
            Assert.True(button.IsEffectivelyVisible && button.IsAttachedToVisualTree());
        }
        finally { window.Close(); }
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void GroupHeadersSpanRowsAndAreExcludedFromSelection(bool grid)
    {
        var leaves = new System.Collections.ObjectModel.ObservableCollection<string> { "Apricot", "Apple" };
        var source = new CollectionViewSource
        {
            IsSourceGrouped = true,
            Source = new[] { new { Key = "A", Items = leaves },
                new { Key = "B", Items = new System.Collections.ObjectModel.ObservableCollection<string> { "Banana" } } }
        };
        ListView view = grid ? new GridView() : new ListView();
        view.SelectionMode = ListViewSelectionMode.Multiple;
        view.GroupStyle = new GroupStyle();
        view.ItemsSource = source.View;
        var window = new Window { Width = 460, Height = 420, Content = view };
        window.Show();
        try
        {
            Pump(window);
            var title = Assert.IsAssignableFrom<ListViewBaseHeaderItem>(view.ContainerFromIndex(0));
            Assert.Equal(grid ? typeof(GridViewHeaderItem) : typeof(ListViewHeaderItem), title.GetType());
            Assert.Equal("A", title.Content);
            Assert.True(title.Bounds.Width > 320);
            Assert.True(view.ContainerFromIndex(1)!.Bounds.Y >= title.Bounds.Bottom);
            view.SelectedItem = "Banana";
            leaves.Add("Avocado");
            Pump(window);
            Assert.Equal(6, view.ItemCount);
            Assert.Equal("Banana", view.SelectedItem);
            Assert.Equal(5, view.SelectedIndex);
            view.SelectAll();
            Pump(window);
            Assert.Equal(4, view.SelectedItems!.Count);
            Assert.All(view.SelectedItems!.Cast<object>(), item => Assert.IsType<string>(item));
            source.Source = null;
            leaves.Add("Almond");
            Assert.Empty(source.View);
        }
        finally { window.Close(); }
    }
}
