using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using Xunit;
using TextBox = WinUI.Avalonia.Controls.TextBox;

namespace WinUI.Avalonia.Tests;

public class TableTests
{
    public sealed class Row(int id, string title, int? parent = null) : INotifyPropertyChanged
    {
        public int Id { get; } = id;
        public int? Parent { get; } = parent;
        public event PropertyChangedEventHandler? PropertyChanged;
        public string Title
        {
            get => title;
            set { title = value; PropertyChanged?.Invoke(this, new(nameof(Title))); }
        }
    }

    private static TableView Create(object source) => new()
    {
        ItemsSource = source, IsReadOnly = false,
        Columns =
        {
            new TableViewTextColumn { Header = "Name", Binding = new Binding("Title"), Width = GridLength.Star,
                SortCycle = TableViewSortCycle.AscendingDescendingNone },
            new TableViewTextColumn { Header = "Id", Binding = new Binding("Id"), IsReadOnly = true, Width = new GridLength(100) }
        }
    };

    [AvaloniaFact]
    public void SortAndFilterPreserveIdentityAndCanBeCanceled()
    {
        var items = new ObservableCollection<Row> { new(2, "B"), new(1, "A"), new(3, "A") };
        var source = TableViewSource.From(items);
        var table = Create(source);
        table.Select(0);
        var column = table.Columns[0];
        var cancel = false;
        var sorted = 0;
        table.Sorting += (_, e) => e.Cancel = cancel;
        table.Sorted += (_, _) => sorted++;
        Assert.True(table.ToggleSortDirection(column));
        Assert.Equal(2, table.SelectedIndex);
        Assert.Same(items[0], table.SelectedItem);
        Assert.Equal(SortDirection.Ascending, column.SortDirection);
        cancel = true;
        Assert.False(table.ToggleSortDirection(column));
        Assert.Equal(1, sorted);
        Assert.Equal(SortDirection.Ascending, column.SortDirection);
        cancel = false;
        Assert.True(table.ToggleSortDirection(column));
        Assert.True(table.ToggleSortDirection(column));
        Assert.Equal(SortDirection.None, column.SortDirection);
        source.Sort("Title", SortDirection.Ascending).Sort("Id", SortDirection.Descending);
        table.Select(0);
        Assert.Same(items[2], table.SelectedItem);
        source.Filter(x => ((Row)x).Id != 3);
        Assert.Equal(-1, table.SelectedIndex);
        table.Select(0);
        var selected = table.SelectedItem;
        items.Insert(0, new(4, "A"));
        Assert.Same(selected, table.SelectedItem);
        Assert.Equal(1, table.SelectedIndex);
        table.SelectionMode = TableViewSelectionMode.None;
        table.Select(0);
        Assert.Null(table.SelectedItem);
    }

    [AvaloniaFact]
    public void GroupHeadersAndHierarchyUseDisplayIndices()
    {
        Row[] items = [new(1, "B"), new(2, "B", 1), new(3, "A"), new(4, "B", 2)];
        var source = TableViewSource.From(items).GroupBy(x => ((Row)x).Title);
        var table = Create(source);
        table.Select(0);
        Assert.Equal(-1, table.SelectedIndex);
        table.Select(1);
        Assert.Same(items[0], table.SelectedItem);
        table.CollapseAllGroups();
        table.Select(1);
        Assert.Null(table.SelectedItem);
        table.ExpandAllGroups();
        table.Select(5);
        Assert.Same(items[2], table.SelectedItem);
        Assert.Throws<ArgumentException>(() => source.GroupBy(_ => ""));
        source.ClearGroupBy().ParentBy(x => ((Row)x).Id, x => ((Row)x).Parent);
        table.Select(2);
        Assert.Same(items[3], table.SelectedItem);
        table.CollapseAllRows();
        table.Select(1);
        Assert.Same(items[2], table.SelectedItem);
        table.ExpandAllRows();
        Assert.Equal(3, table.SelectedIndex);
        source.ClearParentBy();
        Assert.Equal(2, table.SelectedIndex);
    }

    [AvaloniaFact]
    public void LiveShapingObservesItemsAndEmptyTemplate()
    {
        var items = new ObservableCollection<Row> { new(1, "A") };
        var source = TableViewSource.From(items).Filter(item => ((Row)item).Title == "A");
        source.IsLiveShaping = true;
        var table = Create(source);
        table.EmptyTemplate = new FuncDataTemplate<object>((_, _) => new TextBlock { Text = "No matches" });
        var window = new Window { Width = 380, Height = 220, Content = table };
        window.Show();
        try
        {
            table.Select(0);
            items[0].Title = "B";
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Assert.Null(table.SelectedItem);
            Assert.Contains(table.GetVisualDescendants().OfType<TextBlock>(), x => x.Text == "No matches");
            items.Add(new(2, "A"));
            table.Select(0);
            Assert.Same(items[1], table.SelectedItem);
            items[1].Title = "C";
            Dispatcher.UIThread.RunJobs();
            Assert.Null(table.SelectedItem);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void EditsAreDeferredCancelableAndKeyboardAccessible()
    {
        var item = new Row(1, "A");
        var table = Create(new[] { item });
        var window = new Window { Width = 420, Height = 260, Content = table };
        window.Show();
        try
        {
            var row = table.GetVisualDescendants().OfType<TableViewRow>().Single();
            table.Select(0);
            Assert.True(row.Focus());
            var cancel = true;
            table.CellEditEnding += (_, args) => args.Cancel = cancel;
            window.KeyPressQwerty(PhysicalKey.F2, RawInputModifiers.None);
            Assert.True(table.IsEditing);
            var editor = row.GetVisualDescendants().OfType<TextBox>().Single();
            editor.Text = "B";
            Assert.Equal("A", item.Title);
            Assert.False(table.CommitEdit());
            Assert.True(table.IsEditing);
            cancel = false;
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Assert.False(table.IsEditing);
            Assert.Equal("A", item.Title);
            window.KeyPressQwerty(PhysicalKey.F2, RawInputModifiers.None);
            editor = row.GetVisualDescendants().OfType<TextBox>().Single();
            editor.Text = "C";
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Assert.Equal("C", item.Title);
            Assert.False(table.IsEditing);
            Assert.False(table.CommitEdit());
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void GridVirtualizesRowsAndSortsViaHeader()
    {
        var items = Enumerable.Range(0, 10000).Select(i => new Row(i, (10000 - i).ToString("D5"))).ToArray();
        var table = Create(items);
        table.Columns[0].FrozenEdge = TableViewFrozenEdge.Leading;
        var window = new Window { Width = 420, Height = 300, Content = table };
        window.Show();
        try
        {
            Assert.InRange(table.GetVisualDescendants().OfType<TableViewRow>().Count(), 1, 30);
            var header = table.GetVisualDescendants().OfType<TableViewColumnHeader>().First();
            var point = header.TranslatePoint(new Point(40, 14), window)!.Value;
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            window.UpdateLayout();
            table.Select(0);
            Assert.Same(items[^1], table.SelectedItem);
            Assert.InRange(table.Columns[0].ActualWidth, 310, 320);
            table.Columns[1].Visibility = Visibility.Collapsed;
            window.UpdateLayout();
            Assert.Single(table.GetVisualDescendants().OfType<TableViewColumnHeader>());
        }
        finally { window.Close(); }
    }
}
