using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using Xunit;
using TextBox = Avalonia.Controls.TextBox;
using ColorPicker = WinUI.Avalonia.Controls.ColorPicker;
using ColorSpectrumShape = WinUI.Avalonia.Controls.ColorSpectrumShape;
using Axis = WinUI.Avalonia.Controls.ColorSpectrumComponents;

namespace WinUI.Avalonia.Tests;

public sealed class ColorPickerTests : IDisposable
{
    private readonly Window _window = new() { Width = 760, Height = 650 };
    private readonly ColorPicker _picker = new() { VerticalAlignment = VerticalAlignment.Top };
    private void Show()
    {
        _window.Content = _picker;
        _window.Show();
        Layout();
    }

    private void Layout()
    {
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    }

    private T Part<T>(string name) where T : Control =>
        _picker.GetVisualDescendants().OfType<T>().Single(c => c.Name == "PART_" + name);
    private void Click(Control control, double x, double y)
    {
        var p = control.TranslatePoint(new Point(x,y), _window)!.Value;
        _window.MouseMove(p);
        _window.MouseDown(p, MouseButton.Left);
        _window.MouseUp(p, MouseButton.Left);
        Layout();
    }

    // Selection ellipse centers measured relative to a native 256 DIP spectrum.
    [AvaloniaTheory]
    [InlineData(Axis.HueValue, 107, 55.2, 40.7, 177.6)]
    [InlineData(Axis.ValueHue, 55.2, 107, 143.9, 200.8)]
    [InlineData(Axis.HueSaturation, 107, 192, 100.2, 143.8)]
    [InlineData(Axis.SaturationHue, 192, 107, 128, 53.5)]
    [InlineData(Axis.SaturationValue, 64, 55.2, 128, 228.4)]
    [InlineData(Axis.ValueSaturation, 55.2, 64, 148.5, 221.8)]
    public void PointerCoordinatesMatchNativePicker(Axis axis, double x, double y, double rx, double ry)
    {
        _picker.IsAlphaEnabled = true;
        _picker.ColorSpectrumComponents = axis;
        Show();
        var spectrum = Part<ColorSpectrum>("Spectrum");
        var slider = Part<ColorSlider>("ValueSlider");
        foreach (var shape in new[] { ColorSpectrumShape.Box, ColorSpectrumShape.Ring })
        {
            _picker.ColorSpectrumShape = shape;
            _picker.Color = slider.Mode switch
            {
                ColorSliderMode.Hue => Color.FromArgb(128, 0, 100, 50),
                ColorSliderMode.Saturation => Color.FromArgb(128, 100, 75, 75),
                _ => Color.FromArgb(128, 200, 0, 0)
            };
            if (shape == ColorSpectrumShape.Box) Click(spectrum, x, y);
            else Click(spectrum, rx, ry);
            Assert.InRange((int)_picker.Color.R, 148, 152);
            Assert.InRange((int)_picker.Color.G, 198, 202);
            Assert.InRange((int)_picker.Color.B, 173, 177);
            Assert.Equal(128, _picker.Color.A);
        }
    }

    [AvaloniaFact]
    public void AlphaHexAndPreviousColorSurviveEditingAndOrientationChanges()
    {
        Assert.Equal(Colors.White, _picker.Color);
        Assert.Null(_picker.PreviousColor);
        Show();
        var changes = new List<ColorPickerColorChangedEventArgs>();
        _picker.ColorChanged += (_, args) => changes.Add(args);
        _picker.PreviousColor = Colors.Blue;
        _picker.IsAlphaEnabled = true;
        _picker.Color = Color.FromArgb(128, 150, 200, 175);
        _picker.Orientation = Orientation.Horizontal;
        Layout();
        var input = Part<TextBox>("HexInput");
        Assert.Equal("#8096C8AF", input.Text);
        Assert.Equal("50%", Part<TextBox>("AlphaInput").Text);
        var slider = Part<ColorSlider>("ValueSlider");
        Assert.Equal(Orientation.Vertical, slider.Orientation);
        Assert.Equal(256, slider.Bounds.Height);
        Assert.Equal(128, Part<Border>("Previous").Bounds.Height);
        Assert.InRange(_picker.Bounds.Width, 662, 670);
        Assert.Equal(312, _picker.Bounds.Height);
        Assert.Equal(Colors.White, Assert.Single(changes).OldColor);
        input.Focus();
        input.Text = "#40FF0000";
        _window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        _window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Layout();
        Assert.Equal(Color.FromArgb(64, 255, 0, 0), _picker.Color);
        Assert.Equal(2, changes.Count);
        Assert.Equal(Colors.Blue, ((ISolidColorBrush)Part<Border>("Previous").Background!).Color);
        _picker.PreviousColor = null;
        _picker.Orientation = Orientation.Vertical;
        Layout();
        Assert.False(Part<Border>("Previous").IsVisible);
        Assert.Equal(256, Part<Border>("Preview").Bounds.Height);
        Assert.Equal(312, _picker.Bounds.Width);
        Assert.InRange(_picker.Bounds.Height, 584, 596);
    }

    [AvaloniaFact]
    public void RangeChangesClampAffectedChannelAndConstrainSliderAndKeyboard()
    {
        _picker.Color = Colors.Aquamarine;
        Show();
        _picker.MinHue = 100;
        _picker.MaxHue = 120;
        _picker.MaxValue = 75;
        _picker.MinSaturation = 45;
        Assert.Equal(Color.FromRgb(95, 191, 95), _picker.Color);
        _picker.ColorSpectrumComponents = Axis.SaturationValue;
        var slider = Part<ColorSlider>("ValueSlider");
        Assert.Equal(ColorSliderMode.Hue, slider.Mode);
        Click(slider, 156, 16);
        var spectrum = Part<ColorSpectrum>("Spectrum");
        Assert.Equal(110, spectrum.Hue, 2);
        slider.Focus();
        _window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.None);
        _window.KeyReleaseQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.None);
        Assert.Equal(109, spectrum.Hue, 2);
        _picker.MinHue = 140;
        Assert.Equal(140, spectrum.Hue, 2);
        Assert.True(double.IsFinite(slider.Value));
        Assert.Throws<ArgumentException>(() => _picker.MaxValue = 101);
    }

    public void Dispose() => _window.Close();
}
