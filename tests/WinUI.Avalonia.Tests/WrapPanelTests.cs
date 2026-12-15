using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using W = WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public class WrapPanelTests
{
    private static void Layout(Control panel, double width, double height)
    {
        panel.Measure(new Size(width, height));
        panel.Arrange(new Rect(0, 0, width, height));
    }

    [AvaloniaFact]
    public void FirstChildDeterminesAutoDimensionsBeforeSpanning()
    {
        var grid = new W.VariableSizedWrapGrid { Orientation = Orientation.Horizontal };
        for (var i = 0; i < 7; i++) grid.Children.Add(new Border());
        Assert.True(double.IsNaN(grid.ItemWidth) && double.IsNaN(grid.ItemHeight));
        Assert.Equal(-1, grid.MaximumRowsOrColumns);
        grid.Children[0].MinWidth = 68;
        grid.Children[0].MinHeight = 36;
        W.VariableSizedWrapGrid.SetColumnSpan(grid.Children[0], 2);
        Layout(grid, 250, 150);
        Assert.Equal(new Rect(0, 0, 136, 36), grid.Children[0].Bounds);
        Assert.Equal(new Rect(136, 0, 68, 36), grid.Children[1].Bounds);
        Assert.Equal(new Rect(68, 72, 68, 36), grid.Children[6].Bounds);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void OversizeSpanDoesNotHideLaterTiles(bool horizontal)
    {
        var grid = new W.VariableSizedWrapGrid
        {
            Orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical,
            ItemWidth = 60, ItemHeight = 40, MaximumRowsOrColumns = 10,
            Children = { new Border(), new Border(), new Border() }
        };
        if (horizontal) W.VariableSizedWrapGrid.SetColumnSpan(grid.Children[0], int.MaxValue);
        else W.VariableSizedWrapGrid.SetRowSpan(grid.Children[0], int.MaxValue);
        Layout(grid, 250, 150);
        Assert.Equal(horizontal ? new Rect(0, 0, 250, 40) : new Rect(0, 0, 60, 150), grid.Children[0].Bounds);
        Assert.Equal(horizontal ? new Rect(0, 40, 60, 40) : new Rect(60, 0, 60, 40), grid.Children[1].Bounds);
        Assert.Equal(new Rect(60, 40, 60, 40), grid.Children[2].Bounds);
    }

    [AvaloniaFact]
    public void MultiRowTilesKeepReadingOrderAndCenterTheGrid()
    {
        var grid = new W.VariableSizedWrapGrid
        {
            ItemWidth = 60, ItemHeight = 40,
            HorizontalChildrenAlignment = HorizontalAlignment.Center,
            VerticalChildrenAlignment = VerticalAlignment.Center
        };
        for (var i = 0; i < 6; i++) grid.Children.Add(new Border());
        W.VariableSizedWrapGrid.SetColumnSpan(grid.Children[0], 2);
        W.VariableSizedWrapGrid.SetRowSpan(grid.Children[1], 2);
        Layout(grid, 250, 150);
        Assert.Equal(new Rect(35, 15, 120, 40), grid.Children[0].Bounds);
        Assert.Equal(new Rect(35, 55, 60, 80), grid.Children[1].Bounds);
        Assert.Equal(new Rect(95, 55, 60, 40), grid.Children[2].Bounds);
        Assert.Equal(new Rect(155, 55, 60, 40), grid.Children[5].Bounds);
        grid.Orientation = Orientation.Horizontal;
        grid.HorizontalChildrenAlignment = HorizontalAlignment.Left;
        grid.VerticalChildrenAlignment = VerticalAlignment.Top;
        Layout(grid, 250, 150);
        Assert.Equal(new Rect(180, 40, 60, 40), grid.Children[5].Bounds);
    }

    [AvaloniaFact]
    public void WrappingPreservesBothPaddingEdgesAndStretchesOnlyTheLastVisibleChild()
    {
        var wrap = new W.WrapPanel
        {
            ItemSpacing = 8, LineSpacing = 4, Padding = new Thickness(10),
            ItemsStretch = W.WrapPanelItemsStretch.Last
        };
        for (var i = 0; i < 6; i++) wrap.Children.Add(new Border { MinWidth = 70, MinHeight = 30 });
        wrap.Children[5].IsVisible = false;
        Layout(wrap, 250, 150);
        Assert.Equal(new Rect(10, 10, 70, 30), wrap.Children[0].Bounds);
        Assert.Equal(new Rect(166, 10, 70, 30), wrap.Children[2].Bounds);
        Assert.Equal(new Rect(88, 44, 152, 30), wrap.Children[4].Bounds);
        wrap.Orientation = Orientation.Vertical;
        Layout(wrap, 250, 150);
        Assert.Equal(new Rect(84, 48, 70, 92), wrap.Children[4].Bounds);
        wrap.ItemsStretch = W.WrapPanelItemsStretch.None;
        Layout(wrap, 250, 150);
        Assert.Equal(new Rect(84, 48, 70, 30), wrap.Children[4].Bounds);
    }

    [AvaloniaFact]
    public void UnboundedMeasureIsFiniteAndReflowsToTheActualWidth()
    {
        var wrap = new W.WrapPanel { Padding = new Thickness(6), ItemsStretch = W.WrapPanelItemsStretch.Last,
            ItemWidth = 100, ItemHeight = 50, LineSpacing = 4, Children = { new Border(), new Border() } };
        wrap.Measure(Size.Infinity);
        Assert.Equal(new Size(212, 62), wrap.DesiredSize);
        wrap.Arrange(new Rect(0, 0, 150, 160));
        Assert.Equal(new Rect(6, 60, 138, 50), wrap.Children[1].Bounds);
    }
}
