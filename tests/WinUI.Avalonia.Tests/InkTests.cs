using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public class InkTests
{
    [AvaloniaFact]
    public void ToolsKeepIndependentStateAndUpdateThePresenter()
    {
        var canvas = new InkCanvas();
        var toolbar = new InkToolbar { TargetInkCanvas = canvas, SelectedColor = Colors.OrangeRed, SelectedThickness = 6 };
        var highlighter = Assert.IsType<InkToolbarHighlighterButton>(toolbar.GetToolButton(InkToolbarTool.Highlighter));
        var pen = toolbar.ActiveTool;
        toolbar.ActiveTool = highlighter;
        Assert.True(canvas.InkPresenter.CopyDefaultDrawingAttributes().DrawAsHighlighter);
        toolbar.SelectedThickness = 20;
        toolbar.SelectedColor = Colors.SeaGreen;
        var stroke = canvas.AddStroke([new Point(12, 10), new Point(90, 20)]);
        toolbar.ActiveTool = pen;
        Assert.Equal(Colors.OrangeRed, toolbar.SelectedColor);
        Assert.Equal(6, canvas.DefaultStrokeThickness);
        Assert.False(canvas.InkPresenter.CopyDefaultDrawingAttributes().DrawAsHighlighter);
        Assert.Equal(20, stroke.Thickness);
        Assert.Equal(Colors.SeaGreen, stroke.DrawingAttributes.Color);
        Assert.True(stroke.DrawingAttributes.DrawAsHighlighter);
        toolbar.ActiveTool = highlighter;
        Assert.Equal(20, toolbar.SelectedThickness);
        toolbar.InitialControls = InkToolbarInitialControls.None;
        Assert.Null(toolbar.ActiveTool);
        var custom = new InkToolbarCustomPenButton { SelectedStrokeWidth = 4 };
        toolbar.Children.Add(custom);
        Assert.Same(custom, toolbar.ActiveTool);
        Assert.Equal(4, canvas.DefaultStrokeThickness);
    }

    [AvaloniaFact]
    public void FastEraseCrossingMultipleStrokesIsOneUndoOperation()
    {
        var canvas = new InkCanvas { Background = Brushes.White };
        var toolbar = new InkToolbar { TargetInkCanvas = canvas };
        var owner = new Window { Content = canvas, Width = 400, Height = 300 };
        owner.Show();
        try
        {
            var collected = 0;
            var erased = 0;
            canvas.InkPresenter.StrokesCollected += (_, e) => collected += e.Strokes.Count;
            canvas.InkPresenter.StrokesErased += (_, e) => erased += e.Strokes.Count;
            foreach (var y in new[] { 80, 160 })
            {
                owner.MouseDown(new Point(10, y), MouseButton.Left);
                owner.MouseMove(new Point(90, y));
                owner.MouseUp(new Point(320, y), MouseButton.Left);
            }
            Assert.Equal(2, collected);
            Assert.Equal(2, canvas.Strokes.Count);
            toolbar.ActiveTool = toolbar.GetToolButton(InkToolbarTool.Eraser);
            owner.MouseDown(new Point(140, 20), MouseButton.Left);
            owner.MouseUp(new Point(140, 250), MouseButton.Left);
            Assert.Empty(canvas.Strokes);
            Assert.Equal(2, erased);
            owner.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Assert.Equal(2, canvas.Strokes.Count);
            Assert.True(canvas.CanRedo);
            owner.KeyPressQwerty(PhysicalKey.Y, RawInputModifiers.Control);
            Assert.Empty(canvas.Strokes);
            canvas.Undo();
            canvas.Clear();
            Assert.False(canvas.CanRedo);
            canvas.Undo();
            Assert.Equal(2, canvas.Strokes.Count);
            canvas.InkPresenter.InputDeviceTypes = CoreInputDeviceTypes.Pen;
            owner.MouseDown(new Point(140, 80), MouseButton.Left);
            owner.MouseUp(new Point(140, 160), MouseButton.Left);
            Assert.Equal(2, canvas.Strokes.Count);
        }
        finally { owner.Close(); }
    }

    [AvaloniaFact]
    public void RulerSnapsDrawingAndMovingTheGuideDoesNotDraw()
    {
        var canvas = new InkCanvas { Background = Brushes.White };
        var toolbar = new InkToolbar { TargetInkPresenter = canvas.InkPresenter, IsRulerButtonChecked = true };
        var owner = new Window { Content = canvas, Width = 400, Height = 300 };
        owner.Show();
        try
        {
            var button = Assert.IsType<InkToolbarStencilButton>(toolbar.GetMenuButton(InkToolbarMenuKind.Stencil));
            Assert.True(button.Ruler!.IsVisible);
            owner.MouseDown(new Point(15, 119), MouseButton.Left);
            owner.MouseUp(new Point(270, 122), MouseButton.Left);
            var line = Assert.Single(canvas.Strokes);
            Assert.Equal(line.Points[0].Y, line.Points[^1].Y);
            owner.MouseDown(new Point(200, 150), MouseButton.Left);
            owner.MouseMove(new Point(240, 180));
            owner.MouseUp(new Point(240, 180), MouseButton.Left);
            Assert.Single(canvas.Strokes);
            Assert.Equal(new Point(240, 180), button.Ruler.Center);
            button.SelectedStencil = InkToolbarStencilKind.Protractor;
            Assert.False(button.Ruler.IsVisible);
            Assert.True(button.Protractor!.IsVisible);
            toolbar.IsStencilButtonChecked = false;
            Assert.False(button.Protractor.IsVisible);
        }
        finally { owner.Close(); }
    }

    [AvaloniaFact]
    public void VerticalToolbarIsOperableWithAPointer()
    {
        var toolbar = new InkToolbar { Orientation = Orientation.Vertical, TargetInkCanvas = new InkCanvas() };
        var owner = new Window { Content = toolbar, Width = 90, Height = 610 };
        owner.Show();
        try
        {
            var pencil = toolbar.GetToolButton(InkToolbarTool.Pencil)!;
            var point = pencil.TranslatePoint(new Point(16, 16), owner)!.Value;
            owner.MouseDown(point, MouseButton.Left);
            owner.MouseUp(point, MouseButton.Left);
            Assert.Same(pencil, toolbar.ActiveTool);
            Assert.Equal(InkDrawingAttributesKind.Pencil, toolbar.InkDrawingAttributes.Kind);
            Assert.Equal(2, toolbar.SelectedThickness);
            Assert.True(pencil.IsChecked);
        }
        finally { owner.Close(); }
    }
}
