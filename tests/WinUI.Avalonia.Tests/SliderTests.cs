using System.Globalization;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class SliderTests : IDisposable
{
    private readonly Window _window = new() { Width = 520, Height = 440 };
    private readonly W.Slider _slider = new() { Width = 218, HorizontalAlignment = HorizontalAlignment.Left };
    private Grid Thumb => _slider.GetVisualDescendants().OfType<Grid>().Single(g => g.Name == "PART_Thumb");
    private W.SliderPresenter Track => _slider.GetVisualDescendants().OfType<W.SliderPresenter>().Single();
    private Popup Tip => _slider.GetVisualDescendants().OfType<Popup>().Single();

    private void Show(Control? control = null)
    {
        _window.Content = control ?? _slider;
        _window.Show();
        Layout();
    }

    private void Layout()
    {
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    }

    private Point Position(double fraction)
    {
        var horizontal = _slider.Orientation == Orientation.Horizontal;
        var length = horizontal ? Track.Bounds.Width : Track.Bounds.Height;
        var grip = horizontal ? Thumb.Bounds.Width : Thumb.Bounds.Height;
        var offset = grip / 2 + (length - grip) * fraction;
        return Track.TranslatePoint(horizontal ? new Point(offset, Track.Bounds.Height / 2) :
            new Point(Track.Bounds.Width / 2, offset), _window)!.Value;
    }

    private void Key(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        _window.KeyPressQwerty(key, modifiers);
        _window.KeyReleaseQwerty(key, modifiers);
        Layout();
    }

    [AvaloniaFact]
    public void DirectAssignmentsDoNotSnapOrBackPropagateIntermediateValues()
    {
        Assert.Equal(W.TickPlacement.Inline, _slider.TickPlacement);
        Assert.Equal(W.SliderSnapsTo.StepValues, _slider.SnapsTo);
        Assert.Equal(1, _slider.StepFrequency);
        Assert.Equal(0, _slider.TickFrequency);
        Assert.True(_slider.IsThumbToolTipEnabled);
        _slider.SnapsTo = W.SliderSnapsTo.Ticks;
        _slider.TickFrequency = 20;
        _slider.Header = "Volume";
        _slider.Value = 33.7;
        Show();
        Assert.Equal(33.7, _slider.IntermediateValue);
        Assert.InRange(Thumb.Bounds.X, 66, 68);
        _slider.IntermediateValue = 115;
        Layout();
        Assert.Equal(115, _slider.IntermediateValue);
        Assert.Equal(33.7, _slider.Value);
        Assert.Equal(Track.Bounds.Width, Thumb.Bounds.Right);
        _slider.Value = 120;
        Assert.Equal(100, _slider.IntermediateValue);
        _slider.Maximum = 90;
        Assert.Equal(90, _slider.IntermediateValue);
        Assert.InRange(_slider.Bounds.Height, 52, 59);
    }

    [AvaloniaTheory]
    [InlineData(false, false, false, 37, 40)]
    [InlineData(true, false, false, 63, 60)]
    [InlineData(false, true, false, 63, 60)]
    [InlineData(true, true, false, 37, 40)]
    [InlineData(false, false, true, 37, 25)]
    public void TrackFollowsPointerWhileValueSnaps(bool vertical, bool reversed, bool ticks, double raw, double value)
    {
        _slider.StepFrequency = 10;
        _slider.TickFrequency = 25;
        _slider.SnapsTo = ticks ? W.SliderSnapsTo.Ticks : W.SliderSnapsTo.StepValues;
        _slider.IsDirectionReversed = reversed;
        if (vertical)
        {
            _slider.Orientation = Orientation.Vertical;
            _slider.Width = double.NaN;
            _slider.Height = 218;
        }
        Show();
        var p = Position(.37);
        _window.MouseDown(p, MouseButton.Left);
        Layout();
        Assert.Equal(raw, _slider.IntermediateValue, 6);
        Assert.Equal(value, _slider.Value);
        Assert.True(Tip.IsOpen);
        Assert.Equal(vertical ? PlacementMode.Left : PlacementMode.Top, Tip.Placement);
        var center = Track.TranslatePoint(Thumb.Bounds.Center, _window)!.Value;
        Assert.InRange(Math.Abs(center.X - p.X) + Math.Abs(center.Y - p.Y), 0, .75);
        _window.MouseUp(p, MouseButton.Left);
        Layout();
        Assert.False(Tip.IsOpen);
        Assert.Equal(value, _slider.IntermediateValue);
    }

    [AvaloniaFact]
    public void DragPreservesGrabOffsetAndReleasesCaptureWhenDisabled()
    {
        _slider.StepFrequency = 20;
        _slider.Value = 40;
        Show();
        var edge = Position(.43);
        _window.MouseDown(edge, MouseButton.Left);
        Assert.Equal(40, _slider.IntermediateValue);
        _window.MouseMove(Position(.68), RawInputModifiers.LeftMouseButton);
        Layout();
        Assert.Equal(65, _slider.IntermediateValue, 6);
        Assert.Equal(60, _slider.Value);
        _slider.IsEnabled = false;
        Assert.False(Tip.IsOpen);
        Assert.Equal(60, _slider.IntermediateValue);
        _slider.IsEnabled = true;
        _window.MouseMove(Position(.84), RawInputModifiers.LeftMouseButton);
        _window.MouseUp(Position(.84), MouseButton.Left);
        Assert.Equal(60, _slider.Value);
    }

    [AvaloniaTheory]
    [InlineData(.05, 5, 0)]
    [InlineData(.15, 15, 10)]
    [InlineData(.99, 99, 100)]
    public void HalfwayStepsUseLowerValue(double fraction, double raw, double snapped)
    {
        _slider.Value = 60;
        _slider.StepFrequency = 10;
        Show();
        var p = Position(fraction);
        _window.MouseDown(p, MouseButton.Left);
        Assert.Equal(raw, _slider.IntermediateValue, 6);
        Assert.Equal(snapped, _slider.Value);
        _window.MouseUp(p, MouseButton.Left);
    }

    [AvaloniaFact]
    public void KeyboardHonorsSmallChangeTicksAndDirection()
    {
        _slider.Maximum = 103;
        _slider.StepFrequency = 10;
        _slider.TickFrequency = 20;
        _slider.SmallChange = 3;
        _slider.Value = 30;
        Show();
        _slider.Focus();
        Key(PhysicalKey.ArrowRight);
        Assert.Equal(33, _slider.Value);
        Assert.True(Tip.IsOpen);
        _slider.SnapsTo = W.SliderSnapsTo.Ticks;
        Key(PhysicalKey.ArrowRight);
        Assert.Equal(60, _slider.Value);
        _slider.FlowDirection = FlowDirection.RightToLeft;
        Key(PhysicalKey.ArrowRight);
        Assert.Equal(40, _slider.Value);
        _slider.IsDirectionReversed = true;
        Key(PhysicalKey.ArrowRight);
        Assert.Equal(60, _slider.Value);
        Key(PhysicalKey.ArrowUp);
        Assert.Equal(40, _slider.Value);
        Key(PhysicalKey.End);
        Assert.Equal(103, _slider.Value);
        Key(PhysicalKey.ArrowUp);
        Assert.Equal(100, _slider.Value);
        Key(PhysicalKey.Home);
        Assert.Equal(0, _slider.Value);
        _slider.IsThumbToolTipEnabled = false;
        Assert.False(Tip.IsOpen);
    }

    [AvaloniaFact]
    public void LiveConverterAndTwoWayBindingSurvivePointerInput()
    {
        var source = new W.Slider { Value = 10 };
        _slider.Bind(W.Slider.ValueProperty, new Binding("Value") { Source = source, Mode = BindingMode.TwoWay });
        _slider.ThumbToolTipValueConverter = new FuncValueConverter<double, string>(v => $"Volume {v:0}%");
        _slider.StepFrequency = .25;
        Show();
        var p = Position(.37);
        _window.MouseDown(p, MouseButton.Left);
        Layout();
        var label = Assert.IsType<ContentControl>(Assert.IsType<Border>(Tip.Child).Child);
        Assert.Equal("Volume 37%", label.Content);
        _slider.ThumbToolTipValueConverter = null;
        Assert.Equal(37d.ToString("F2", CultureInfo.CurrentCulture), label.Content);
        _window.MouseUp(p, MouseButton.Left);
        Assert.Equal(37, source.Value);
        source.Value = 73;
        Assert.Equal(73, _slider.IntermediateValue);
        _window.MouseDown(Position(.45), MouseButton.Left);
        var tip = Tip;
        _window.Content = null;
        Assert.False(tip.IsOpen);
    }

    [AvaloniaFact]
    public void PeerExposesNumericAndFormattedValue()
    {
        _slider.Header = "Zoom";
        Show();
        var peer = ControlAutomationPeer.CreatePeerForElement(_slider)!;
        Assert.Equal(AutomationControlType.Slider, peer.GetAutomationControlType());
        Assert.Equal("Zoom", peer.GetName());
        var range = Assert.IsAssignableFrom<IRangeValueProvider>(peer);
        var formatted = Assert.IsAssignableFrom<IValueProvider>(peer);
        range.SetValue(64);
        Assert.Equal("64", formatted.Value);
        formatted.SetValue("25");
        Assert.Equal(25, range.Value);
    }

    [AvaloniaFact]
    public void ChannelSlidersUseDegreesAndPercentagesInsideThePicker()
    {
        var picker = new W.ColorPicker
        {
            ColorSpectrumComponents = W.ColorSpectrumComponents.SaturationValue,
            IsAlphaEnabled = true, Color = Colors.Green
        };
        Show(picker);
        var channels = picker.GetVisualDescendants().OfType<W.ColorPickerSlider>().ToArray();
        var hue = channels.Single(x => x.ColorChannel == W.ColorPickerHsvChannel.Hue);
        var alpha = channels.Single(x => x.ColorChannel == W.ColorPickerHsvChannel.Alpha);
        Assert.Equal(359, hue.Maximum);
        Assert.Equal(100, alpha.Maximum);
        alpha.Value = 50;
        Assert.Equal(128, picker.Color.A);
        picker.MinHue = 100;
        picker.MaxHue = 128;
        Assert.Equal(100, hue.Minimum);
        Assert.Equal(128, hue.Maximum);
        hue.Focus();
        Key(PhysicalKey.ArrowRight, RawInputModifiers.Control);
        Assert.Equal(128, hue.Value);
        picker.ColorSpectrumComponents = W.ColorSpectrumComponents.HueValue;
        Assert.Equal(W.ColorPickerHsvChannel.Saturation, hue.ColorChannel);
        Assert.Equal(100, hue.Maximum);
        Assert.Equal(0, hue.Minimum);
        picker.ColorSpectrumComponents = W.ColorSpectrumComponents.HueSaturation;
        Assert.Equal(W.ColorPickerHsvChannel.Value, hue.ColorChannel);
        picker.MaxValue = 40;
        Assert.Equal(40, hue.Maximum);
        Assert.InRange(hue.Value, 0, 40);
    }

    [AvaloniaFact]
    public void NormalizedColorSliderAndStrokeWidthPreserveTheirRanges()
    {
        var normalized = new W.ColorSlider { Width = 210, Value = .6 };
        var stroke = new W.InkToolbarStrokeWidthSlider { Minimum = 1, Maximum = 24, Value = 7 };
        Show(new StackPanel { Children = { normalized, stroke } });
        Assert.Equal(1, normalized.Maximum);
        normalized.Focus();
        Key(PhysicalKey.ArrowLeft);
        Assert.Equal(.59, normalized.Value, 5);
        var provider = Assert.IsAssignableFrom<IValueProvider>(ControlAutomationPeer.CreatePeerForElement(stroke));
        Assert.Equal("7 px", provider.Value);
        stroke.Focus();
        Key(PhysicalKey.ArrowRight);
        Assert.Equal("8 px", provider.Value);
    }

    [AvaloniaFact]
    public void DenseTicksAndCollapsedRangesStayFinite()
    {
        _slider.TickPlacement = W.TickPlacement.Outside;
        _slider.TickFrequency = 1e-17;
        _slider.StepFrequency = 0;
        Show();
        var p = Position(.313);
        _window.MouseDown(p, MouseButton.Left);
        _window.MouseUp(p, MouseButton.Left);
        Assert.Equal(31.3, _slider.Value, 5);
        _slider.Maximum = 0;
        Layout();
        Assert.Equal(0, _slider.Value);
        Assert.Equal(0, _slider.IntermediateValue);
        Assert.True(double.IsFinite(Thumb.Bounds.X));
        Assert.Equal(0, Thumb.Bounds.X);
    }

    public void Dispose() => _window.Close();
}
