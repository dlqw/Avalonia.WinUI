using Avalonia;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public enum ColorSpectrumComponents
{
    HueValue, ValueHue, HueSaturation, SaturationHue, SaturationValue, ValueSaturation
}

internal readonly record struct SpectrumRange(double Min, double Max)
{
    public double Clamp(double value) => Math.Clamp(value, Min, Math.Max(Min, Max));
    public double At(double fraction) => Min + Math.Max(0, Max - Min) * Math.Clamp(fraction, 0, 1);
    public double Fraction(double value) => Max > Min ? (Clamp(value) - Min) / (Max - Min) : 0;
}

internal readonly record struct SpectrumAxes(ColorSpectrumComponents Components,
    SpectrumRange Hue, SpectrumRange Saturation, SpectrumRange Value)
{
    public ColorSliderMode Third => Components switch
    {
        ColorSpectrumComponents.HueValue or ColorSpectrumComponents.ValueHue => ColorSliderMode.Saturation,
        ColorSpectrumComponents.ValueSaturation or ColorSpectrumComponents.SaturationValue => ColorSliderMode.Hue,
        _ => ColorSliderMode.Value
    };

    public SpectrumRange Slider => Third switch
    {
        ColorSliderMode.Hue => Hue,
        ColorSliderMode.Saturation => Saturation,
        _ => Value
    };

    public double ThirdValue(double h, double s, double v) => Third switch
    {
        ColorSliderMode.Hue => h,
        ColorSliderMode.Saturation => s,
        _ => v
    };

    public Point Position(double h, double s, double v)
    {
        var x = Hue.Fraction(h);
        var y = Saturation.Fraction(s);
        var z = 1 - Value.Fraction(v);
        return Components switch
        {
            ColorSpectrumComponents.HueValue => new(x, z),
            ColorSpectrumComponents.ValueHue => new(z, x),
            ColorSpectrumComponents.HueSaturation => new(x, 1 - y),
            ColorSpectrumComponents.SaturationHue => new(1 - y, x),
            ColorSpectrumComponents.SaturationValue => new(y, z),
            _ => new(z, y)
        };
    }

    public (double H, double S, double V) At(double x, double y, double third) => Components switch
    {
        ColorSpectrumComponents.HueValue => (Hue.At(x), third, Value.At(1 - y)),
        ColorSpectrumComponents.ValueHue => (Hue.At(y), third, Value.At(1 - x)),
        ColorSpectrumComponents.HueSaturation => (Hue.At(x), Saturation.At(1 - y), third),
        ColorSpectrumComponents.SaturationHue => (Hue.At(y), Saturation.At(1 - x), third),
        ColorSpectrumComponents.SaturationValue => (third, Saturation.At(x), Value.At(1 - y)),
        _ => (third, Saturation.At(y), Value.At(1 - x))
    };

    public Color SliderColor(double fraction, double hue, double saturation, double value)
    {
        var channel = Slider.At(fraction);
        return Third switch
        {
            ColorSliderMode.Hue => ColorSpectrum.HsvToRgb(channel, saturation, value),
            ColorSliderMode.Saturation => ColorSpectrum.HsvToRgb(hue, channel, value),
            _ => ColorSpectrum.HsvToRgb(hue, saturation, channel)
        };
    }

    public Point Step => Components switch
    {
        ColorSpectrumComponents.HueValue or ColorSpectrumComponents.HueSaturation =>
            new(1 / Math.Max(1, Hue.Max - Hue.Min), .01 / Math.Max(.01, Components == ColorSpectrumComponents.HueValue ?
                Value.Max - Value.Min : Saturation.Max - Saturation.Min)),
        ColorSpectrumComponents.ValueHue or ColorSpectrumComponents.SaturationHue =>
            new(.01 / Math.Max(.01, Components == ColorSpectrumComponents.ValueHue ?
                Value.Max - Value.Min : Saturation.Max - Saturation.Min), 1 / Math.Max(1, Hue.Max - Hue.Min)),
        ColorSpectrumComponents.SaturationValue =>
            new(.01 / Math.Max(.01, Saturation.Max - Saturation.Min), .01 / Math.Max(.01, Value.Max - Value.Min)),
        _ => new(.01 / Math.Max(.01, Value.Max - Value.Min), .01 / Math.Max(.01, Saturation.Max - Saturation.Min))
    };
}

