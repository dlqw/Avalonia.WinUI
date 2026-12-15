using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class SwipeControlTests : IDisposable
{
    private readonly Window _window = new() { Width = 380, Height = 300 };
    private readonly SwipeControl _swipe = new()
    {
        Width = 300, Height = 144, VerticalAlignment = VerticalAlignment.Top,
        HorizontalAlignment = HorizontalAlignment.Left, Content = "Entry"
    };
    private readonly SwipeItem _item = new() { Text = "Pin", Background = Brushes.Blue };
    private void Show()
    {
        _window.Content = _swipe;
        _window.Show();
        Layout();
    }

    private void Layout()
    {
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    }

    private void Drag(int x, int y)
    {
        var from = new Point(150, 72);
        var to = from + new Vector(x, y);
        _window.MouseMove(from);
        _window.MouseDown(from, MouseButton.Left);
        _window.MouseMove(to, RawInputModifiers.LeftMouseButton);
        _window.MouseUp(to, MouseButton.Left);
        Layout();
    }

    [AvaloniaTheory]
    [InlineData(true, 1)]
    [InlineData(true, -1)]
    [InlineData(false, 1)]
    [InlineData(false, -1)]
    public void RevealFromEachEdgeClosesOnReverseGestureOrOutsidePress(bool vertical, int sign)
    {
        var actions = new SwipeItems { _item };
        if (vertical && sign > 0) _swipe.TopItems = actions;
        else if (vertical) _swipe.BottomItems = actions;
        else if (sign > 0) _swipe.LeftItems = actions;
        else _swipe.RightItems = actions;
        Show();
        int dx = vertical ? 0 : 88 * sign;
        int dy = vertical ? 48 * sign : 0;
        Drag(dy, dx);
        Assert.False(_swipe.IsOpen);
        Drag(dx / 4, dy / 4);
        Assert.False(_swipe.IsOpen);
        Drag(dx, dy);
        Assert.True(_swipe.IsOpen);
        var button = _swipe.GetVisualDescendants().OfType<Button>().Single();
        Assert.True(button.IsEffectivelyVisible);
        Assert.Equal(vertical ? 300 : 88, button.Bounds.Width);
        Assert.Equal(vertical ? 48 : 144, button.Bounds.Height);
        Drag(-dx, -dy);
        Assert.False(_swipe.IsOpen);
        Drag(dx, dy);
        Assert.True(_swipe.IsOpen);
        _window.MouseDown(new Point(340, 220), MouseButton.Left);
        _window.MouseUp(new Point(340, 220), MouseButton.Left);
        Assert.False(_swipe.IsOpen);
        Drag(dx, dy);
        actions.Clear();
        Assert.False(_swipe.IsOpen);
    }

    [AvaloniaFact]
    public void ExecuteOnlyFiresOnceAndCanRemainOpen()
    {
        _item.BehaviorOnInvoked = SwipeBehaviorOnInvoked.RemainOpen;
        var actions = new SwipeItems { Mode = SwipeMode.Execute };
        actions.Add(_item);
        Assert.Throws<ArgumentException>(() => actions.Add(new SwipeItem()));
        _swipe.BottomItems = actions;
        int invoked = 0;
        _item.Invoked += (_, args) =>
        {
            Assert.Same(_swipe, args.SwipeControl);
            invoked++;
        };
        Show();
        Drag(0, -55);
        Assert.True(_swipe.IsOpen);
        Assert.Equal(1, invoked);
        Drag(0, 48);
        Assert.False(_swipe.IsOpen);
        Assert.Equal(1, invoked);
        _item.BehaviorOnInvoked = SwipeBehaviorOnInvoked.Close;
        Drag(0, -55);
        Assert.False(_swipe.IsOpen);
        Assert.Equal(2, invoked);
    }

    [AvaloniaFact]
    public void AxisCanChangeAfterRemovingOldItemsAndDetachCloses()
    {
        _swipe.LeftItems = [_item];
        Assert.Throws<ArgumentException>(() => _swipe.TopItems = [_item]);
        _swipe.LeftItems = null;
        _swipe.TopItems = [_item];
        Show();
        Drag(0, 44);
        Assert.True(_swipe.IsOpen);
        _window.Content = null;
        Assert.False(_swipe.IsOpen);
    }

    [AvaloniaFact]
    public void DistinctDialogThemesApplyAndCanBeCleared()
    {
        var dialog = new ContentDialog
        {
            PrimaryButtonText = "Save", SecondaryButtonText = "Discard", CloseButtonText = "Cancel",
            PrimaryButtonStyle = new ControlTheme(typeof(Button)),
            SecondaryButtonStyle = new ControlTheme(typeof(Button)),
            CloseButtonStyle = new ControlTheme(typeof(Button))
        };
        _window.Content = dialog;
        _window.Show();
        Layout();
        Button Find(string id) => dialog.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_" + id + "Button");
        Assert.Same(dialog.PrimaryButtonStyle, Find("Primary").Theme);
        Assert.Same(dialog.SecondaryButtonStyle, Find("Secondary").Theme);
        Assert.Same(dialog.CloseButtonStyle, Find("Close").Theme);
        dialog.PrimaryButtonStyle = null;
        Layout();
        Assert.Null(Find("Primary").Theme);
        Assert.Same(dialog.SecondaryButtonStyle, Find("Secondary").Theme);
    }

    public void Dispose() => _window.Close();
}
