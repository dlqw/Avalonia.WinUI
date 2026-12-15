using TextBox = Avalonia.Controls.TextBox;
using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class TabViewTests
{
    private sealed class Host : IDisposable
    {
        public readonly ObservableCollection<string> Documents = ["A", "B", "C"];
        public readonly TabView View = new() { CanDragTabs = true, Height = 160 };
        public readonly Window Window = new() { Width = 690, Height = 400 };

        public Host(TabView? second = null)
        {
            View.TabItemTemplate = new FuncDataTemplate<string>((name, _) =>
                new TabViewItem { Header = name, Content = new TextBlock { Text = $"Document {name}" } });
            View.TabItemsSource = Documents;
            var panel = new StackPanel { Children = { View } };
            if (second != null) panel.Children.Add(second);
            Window.Content = panel;
            Window.Show();
            Layout();
        }

        public void Layout()
        {
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
        }

        public TabViewItem Tab(int i) => Assert.IsType<TabViewItem>(View.ContainerFromIndex(i));
        public Point At(int i, int offset = 28) => Tab(i).TranslatePoint(new Point(offset, 15), Window)!.Value;
        public void Drag(Point end, bool escape = false)
        {
            var start = At(0);
            Window.MouseMove(start);
            Window.MouseDown(start, MouseButton.Left);
            Window.MouseMove(end, RawInputModifiers.LeftMouseButton);
            if (escape) Press(PhysicalKey.Escape, RawInputModifiers.None);
            Window.MouseUp(end, MouseButton.Left);
            Layout();
        }

        public void Press(PhysicalKey key, RawInputModifiers mods = RawInputModifiers.Control)
        {
            Window.KeyPressQwerty(key, mods);
            Window.KeyReleaseQwerty(key, mods);
            Layout();
        }
        public void Dispose() => Window.Close();
    }

    [AvaloniaFact]
    public void BoundTabTemplateReflectsSelectionContentAndWidths()
    {
        using var host = new Host();
        var view = host.View;
        var body = view.GetVisualDescendants().OfType<ContentPresenter>().Single(p => p.Name == "PART_SelectedContent");
        Assert.Same(host.Tab(0), view.SelectedTab);
        Assert.Equal("Document A", Assert.IsType<TextBlock>(body.Content).Text);
        Assert.InRange(host.Tab(0).Bounds.Width, 213, 217);
        view.SelectedIndex = 2;
        view.TabWidthMode = TabViewWidthMode.Compact;
        host.Layout();
        Assert.Equal(66, host.Tab(0).Bounds.Width);
        Assert.Equal("Document C", Assert.IsType<TextBlock>(body.Content).Text);
        Assert.Equal("C", host.Tab(2).DataContext);
        Assert.NotNull(host.Tab(2).TabViewTemplateSettings.TabGeometry);
        view.TabWidthMode = TabViewWidthMode.SizeToContent;
        view.TabItemTemplateSelector = new Selector();
        host.Layout();
        Assert.Equal("File C", host.Tab(2).Header);
        Assert.Same(host.Tab(2).Content, body.Content);
        view.ItemsSource = null;
        host.Layout();
        Assert.Null(view.SelectedTab);
        Assert.Null(body.Content);
    }

    private sealed class Selector : IDataTemplateSelector
    {
        public IDataTemplate SelectTemplate(object? item, Control? container)
            => new FuncDataTemplate<string>((name, _) => new TabViewItem { Header = $"File {name}", Content = $"Page {name}" });
    }

    [AvaloniaFact]
    public void CloseLeavesTabIntactUntilOwnerRemovesItAndRetainsOriginalData()
    {
        using var host = new Host();
        var tab = host.Tab(0);
        var log = new List<string>();
        host.View.TabCloseRequested += (_, e) => log.Add($"view {e.Item}");
        tab.CloseRequested += (_, e) => log.Add($"item {e.Item}");
        tab.Focus();
        host.Press(PhysicalKey.W);
        Assert.Equal(["view A", "item A"], log);
        Assert.Equal(1, tab.Opacity);
        Assert.Equal(3, host.View.ItemCount);
        tab.IsClosable = false;
        host.Press(PhysicalKey.F4);
        Assert.Equal(2, log.Count);
        tab.IsClosable = true;
        host.View.TabCloseRequested += (_, e) => host.View.RemoveTab(e.Tab);
        var pt = host.At(0);
        host.Window.MouseMove(pt);
        host.Window.MouseDown(pt, MouseButton.Middle);
        host.Window.MouseUp(pt, MouseButton.Middle);
        host.Layout();
        Assert.Equal(["view A", "item A", "view A", "item A"], log);
        Assert.Equal(["B", "C"], host.Documents);
        Assert.Equal("B", host.View.SelectedTab?.Header);
        host.View.SelectedIndex = 1;
        host.View.RemoveTab(host.Tab(1));
        host.Layout();
        Assert.Equal("B", host.View.SelectedTab?.Header);
        host.View.RemoveTab(host.Tab(0));
        host.Layout();
        Assert.Null(host.View.SelectedTab);
    }

    [AvaloniaFact]
    public void KeyboardSwitchesWrapAndAddUsesButtonEvent()
    {
        using var host = new Host();
        host.Tab(0).Focus();
        host.View.AddTabButtonClick += (_, _) => host.Documents.Add("D");
        host.Press(PhysicalKey.T);
        Assert.Equal(4, host.Documents.Count);
        host.Press(PhysicalKey.Digit9);
        Assert.Equal("D", host.View.SelectedItem);
        host.Press(PhysicalKey.Tab);
        Assert.Equal("A", host.View.SelectedItem);
        host.Press(PhysicalKey.Tab, RawInputModifiers.Control | RawInputModifiers.Shift);
        Assert.Equal("D", host.View.SelectedItem);
        host.Press(PhysicalKey.Digit2);
        Assert.Equal("B", host.View.SelectedItem);
    }

    [AvaloniaFact]
    public void DragCancellationAndReorderingPreserveBoundModel()
    {
        using var host = new Host();
        var view = host.View;
        var results = new List<DragDropEffects>();
        bool cancel = true;
        int starts = 0;
        view.TabDragStarting += (_, e) => { starts++; e.Cancel = cancel; };
        view.TabDragCompleted += (_, e) => results.Add(e.DropResult);
        var end = host.At(2, 145);
        host.Drag(end);
        Assert.Equal(1, starts);
        Assert.Empty(results);
        cancel = false;
        host.Drag(end, escape: true);
        Assert.Equal([DragDropEffects.None], results);
        Assert.Equal(["A", "B", "C"], host.Documents);
        host.Drag(end);
        Assert.Equal([DragDropEffects.None, DragDropEffects.Move], results);
        Assert.Equal(["B", "C", "A"], host.Documents);
        Assert.Equal(2, view.SelectedIndex);
    }

    [AvaloniaFact]
    public void DragAcrossStripsHonorsRejectionAndTransfersOnce()
    {
        var destination = new ObservableCollection<string>();
        var other = new TabView { TabItemsSource = destination, Height = 160 };
        using var host = new Host(other);
        var end = other.TranslatePoint(new Point(140, 21), host.Window)!.Value;
        host.View.CanTearOutTabs = true;
        int drops = 0;
        bool allow = false;
        other.ExternalTornOutTabsDropping += (_, e) => e.AllowDrop = allow;
        other.ExternalTornOutTabsDropped += (_, e) => { Assert.Equal("A", e.Items.Single()); drops++; };
        host.Drag(end);
        Assert.Empty(destination);
        allow = true;
        host.Drag(end);
        Assert.Equal(1, drops);
        Assert.Equal(["A"], destination);
        Assert.Equal(["B", "C"], host.Documents);
        Assert.Equal("A", other.SelectedItem);
    }

    [AvaloniaFact]
    public void TearOutRetainsControlContentAndHonorsWindowRequest()
    {
        using var host = new Host();
        var first = new TabViewItem { Header = "First", Content = new TextBox { Text = "draft" } };
        var view = host.View;
        view.TabItemsSource = null;
        view.TabItems.Add(first);
        view.TabItems.Add(new TabViewItem { Header = "Second" });
        view.CanTearOutTabs = true;
        var target = new TabView { CanTearOutTabs = true };
        var next = new Window { Content = target };
        host.Layout();
        try
        {
            view.TabTearOutWindowRequested += (_, e) => e.NewWindowId = next;
            view.TabTearOutRequested += (_, e) =>
            {
                Assert.Same(next, e.NewWindowId);
                Assert.True(view.MoveTab(e.Tabs.Single(), target, 0));
                next.Show();
            };
            host.Drag(new Point(30, 270));
            Assert.Same(first, target.SelectedTab);
            Assert.Equal("draft", Assert.IsType<TextBox>(first.Content).Text);
            Assert.Single(view.Items);
        }
        finally { next.Close(); }
    }
}
