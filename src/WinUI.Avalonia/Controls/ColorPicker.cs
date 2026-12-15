using Avalonia;
using Avalonia.Layout;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using System;
using System.Globalization;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

public class ColorPicker : TemplatedControl
{
    public static readonly StyledProperty<Color> ColorProperty =
        AvaloniaProperty.Register<ColorPicker, Color>(
            nameof(Color), Colors.White, defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<ColorSpectrumShape> ColorSpectrumShapeProperty =
        AvaloniaProperty.Register<ColorPicker, ColorSpectrumShape>(nameof(ColorSpectrumShape));

    public static readonly StyledProperty<bool> IsMoreButtonVisibleProperty =
        AvaloniaProperty.Register<ColorPicker, bool>(nameof(IsMoreButtonVisible));

    public static readonly StyledProperty<bool> IsColorPreviewVisibleProperty =
        AvaloniaProperty.Register<ColorPicker, bool>(nameof(IsColorPreviewVisible), true);

    public static readonly StyledProperty<bool> IsColorSliderVisibleProperty =
        AvaloniaProperty.Register<ColorPicker, bool>(nameof(IsColorSliderVisible), true);

    public static readonly StyledProperty<bool> IsColorChannelTextInputVisibleProperty =
        AvaloniaProperty.Register<ColorPicker, bool>(nameof(IsColorChannelTextInputVisible), true);

    public static readonly StyledProperty<bool> IsHexInputVisibleProperty =
        AvaloniaProperty.Register<ColorPicker, bool>(nameof(IsHexInputVisible), true);

    public static readonly StyledProperty<bool> IsAlphaEnabledProperty =
        AvaloniaProperty.Register<ColorPicker, bool>(nameof(IsAlphaEnabled));

    public static readonly StyledProperty<bool> IsAlphaSliderVisibleProperty =
        AvaloniaProperty.Register<ColorPicker, bool>(nameof(IsAlphaSliderVisible), true);

    public static readonly StyledProperty<bool> IsAlphaTextInputVisibleProperty =
        AvaloniaProperty.Register<ColorPicker, bool>(nameof(IsAlphaTextInputVisible), true);

    public static readonly StyledProperty<bool> IsColorSpectrumVisibleProperty =
        AvaloniaProperty.Register<ColorPicker, bool>(nameof(IsColorSpectrumVisible), true);

    public static readonly StyledProperty<int> MinHueProperty =
        ColorSpectrum.MinHueProperty.AddOwner<ColorPicker>();
    public static readonly StyledProperty<int> MaxHueProperty =
        ColorSpectrum.MaxHueProperty.AddOwner<ColorPicker>();
    public static readonly StyledProperty<int> MinSaturationProperty =
        ColorSpectrum.MinSaturationProperty.AddOwner<ColorPicker>();
    public static readonly StyledProperty<int> MaxSaturationProperty =
        ColorSpectrum.MaxSaturationProperty.AddOwner<ColorPicker>();
    public static readonly StyledProperty<int> MinValueProperty =
        ColorSpectrum.MinValueProperty.AddOwner<ColorPicker>();
    public static readonly StyledProperty<int> MaxValueProperty =
        ColorSpectrum.MaxValueProperty.AddOwner<ColorPicker>();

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

    private SpectrumAxes Axes => new(ColorSpectrumComponents,
        new(MinHue, MaxHue), new(MinSaturation / 100d, MaxSaturation / 100d), new(MinValue / 100d, MaxValue / 100d));

    public static readonly StyledProperty<ColorSpectrumComponents> ColorSpectrumComponentsProperty =
        AvaloniaProperty.Register<ColorPicker, ColorSpectrumComponents>(nameof(ColorSpectrumComponents),
            ColorSpectrumComponents.HueSaturation);
    public static readonly StyledProperty<Color?> PreviousColorProperty =
        AvaloniaProperty.Register<ColorPicker, Color?>(nameof(PreviousColor));
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<ColorPicker, Orientation>(nameof(Orientation), Orientation.Vertical);

    public ColorSpectrumComponents ColorSpectrumComponents
    {
        get => GetValue(ColorSpectrumComponentsProperty);
        set => SetValue(ColorSpectrumComponentsProperty, value);
    }

    public Color? PreviousColor
    {
        get => GetValue(PreviousColorProperty);
        set => SetValue(PreviousColorProperty, value);
    }

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    private StackPanel? _root;
    private StackPanel? _sliders;
    private Control? _surface;
    private Control? _inputs;
    private ColorSpectrum? _spectrum;
    private ColorSlider? _valueSlider;
    private ColorSlider? _alphaSlider;
    private ComboBox? _model;
    private TextBox? _hexInput;
    private TextBox? _channel1;
    private TextBox? _channel2;
    private TextBox? _channel3;
    private TextBox? _alphaInput;
    private AvTextBlock? _alphaLabel;
    private AvTextBlock? _label1;
    private AvTextBlock? _label2;
    private AvTextBlock? _label3;
    private Border? _preview;
    private Border? _previous;
    private Control? _previewBar;
    private Control? _details;
    private Button? _moreButton;
    private FontIcon? _moreIcon;

    private double _hue;
    private double _saturation;
    private double _value;
    private byte _alpha;
    private bool _syncing;

    static ColorPicker()
    {
        AffectsRender<ColorPicker>(ColorProperty);
    }

    public ColorPicker()
    {
        RgbToHsv(Color, out _hue, out _saturation, out _value);
        _alpha = Color.A;
    }

    public Color Color
    {
        get => GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    public ColorSpectrumShape ColorSpectrumShape
    {
        get => GetValue(ColorSpectrumShapeProperty);
        set => SetValue(ColorSpectrumShapeProperty, value);
    }

    public bool IsMoreButtonVisible
    {
        get => GetValue(IsMoreButtonVisibleProperty);
        set => SetValue(IsMoreButtonVisibleProperty, value);
    }

    public bool IsColorPreviewVisible
    {
        get => GetValue(IsColorPreviewVisibleProperty);
        set => SetValue(IsColorPreviewVisibleProperty, value);
    }

    public bool IsColorSliderVisible
    {
        get => GetValue(IsColorSliderVisibleProperty);
        set => SetValue(IsColorSliderVisibleProperty, value);
    }

    public bool IsColorChannelTextInputVisible
    {
        get => GetValue(IsColorChannelTextInputVisibleProperty);
        set => SetValue(IsColorChannelTextInputVisibleProperty, value);
    }

    public bool IsHexInputVisible
    {
        get => GetValue(IsHexInputVisibleProperty);
        set => SetValue(IsHexInputVisibleProperty, value);
    }

    public bool IsAlphaEnabled
    {
        get => GetValue(IsAlphaEnabledProperty);
        set => SetValue(IsAlphaEnabledProperty, value);
    }

    public bool IsAlphaSliderVisible
    {
        get => GetValue(IsAlphaSliderVisibleProperty);
        set => SetValue(IsAlphaSliderVisibleProperty, value);
    }

    public bool IsAlphaTextInputVisible
    {
        get => GetValue(IsAlphaTextInputVisibleProperty);
        set => SetValue(IsAlphaTextInputVisibleProperty, value);
    }

    public bool IsColorSpectrumVisible
    {
        get => GetValue(IsColorSpectrumVisibleProperty);
        set => SetValue(IsColorSpectrumVisibleProperty, value);
    }

    public event EventHandler<ColorPickerColorChangedEventArgs>? ColorChanged;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        DetachParts();

        _root = e.NameScope.Find<StackPanel>("PART_Root");
        _sliders = e.NameScope.Find<StackPanel>("PART_Sliders");
        _surface = e.NameScope.Find<Control>("PART_Surface");
        _inputs = e.NameScope.Find<Control>("PART_Inputs");
        _spectrum = e.NameScope.Find<ColorSpectrum>("PART_Spectrum");
        _valueSlider = e.NameScope.Find<ColorSlider>("PART_ValueSlider");
        _alphaSlider = e.NameScope.Find<ColorSlider>("PART_AlphaSlider");
        _model = e.NameScope.Find<ComboBox>("PART_Model");
        _hexInput = e.NameScope.Find<TextBox>("PART_HexInput");
        _channel1 = e.NameScope.Find<TextBox>("PART_Channel1");
        _channel2 = e.NameScope.Find<TextBox>("PART_Channel2");
        _channel3 = e.NameScope.Find<TextBox>("PART_Channel3");
        _alphaInput = e.NameScope.Find<TextBox>("PART_AlphaInput");
        _alphaLabel = e.NameScope.Find<AvTextBlock>("PART_AlphaLabel");
        _label1 = e.NameScope.Find<AvTextBlock>("PART_Label1");
        _label2 = e.NameScope.Find<AvTextBlock>("PART_Label2");
        _label3 = e.NameScope.Find<AvTextBlock>("PART_Label3");
        _preview = e.NameScope.Find<Border>("PART_Preview");
        _previous = e.NameScope.Find<Border>("PART_Previous");
        _previewBar = e.NameScope.Find<Control>("PART_PreviewBar");
        _details = e.NameScope.Find<Control>("PART_Details");
        _moreButton = e.NameScope.Find<Button>("PART_MoreButton");
        _moreIcon = e.NameScope.Find<FontIcon>("PART_MoreIcon");

        if (_spectrum is not null)
        {
            _spectrum.Shape = ColorSpectrumShape;
            _spectrum.ColorChanged += OnSpectrumColorChanged;
        }

        if (_valueSlider is not null)
        {
            _valueSlider.Mode = ColorSliderMode.Value;
            _valueSlider.ValueChanged += OnValueChanged;
        }

        if (_alphaSlider is not null)
        {
            _alphaSlider.Mode = ColorSliderMode.Alpha;
            _alphaSlider.ValueChanged += OnAlphaChanged;
        }

        if (_model is not null)
            _model.SelectionChanged += OnModelSelectionChanged;

        Subscribe(_hexInput, OnHexCommitted);
        Subscribe(_channel1, OnChannelCommitted);
        Subscribe(_channel2, OnChannelCommitted);
        Subscribe(_channel3, OnChannelCommitted);
        Subscribe(_alphaInput, OnAlphaCommitted);

        if (_moreButton is not null)
            _moreButton.Click += OnMoreClicked;
        if (_details is not null)
            _details.IsVisible = !IsMoreButtonVisible;

        UpdateAll(syncHsv: false);
    }

    private void DetachParts()
    {
        if (_spectrum is not null)
            _spectrum.ColorChanged -= OnSpectrumColorChanged;
        if (_valueSlider is not null)
            _valueSlider.ValueChanged -= OnValueChanged;
        if (_alphaSlider is not null)
            _alphaSlider.ValueChanged -= OnAlphaChanged;
        if (_model is not null)
            _model.SelectionChanged -= OnModelSelectionChanged;
        Unsubscribe(_hexInput, OnHexCommitted);
        Unsubscribe(_channel1, OnChannelCommitted);
        Unsubscribe(_channel2, OnChannelCommitted);
        Unsubscribe(_channel3, OnChannelCommitted);
        Unsubscribe(_alphaInput, OnAlphaCommitted);
        if (_moreButton is not null)
            _moreButton.Click -= OnMoreClicked;
    }

    private static void Subscribe(TextBox? box, EventHandler<RoutedEventArgs> handler)
    {
        if (box is null)
            return;
        box.LostFocus += handler;
        box.KeyDown += OnCommitKey;
    }

    private static void Unsubscribe(TextBox? box, EventHandler<RoutedEventArgs> handler)
    {
        if (box is null)
            return;
        box.LostFocus -= handler;
        box.KeyDown -= OnCommitKey;
    }

    private static void OnCommitKey(object? sender, KeyEventArgs e)
    {
        if (sender is not TextBox box)
            return;
        if (e.Key != Key.Enter)
            return;
        box.RaiseEvent(new RoutedEventArgs(TextBox.LostFocusEvent));
        e.Handled = true;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ColorProperty)
        {
            if (!_syncing)
            {
                UpdateAll();
                ColorChanged?.Invoke(this, new(change.GetOldValue<Color>(), Color));
            }
        }
        else if (change.Property == MinHueProperty || change.Property == MaxHueProperty ||
                 change.Property == MinSaturationProperty || change.Property == MaxSaturationProperty ||
                 change.Property == MinValueProperty || change.Property == MaxValueProperty)
        {
            var axes = Axes;
            if (change.Property == MinHueProperty || change.Property == MaxHueProperty)
                _hue = axes.Hue.Clamp(_hue);
            if (change.Property == MinSaturationProperty || change.Property == MaxSaturationProperty)
                _saturation = axes.Saturation.Clamp(_saturation);
            if (change.Property == MinValueProperty || change.Property == MaxValueProperty)
                _value = axes.Value.Clamp(_value);
            ApplyColor(ColorSpectrum.HsvToRgb(_hue, _saturation, _value, _alpha));
        }
        else if (change.Property == PreviousColorProperty || change.Property == OrientationProperty ||
                 change.Property == ColorSpectrumComponentsProperty || change.Property == IsAlphaEnabledProperty)
        {
            UpdateAll(syncHsv: false);
        }
        else if (change.Property == IsMoreButtonVisibleProperty && _details is not null)
        {
            _details.IsVisible = !IsMoreButtonVisible;
            UpdateVisibility();
        }
        else if (change.Property == ColorSpectrumShapeProperty)
        {
            if (_spectrum is not null)
                _spectrum.Shape = ColorSpectrumShape;
        }
        else if (change.Property == IsAlphaSliderVisibleProperty ||
                 change.Property == IsAlphaTextInputVisibleProperty ||
                 change.Property == IsColorSpectrumVisibleProperty ||
                 change.Property == IsColorSliderVisibleProperty ||
                 change.Property == IsColorChannelTextInputVisibleProperty ||
                 change.Property == IsHexInputVisibleProperty ||
                 change.Property == IsColorPreviewVisibleProperty ||
                 change.Property == IsMoreButtonVisibleProperty)
        {
            UpdateVisibility();
        }
    }

    private void OnSpectrumColorChanged(object? sender, ColorSpectrumColorChangedEventArgs e)
    {
        if (_syncing || _spectrum is null)
            return;
        _hue = _spectrum.Hue;
        _saturation = _spectrum.Saturation;
        _value = _spectrum.Value;
        ApplyHsv();
    }

    private void OnValueChanged(object? sender, EventArgs e)
    {
        if (_syncing || _valueSlider is null)
            return;
        var axes = Axes;
        var value = axes.Slider.At(_valueSlider.NormalizedValue);
        switch (axes.Third)
        {
            case ColorSliderMode.Hue: _hue = value; break;
            case ColorSliderMode.Saturation: _saturation = value; break;
            default: _value = value; break;
        }
        ApplyHsv();
    }

    private void OnAlphaChanged(object? sender, EventArgs e)
    {
        if (_syncing || _alphaSlider is null)
            return;
        _alpha = (byte)Math.Round(_alphaSlider.NormalizedValue * 255);
        ApplyHsv();
    }

    private void OnModelSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_syncing)
            return;
        UpdateChannels();
    }

    private void OnHexCommitted(object? sender, RoutedEventArgs e)
    {
        if (_syncing || _hexInput is null)
            return;
        if (!TryParseHex(_hexInput.Text, out var parsed))
        {
            UpdateAll();
            return;
        }
        RgbToHsv(parsed, out _hue, out _saturation, out _value);
        _alpha = IsAlphaEnabled ? parsed.A : (byte)255;
        ApplyHsv();
    }

    private void OnChannelCommitted(object? sender, RoutedEventArgs e)
    {
        if (_syncing)
            return;
        var isHsv = _model?.SelectedIndex == 1;
        if (!TryRead(_channel1, out var first) || !TryRead(_channel2, out var second) || !TryRead(_channel3, out var third))
        {
            UpdateAll();
            return;
        }

        if (isHsv)
        {
            _hue = Math.Clamp(first, 0, 360);
            _saturation = Math.Clamp(second / 100, 0, 1);
            _value = Math.Clamp(third / 100, 0, 1);
        }
        else
        {
            var color = Color.FromArgb(_alpha, (byte)Math.Clamp(first, 0, 255), (byte)Math.Clamp(second, 0, 255), (byte)Math.Clamp(third, 0, 255));
            RgbToHsv(color, out _hue, out _saturation, out _value);
        }

        ApplyHsv();
    }

    private void OnAlphaCommitted(object? sender, RoutedEventArgs e)
    {
        if (_syncing || _alphaInput is null)
            return;
        if (!TryRead(_alphaInput, out var alpha))
        {
            UpdateAll();
            return;
        }
        _alpha = (byte)Math.Round(Math.Clamp(alpha, 0, 100) / 100d * 255);
        ApplyHsv();
    }

    private void ApplyHsv()
    {
        var axes = Axes;
        _hue = axes.Hue.Clamp(_hue);
        _saturation = axes.Saturation.Clamp(_saturation);
        _value = axes.Value.Clamp(_value);
        var color = ColorSpectrum.HsvToRgb(_hue, _saturation, _value, _alpha);
        ApplyColor(color);
    }

    private void ApplyColor(Color color)
    {
        if (color == Color)
        {
            UpdateAll(syncHsv: false);
            return;
        }
        var previous = Color;
        _syncing = true;
        try { SetCurrentValue(ColorProperty, color); }
        finally { _syncing = false; }
        UpdateAll(syncHsv: false);
        ColorChanged?.Invoke(this, new(previous, color));
    }

    private void UpdateAll(bool syncHsv = true)
    {
        _syncing = true;
        try
        {
            _alpha = IsAlphaEnabled ? Color.A : (byte)255;
            if (syncHsv)
                RgbToHsv(Color, out _hue, out _saturation, out _value);

            if (_spectrum is not null)
            {
                _spectrum.Shape = ColorSpectrumShape;
                _spectrum.Components = ColorSpectrumComponents;
                _spectrum.MinHue = MinHue;
                _spectrum.MaxHue = MaxHue;
                _spectrum.MinSaturation = MinSaturation;
                _spectrum.MaxSaturation = MaxSaturation;
                _spectrum.MinValue = MinValue;
                _spectrum.MaxValue = MaxValue;
                _spectrum.HsvColor = new((float)_hue, (float)_saturation, (float)_value, _alpha / 255f);
            }
            if (_previous != null)
                _previous.Background = PreviousColor is { } old ? new SolidColorBrush(old) : null;
            if (_valueSlider is not null)
            {
                var axes = Axes;
                _valueSlider.Configure(axes, _hue, _saturation, _value);
                _valueSlider.NormalizedValue = axes.Slider.Fraction(axes.ThirdValue(_hue, _saturation, _value));
            }
            if (_alphaSlider is not null)
            {
                _alphaSlider.BaseColor = Color;
                _alphaSlider.NormalizedValue = _alpha / 255d;
            }
            if (_preview is not null)
                _preview.Background = new SolidColorBrush(Color);
            if (_hexInput is not null)
                _hexInput.Text = FormatHex(Color);
            if (_alphaInput is not null)
                _alphaInput.Text = Math.Round(_alpha / 255d * 100).ToString(CultureInfo.CurrentCulture) + "%";
            UpdateChannels();
            UpdateVisibility();
        }
        finally
        {
            _syncing = false;
        }
    }

    private void UpdateChannels()
    {
        var isHsv = _model?.SelectedIndex == 1;
        if (_label1 is not null)
            _label1.Text = isHsv ? "Hue" : "Red";
        if (_label2 is not null)
            _label2.Text = isHsv ? "Saturation" : "Green";
        if (_label3 is not null)
            _label3.Text = isHsv ? "Value" : "Blue";
        if (_channel1 is not null)
            _channel1.Text = isHsv ? Math.Round(_hue).ToString(CultureInfo.CurrentCulture) : Color.R.ToString(CultureInfo.CurrentCulture);
        if (_channel2 is not null)
            _channel2.Text = isHsv ? Math.Round(_saturation * 100).ToString(CultureInfo.CurrentCulture) : Color.G.ToString(CultureInfo.CurrentCulture);
        if (_channel3 is not null)
            _channel3.Text = isHsv ? Math.Round(_value * 100).ToString(CultureInfo.CurrentCulture) : Color.B.ToString(CultureInfo.CurrentCulture);
    }

    private void UpdateVisibility()
    {
        if (_spectrum is not null)
            _spectrum.IsVisible = IsColorSpectrumVisible;
        if (_valueSlider is not null)
            _valueSlider.IsVisible = IsColorSliderVisible;
        if (_alphaSlider is not null)
            _alphaSlider.IsVisible = IsAlphaEnabled && IsAlphaSliderVisible && IsColorSliderVisible;
        if (_channel1 is not null)
            _channel1.IsVisible = IsColorChannelTextInputVisible;
        if (_channel2 is not null)
            _channel2.IsVisible = IsColorChannelTextInputVisible;
        if (_channel3 is not null)
            _channel3.IsVisible = IsColorChannelTextInputVisible;
        if (_alphaInput is not null)
            _alphaInput.IsVisible = IsAlphaEnabled && IsAlphaTextInputVisible;
        if (_alphaLabel is not null)
            _alphaLabel.IsVisible = IsAlphaEnabled && IsAlphaTextInputVisible;
        if (_label1 is not null)
            _label1.IsVisible = IsColorChannelTextInputVisible;
        if (_label2 is not null)
            _label2.IsVisible = IsColorChannelTextInputVisible;
        if (_label3 is not null)
            _label3.IsVisible = IsColorChannelTextInputVisible;
        if (_hexInput is not null)
            _hexInput.IsVisible = IsHexInputVisible;
        if (_preview is not null)
            _preview.IsVisible = IsColorPreviewVisible;
        if (_previous is not null)
            _previous.IsVisible = IsColorPreviewVisible && PreviousColor.HasValue;
        if (_preview is not null)
            _preview.Height = PreviousColor.HasValue ? 128 : 256;
        if (_previewBar is not null)
            _previewBar.IsVisible = IsColorPreviewVisible;
        if (_moreButton is not null)
            _moreButton.IsVisible = IsMoreButtonVisible;
        if (_details is not null && !IsMoreButtonVisible)
            _details.IsVisible = true;
        UpdateLayoutParts();
    }

    private void UpdateLayoutParts()
    {
        var wide = Orientation == Orientation.Horizontal;
        var alpha = IsAlphaEnabled && IsAlphaSliderVisible && IsColorSliderVisible;
        if (_root != null)
        {
            _root.Orientation = Orientation;
            _root.Width = wide ? double.NaN : 312;
            _root.MinHeight = wide ? 292 : 0;
        }
        if (_surface != null)
        {
            _surface.IsVisible = IsColorPreviewVisible || IsColorSpectrumVisible;
            _surface.Margin = wide ? new Thickness(0, 0, 16, 0) : new Thickness(0, 0, 0, 16);
        }
        if (_sliders != null)
        {
            _sliders.Orientation = Orientation;
            _sliders.IsVisible = IsColorSliderVisible;
            _sliders.Margin = wide ? new Thickness(0, 0, alpha ? 16 : 6, 0) : new Thickness(0, 0, 0, alpha ? 16 : 6);
        }
        foreach (var slider in new[] { _valueSlider, _alphaSlider })
        {
            if (slider == null) continue;
            slider.Orientation = wide ? Orientation.Vertical : Orientation.Horizontal;
            slider.Width = wide ? 32.8 : double.NaN;
            slider.Height = wide ? 256 : 32.8;
        }
        if (_inputs != null)
        {
            _inputs.Width = wide ? 250.4 : double.NaN;
            _inputs.IsVisible = IsMoreButtonVisible || IsColorChannelTextInputVisible ||
                IsHexInputVisible || IsAlphaEnabled && IsAlphaTextInputVisible;
        }
        if (_model != null)
        {
            _model.IsVisible = IsColorChannelTextInputVisible;
            Grid.SetRow(_model, wide && IsHexInputVisible ? 1 : 0);
            if (_model.Parent is Grid grid) grid.RowSpacing = wide && IsHexInputVisible ? 12 : 0;
        }
        if (_hexInput != null)
        {
            Grid.SetColumn(_hexInput, wide ? 0 : 1);
            _hexInput.Width = wide ? 120 : 132;
        }
    }

    private void OnMoreClicked(object? sender, RoutedEventArgs e)
    {
        if (_details is not null)
        {
            _details.IsVisible = !_details.IsVisible;
            UpdateLayoutParts();
            if (_moreIcon is not null)
                _moreIcon.Glyph = _details.IsVisible ? "\uE70E" : "\uE70D";
        }
    }

    private string FormatHex(Color color) => IsAlphaEnabled
        ? $"#{_alpha:X2}{color.R:X2}{color.G:X2}{color.B:X2}"
        : $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    private static bool TryParseHex(string? text, out Color color)
    {
        color = default;
        var value = text?.Trim().TrimStart('#') ?? string.Empty;
        if (value.Length is not (6 or 8))
            return false;
        if (!uint.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var packed))
            return false;
        if (value.Length == 6)
        {
            color = Color.FromRgb((byte)(packed >> 16), (byte)(packed >> 8), (byte)packed);
            return true;
        }
        color = Color.FromArgb((byte)(packed >> 24), (byte)(packed >> 16), (byte)(packed >> 8), (byte)packed);
        return true;
    }

    private static bool TryRead(TextBox? box, out double value) =>
        double.TryParse(box?.Text?.Trim().TrimEnd('%', '°'), NumberStyles.Float, CultureInfo.CurrentCulture, out value) && double.IsFinite(value);

    private static void RgbToHsv(Color color, out double hue, out double saturation, out double value) =>
        ColorSpectrum.RgbToHsv(color, out hue, out saturation, out value);
}

public sealed class ColorPickerColorChangedEventArgs : EventArgs
{
    public ColorPickerColorChangedEventArgs(Color oldColor, Color newColor)
    {
        OldColor = oldColor;
        NewColor = newColor;
    }

    public Color OldColor { get; }

    public Color NewColor { get; }
}
