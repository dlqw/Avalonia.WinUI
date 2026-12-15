using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Diagnostics;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class ToolTipTests : IDisposable
{
    private readonly Window _window = new() { Width = 580, Height = 420 };
    private readonly Button _button = new() { Width = 100, Height = 40, Content = "Open" };
    private readonly W.ToolTip _tip = new() { Content = "ToolTip" };

    private void Show()
    {
        _window.Content = _button;
        _window.Show();
        Layout();
    }

    private void Layout()
    {
        _window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    }

    [AvaloniaFact]
    public void ProgrammaticOpenAndHoverShareOneLifetime()
    {
        int opened = 0, closed = 0;
        _tip.Opened += (_, _) => ++opened;
        _tip.Closed += (_, _) => ++closed;
        Assert.Equal(PlacementMode.Top, _tip.Placement);
        Assert.Equal(0, _tip.TemplateSettings.FromHorizontalOffset);
        Assert.Equal(0, _tip.TemplateSettings.FromVerticalOffset);
        W.ToolTipService.SetToolTip(_button, _tip);
        W.ToolTipService.SetInitialShowDelay(_button, 0);
        Show();
        for (int i = 1; i <= 3; i++)
        {
            _tip.IsOpen = true;
            Layout();
            Assert.NotNull(((IPopupHostProvider)_tip).PopupHost);
            Assert.True(ToolTip.GetIsOpen(_button));
            Assert.Equal(i, opened);
            _tip.IsOpen = false;
            Layout();
            Assert.Null(((IPopupHostProvider)_tip).PopupHost);
            Assert.Equal(i, closed);
        }
        var p = _button.TranslatePoint(new Point(20, 20), _window)!.Value;
        _window.MouseMove(p);
        Layout();
        Assert.True(_tip.IsOpen);
        _window.MouseMove(p.WithX(p.X + 10));
        Layout();
        Assert.Equal(4, opened);
        _window.MouseMove(new Point(5, 5));
        Layout();
        Assert.False(_tip.IsOpen);
        Assert.Equal(4, closed);
    }

    [AvaloniaFact]
    public void StandaloneOpenPreservesOwnersAttachedTip()
    {
        Show();
        ToolTip.SetTip(_button, "Existing");
        _tip.PlacementTarget = _button;
        _tip.IsOpen = true;
        Layout();
        Assert.Same(_tip, ToolTip.GetTip(_button));
        Assert.True(ToolTip.GetIsOpen(_button));
        _tip.IsOpen = false;
        Layout();
        Assert.Equal("Existing", ToolTip.GetTip(_button));
        Assert.False(ToolTip.GetIsOpen(_button));
    }

    [AvaloniaFact]
    public void OpenBeforeAttachAndDetachCloseCleanly()
    {
        W.ToolTipService.SetToolTip(_button, _tip);
        _tip.IsOpen = true;
        Show();
        Assert.True(ToolTip.GetIsOpen(_button));
        Assert.NotNull(((IPopupHostProvider)_tip).PopupHost);
        _window.Content = null;
        Layout();
        Assert.False(_tip.IsOpen);
        Assert.Null(((IPopupHostProvider)_tip).PopupHost);
        _window.Content = _button;
        _tip.IsOpen = true;
        Layout();
        Assert.True(ToolTip.GetIsOpen(_button));
    }

    [AvaloniaFact]
    public void PlacementFollowsLiveChangesAndResetsAfterReplacement()
    {
        ToolTip.SetHorizontalOffset(_button, 44);
        W.ToolTipService.SetToolTip(_button, _tip);
        W.ToolTipService.SetPlacement(_button, PlacementMode.Right);
        Show();
        _tip.IsOpen = true;
        Layout();
        _tip.VerticalOffset = 15;
        _tip.HorizontalOffset = 9;
        _tip.Placement = PlacementMode.Bottom;
        _tip.PlacementRect = new Rect(5, 10, 20, 12);
        Layout();
        Assert.True(_tip.IsOpen);
        Assert.Equal(9, ToolTip.GetHorizontalOffset(_button));
        Assert.Equal(15, ToolTip.GetVerticalOffset(_button));
        W.ToolTipService.SetToolTip(_button, "replacement");
        Layout();
        var replacement = Assert.IsType<W.ToolTip>(ToolTip.GetTip(_button));
        Assert.True(replacement.IsOpen);
        Assert.False(_tip.IsOpen);
        Assert.Equal(0, ToolTip.GetHorizontalOffset(_button));
        W.ToolTipService.SetToolTip(_button, null);
        Assert.False(replacement.IsOpen);
        Assert.Equal(44, ToolTip.GetHorizontalOffset(_button));
        Assert.Null(ToolTip.GetCustomPopupPlacementCallback(_button));
    }

    [AvaloniaFact]
    public async Task DurationStopsAfterCloseAndResetsOnReopen()
    {
        W.ToolTipService.SetToolTip(_button, _tip);
        W.ToolTipService.SetShowDuration(_button, 75);
        Show();
        _tip.IsOpen = true;
        Layout();
        await Task.Delay(190);
        Assert.False(_tip.IsOpen);
        W.ToolTipService.SetShowDuration(_button, 0);
        _tip.IsOpen = true;
        Layout();
        await Task.Delay(130);
        Assert.True(_tip.IsOpen);
        W.ToolTipService.SetShowDuration(_button, 45);
        await Task.Delay(120);
        Assert.False(_tip.IsOpen);
    }

    [AvaloniaTheory]
    [InlineData(PlacementMode.Top, 0, -1)]
    [InlineData(PlacementMode.Bottom, 0, 1)]
    [InlineData(PlacementMode.Left, -1, 0)]
    [InlineData(PlacementMode.Right, 1, 0)]
    public void PlacementRectAndTargetAreUsedInOwnerCoordinates(PlacementMode mode, int dx, int dy)
    {
        W.ToolTipService.SetPlacement(_button, mode);
        W.ToolTipService.SetToolTip(_button, _tip);
        var target = new Border { Width = 140, Height = 70 };
        var host = new StackPanel { VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center, Children = { target, _button } };
        _window.Content = host;
        _window.Show();
        Layout();
        W.ToolTipService.SetPlacementTarget(_button, target);
        var rect = new Rect(20, 30, 42, 16);
        W.ToolTipService.SetPlacementRect(_button, rect);
        _tip.IsOpen = true;
        Layout();
        var anchor = target.PointToScreen(rect.Center);
        var center = _tip.PointToScreen(new Point(_tip.Bounds.Width / 2, _tip.Bounds.Height / 2));
        var expectedX = anchor.X + dx * (rect.Width / 2 + _tip.Bounds.Width / 2 + 4);
        var expectedY = anchor.Y + dy * (rect.Height / 2 + _tip.Bounds.Height / 2 + 4);
        Assert.InRange(Math.Abs(center.X - expectedX), 0, 1.5);
        Assert.InRange(Math.Abs(center.Y - expectedY), 0, 1.5);

        _tip.PlacementRect = rect.Translate(new Vector(12, 5));
        Layout();
        var moved = _tip.PointToScreen(new Point(_tip.Bounds.Width / 2, _tip.Bounds.Height / 2));
        Assert.InRange(moved.X - center.X, 11, 13);
        Assert.InRange(moved.Y - center.Y, 4, 6);
    }

    public void Dispose() => _window.Close();
}
