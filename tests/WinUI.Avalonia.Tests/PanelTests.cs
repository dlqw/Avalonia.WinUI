using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public class PanelTests
{
    [AvaloniaFact]
    public void PanelPreservesChildrenAndRespondsToLayoutChanges()
    {
        var view = new BoundDataView();
        var owner = new Window { Content = view, Width = 620, Height = 540 };
        owner.Show();
        try
        {
            var bar = view.FindControl<LayoutPanel>("Bar")!;
            Assert.Equal(2, bar.Children.Count);
            var first = bar.Children[0];
            Assert.Equal(82, bar.Children[1].Bounds.X);
            var stack = Assert.IsType<StackLayout>(bar.Layout);
            stack.Spacing = 22;
            owner.UpdateLayout();
            Assert.Equal(94, bar.Children[1].Bounds.X);
            bar.Layout = new UniformGridLayout { MinItemHeight = 40, MinItemWidth = 160, MinRowSpacing = 8, MaximumRowsOrColumns = 1 };
            owner.UpdateLayout();
            Assert.Same(first, bar.Children[0]);
            Assert.Equal(48, bar.Children[1].Bounds.Y - first.Bounds.Y);
        }
        finally { owner.Close(); }
    }

    [AvaloniaFact]
    public void UniformGridRespectsJustificationStretchAndOrientation()
    {
        var layout = new UniformGridLayout
        {
            MinItemWidth = 80, MinItemHeight = 40, MaximumRowsOrColumns = 2,
            VerticalSpacing = 0, HorizontalSpacing = 0, ItemsStretch = UniformGridLayoutItemsStretch.None,
            ItemsJustification = UniformGridLayoutItemsJustification.SpaceEvenly
        };
        Control[] tiles = [new Border(), new Border(), new Border()];
        var size = new Size(280, 120);
        layout.Measure(size, tiles);
        layout.Arrange(size, tiles);
        Assert.Equal(new Rect(40, 0, 80, 40), tiles[0].Bounds);
        Assert.Equal(new Rect(160, 0, 80, 40), tiles[1].Bounds);
        layout.ItemsStretch = UniformGridLayoutItemsStretch.Uniform;
        Assert.Equal(140, layout.Measure(size, tiles).Height);
        layout.Orientation = Orientation.Vertical;
        layout.ItemsStretch = UniformGridLayoutItemsStretch.Fill;
        layout.Measure(size, tiles);
        layout.Arrange(size, tiles);
        Assert.Equal(new Rect(0, 60, 80, 60), tiles[1].Bounds);
        // WinUI justifies the single cell in the last column independently.
        Assert.Equal(new Rect(80, 30, 80, 60), tiles[2].Bounds);
    }

    [AvaloniaFact]
    public void WrapGridSkipsCollapsedChildrenAndAlignsWholeGroup()
    {
        var grid = new WrapGrid
        {
            Orientation = Orientation.Vertical, HorizontalChildrenAlignment = HorizontalAlignment.Right,
            ItemWidth = 50, ItemHeight = 30, MaximumRowsOrColumns = 2,
            Children = { new Border(), new Border { IsVisible = false }, new Border(), new Border() }
        };
        grid.Measure(new Size(180, 95));
        grid.Arrange(new Rect(0, 0, 180, 95));
        Assert.Equal(new Rect(80, 30, 50, 30), grid.Children[2].Bounds);
        Assert.Equal(new Rect(130, 0, 50, 30), grid.Children[3].Bounds);
        grid.Orientation = Orientation.Horizontal;
        grid.Measure(new Size(180, 95));
        grid.Arrange(new Rect(0, 0, 180, 95));
        Assert.Equal(new Rect(80, 30, 50, 30), grid.Children[3].Bounds);
    }

    [AvaloniaFact]
    public void VerticalFlipViewPreservesSelectionAcrossInsertAndSupportsKeyboard()
    {
        var items = new ObservableCollection<string> { "One", "Two", "Three" };
        var flip = new FlipView { ItemsSource = items, Orientation = Orientation.Vertical };
        var owner = new Window { Content = flip, Width = 400, Height = 240 };
        owner.Show();
        try
        {
            Assert.True(flip.Focus());
            owner.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            Assert.Equal("Two", flip.SelectedItem);
            items.Insert(0, "Before");
            owner.UpdateLayout();
            Assert.Equal(2, flip.SelectedIndex);
            Assert.Equal("Two", flip.SelectedItem);
            var current = Assert.Single(flip.GetVisualDescendants().OfType<FlipViewItem>(), item => item.IsVisible);
            Assert.Equal("Two", current.Content);
            flip.SelectedItem = "Three";
            owner.UpdateLayout();
            var next = flip.GetVisualDescendants().OfType<Button>().Single(x => x.Name == "PART_NextButton");
            Assert.False(next.IsVisible);
            flip.IsLooping = true;
            owner.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            Assert.Equal("Before", flip.SelectedItem);
        }
        finally { owner.Close(); }
    }
}
