using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using WinUI.Avalonia.Gallery;
using Xunit;
using WinTextBox = WinUI.Avalonia.Controls.TextBox;

namespace WinUI.Avalonia.Tests;

using ScrollViewer = global::Avalonia.Controls.ScrollViewer;

public sealed class CollectionGalleryTests : IDisposable
{
    private readonly Window _window = new() { Width = 950, Height = 720 };

    private GalleryControlExample Example(string pageId, string title)
    {
        Assert.True(GalleryReferencePageFactory.TryCreate(GalleryCatalog.Find(pageId)!, out var page));
        _window.Content = page;
        _window.Show();
        Layout();
        var example = page.GetVisualDescendants().OfType<GalleryControlExample>().Single(c => c.Header.Contains(title));
        var scroll = (ScrollViewer)((GalleryReferencePage)page).Content!;
        scroll.Offset = new Vector(0, example.Bounds.Y);
        Layout();
        return example;
    }

    private void Layout()
    {
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
    }

    private void Click(Control target)
    {
        var point = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), _window)!.Value;
        _window.MouseMove(point);
        _window.MouseDown(point, MouseButton.Left);
        _window.MouseUp(point, MouseButton.Left);
        Layout();
    }

    [AvaloniaFact]
    public void AnchorExampleReportsSelectionAndTracksLayoutChanges()
    {
        var example = Example("itemsrepeater", "Virtualizing, scrollable");
        var host = Assert.IsType<ItemsRepeaterScrollHost>(example.Sample);
        var combo = example.GetVisualDescendants().OfType<WinUI.Avalonia.Controls.ComboBox>().Single();
        var status = Assert.IsType<TextBlock>(example.Output);
        Assert.Contains("Anchor index 0", status.Text);
        combo.SelectedIndex = 1;
        Layout();
        Layout();
        Assert.Equal(.5, host.VerticalAnchorRatio);
        Assert.Equal(.5, host.HorizontalAnchorRatio);
        Assert.NotNull(host.CurrentAnchor);
        var repeater = Assert.IsType<ItemsRepeater>(host.Content);
        Assert.Contains($"Anchor index {repeater.GetElementIndex(host.CurrentAnchor)}", status.Text);
        host.ScrollViewer!.ScrollToVerticalOffset(800);
        Layout();
        Layout();
        Assert.True(repeater.GetElementIndex(host.CurrentAnchor!) > 3);
        Assert.Contains($"Anchor index {repeater.GetElementIndex(host.CurrentAnchor!)}", status.Text);
    }

    [AvaloniaFact]
    public void ButtonAndCheckBoxExamplesInitializeAndUpdateTheirOutput()
    {
        var buttons = new GalleryButtonPage();
        _window.Content = buttons;
        _window.Show();
        Layout();
        foreach (var example in buttons.GetVisualDescendants().OfType<GalleryControlExample>().Where(c => c.Output is TextBlock))
        {
            var text = Assert.IsType<TextBlock>(example.Output);
            Assert.Contains("0", text.Text);
            var button = Assert.IsType<Button>(example.Sample);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Contains("1", text.Text);
        }
        var boxes = new GalleryCheckBoxPage();
        _window.Content = boxes;
        Layout();
        var examples = boxes.GetVisualDescendants().OfType<GalleryControlExample>().Where(c => c.Output is TextBlock).ToList();
        Assert.Equal(2, examples.Count);
        foreach (var example in examples)
        {
            var check = Assert.IsType<CheckBox>(example.Sample);
            var text = Assert.IsType<TextBlock>(example.Output);
            Assert.Equal("Unchecked", text.Text);
            check.IsChecked = true;
            Assert.Equal("Checked", text.Text);
            if (!check.IsThreeState) continue;
            check.IsChecked = null;
            Assert.Equal("Indeterminate", text.Text);
        }
    }

    [AvaloniaFact]
    public void WindowExampleTracksClosingAnOwnedWindow()
    {
        var example = Example("createmultiplewindows", "Open multiple");
        var status = Assert.IsType<TextBlock>(example.Output);
        Assert.Contains("0", status.Text);
        Click(Assert.IsType<Button>(example.Sample));
        var opened = Assert.Single(_window.OwnedWindows);
        Assert.Contains("1", status.Text);
        opened.Close();
        Assert.Contains("0", status.Text);
    }

    public void Dispose() => _window.Close();

    [AvaloniaFact]
    public void NestedRepeatersKeepGroupHeadersAndShiftSelectionInSync()
    {
        var example = Example("itemsrepeater", "SelectionModel");
        CheckBox Box(string name) => example.GetVisualDescendants().OfType<CheckBox>()
            .Single(box => Equals(box.Content, name));
        Assert.Null(Box("Fruits").IsChecked);
        Click(Box("Fruits"));
        Assert.True(Box("Plum").IsChecked);
        Assert.True(Box("Fruits").IsChecked);
        Click(Box("Orange"));
        Assert.Null(Box("Fruits").IsChecked);
        var peas = Box("Peas");
        Assert.True(peas.Focus());
        _window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.Shift);
        _window.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.Shift);
        Layout();
        Assert.True(Box("Carrot").IsChecked);
        Assert.True(Box("Orange").IsChecked);
        Assert.Null(Box("Vegetables").IsChecked);
        Click(Box("Select all"));
        Assert.True(Box("Proteins").IsChecked);
        Click(Box("Select all"));
        Assert.All(example.GetVisualDescendants().OfType<CheckBox>(), box => Assert.False(box.IsChecked));
    }

    [AvaloniaFact]
    public void MovingMultipleNamesAcrossListsSupportsMouseAndButtons()
    {
        var example = Example("listview", "Reordering");
        var lists = example.GetVisualDescendants().OfType<ListView>().ToArray();
        var left = lists[0];
        var right = lists[1];
        Click(left.ContainerFromIndex(0)!);
        Click(left.ContainerFromIndex(1)!);
        Assert.Equal(2, left.SelectedItems!.Count);
        var start = left.ContainerFromIndex(0)!.TranslatePoint(new Point(18, 18), _window)!.Value;
        var end = right.ContainerFromIndex(1)!.TranslatePoint(new Point(18, 18), _window)!.Value;
        _window.MouseDown(start, MouseButton.Left);
        _window.MouseMove(end, RawInputModifiers.LeftMouseButton);
        _window.MouseUp(end, MouseButton.Left);
        Layout();
        Assert.Equal(3, left.ItemCount);
        Assert.Equal(7, right.ItemCount);
        Assert.Equal("Kendall Collins", right.Items[1]);
        var remove = example.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == "Remove selected");
        Click(remove);
        Assert.Equal(5, left.ItemCount);
        Assert.Equal(5, right.ItemCount);
    }

    [AvaloniaFact]
    public void FilteringUpdatesRowsAndResultCount()
    {
        var example = Example("listview", "Filtering");
        var search = example.GetVisualDescendants().OfType<WinTextBox>().Single();
        var list = example.GetVisualDescendants().OfType<ListView>().Single();
        search.Text = "ross";
        Layout();
        Assert.Equal(1, list.ItemCount);
        Assert.Equal("1 result", Assert.IsType<TextBlock>(example.Output).Text);
        search.Text = "contoso";
        Layout();
        Assert.Equal(4, list.ItemCount);
        search.Text = "";
        Layout();
        Assert.Equal(10, list.ItemCount);
    }

    [AvaloniaFact]
    public void MessageListScrollsToLastEntryAndClears()
    {
        var example = Example("listview", "Messaging");
        var input = example.GetVisualDescendants().OfType<WinTextBox>().Single();
        var list = example.GetVisualDescendants().OfType<ListView>().Single();
        Button Action(string name) => example.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == name);
        input.Text = "Avalonia";
        Layout();
        Click(Action("Send"));
        Assert.Contains("Avalonia", Assert.IsType<string>(list.Items[2]));
        Assert.Equal("", input.Text);
        for (int i = 0; i < 9; i++) Click(Action("Receive"));
        Assert.Equal(12, list.ItemCount);
        Assert.NotNull(list.ContainerFromIndex(11));
        var scroll = list.GetVisualDescendants().OfType<ScrollViewer>().First();
        Assert.True(scroll.Offset.Y >= scroll.Extent.Height - scroll.Viewport.Height - 1);
        Click(Action("Clear"));
        Assert.Empty(list.Items);
    }

    [AvaloniaFact]
    public void GridTemplatesSelectionAndDragOptionsAffectVisibleGrid()
    {
        var example = Example("gridview", "Content inside");
        var grid = Assert.IsType<GridView>(example.Sample);
        var options = Assert.IsType<StackPanel>(example.Options);
        var templates = options.Children.OfType<RadioButtons>().Single();
        templates.SelectedIndex = 2;
        Layout();
        var first = grid.ContainerFromIndex(0)!;
        Assert.Contains(first.GetVisualDescendants(), x => x is FontIcon { Glyph: "\uE91B" });
        Assert.Contains(first.GetVisualDescendants(), x => x is TextBlock { Text: "Cliff" });
        var mode = options.Children.OfType<WinUI.Avalonia.Controls.ComboBox>().Single();
        mode.SelectedIndex = 1;
        Layout();
        Assert.Equal(ListViewSelectionMode.Multiple, grid.SelectionMode);
        var reorder = options.Children.OfType<CheckBox>().Single(x => x.Content as string == "Can Reorder Items");
        reorder.IsChecked = true;
        Assert.True(grid.CanReorderItems);
        templates.SelectedIndex = 4;
        Layout();
        Assert.Contains(grid.ContainerFromIndex(0)!.GetVisualDescendants(), x => x is Image);
        Assert.Contains(grid.ContainerFromIndex(0)!.GetVisualDescendants(), x => x is TextBlock { Text: "Cliff" });
    }

    [AvaloniaFact]
    public void RepeaterFiltersSortsAndRestoresAfterEmptyResults()
    {
        var example = Example("itemsrepeater", "Filtering and Sorting");
        var controls = example.GetVisualDescendants().ToList();
        var search = controls.OfType<AutoSuggestBox>().Single();
        var sort = controls.OfType<Controls.ComboBox>().Single();
        var repeater = controls.OfType<ItemsRepeater>().Single();
        Assert.Equal(13, repeater.ItemCount);
        Assert.IsType<LinedFlowLayoutItemCollectionTransitionProvider>(repeater.ItemTransitionProvider);
        var view = repeater.ItemsSource;
        var changes = new List<System.Collections.Specialized.NotifyCollectionChangedAction>();
        repeater.ItemsSourceView.CollectionChanged += (_, args) => changes.Add(args.Action);
        sort.SelectedIndex = 2;
        Layout();
        Assert.Contains(repeater.ContainerFromIndex(0)!.GetVisualDescendants(), v => v is TextBlock { Text: "Valley" });
        Assert.Same(view, repeater.ItemsSource);
        Assert.Contains(System.Collections.Specialized.NotifyCollectionChangedAction.Move, changes);
        Assert.DoesNotContain(System.Collections.Specialized.NotifyCollectionChangedAction.Reset, changes);
        search.Text = "zzz";
        Layout();
        Assert.Empty(repeater.Items);
        search.Text = " beaCH ";
        Layout();
        Assert.Single(repeater.Items);
        Assert.Contains(repeater.GetVisualDescendants(), v => v is TextBlock { Text: "Beach" });
        search.Text = "";
        Layout();
        Assert.Equal(13, repeater.ItemCount);
    }

    [AvaloniaFact]
    public void RepeaterUsesScrollableViewportAndSwitchesLayout()
    {
        var example = Example("itemsrepeater", "Virtualizing, scrollable");
        var repeater = example.GetVisualDescendants().OfType<ItemsRepeater>().Single();
        Assert.InRange(repeater.GetRealizedContainers().Count(), 1, 65);
        var options = example.GetVisualDescendants().OfType<RadioButtons>().Single();
        options.SelectedIndex = 0;
        Layout();
        Assert.Equal(48, Assert.IsType<UniformGridLayout>(repeater.Layout).MinItemHeight);
        repeater.ScrollIntoView(99);
        Layout();
        Assert.NotNull(repeater.ContainerFromIndex(99));
        Assert.Null(repeater.ContainerFromIndex(0));
    }

    [AvaloniaFact]
    public void SwatchesUpdateDetailsOnClick()
    {
        var example = Example("itemsrepeater", "Animated Scrolling");
        var repeater = example.GetVisualDescendants().OfType<ItemsRepeater>().Single();
        Click(repeater.ContainerFromIndex(0)!.GetVisualDescendants().OfType<Button>().Single());
        Assert.Contains(example.GetVisualDescendants(), v => v is TextBlock { Text: "Cobalt   #005FB8" });
    }
    [AvaloniaTheory]
    [InlineData("gridview")]
    [InlineData("listview")]
    public void LargeCollectionSampleJumpsAndChangesCache(string route)
    {
        var example = Example(route, "Virtualization with 100,000");
        var panel = Assert.IsType<StackPanel>(example.Sample);
        var list = panel.GetVisualDescendants().OfType<ListView>().Single();
        var buttons = panel.GetVisualDescendants().OfType<Button>().ToList();
        var cache = panel.GetVisualDescendants().OfType<CheckBox>().First(x => Equals(x.Content, "Cache nearby items"));
        var layout = Assert.IsAssignableFrom<VirtualizingItemsPanel>(list.ItemsPanelRoot);
        Click(buttons.Single(b => Equals(b.Content, "50,000")));
        Assert.Equal(50_000, list.SelectedIndex);
        Assert.InRange(50_000, layout.FirstVisibleIndex, layout.LastVisibleIndex);
        var status = Assert.IsType<global::Avalonia.Controls.TextBlock>(panel.Children[^1]);
        Assert.Contains(layout.FirstVisibleIndex.ToString("N0"), status.Text);
        int perLine = list is GridView
            ? (int)Math.Floor(layout.Bounds.Width / ((ItemsWrapGrid)layout).ItemWidth) : 1;
        Assert.Equal(list is GridView ? 3 * perLine : 6, layout.LastVisibleIndex - layout.FirstVisibleIndex + 1);
        var count = list.GetRealizedContainers().Count();
        Assert.InRange(count, 2, 240);
        Click(cache);
        Assert.Equal(0, layout.CacheLength);
        Assert.True(list.GetRealizedContainers().Count() < count);
        Click(buttons.Single(b => Equals(b.Content, "Last")));
        Assert.Equal(99_999, layout.LastVisibleIndex);
        Click(buttons.Single(b => Equals(b.Content, "First")));
        Assert.Equal(0, layout.FirstVisibleIndex);
    }
}
