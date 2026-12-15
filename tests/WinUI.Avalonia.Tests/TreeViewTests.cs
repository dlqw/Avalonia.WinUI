using TreeViewItem = Avalonia.Controls.TreeViewItem;
using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using TreeView = WinUI.Avalonia.Controls.TreeView;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class TreeViewTests : IDisposable
{
    private readonly TreeView _tree = new() { AllowDrop = true };
    private readonly Window _window = new() { Width = 350, Height = 300 };
    private readonly TreeViewNode _work = new() { Content = "Work Documents", IsExpanded = true };
    private readonly TreeViewNode _report = new() { Content = "Report.docx" };
    private readonly TreeViewNode _home = new() { Content = "Personal Documents" };

    private void Show(bool populate = true)
    {
        if (populate)
        {
            _work.Children.Add(_report);
            _tree.RootNodes.Add(_work);
            _tree.RootNodes.Add(_home);
        }
        _window.Content = _tree;
        _window.Show();
        Layout();
    }

    private void Layout()
    {
        for (int i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
            _window.UpdateLayout();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }

    private TreeViewItem Container(TreeViewNode n) => Assert.IsAssignableFrom<TreeViewItem>(_tree.ContainerFromNode(n));
    private T Part<T>(TreeViewItem row, string name) where T : Control =>
        row.GetVisualDescendants().OfType<T>().Single(c => c.TemplatedParent == row && c.Name == "PART_" + name);
    private Point Header(TreeViewItem row) => Part<Border>(row, "LayoutRoot").TranslatePoint(new Point(100, 16), _window)!.Value;
    private void Click(Point pt)
    {
        _window.MouseMove(pt);
        _window.MouseDown(pt, MouseButton.Left);
        _window.MouseUp(pt, MouseButton.Left);
        Layout();
    }

    private void Drag(Point start, Point end, bool escape = false)
    {
        _window.MouseMove(start);
        _window.MouseDown(start, MouseButton.Left);
        _window.MouseMove(end, RawInputModifiers.LeftMouseButton);
        if (escape)
        {
            _window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            _window.KeyReleaseQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        }
        _window.MouseUp(end, MouseButton.Left);
        Layout();
    }

    [AvaloniaFact]
    public void RootNodesRejectCyclesPreserveDepthAndBindHeaders()
    {
        Assert.Equal(-1, _work.Depth);
        Show();
        Assert.Equal(0, _work.Depth);
        Assert.Equal(1, _report.Depth);
        Assert.Same(_work, _report.Parent);
        Assert.Throws<InvalidOperationException>(() => _report.Children.Add(_work));
        Assert.Throws<InvalidOperationException>(() => _tree.RootNodes.Add(_report));
        Assert.Same(_report, _tree.NodeFromContainer(Container(_report)));
        Assert.Equal("Report.docx", Container(_report).Header);
        _report.Content = "Revised.docx";
        Layout();
        Assert.Equal("Revised.docx", Container(_report).Header);
        Assert.Equal(32, Part<Border>(Container(_work), "LayoutRoot").Bounds.Height);
        Assert.Equal(60, Part<ContentPresenter>(Container(_report), "HeaderPresenter").TranslatePoint(default, _tree)!.Value.X);
        _tree.SelectedNode = _report;
        _tree.RootNodes.Remove(_work);
        Layout();
        Assert.Null(_tree.SelectedNode);
        Assert.Null(_tree.ContainerFromNode(_report));
        Assert.Null(_work.Parent);
        Assert.Equal(-1, _work.Depth);
        Assert.Equal(0, _report.Depth);
    }

    [AvaloniaFact]
    public void DeferredBranchLoadsFromChevronAndCollapsesOnce()
    {
        _home.HasUnrealizedChildren = true;
        Show();
        int opened = 0, closed = 0;
        _tree.Expanding += (_, e) =>
        {
            Assert.Same(_home, e.Node);
            opened++;
            _home.Children.Add(new TreeViewNode { Content = "Album" });
            _home.HasUnrealizedChildren = false;
        };
        _tree.Collapsed += (_, e) => closed++;
        var toggle = Part<global::Avalonia.Controls.Primitives.ToggleButton>(Container(_home), "ExpandCollapseChevron");
        Assert.True(toggle.IsVisible);
        Click(toggle.TranslatePoint(new Rect(toggle.Bounds.Size).Center, _window)!.Value);
        Assert.True(_home.IsExpanded);
        Assert.Equal("Album", Container(_home.Children.Single()).Header);
        _tree.Collapse(_home);
        _tree.Collapse(_home);
        Layout();
        Assert.False(Container(_home).IsExpanded);
        Assert.Equal(1, opened);
        Assert.Equal(1, closed);
    }

    [AvaloniaFact]
    public void MultipleChecksPropagateAndShowMixedParent()
    {
        _tree.SelectionMode = TreeViewSelectionMode.Multiple;
        var second = new TreeViewNode { Content = "Draft" };
        _work.Children.Add(second);
        Show();
        void Check(TreeViewNode n)
        {
            var box = Part<CheckBox>(Container(n), "MultiSelect");
            Assert.True(box.IsVisible);
            Click(box.TranslatePoint(new Point(10, 14), _window)!.Value);
        }
        Check(_work);
        Assert.Equal(3, _tree.SelectedNodes.Count);
        Check(_report);
        Assert.Null(Part<CheckBox>(Container(_work), "MultiSelect").IsChecked);
        Assert.Equal([second], _tree.SelectedNodes);
        Check(_report);
        Assert.True(Part<CheckBox>(Container(_work), "MultiSelect").IsChecked);
        _tree.SelectedNodes.Clear();
        Layout();
        Assert.Empty(_tree.SelectedItems);
    }

    [AvaloniaFact]
    public void MultiSelectionTracksNewChildrenAndMixedParentAfterRemoval()
    {
        _tree.SelectionMode = TreeViewSelectionMode.Multiple;
        Show();
        _tree.SelectedNodes.Add(_work);
        Layout();
        var draft = new TreeViewNode { Content = "Draft" };
        _work.Children.Add(draft);
        Layout();
        Assert.Contains(draft, _tree.SelectedNodes);
        _tree.SelectedNodes.Remove(_report);
        Layout();
        Assert.Equal([draft], _tree.SelectedNodes);
        _work.Children.Remove(_report);
        Layout();
        Assert.Contains(_work, _tree.SelectedNodes);
        Assert.True(Part<CheckBox>(Container(_work), "MultiSelect").IsChecked);
    }

    [AvaloniaFact]
    public void InvokeWithNoSelectionDoesNotLeaveASelectedRow()
    {
        _tree.SelectionMode = TreeViewSelectionMode.None;
        Show();
        var invoked = new List<object>();
        _tree.ItemInvoked += (_, e) => invoked.Add(e.InvokedItem);
        Click(Header(Container(_report)));
        Assert.Equal([_report], invoked);
        Assert.Empty(_tree.SelectedItems);
        Assert.False(Container(_report).IsSelected);
    }

    [AvaloniaFact]
    public void DragUsesOnlyTheParentHeaderAndCancelPreservesModel()
    {
        Show();
        var results = new List<DragDropEffects>();
        bool cancel = true;
        _tree.DragItemsStarting += (_, e) => e.Cancel = cancel;
        _tree.DragItemsCompleted += (_, e) => results.Add(e.DropResult);
        var from = Header(Container(_home));
        var to = Header(Container(_work));
        Drag(from, to);
        Assert.Equal(2, _tree.RootNodes.Count);
        cancel = false;
        Drag(from, to, true);
        Assert.Equal([DragDropEffects.None], results);
        Drag(from, to);
        Assert.Equal([DragDropEffects.None, DragDropEffects.Move], results);
        Assert.Single(_tree.RootNodes);
        Assert.Same(_work, _home.Parent);
        Assert.Same(_home, _tree.SelectedNode);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void DragRespectsMutabilityOfBoundItems(bool readOnly)
    {
        var source = new ObservableCollection<string> { "First", "Second" };
        _tree.ItemsSource = readOnly ? new ReadOnlyObservableCollection<string>(source) : source;
        Show(false);
        Drag(Header((TreeViewItem)_tree.ContainerFromIndex(1)!), new Point(100, 2));
        Assert.Equal(readOnly ? "First" : "Second", source[0]);
    }

    private sealed class Folder(string name, params Folder[] children)
    {
        public string Name { get; } = name;
        public ObservableCollection<Folder> Children { get; } = new(children);
    }

    private void Bind(ObservableCollection<Folder> source)
    {
        _tree.ItemsSource = source;
        _tree.ItemTemplate = new global::Avalonia.Controls.Templates.FuncTreeDataTemplate<Folder>(
            (entry, _) => new TextBlock { Text = entry.Name }, entry => entry.Children);
    }

    [AvaloniaFact]
    public void BoundNodesPreserveIdentityAndSelectionAfterMoveAndDetachOnReset()
    {
        var a = new Folder("a", new Folder("b"));
        var b = new Folder("d");
        var source = new ObservableCollection<Folder> { a, b };
        Bind(source);
        var root = _tree.RootNodes[0];
        Assert.Throws<InvalidOperationException>(() => _tree.RootNodes.RemoveAt(0));
        Assert.Throws<InvalidOperationException>(() => root.Children.Clear());
        var child = Assert.Single(root.Children);
        Assert.Same(a, root.Content);
        Assert.Same(a.Children[0], child.Content);
        _tree.Expand(root);
        Show(false);
        Assert.Same(child, _tree.NodeFromContainer(Container(child)));
        _tree.SelectedNode = child;
        Assert.Same(a.Children[0], _tree.SelectedItem);
        source.Move(0, 1);
        Layout();
        Assert.Same(root, _tree.RootNodes[1]);
        Assert.Same(child, _tree.SelectedNode);
        Assert.True(Container(root).IsExpanded);
        Assert.Same(child, _tree.NodeFromContainer(Container(child)));
        a.Children[0] = new Folder("c");
        Layout();
        Assert.Null(_tree.SelectedItem);
        Assert.Null(child.Parent);
        Assert.Same(a.Children[0], Assert.Single(root.Children).Content);
        _tree.ItemsSource = null;
        a.Children.Clear();
        Assert.Single(root.Children);
        Assert.Empty(_tree.RootNodes);
        _tree.RootNodes.Add(_work);
        Layout();
        Assert.Same(_work, _tree.NodeFromContainer(Container(_work)));
    }

    [AvaloniaFact]
    public void BoundBranchTracksSelectionBeforeFirstExpansion()
    {
        _tree.SelectionMode = TreeViewSelectionMode.Multiple;
        var a = new Folder("photos", new Folder("2024"), new Folder("2025"));
        Bind([a]);
        Show(false);
        var root = Assert.Single(_tree.RootNodes);
        _tree.SelectedNodes.Add(root);
        Layout();
        Assert.Equal(3, _tree.SelectedNodes.Count);
        Assert.Contains(a.Children[1], _tree.SelectedItems.Cast<object>());
        a.Children.Add(new Folder("2026"));
        Assert.Equal(4, _tree.SelectedNodes.Count);
        _tree.SelectedItems.Remove(a.Children[0]);
        _tree.Expand(root);
        Layout();
        Assert.Null(TreeView.GetCheckState(Container(root)));
        Assert.True(TreeView.GetCheckState(Container(root.Children[1])));
        Assert.False(TreeView.GetCheckState(Container(root.Children[0])));
        _tree.Collapse(root);
        a.Children.Clear();
        Layout();
        Assert.Empty(_tree.SelectedNodes);
    }

    [AvaloniaFact]
    public void GeneratedRowTracksCustomGlyphsIndentationTransitionsAndDeferredChildren()
    {
        Show();
        var parent = Assert.IsType<Controls.TreeViewItem>(Container(_work));
        var leaf = Assert.IsType<Controls.TreeViewItem>(Container(_report));
        Assert.Equal(0, leaf.GlyphOpacity);
        Assert.Equal(16, leaf.TreeViewItemTemplateSettings.Indentation.Left);
        Assert.Equal(Visibility.Visible, parent.TreeViewItemTemplateSettings.ExpandedGlyphVisibility);
        Assert.Equal(1, parent.GlyphOpacity);
        parent.ExpandedGlyph = "A";
        parent.CollapsedGlyph = "B";
        parent.GlyphBrush = global::Avalonia.Media.Brushes.Orange;
        parent.GlyphSize = 11;
        parent.GlyphOpacity = .67;
        var glyph = parent.GetVisualDescendants().OfType<FontIcon>().First(icon => icon.Name == "Chevron");
        Assert.Equal("A", glyph.Glyph);
        Assert.Equal(parent.GlyphBrush, glyph.Foreground);
        Assert.Equal(11, glyph.FontSize);
        Assert.Equal(.67, glyph.Opacity);
        _report.HasUnrealizedChildren = true;
        Layout();
        Assert.Equal(1, leaf.GlyphOpacity);
        _tree.ItemContainerTransitions = new global::Avalonia.Animation.Transitions();
        Assert.Same(_tree.ItemContainerTransitions, leaf.Transitions);
        _tree.Collapse(_work);
        Layout();
        Assert.Equal("B", glyph.Glyph);
        Assert.Equal(Visibility.Collapsed, parent.TreeViewItemTemplateSettings.ExpandedGlyphVisibility);
    }

    [AvaloniaFact]
    public void DragSelectedFoldersTransfersWholeBranchesInOrderWithoutInvoking()
    {
        _tree.SelectionMode = TreeViewSelectionMode.Multiple;
        var a = new Folder("a", new Folder("photo"));
        var b = new Folder("b");
        var c = new Folder("c");
        var destination = new Folder("other", new Folder("unchanged"));
        var source = new ObservableCollection<Folder> { a, b, c, destination };
        Bind(source);
        var first = _tree.RootNodes[0];
        var third = _tree.RootNodes[2];
        var other = _tree.RootNodes[3];
        first.IsExpanded = true;
        Show(false);
        _tree.SelectedNodes.Add(third);
        _tree.SelectedNodes.Add(first);
        Layout();
        var from = Header(Container(third));
        var to = Header(Container(other));
        int invoked = 0;
        _tree.ItemInvoked += (_, _) => invoked++;
        var results = new List<TreeViewDragItemsCompletedEventArgs>();
        _tree.DragItemsCompleted += (_, e) => results.Add(e);
        Drag(from, to, true);
        Assert.Equal(4, source.Count);
        Assert.Equal(DragDropEffects.None, Assert.Single(results).DropResult);
        Assert.Contains(third, _tree.SelectedNodes);
        var row = Assert.IsType<Controls.TreeViewItem>(Container(third));
        _window.MouseMove(from);
        _window.MouseDown(from, MouseButton.Left);
        _window.MouseMove(to, RawInputModifiers.LeftMouseButton);
        Assert.Equal(2, row.TreeViewItemTemplateSettings.DragItemsCount);
        _window.MouseUp(to, MouseButton.Left);
        Layout();
        Assert.Equal(0, row.TreeViewItemTemplateSettings.DragItemsCount);
        Assert.Equal(0, invoked);
        Assert.Equal(DragDropEffects.Move, results.Last().DropResult);
        Assert.Equal([a, c], results.Last().Items);
        Assert.Same(destination, results.Last().NewParentItem);
        Assert.Equal([b, destination], source);
        Assert.Equal([a, c], destination.Children.Skip(1));
        Assert.Same(first, other.Children[1]);
        Assert.Same(third, other.Children[2]);
        Assert.True(first.IsExpanded);
        Assert.Same(first, _tree.NodeFromContainer(Container(first)));
        Assert.Contains(third, _tree.SelectedNodes);
        Assert.Contains(first.Children[0], _tree.SelectedNodes);
        Assert.Null(TreeView.GetCheckState(Container(other)));
    }

    [AvaloniaFact]
    public void RejectedSecondInsertRollsBackEveryCollectionAndPreservesSelectedNodes()
    {
        _tree.SelectionMode = TreeViewSelectionMode.Multiple;
        var a = new Folder("a");
        var b = new Folder("b");
        var d = new Folder("target");
        var source = new ObservableCollection<Folder> { a, b, d };
        Bind(source);
        var nodes = _tree.RootNodes.ToArray();
        Show(false);
        _tree.SelectedNodes.Add(nodes[0]);
        _tree.SelectedNodes.Add(nodes[1]);
        Layout();
        d.Children.CollectionChanged += (_, e) =>
        {
            if (e.NewItems?.Contains(b) == true) throw new InvalidOperationException("Cannot accept b");
        };
        var completed = new List<DragDropEffects>();
        _tree.DragItemsCompleted += (_, e) => completed.Add(e.DropResult);
        Drag(Header(Container(nodes[1])), Header(Container(nodes[2])));
        Assert.Equal([DragDropEffects.None], completed);
        Assert.Equal([a, b, d], source);
        Assert.Empty(d.Children);
        Assert.Equal(nodes, _tree.RootNodes);
        Assert.Equal(nodes.Take(2), _tree.SelectedNodes);
        Assert.Empty(nodes[2].Children);
    }

    [AvaloniaFact]
    public void MultipleDropBeforeSameLevelSubtractsAllEarlierIndexes()
    {
        _tree.SelectionMode = TreeViewSelectionMode.Multiple;
        var extra = new TreeViewNode { Content = "drafts" };
        Show();
        _tree.RootNodes.Add(extra);
        _tree.SelectedNodes.Add(_work);
        _tree.SelectedNodes.Add(_home);
        Layout();
        Drag(Header(Container(_home)), Header(Container(extra)) + new Vector(0, 14));
        Assert.Equal([extra, _work, _home], _tree.RootNodes);
        Assert.Equal(3, _tree.SelectedNodes.Count);
    }

    public void Dispose() => _window.Close();
}
