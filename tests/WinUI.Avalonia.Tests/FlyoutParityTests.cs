using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;
using P = WinUI.Avalonia.Controls.Primitives;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class FlyoutParityTests : IDisposable
{
    private readonly Button _button = new() { Content = "Target", HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Center, Width = 144, Height = 56 };
    private readonly Window _window = new() { Width = 680, Height = 520 };
    private readonly Grid _root = new();

    public FlyoutParityTests()
    {
        _root.Children.Add(_button);
        _window.Content = _root;
        _window.Show();
        Pump();
    }

    public void Dispose() => _window.Close();

    private void Pump()
    {
        for (int i = 0; i < 5; i++)
        {
            _window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }

    [AvaloniaFact]
    public void PlacementFollowsAnchorOnEveryEdgeAndRestoresAfterFull()
    {
        var f = new W.Flyout { Content = "Hello" };
        foreach (var mode in Enum.GetValues<P.FlyoutPlacementMode>())
        {
            f.ShowAt(_button, new P.FlyoutShowOptions { Placement = mode });
            Pump();
            var child = Assert.IsType<W.FlyoutPresenter>(f.PopupHost.Child);
            var pos = child.TranslatePoint(default, _button)!.Value;
            var rect = new Rect(pos, child.Bounds.Size);
            Assert.Same(_window, f.XamlRoot);
            Assert.True(f.IsConstrainedToRootBounds);
            Assert.Equal(P.FlyoutPlacementMode.Top, f.Placement);
            if (mode == P.FlyoutPlacementMode.Full)
            {
                Assert.Equal(456, child.Bounds.Width);
                Assert.Equal(_window.ClientSize.Height, child.Bounds.Height);
            }
            else
            {
                var name = mode == P.FlyoutPlacementMode.Auto ? "Top" : mode.ToString();
                Assert.InRange(child.Bounds.Width, 95, 97);
                if (name.StartsWith("Top")) Assert.InRange(rect.Bottom, -5, -3);
                if (name.StartsWith("Bottom")) Assert.InRange(pos.Y, 59, 61);
                if (name.StartsWith("Right")) Assert.InRange(pos.X, 147, 149);
                if (name.StartsWith("Left")) Assert.InRange(rect.Right, -5, -3);
                if (name.EndsWith("AlignedLeft")) Assert.InRange(pos.X, -1, 1);
                if (name.EndsWith("AlignedRight")) Assert.InRange(rect.Right, 143, 145);
                if (name.EndsWith("AlignedTop")) Assert.InRange(pos.Y, -1, 1);
                if (name.EndsWith("AlignedBottom")) Assert.InRange(rect.Bottom, 55, 57);
            }
            f.Hide();
            Pump();
        }
    }

    [AvaloniaFact]
    public void PointExclusionRectAndTransientFocusAreScopedToRequest()
    {
        var box = new TextBox();
        var f = new W.Flyout { Content = box, AreOpenCloseAnimationsEnabled = false };
        _button.Focus();
        f.ShowAt(_button, new P.FlyoutShowOptions
        {
            Position = new Point(20, 22), ExclusionRect = new Rect(0, 0, 120, 93),
            Placement = P.FlyoutPlacementMode.Bottom, ShowMode = P.FlyoutShowMode.Transient
        });
        Pump();
        var child = f.PopupHost.Child!;
        Assert.InRange(child.TranslatePoint(default, _button)!.Value.Y, 92, 94);
        Assert.Contains("noFlyoutAnimations", child.Classes);
        Assert.True(_button.IsFocused);
        f.Hide();
        f.AreOpenCloseAnimationsEnabled = true;
        f.ShowAt(_button, new P.FlyoutShowOptions());
        Pump();
        Assert.DoesNotContain("noFlyoutAnimations", child.Classes);
        Assert.Equal(P.FlyoutShowMode.Standard, f.ShowMode);
        Assert.True(box.IsFocused);
        f.Hide();
        Pump();
        Assert.True(_button.IsFocused);
    }

    [AvaloniaFact]
    public void CanceledOpeningClosingAndReopeningDoNotLeaveAStaleTarget()
    {
        var f = new W.Flyout { Content = "Open" };
        var opens = 0;
        var closes = 0;
        f.Opening += (_, e) => ((System.ComponentModel.CancelEventArgs)e).Cancel = ++opens == 1;
        f.Closing += (_, e) => e.Cancel = ++closes == 1;
        var other = new Button();
        _root.Children.Add(other);
        f.ShowAt(_button);
        Assert.False(f.IsOpen);
        Assert.Null(f.Target);
        Assert.Null(f.PopupHost.Parent);
        f.ShowAt(_button);
        Pump();
        f.ShowAt(other);
        Assert.Same(_button, f.Target);
        f.Closed += (_, _) => f.ShowAt(other);
        f.Hide();
        Pump();
        Assert.True(f.IsOpen);
        Assert.Same(other, f.Target);
        _root.Children.Remove(other);
        Pump();
        Assert.False(f.IsOpen);
    }

    [AvaloniaFact]
    public void HideDuringOpenedCleansUpAndShortcutInvokesOnce()
    {
        var action = new W.AppBarButton { Label = "Run", KeyboardAccelerators = { new() { Key = Key.F3 } } };
        int clicks = 0, count = 0;
        action.Click += (_, _) => clicks++;
        var f = new W.Flyout { Content = action };
        f.Opened += (_, _) => { if (++count == 1) f.Hide(); };
        f.ShowAt(_button);
        Pump();
        Assert.False(f.IsOpen);
        f.ShowAt(_button);
        Pump();
        var e = new KeyEventArgs { Key = Key.F3 };
        Assert.True(f.TryInvokeKeyboardAccelerator(e));
        Assert.False(f.TryInvokeKeyboardAccelerator(e));
        Assert.Equal(1, clicks);
        f.Hide();
    }

    [AvaloniaFact]
    public void PopupTracksDesiredAndFlippedPlacementAndRestoresChildTransitions()
    {
        var child = new Border { Width = 96, Height = 48 };
        var popup = new P.Popup
        {
            Child = child, PlacementTarget = _button, ChildTransitions = new(),
            DesiredPlacement = P.PopupPlacementMode.Bottom
        };
        _root.Children.Add(popup);
        var changes = new List<P.PopupPlacementMode>();
        popup.ActualPlacementChanged += (_, _) => changes.Add(popup.ActualPlacement);
        popup.IsOpen = true;
        Pump();
        Assert.Same(popup.ChildTransitions, child.Transitions);
        Assert.Equal(P.PopupPlacementMode.Bottom, popup.ActualPlacement);
        Assert.InRange(child.TranslatePoint(default, _button)!.Value.Y, 55, 57);
        popup.DesiredPlacement = P.PopupPlacementMode.TopEdgeAlignedRight;
        Pump();
        Assert.Equal(P.PopupPlacementMode.TopEdgeAlignedRight, popup.ActualPlacement);
        Assert.InRange(child.TranslatePoint(default, _button)!.Value.X, 47, 49);
        _button.VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top;
        Pump();
        Assert.Equal(P.PopupPlacementMode.BottomEdgeAlignedRight, popup.ActualPlacement);
        popup.IsOpen = false;
        Assert.Null(child.Transitions);
        Assert.Equal(new[] { P.PopupPlacementMode.Bottom, P.PopupPlacementMode.TopEdgeAlignedRight, P.PopupPlacementMode.BottomEdgeAlignedRight }, changes);
    }

    [AvaloniaFact]
    public void ElementSoundModeHonorsFocusOnlyAndOffWithoutPlayingSystemAudio()
    {
        var received = new List<ElementSoundKind>();
        var f = new W.Flyout { Content = new TextBox() };
        var output = ElementSoundPlayer.AudioOutput;
        var state = ElementSoundPlayer.State;
        try
        {
            ElementSoundPlayer.AudioOutput = (kind, pcm) =>
            {
                Assert.True(pcm.Span.StartsWith("RIFF"u8));
                Assert.Equal(pcm.Length, BitConverter.ToInt32(pcm.Span[4..8]) + 8);
                received.Add(kind);
            };
            ElementSoundPlayer.State = ElementSoundPlayerState.On;
            foreach (var mode in Enum.GetValues<ElementSoundMode>())
            {
                received.Clear();
                f.ElementSoundMode = mode;
                _button.Focus();
                f.ShowAt(_button);
                Pump();
                f.Hide();
                Assert.Equal(mode == ElementSoundMode.Default, received.Contains(ElementSoundKind.Show));
                Assert.Equal(mode == ElementSoundMode.Default, received.Contains(ElementSoundKind.Hide));
                Assert.Equal(mode != ElementSoundMode.Off, received.Contains(ElementSoundKind.Focus));
            }
        }
        finally
        {
            ElementSoundPlayer.AudioOutput = output;
            ElementSoundPlayer.State = state;
        }
    }
}
