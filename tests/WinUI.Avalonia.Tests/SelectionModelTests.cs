using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Avalonia.Headless.XUnit;
using WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class SelectionModelTests
{
    private static IndexPath Path(params int[] steps) => IndexPath.CreateFromIndices(steps);

    [Fact]
    public void PathsOwnCoordinatesAndOrderParentsBeforeChildren()
    {
        var input = new[] { 1, 0, 9 };
        var path = Path(input);
        input[1] = 2;
        Assert.Equal("R.1.0.9", path.ToString());
        Assert.Equal(Path(1, 0, 9), path);
        Assert.Equal(-1, Path(1, 0).CompareTo(path));
        Assert.Equal(1, Path(2).CompareTo(path));
        Assert.Equal(0, IndexPath.CreateFromIndices(null).GetSize());
        Assert.Throws<ArgumentOutOfRangeException>(() => path.GetAt(3));
    }

    [Fact]
    public void SparseUnboundSelectionDoesNotMaterializeAnItemPerIndex()
    {
        var model = new SelectionModel();
        model.SetAnchorIndex(1);
        model.SelectRangeFromAnchor(int.MaxValue);
        Assert.Equal(int.MaxValue, model.SelectedIndices.Count);
        Assert.Equal(Path(int.MaxValue), model.SelectedIndices[int.MaxValue - 1]);
        Assert.Empty(model.SelectedItems);
        model.DeselectRange(Path(1), Path(int.MaxValue - 1));
        Assert.Equal(Path(int.MaxValue), Assert.Single(model.SelectedIndices));
        Assert.True(model.IsSelected(int.MaxValue));
    }

    [Fact]
    public void GroupRangeCanBeReversedAndUsesPartialStateForAncestors()
    {
        var model = new SelectionModel { Source = new[] { new[] { 1, 2 }, new[] { 3, 4 }, new[] { 5, 6 } } };
        model.SetAnchorIndex(2, 0);
        model.SelectRangeFromAnchorTo(Path(0, 1));
        Assert.Equal(new[] { 2, 3, 4, 5 }, model.SelectedItems.Cast<int>());
        Assert.Null(model.IsSelectedAt(Path()));
        Assert.True(model.IsSelected(1));
        Assert.Null(model.IsSelected(2));
        model.DeselectRangeFromAnchor(1, 1);
        Assert.Equal(new[] { Path(0, 1), Path(1, 0) }, model.SelectedIndices);
        Assert.False(model.IsSelected(2));
        Assert.Equal(Path(2, 0), model.AnchorIndex);
    }

    [Fact]
    public void ReplacingAndMovingGroupsRemapsSelectionAndDetachesOldSource()
    {
        var rows = new ObservableCollection<string> { "alpha", "beta", "gamma" };
        var groups = new ObservableCollection<ObservableCollection<string>> { rows, new() { "delta" } };
        var model = new SelectionModel { Source = groups };
        model.Select(0, 1);
        groups.Move(0, 1);
        Assert.Equal(Path(1, 1), model.AnchorIndex);
        rows.Move(1, 2);
        Assert.Equal(Path(1, 2), model.SelectedIndex);
        Assert.Equal("beta", model.SelectedItem);
        var view = model.SelectedIndices;
        groups[1] = new() { "replacement" };
        Assert.Throws<ExternalException>(() => view[0]);
        Assert.Empty(model.SelectedItems);
        int changes = 0;
        model.SelectionChanged += (_, _) => changes++;
        rows.Insert(0, "old");
        Assert.Equal(0, changes);
    }

    [Fact]
    public void NestedSourceResolverIsLazyAndHandlesCallbackLifetime()
    {
        var model = new SelectionModel { Source = new[] { "projects", "files" } };
        SelectionModelChildrenRequestedEventArgs? captured = null;
        model.ChildrenRequested += (_, e) =>
        {
            captured = e;
            Assert.Equal("files", e.Source);
            Assert.Equal(Path(1), e.SourceIndex);
            e.Children = new[] { "a", "b" };
        };
        Assert.False(model.IsSelected(1, 0));
        Assert.Null(captured);
        model.Select(1, 0);
        Assert.Equal("a", model.SelectedItem);
        Assert.NotNull(captured);
        Assert.Throws<ExternalException>(() => captured.SourceIndex);
        Assert.Throws<ExternalException>(() => captured.Source);
    }

    [Fact]
    public void SelectionChangedSeesCommittedStateAndBindingsCanReadSelectedItem()
    {
        var model = new SelectionModel { Source = new[] { "A", "B", "C" } };
        var log = new List<string>();
        model.PropertyChanged += (_, e) => log.Add(e.PropertyName!);
        model.SelectionChanged += (_, _) => log.Add($"selection {model.SelectedItem}");
        model.SelectRange(Path(2), Path(2));
        model.Select(2);
        Assert.Equal(new[] { "AnchorIndex", "selection C", "SelectedIndex", "SelectedIndices", "SelectedItem", "SelectedItems" }, log);
        var selected = TypeDescriptor.GetProperties(model)[nameof(model.SelectedItem)]!;
        Assert.True(selected.IsReadOnly);
        Assert.Equal("C", selected.GetValue(model));
        model.Select(0);
        model.SingleSelect = true;
        Assert.Equal("A", Assert.Single(model.SelectedItems));
        model.SelectedIndex = Path(1);
        Assert.Equal("B", model.SelectedItem);
        model.SelectedIndex = null;
        Assert.Empty(model.SelectedItems);
    }

    [Fact]
    public void AnchorObserversReadTheNewSelectionAndCurrentItem()
    {
        var rows = new ObservableCollection<int> { 2, 4, 6 };
        var model = new SelectionModel { Source = rows };
        Assert.Empty(model.SelectedItems);
        var changes = new List<(IndexPath?, object?)>();
        model.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(model.AnchorIndex))
                changes.Add((model.SelectedIndex, model.SelectedItem));
        };
        model.Select(1);
        rows.Insert(1, 3);
        model.ClearSelection();
        Assert.Equal(new (IndexPath?, object?)[] { (Path(1), 4), (Path(2), 4), (null, null) }, changes);
    }

    [Fact]
    public void BulkChangesKeepSelectionsAttachedToOriginalItems()
    {
        var random = new Random(14581);
        int key = 100;
        var source = new ObservableCollection<int>(Enumerable.Range(0, 40));
        var expected = new HashSet<int>();
        var model = new SelectionModel { Source = source };
        for (int step = 0; step < 1200; step++)
        {
            int a = random.Next(source.Count);
            int b = random.Next(source.Count);
            int action = random.Next(8);
            switch (action)
            {
                case 0:
                case 1:
                    if (action == 0) model.SelectRange(Path(a), Path(b));
                    else model.DeselectRange(Path(a), Path(b));
                    for (int i = Math.Min(a, b); i <= Math.Max(a, b); i++)
                        if (action == 0) expected.Add(source[i]); else expected.Remove(source[i]);
                    break;
                case 2:
                    source.Move(a, b);
                    break;
                case 3:
                    source.Insert(a, key++);
                    break;
                case 4 when source.Count > 1:
                    expected.Remove(source[a]);
                    source.RemoveAt(a);
                    break;
                case 5:
                    expected.Remove(source[a]);
                    source[a] = key++;
                    break;
                case 6:
                    model.SelectAllFlat();
                    expected.UnionWith(source);
                    break;
                default:
                    model.Deselect(a);
                    expected.Remove(source[a]);
                    break;
            }
            Assert.Equal(source.Where(expected.Contains), model.SelectedItems.Cast<int>());
            Assert.Equal(expected.Count, model.SelectedIndices.Count);
        }
    }

    [AvaloniaFact]
    public void RepeaterViewForwardsChangesToTheSelectionModel()
    {
        var source = new ObservableCollection<string> { "alpha", "beta" };
        var repeater = new ItemsRepeater { ItemsSource = source };
        var model = new SelectionModel { Source = repeater.ItemsSourceView };
        model.Select(1);
        source.Insert(0, "first");
        Assert.Equal(Path(2), model.SelectedIndex);
        Assert.Equal("beta", model.SelectedItem);
        repeater.ItemsSource = new[] { "other" };
        Assert.Empty(model.SelectedItems);
    }
}
