using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class ToggleSwitchTests : IDisposable
{
    private readonly W.ToggleSwitch _switch = new() { Header = "Network", OnContent = "Connected", OffContent = "Disconnected" };
    private readonly Window _window = new() { Width = 450, Height = 200 };
    private readonly Border _track;
    private readonly Grid _knob;

    public ToggleSwitchTests()
    {
        _window.Content = _switch;
        _window.Show();
        Pump();
        _track = _switch.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "SwitchKnobBounds");
        _knob = _switch.GetVisualDescendants().OfType<Grid>().Single(b => b.Name == "PART_MovingKnobs");
        _switch.KnobTransitions = null!;
    }

    private Point At(double x) => _track.TranslatePoint(new Point(x, 10), _window)!.Value;
    private void Pump()
    {
        _window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        _window.UpdateLayout();
    }

    public void Dispose() => _window.Close();

    [AvaloniaFact]
    public void EachChangeUpdatesBothPropertiesBeforeToggledAndPreservesTwoWayBinding()
    {
        var source = new CheckBox { IsChecked = false };
        using var binding = _switch.Bind(W.ToggleSwitch.IsOnProperty, new Binding("IsChecked") { Source = source });
        int calls = 0;
        _switch.Toggled += (_, _) =>
        {
            Assert.Equal(_switch.IsOn, _switch.IsChecked);
            calls++;
        };
        source.IsChecked = true;
        Assert.True(_switch.IsOn);
        _window.MouseDown(At(28), MouseButton.Left);
        _window.MouseUp(At(28), MouseButton.Left);
        Pump();
        Assert.False(source.IsChecked);
        _switch.IsChecked = true;
        _switch.IsChecked = true;
        Pump();
        Assert.True(source.IsChecked);
        Assert.Equal(3, calls);
    }

    [AvaloniaFact]
    public void DirectionalKeysCommitOnReleaseAndMirrorWithFlow()
    {
        _switch.Focus();
        void KeyPress(PhysicalKey key)
        {
            var before = _switch.IsOn;
            _window.KeyPressQwerty(key, RawInputModifiers.None);
            Assert.Equal(before, _switch.IsOn);
            _window.KeyReleaseQwerty(key, RawInputModifiers.None);
        }
        KeyPress(PhysicalKey.ArrowRight);
        Assert.True(_switch.IsOn);
        KeyPress(PhysicalKey.ArrowDown);
        Assert.False(_switch.IsOn);
        KeyPress(PhysicalKey.End);
        Assert.True(_switch.IsOn);
        KeyPress(PhysicalKey.Home);
        Assert.False(_switch.IsOn);
        _switch.FlowDirection = FlowDirection.RightToLeft;
        KeyPress(PhysicalKey.ArrowLeft);
        Assert.True(_switch.IsOn);
        KeyPress(PhysicalKey.ArrowRight);
        Assert.False(_switch.IsOn);
        KeyPress(PhysicalKey.Space);
        Assert.True(_switch.IsOn);
        KeyPress(PhysicalKey.Enter);
        Assert.True(_switch.IsOn);
    }

    [AvaloniaFact]
    public void DragAcrossTrackClampsAndCommitsOnlyOnRelease()
    {
        var settings = _switch.TemplateSettings;
        Assert.Equal(20, settings.KnobOnToOffOffset);
        Assert.Equal(-20, settings.KnobOffToOnOffset);
        Assert.Equal(0, settings.CurtainOffToOnOffset);
        Assert.False(_knob.IsHitTestVisible);
        int calls = 0;
        _switch.Toggled += (_, _) => calls++;
        _window.MouseDown(At(7), MouseButton.Left);
        _window.MouseMove(At(15));
        Pump();
        Assert.Equal(8, Canvas.GetLeft(_knob));
        Assert.Equal(8, settings.KnobCurrentToOffOffset);
        Assert.Equal(-12, settings.KnobCurrentToOnOffset);
        Assert.False(_switch.IsOn);
        _window.MouseMove(At(80));
        Pump();
        Assert.Equal(20, Canvas.GetLeft(_knob));
        Assert.False(_switch.IsOn);
        _window.MouseUp(At(80), MouseButton.Left);
        Pump();
        Assert.True(_switch.IsOn);
        Assert.Equal(1, calls);
        _window.MouseDown(At(27), MouseButton.Left);
        _window.MouseMove(At(20));
        _window.MouseUp(At(20), MouseButton.Left);
        Assert.True(_switch.IsOn);
        Assert.Equal(1, calls);
        _window.MouseDown(At(26), MouseButton.Left);
        _window.MouseMove(At(6));
        _window.MouseUp(At(6), MouseButton.Left);
        Pump();
        Assert.False(_switch.IsOn);
        Assert.Equal(2, calls);
        Assert.Equal(0, Canvas.GetLeft(_knob));
        Assert.False(_switch.IsPressed);
    }

    [AvaloniaFact]
    public void CanceledDragRestoresTrackAndNextTapWorks()
    {
        _switch.Focus();
        _window.MouseDown(At(8), MouseButton.Left);
        _window.MouseMove(At(24));
        _window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        _window.MouseUp(At(24), MouseButton.Left);
        Pump();
        Assert.False(_switch.IsOn);
        Assert.False(_switch.IsPressed);
        Assert.DoesNotContain(":dragging", _switch.Classes);
        Assert.Equal(0, Canvas.GetLeft(_knob));
        _window.MouseDown(At(8), MouseButton.Left);
        _window.MouseUp(At(8), MouseButton.Left);
        Assert.True(_switch.IsOn);
    }

    [AvaloniaFact]
    public void DragUsesLocalCoordinatesInRightToLeftLayout()
    {
        _switch.FlowDirection = FlowDirection.RightToLeft;
        Pump();
        Assert.True(At(5).X > At(27).X);
        _window.MouseDown(At(5), MouseButton.Left);
        _window.MouseMove(At(27));
        _window.MouseUp(At(27), MouseButton.Left);
        Pump();
        Assert.True(_switch.IsOn);
    }
}
