using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public enum ColorPickerHsvChannel { Hue, Saturation, Value, Alpha }

public sealed class ColorPickerSlider : ColorSlider
{
    public static readonly StyledProperty<ColorPickerHsvChannel> ColorChannelProperty =
        AvaloniaProperty.Register<ColorPickerSlider, ColorPickerHsvChannel>(nameof(ColorChannel), ColorPickerHsvChannel.Value);

    static ColorPickerSlider()
    {
        MaximumProperty.OverrideDefaultValue<ColorPickerSlider>(100);
        StepFrequencyProperty.OverrideDefaultValue<ColorPickerSlider>(1);
        SmallChangeProperty.OverrideDefaultValue<ColorPickerSlider>(1);
        ModeProperty.OverrideDefaultValue<ColorPickerSlider>(ColorSliderMode.Value);
    }

    public ColorPickerHsvChannel ColorChannel
    {
        get => GetValue(ColorChannelProperty);
        set => SetValue(ColorChannelProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ColorChannelProperty)
        {
            SetCurrentValue(ModeProperty, ColorChannel switch
            {
                ColorPickerHsvChannel.Alpha => ColorSliderMode.Alpha,
                ColorPickerHsvChannel.Saturation => ColorSliderMode.Saturation,
                ColorPickerHsvChannel.Hue => ColorSliderMode.Hue,
                _ => ColorSliderMode.Value
            });
        }
        if (change.Property == ModeProperty)
        {
            SetCurrentValue(ColorChannelProperty, Mode switch
            {
                ColorSliderMode.Alpha => ColorPickerHsvChannel.Alpha,
                ColorSliderMode.Saturation => ColorPickerHsvChannel.Saturation,
                ColorSliderMode.Hue => ColorPickerHsvChannel.Hue,
                _ => ColorPickerHsvChannel.Value
            });
            UpdateTip();
        }
    }

    protected override string FormatValue(double value) =>
        ColorChannel == ColorPickerHsvChannel.Hue ? $"Hue {value:0}°" : $"{ColorChannel} {value:0}%";

    protected override double StepFromKey(bool forward, KeyModifiers modifiers)
    {
        var amount = modifiers.HasFlag(KeyModifiers.Control) ? LargeChange : SmallChange;
        return Math.Clamp(Value + (forward ? amount : -amount), Minimum, Maximum);
    }
}

// The original ColorSlider exposes a normalized range. ColorPickerSlider works in degrees and percentages.
public class ColorSlider : Slider
{
    public static readonly StyledProperty<ColorSliderMode> ModeProperty =
        AvaloniaProperty.Register<ColorSlider, ColorSliderMode>(nameof(Mode));

    public static readonly StyledProperty<Color> BaseColorProperty =
        AvaloniaProperty.Register<ColorSlider, Color>(nameof(BaseColor), Colors.DodgerBlue);

    private static readonly IBrush CheckerBrush = new SolidColorBrush(Color.Parse("#E4E4E4"));
    private (SpectrumAxes Axes, double H, double S, double V)? _channels;

    static ColorSlider()
    {
        MaximumProperty.OverrideDefaultValue<ColorSlider>(1);
        SmallChangeProperty.OverrideDefaultValue<ColorSlider>(.01);
        StepFrequencyProperty.OverrideDefaultValue<ColorSlider>(.01);
    }

    public ColorSlider() => PseudoClasses.Set(":color", true);

    protected override Type StyleKeyOverride => typeof(Slider);

    public ColorSliderMode Mode
    {
        get => GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }

    public Color BaseColor
    {
        get => GetValue(BaseColorProperty);
        set => SetValue(BaseColorProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ModeProperty || change.Property == BaseColorProperty)
        {
            _channels = null;
            InvalidateTrack();
        }
    }

    internal void Configure(SpectrumAxes axes, double h, double s, double v)
    {
        Mode = axes.Third;
        BaseColor = axes.SliderColor(1, h, s, v);
        _channels = (axes, h, s, v);
        if (this is ColorPickerSlider)
        {
            var scale = Mode == ColorSliderMode.Hue ? 1 : 100;
            Minimum = Math.Round(axes.Slider.Min * scale);
            Maximum = Math.Round(axes.Slider.Max * scale);
        }
        else
        {
            SmallChange = StepFrequency = (Mode == ColorSliderMode.Hue ? 1 : .01) /
                Math.Max(.01, axes.Slider.Max - axes.Slider.Min);
        }
        InvalidateTrack();
    }

    internal double NormalizedValue
    {
        get => Maximum > Minimum ? (Value - Minimum) / (Maximum - Minimum) : 0;
        set => SetCurrentValue(ValueProperty, Minimum + value * (Maximum - Minimum));
    }

    internal void DrawGradient(DrawingContext context, Rect track)
    {
        if (Mode == ColorSliderMode.Alpha)
        {
            using (context.PushClip(new RoundedRect(track, 2, 2)))
                DrawCheckerboard(context, track);
        }
        context.DrawRectangle(CreateBrush(Horizontal), null, track, 2, 2);
    }

    private static void DrawCheckerboard(DrawingContext context, Rect track)
    {
        const double cell = 4;
        context.DrawRectangle(Brushes.White, null, track);
        var horizontal = track.Width >= track.Height;
        var length = horizontal ? track.Width : track.Height;
        var cross = horizontal ? track.Height : track.Width;
        for (var i = 0; i < Math.Ceiling(length / cell); i++)
        {
            for (var j = 0; j < Math.Ceiling(cross / cell); j++)
            {
                if ((i + j) % 2 == 0)
                    continue;
                var x = horizontal ? track.X + i * cell : track.X + j * cell;
                var y = horizontal ? track.Y + j * cell : track.Y + i * cell;
                context.DrawRectangle(CheckerBrush, null, new Rect(x, y, Math.Min(cell, track.Right - x), Math.Min(cell, track.Bottom - y)));
            }
        }
    }

    private IBrush CreateBrush(bool horizontal)
    {
        var start = horizontal
            ? new RelativePoint(0, 0.5, RelativeUnit.Relative)
            : new RelativePoint(0.5, 1, RelativeUnit.Relative);
        var end = horizontal
            ? new RelativePoint(1, 0.5, RelativeUnit.Relative)
            : new RelativePoint(0.5, 0, RelativeUnit.Relative);

        if (IsDirectionReversed) (start, end) = (end, start);

        if (Mode == ColorSliderMode.Alpha)
        {
            return new LinearGradientBrush
            {
                StartPoint = start,
                EndPoint = end,
                GradientStops =
                {
                    new GradientStop(Color.FromArgb(0, BaseColor.R, BaseColor.G, BaseColor.B), 0),
                    new GradientStop(Color.FromArgb(255, BaseColor.R, BaseColor.G, BaseColor.B), 1),
                },
            };
        }

        if (_channels is { } channels && channels.Axes.Third == Mode)
        {
            var brush = new LinearGradientBrush { StartPoint = start, EndPoint = end };
            var count = Mode == ColorSliderMode.Hue ? 36 : 1;
            for (int i = 0; i <= count; i++)
            {
                var offset = (double)i / count;
                brush.GradientStops.Add(new(channels.Axes.SliderColor(offset, channels.H, channels.S, channels.V), offset));
            }
            return brush;
        }
        if (Mode == ColorSliderMode.Saturation)
        {
            ColorSpectrum.RgbToHsv(BaseColor, out var h, out _, out var v);
            return new LinearGradientBrush
            {
                StartPoint = start, EndPoint = end,
                GradientStops = { new(ColorSpectrum.HsvToRgb(h, 0, v), 0), new(ColorSpectrum.HsvToRgb(h, 1, v), 1) }
            };
        }

        if (Mode == ColorSliderMode.Value)
        {
            return new LinearGradientBrush
            {
                StartPoint = start,
                EndPoint = end,
                GradientStops =
                {
                    new GradientStop(Colors.Black, 0),
                    new GradientStop(Color.FromArgb(255, BaseColor.R, BaseColor.G, BaseColor.B), 1),
                },
            };
        }

        return new LinearGradientBrush
        {
            StartPoint = start,
            EndPoint = end,
            GradientStops =
            {
                new GradientStop(Color.FromRgb(255, 0, 0), 0),
                new GradientStop(Color.FromRgb(255, 255, 0), 1.0 / 6),
                new GradientStop(Color.FromRgb(0, 255, 0), 2.0 / 6),
                new GradientStop(Color.FromRgb(0, 255, 255), 3.0 / 6),
                new GradientStop(Color.FromRgb(0, 0, 255), 4.0 / 6),
                new GradientStop(Color.FromRgb(255, 0, 255), 5.0 / 6),
                new GradientStop(Color.FromRgb(255, 0, 0), 1),
            },
        };
    }
}
