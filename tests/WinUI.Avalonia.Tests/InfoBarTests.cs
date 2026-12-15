using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class InfoBarTests : IDisposable
{
    private readonly Window _window = new() { Width = 720, Height = 420 };
    private readonly InfoBar _bar = new()
    {
        Width = 660, Title = "Update", Message = "A new version is available.",
        HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left,
        VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top,
        ActionButton = new Button { Content = "Install" }
    };

    private void Layout()
    {
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    }

    private T Part<T>(string name) where T : Control =>
        _bar.GetVisualDescendants().OfType<T>().Single(c => c.Name == "PART_" + name);
    private Point Offset(Control c) => c.TranslatePoint(default, _bar)!.Value;

    [AvaloniaFact]
    public void ReflowsTitleMessageAndActionAsOneColumnWhenSpaceIsLimited()
    {
        _window.Content = _bar;
        _window.Show();
        Layout();
        Assert.False(_bar.IsOpen);
        Assert.Equal(0, _bar.Bounds.Height);
        _bar.IsOpen = true;
        Layout();
        var title = Part<TextBlock>("Title");
        var message = Part<TextBlock>("Message");
        var action = Assert.IsType<Button>(_bar.ActionButton);
        Assert.Equal(Offset(title).Y, Offset(message).Y);
        Assert.True(Offset(message).X >= Offset(title).X + title.Bounds.Width + 11);
        Assert.InRange(_bar.Bounds.Height, 48, 52);
        _bar.Width = 320;
        Layout();
        Assert.Equal(Offset(title).X, Offset(message).X);
        Assert.Equal(Offset(title).X, Offset(action).X);
        Assert.True(Offset(action).Y >= Offset(message).Y + message.Bounds.Height + 11);
        Assert.InRange(_bar.Bounds.Height, 117, 123);
        _bar.Message = string.Join(" ", Enumerable.Repeat("Long notification.", 12));
        Layout();
        Assert.True(Offset(action).Y > Offset(message).Y + message.Bounds.Height);
        Assert.True(Offset(action).Y + action.Bounds.Height < _bar.Bounds.Height);
        _bar.IsIconVisible = false;
        _bar.IsClosable = false;
        Layout();
        Assert.Equal(17, Offset(title).X);
        Assert.False(Part<Button>("CloseButton").IsVisible);
        _bar.Message = "Short";
        _bar.Width = 660;
        Layout();
        Assert.Equal(Offset(title).Y, Offset(message).Y);
    }

    [AvaloniaFact]
    public async Task CanceledCloseDoesNotFireOpenedAndQuickReopenKeepsInput()
    {
        _window.Content = _bar;
        _window.Show();
        var events = new List<string>();
        _bar.Opened += (_, _) => events.Add("open");
        _bar.Closing += (_, e) =>
        {
            events.Add($"closing {e.Reason}");
            e.Cancel = events.Count == 2;
        };
        _bar.Closed += (_, e) => events.Add($"closed {e.Reason}");
        _bar.IsOpen = true;
        Layout();
        var button = Part<Button>("CloseButton");
        var point = button.TranslatePoint(new Rect(button.Bounds.Size).Center, _window)!.Value;
        for (int i = 0; i < 2; i++)
        {
            _window.MouseMove(point);
            _window.MouseDown(point, MouseButton.Left);
            _window.MouseUp(point, MouseButton.Left);
            Layout();
        }
        Assert.Equal(["open", "closing CloseButton", "closing CloseButton", "closed CloseButton"], events);
        Assert.False(Part<Border>("Root").IsHitTestVisible);
        _bar.IsOpen = true;
        await Task.Delay(200);
        Layout();
        Assert.True(Part<Border>("Root").IsHitTestVisible && button.IsEffectivelyVisible);
        _bar.IsOpen = false;
        await Task.Delay(200);
        Layout();
        Assert.Equal(0, _bar.Bounds.Height);
        Assert.Equal("closed Programmatic", events.Last());
    }

    [AvaloniaFact]
    public void BadgeClearsPreviousVisualWhenSwitchingBetweenIconValueAndDot()
    {
        var badge = new InfoBadge { IconSource = new SymbolIconSource { Symbol = Symbol.Home } };
        _window.Content = badge;
        _window.Show();
        Layout();
        var icon = badge.GetVisualDescendants().OfType<Viewbox>().Single(v => v.Name == "PART_Icon");
        var value = badge.GetVisualDescendants().OfType<TextBlock>().Single(v => v.Name == "PART_Value");
        Assert.True(icon.IsVisible && !value.IsVisible);
        badge.Value = 100;
        Layout();
        Assert.True(!icon.IsVisible && value.IsVisible);
        Assert.Equal("100", value.Text);
        badge.IconSource = null;
        badge.Value = -1;
        Layout();
        Assert.False(icon.IsVisible || value.IsVisible);
        Assert.Equal(new Size(4, 4), badge.Bounds.Size);
        Assert.Equal(new CornerRadius(2), badge.TemplateSettings.InfoBadgeCornerRadius);
        Assert.Throws<ArgumentException>(() => badge.Value = -2);
    }

    public void Dispose() => _window.Close();
}
