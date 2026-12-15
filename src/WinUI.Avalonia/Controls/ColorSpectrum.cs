using Avalonia;
using Vector4 = System.Numerics.Vector4;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using System;
using System.Runtime.InteropServices;

namespace WinUI.Avalonia.Controls;

public enum ColorSpectrumShape
{
    Box,
    Ring,
}

public sealed class ColorSpectrum : Control
{
    public static readonly StyledProperty<Color> ColorProperty =
        AvaloniaProperty.Register<ColorSpectrum, Color>(nameof(Color), Colors.White, defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<ColorSpectrumShape> ShapeProperty =
        AvaloniaProperty.Register<ColorSpectrum, ColorSpectrumShape>(nameof(Shape));

    public static readonly StyledProperty<int> MinHueProperty =
        AvaloniaProperty.Register<ColorSpectrum, int>(nameof(MinHue), 0, validate: v => v is >= 0 and <= 359);
    public static readonly StyledProperty<int> MaxHueProperty =
        AvaloniaProperty.Register<ColorSpectrum, int>(nameof(MaxHue), 359, validate: v => v is >= 0 and <= 359);
    public static readonly StyledProperty<int> MinSaturationProperty =
        AvaloniaProperty.Register<ColorSpectrum, int>(nameof(MinSaturation), 0, validate: v => v is >= 0 and <= 100);
    public static readonly StyledProperty<int> MaxSaturationProperty =
        AvaloniaProperty.Register<ColorSpectrum, int>(nameof(MaxSaturation), 100, validate: v => v is >= 0 and <= 100);
    public static readonly StyledProperty<int> MinValueProperty =
        AvaloniaProperty.Register<ColorSpectrum, int>(nameof(MinValue), 0, validate: v => v is >= 0 and <= 100);
    public static readonly StyledProperty<int> MaxValueProperty =
        AvaloniaProperty.Register<ColorSpectrum, int>(nameof(MaxValue), 100, validate: v => v is >= 0 and <= 100);

    public int MinHue
    {
        get => GetValue(MinHueProperty);
        set => SetValue(MinHueProperty, value);
    }

    public int MaxHue
    {
        get => GetValue(MaxHueProperty);
        set => SetValue(MaxHueProperty, value);
    }

    public int MinSaturation
    {
        get => GetValue(MinSaturationProperty);
        set => SetValue(MinSaturationProperty, value);
    }

    public int MaxSaturation
    {
        get => GetValue(MaxSaturationProperty);
        set => SetValue(MaxSaturationProperty, value);
    }

    public int MinValue
    {
        get => GetValue(MinValueProperty);
        set => SetValue(MinValueProperty, value);
    }

    public int MaxValue
    {
        get => GetValue(MaxValueProperty);
        set => SetValue(MaxValueProperty, value);
    }

    private SpectrumAxes Axes => new(Components,
        new(MinHue, MaxHue), new(MinSaturation / 100d, MaxSaturation / 100d), new(MinValue / 100d, MaxValue / 100d));

    public static readonly StyledProperty<ColorSpectrumComponents> ComponentsProperty =
        AvaloniaProperty.Register<ColorSpectrum, ColorSpectrumComponents>(nameof(Components), ColorSpectrumComponents.HueSaturation);

    public static readonly StyledProperty<Vector4> HsvColorProperty =
        AvaloniaProperty.Register<ColorSpectrum, Vector4>(nameof(HsvColor), new Vector4(0, 0, 1, 1),
            defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay,
            validate: v => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z) && float.IsFinite(v.W));

    public Vector4 HsvColor
    {
        get => GetValue(HsvColorProperty);
        set => SetValue(HsvColorProperty, value);
    }

    public ColorSpectrumComponents Components
    {
        get => GetValue(ComponentsProperty);
        set => SetValue(ComponentsProperty, value);
    }

    private double _hue;
    private double _saturation;
    private double _value;
    private WriteableBitmap? _bitmap;
    private byte[]? _pixelBuffer;
    private int _bitmapWidth;
    private int _bitmapHeight;
    private double _bitmapValue = double.NaN;
    private SpectrumAxes _bitmapAxes;
    private bool _dragging;

    static ColorSpectrum()
    {
        AffectsRender<ColorSpectrum>(ColorProperty, ShapeProperty);
        FocusableProperty.OverrideDefaultValue<ColorSpectrum>(true);
    }

    public ColorSpectrum()
    {
        RgbToHsv(Color, out _hue, out _saturation, out _value);
    }

    public Color Color
    {
        get => GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    public ColorSpectrumShape Shape
    {
        get => GetValue(ShapeProperty);
        set => SetValue(ShapeProperty, value);
    }

    public double Hue => _hue;

    public double Saturation => _saturation;

    public double Value => _value;

    public event EventHandler<ColorSpectrumColorChangedEventArgs>? ColorChanged;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (_settingHsv) return;
        if (change.Property == ColorProperty)
        {
            RgbToHsv(Color, out _hue, out _saturation, out _value);
            SyncChannels(Color);
            ColorChanged?.Invoke(this, new(change.GetOldValue<Color>(), Color));
        }
        else if (change.Property == HsvColorProperty)
        {
            var hsv = HsvColor;
            _hue = Math.Clamp(hsv.X, 0, 360);
            _saturation = Math.Clamp(hsv.Y, 0, 1);
            _value = Math.Clamp(hsv.Z, 0, 1);
            ApplyHsv((byte)Math.Round(Math.Clamp(hsv.W, 0, 1) * 255));
        }
        else if (change.Property == ShapeProperty || change.Property == ComponentsProperty ||
                 change.Property == MinHueProperty || change.Property == MaxHueProperty ||
                 change.Property == MinSaturationProperty || change.Property == MaxSaturationProperty ||
                 change.Property == MinValueProperty || change.Property == MaxValueProperty)
        {
            _bitmapValue = double.NaN;
            InvalidateVisual();
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _bitmap?.Dispose();
        _bitmap = null;
        _pixelBuffer = null;
        _bitmapValue = double.NaN;
    }

    public override void Render(DrawingContext context)
    {
        var width = (int)Math.Round(Bounds.Width);
        var height = (int)Math.Round(Bounds.Height);
        if (width <= 0 || height <= 0)
            return;

        EnsureBitmap(width, height);
        if (_bitmap is not null)
        {
            var rect = new Rect(0, 0, width, height);
            if (Shape == ColorSpectrumShape.Box)
            {
                using (context.PushClip(new RoundedRect(rect, 4)))
                    context.DrawImage(_bitmap, rect);
            }
            else
            {
                context.DrawImage(_bitmap, rect);
            }
        }

        var unit = Axes.Position(_hue, _saturation, _value);
        var thumb = new Point(unit.X * width, unit.Y * height);
        if (Shape == ColorSpectrumShape.Ring)
        {
            var angle = unit.X * Math.Tau;
            var radius = Math.Min(width, height) * .5 * (1 - unit.Y);
            thumb = new Point(width * .5 + radius * Math.Cos(angle), height * .5 + radius * Math.Sin(angle));
        }
        DrawThumb(context, thumb);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;
        Focus();
        _dragging = true;
        ApplyPosition(e.GetPosition(this));
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_dragging)
            return;
        ApplyPosition(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        _dragging = false;
        base.OnPointerCaptureLost(e);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _dragging = false;
        if (e.Pointer.Captured == this)
            e.Pointer.Capture(null);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var axes = Axes;
        var pt = axes.Position(_hue, _saturation, _value);
        var step = axes.Step;
        var amount = e.KeyModifiers.HasFlag(KeyModifiers.Control) ? 10 : 1;
        var delta = e.Key switch
        {
            Key.Left => new Vector(-step.X, 0),
            Key.Right => new Vector(step.X, 0),
            Key.Up => new Vector(0, -step.Y),
            Key.Down => new Vector(0, step.Y),
            _ => default,
        };
        if (delta == default) return;
        ChangePosition(pt + delta * amount);
        e.Handled = true;
    }

    private static Point ToUnit(double x, double y, double width, double height, bool ring)
    {
        if (!ring) return new Point(x / Math.Max(1, width), y / Math.Max(1, height));
        var dx = x - width * .5;
        var dy = y - height * .5;
        var angle = Math.Atan2(dy, dx) / Math.Tau;
        var distance = 2 * Math.Sqrt(dx * dx + dy * dy) / Math.Max(1, Math.Min(width, height));
        return new Point(angle < 0 ? angle + 1 : angle, 1 - distance);
    }

    private void ApplyPosition(Point position) => ChangePosition(
        ToUnit(position.X, position.Y, Bounds.Width, Bounds.Height, Shape == ColorSpectrumShape.Ring));

    private void ChangePosition(Point unit)
    {
        var axes = Axes;
        var third = axes.ThirdValue(_hue, _saturation, _value);
        (_hue, _saturation, _value) = axes.At(unit.X, unit.Y, third);
        ApplyHsv(Color.A);
    }

    private bool _settingHsv;

    private void ApplyHsv(byte alpha)
    {
        var old = Color;
        var color = HsvToRgb(_hue, _saturation, _value, alpha);
        SyncChannels(color);
        ColorChanged?.Invoke(this, new(old, color));
    }

    private void SyncChannels(Color color)
    {
        _settingHsv = true;
        try
        {
            SetCurrentValue(HsvColorProperty, new Vector4((float)_hue, (float)_saturation, (float)_value, color.A / 255f));
            SetCurrentValue(ColorProperty, color);
        }
        finally { _settingHsv = false; }
        InvalidateVisual();
    }

    private void EnsureBitmap(int width, int height)
    {
        var axes = Axes;
        var third = axes.Third == ColorSliderMode.Value ? 1 : axes.ThirdValue(_hue, _saturation, _value);
        if (_bitmap is not null && _bitmapAxes == axes &&
            _bitmapWidth == width &&
            _bitmapHeight == height &&
            Math.Abs(_bitmapValue - third) < 0.0001)
        {
            return;
        }

        if (_bitmap is null || _bitmapWidth != width || _bitmapHeight != height)
        {
            _bitmap?.Dispose();
            _bitmap = new WriteableBitmap(new PixelSize(width, height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
            _bitmapWidth = width;
            _bitmapHeight = height;
            _pixelBuffer = new byte[width * height * 4];
        }
        _bitmapValue = third;
        _bitmapAxes = axes;

        var pixels = _pixelBuffer!;
        var ring = Shape == ColorSpectrumShape.Ring;
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var point = ToUnit(x + .5, y + .5, width, height, ring);
                var index = (y * width + x) * 4;
                if (point.Y < 0)
                {
                    Array.Clear(pixels, index, 4);
                    continue;
                }
                var (h, s, v) = axes.At(point.X, point.Y, third);
                var color = HsvToRgb(h, s, v);
                pixels[index] = color.B;
                pixels[index + 1] = color.G;
                pixels[index + 2] = color.R;
                pixels[index + 3] = 255;
            }
        }

        using var frame = _bitmap.Lock();
        var rowBytes = width * 4;
        for (var y = 0; y < height; y++)
            Marshal.Copy(pixels, y * rowBytes, frame.Address + y * frame.RowBytes, rowBytes);
    }

    private static void DrawThumb(DrawingContext context, Point point)
    {
        context.DrawEllipse(null, new Pen(Brushes.Black, 2), point, 7, 7);
        context.DrawEllipse(null, new Pen(Brushes.White, 2), point, 5, 5);
    }


    public static Color HsvToRgb(double hue, double saturation, double value, byte alpha = 255)
    {
        hue = ((hue % 360) + 360) % 360;
        saturation = Math.Clamp(saturation, 0, 1);
        value = Math.Clamp(value, 0, 1);
        var c = value * saturation;
        var x = c * (1 - Math.Abs((hue / 60) % 2 - 1));
        var m = value - c;
        var (r, g, b) = hue switch
        {
            < 60 => (c, x, 0d),
            < 120 => (x, c, 0d),
            < 180 => (0d, c, x),
            < 240 => (0d, x, c),
            < 300 => (x, 0d, c),
            _ => (c, 0d, x),
        };
        return Color.FromArgb(alpha,
            (byte)Math.Round((r + m) * 255),
            (byte)Math.Round((g + m) * 255),
            (byte)Math.Round((b + m) * 255));
    }

    public static void RgbToHsv(Color color, out double hue, out double saturation, out double value)
    {
        var r = color.R / 255d;
        var g = color.G / 255d;
        var b = color.B / 255d;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var delta = max - min;
        value = max;
        saturation = max <= 0 ? 0 : delta / max;
        if (delta <= 0)
        {
            hue = 0;
            return;
        }

        hue = max == r
            ? 60 * (((g - b) / delta) % 6)
            : max == g
                ? 60 * ((b - r) / delta + 2)
                : 60 * ((r - g) / delta + 4);
        if (hue < 0)
            hue += 360;
    }
}

public sealed class ColorSpectrumColorChangedEventArgs : EventArgs
{
    public ColorSpectrumColorChangedEventArgs(Color color) : this(color, color) { }
    public ColorSpectrumColorChangedEventArgs(Color oldColor, Color newColor)
    {
        OldColor = oldColor;
        Color = newColor;
    }
    public Color OldColor { get; }
    public Color NewColor => Color;

    public Color Color { get; }
}

public enum ColorSliderMode
{
    Hue,
    Value,
    Alpha,
    Saturation,
}
