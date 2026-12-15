using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class TeachingTipTests : IDisposable
{
    private readonly Window _window = new() { Width = 1040, Height = 820 };
    private readonly Button _target = new() { Content = "Show", VerticalAlignment = VerticalAlignment.Center,
        HorizontalAlignment = HorizontalAlignment.Center };
    private readonly TeachingTip _tip = new()
    {
        Title = "This is the title", Subtitle = "And this is the subtitle",
        CloseButtonContent = "Close button", ActionButtonContent = "Action button",
        PreferredPlacement = TeachingTipPlacementMode.Bottom, IsLightDismissEnabled = true
    };

    public TeachingTipTests()
    {
        _tip.Target = _target;
        _window.Content = new Grid { Children = { _target, _tip } };
        _window.Show();
        Pump();
    }

    private void Pump()
    {
        for (var i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
            _window.UpdateLayout();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }

    private Popup Popup => _tip.GetVisualDescendants().OfType<Popup>().Single();
    private T Part<T>(string name) where T : Control =>
        Popup.Child!.GetVisualDescendants().OfType<T>().Single(c => c.Name == "PART_" + name);

    private Point Center(Control c) => c.TranslatePoint(new Rect(c.Bounds.Size).Center, _window)!.Value;
    private void Click(Point p)
    {
        _window.MouseMove(p);
        _window.MouseDown(p, MouseButton.Left);
        _window.MouseUp(p, MouseButton.Left);
        Pump();
    }

    private void Open()
    {
        _tip.IsOpen = true;
        Pump();
        Assert.True(Popup.IsOpen);
    }

    [AvaloniaFact]
    public void ChangingButtonsWhileOpenUsesFullWidthAndCorrectDismissAffordance()
    {
        Open();
        var action = Part<Button>("ActionButton");
        var close = Part<Button>("CloseButton");
        var dismiss = Part<Button>("DismissButton");
        for (int mode = 0; mode < 8; mode++)
        {
            _tip.IsLightDismissEnabled = (mode & 4) != 0;
            _tip.CloseButtonContent = (mode & 2) != 0 ? "Close" : null;
            _tip.ActionButtonContent = (mode & 1) != 0 ? "Action" : null;
            Pump();
            Assert.Equal(mode < 2, dismiss.IsVisible);
            Assert.Equal((mode & 1) != 0, action.IsVisible);
            Assert.Equal((mode & 2) != 0, close.IsVisible);
            foreach (var button in new[] { close, action }.Where(b => b.IsVisible))
            {
                var expected = (mode & 3) == 3 ? 135 : 278;
                Assert.InRange(button.Bounds.Width, expected - 1, expected + 1);
            }
        }
    }

    [AvaloniaFact]
    public void ActionRemainsOpenAndCloseCanBeVetoed()
    {
        var log = new List<string>();
        _tip.ActionButtonClick += (_, _) => log.Add("action");
        _tip.CloseButtonClick += (_, _) => log.Add("close");
        _tip.Closing += (_, e) => { log.Add($"closing {e.Reason}"); e.Cancel = log.Count == 3; };
        _tip.Closed += (_, e) => log.Add($"closed {e.Reason}");
        Open();
        Click(Center(Part<Button>("ActionButton")));
        Assert.True(_tip.IsOpen && Popup.IsOpen);
        Click(Center(Part<Button>("CloseButton")));
        Assert.True(_tip.IsOpen && Popup.IsOpen);
        Click(Center(Part<Button>("CloseButton")));
        Assert.False(Popup.IsOpen);
        Assert.Equal(["action", "close", "closing CloseButton", "close", "closing CloseButton", "closed CloseButton"], log);
    }

    [AvaloniaFact]
    public async Task OutsidePressWaitsForEveryDeferralAndSupportsCancellation()
    {
        var calls = 0;
        TeachingTipClosingEventArgs? args = null;
        TeachingTipDeferral? first = null, last = null;
        _tip.Closing += (_, e) =>
        {
            args = e;
            first = e.GetDeferral();
            last = e.GetDeferral();
            calls++;
        };
        Open();
        Click(new Point(5, 5));
        Click(new Point(7, 7));
        Assert.Equal(1, calls);
        Assert.Equal(TeachingTipCloseReason.LightDismiss, args!.Reason);
        Assert.Throws<InvalidOperationException>(() => args.GetDeferral());
        first!.Complete();
        first.Dispose();
        Assert.True(Popup.IsOpen);
        args.Cancel = true;
        await Task.Run(last!.Complete);
        Pump();
        Assert.True(Popup.IsOpen && _tip.IsOpen);
        _tip.IsOpen = false;
        Assert.Equal(TeachingTipCloseReason.Programmatic, args.Reason);
        first.Complete();
        last.Complete();
        Assert.False(Popup.IsOpen);
    }

    [AvaloniaFact]
    public void StaleClosingCallbacksCannotCloseReopenedOrReattachedTips()
    {
        TeachingTipDeferral? pending = null;
        _tip.Closing += (_, e) => pending = e.GetDeferral();
        Open();
        _tip.IsOpen = false;
        Open();
        pending!.Complete();
        Assert.True(_tip.IsOpen && Popup.IsOpen);
        _tip.IsOpen = false;
        var panel = (Grid)_window.Content!;
        panel.Children.Remove(_tip);
        Pump();
        panel.Children.Add(_tip);
        Open();
        pending!.Complete();
        Pump();
        Assert.True(_tip.IsOpen && Popup.IsOpen);
    }

    [AvaloniaFact]
    public void AllSidesTrackTheTargetAndRepositionLive()
    {
        _tip.PlacementMargin = new Thickness(3, 7, 11, 15);
        Open();
        var anchor = Center(_target);
        foreach (var mode in Enum.GetValues<TeachingTipPlacementMode>())
        {
            _tip.PreferredPlacement = mode;
            Pump();
            var tip = Part<Border>("Surface");
            var point = Center(Part<Border>("Beak"));
            var bounds = new Rect(tip.TranslatePoint(default, _window)!.Value, tip.Bounds.Size);
            var name = mode.ToString();
            if (name.StartsWith("Left") || name.StartsWith("Right"))
            {
                Assert.InRange(Math.Abs(point.Y - anchor.Y), 0, 1.5);
                Assert.True(name.StartsWith("Left") ? bounds.Right < anchor.X : bounds.Left > anchor.X, name);
            }
            else
            {
                Assert.InRange(Math.Abs(point.X - anchor.X), 0, 1.5);
                Assert.True(name.StartsWith("Bottom") ? bounds.Top > anchor.Y : bounds.Bottom < anchor.Y, name);
            }
        }
        _tip.Target = null;
        _tip.PreferredPlacement = TeachingTipPlacementMode.Auto;
        Pump();
        Assert.False(Part<Border>("Beak").IsVisible);
        Assert.True(Center(Part<Border>("Surface")).Y > 650);
    }

    [AvaloniaFact]
    public void ButtonThemesAndIconCanChangeWithoutReopening()
    {
        Open();
        var style = new ControlTheme(typeof(Button));
        _tip.ActionButtonStyle = style;
        _tip.IconSource = new SymbolIconSource { Symbol = Symbol.Play };
        Pump();
        Assert.Same(style, Part<Button>("ActionButton").Theme);
        Assert.IsType<SymbolIcon>(_tip.TemplateSettings.IconElement);
        _tip.IconSource = null;
        _tip.CloseButtonStyle = style;
        Pump();
        Assert.Null(_tip.TemplateSettings.IconElement);
        Assert.Same(style, Part<Button>("CloseButton").Theme);
    }

    public void Dispose() => _window.Close();
}
