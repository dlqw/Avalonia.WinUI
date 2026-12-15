using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Controls.Shapes;

namespace WinUI.Avalonia.Controls;

/// <summary>
/// WinUI shaped in-app acrylic surface. Avalonia cannot expose a custom
/// compositor brush, so the material is hosted as a content decorator while
/// preserving the WinUI tint and fallback property contract.
/// </summary>
public class AcrylicSurface : ContentControl
{
    public static readonly StyledProperty<Color> TintColorProperty =
        AvaloniaProperty.Register<AcrylicSurface, Color>(nameof(TintColor), Color.FromArgb(255, 255, 255, 255));

    public static readonly StyledProperty<double> TintOpacityProperty =
        AvaloniaProperty.Register<AcrylicSurface, double>(nameof(TintOpacity), 0.8, coerce: (_, v) => System.Math.Clamp(v, 0, 1));

    public static readonly StyledProperty<double> TintLuminosityOpacityProperty =
        AvaloniaProperty.Register<AcrylicSurface, double>(nameof(TintLuminosityOpacity), 0.8, coerce: (_, v) => System.Math.Clamp(v, 0, 1));

    public static readonly StyledProperty<Color> FallbackColorProperty =
        AvaloniaProperty.Register<AcrylicSurface, Color>(nameof(FallbackColor), Colors.Transparent);

    public static readonly StyledProperty<bool> AlwaysUseFallbackProperty =
        AvaloniaProperty.Register<AcrylicSurface, bool>(nameof(AlwaysUseFallback));

    public static readonly StyledProperty<Visual?> BackdropSourceProperty =
        AvaloniaProperty.Register<AcrylicSurface, Visual?>(nameof(BackdropSource));

    public static readonly StyledProperty<double> BackdropBlurRadiusProperty =
        AvaloniaProperty.Register<AcrylicSurface, double>(nameof(BackdropBlurRadius), 24d,
            coerce: (_, value) => double.IsFinite(value) ? System.Math.Clamp(value, 0, 200) : 24d);

    public static readonly DirectProperty<AcrylicSurface, ExperimentalAcrylicMaterial> MaterialProperty =
        AvaloniaProperty.RegisterDirect<AcrylicSurface, ExperimentalAcrylicMaterial>(nameof(Material), o => o.Material);

    private ExperimentalAcrylicMaterial _material;
    private ExperimentalAcrylicBorder? _acrylic;
    private Border? _fallback;
    private Border? _backdropHost;
    private Rectangle? _backdrop;
    private Border? _tint;
    private Border? _luminosity;

    public AcrylicSurface()
    {
        _material = CreateMaterial();
    }

    public Color TintColor
    {
        get => GetValue(TintColorProperty);
        set => SetValue(TintColorProperty, value);
    }

    public double TintOpacity
    {
        get => GetValue(TintOpacityProperty);
        set => SetValue(TintOpacityProperty, value);
    }

    public double TintLuminosityOpacity
    {
        get => GetValue(TintLuminosityOpacityProperty);
        set => SetValue(TintLuminosityOpacityProperty, value);
    }

    public Color FallbackColor
    {
        get => GetValue(FallbackColorProperty);
        set => SetValue(FallbackColorProperty, value);
    }

    public bool AlwaysUseFallback
    {
        get => GetValue(AlwaysUseFallbackProperty);
        set => SetValue(AlwaysUseFallbackProperty, value);
    }

    /// <summary>
    /// Gets or sets a visual that is sampled, blurred and painted behind the
    /// acrylic tint. Avalonia has no compositor backdrop-sampling brush, so an
    /// explicit source is the portable equivalent of an in-app AcrylicBrush.
    /// </summary>
    public Visual? BackdropSource
    {
        get => GetValue(BackdropSourceProperty);
        set => SetValue(BackdropSourceProperty, value);
    }

    public double BackdropBlurRadius
    {
        get => GetValue(BackdropBlurRadiusProperty);
        set => SetValue(BackdropBlurRadiusProperty, value);
    }

    public ExperimentalAcrylicMaterial Material
    {
        get => _material;
        private set => SetAndRaise(MaterialProperty, ref _material, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _acrylic = e.NameScope.Find<ExperimentalAcrylicBorder>("PART_Acrylic");
        _fallback = e.NameScope.Find<Border>("PART_Fallback");
        _backdropHost = e.NameScope.Find<Border>("PART_BackdropHost");
        _backdrop = e.NameScope.Find<Rectangle>("PART_Backdrop");
        _tint = e.NameScope.Find<Border>("PART_Tint");
        _luminosity = e.NameScope.Find<Border>("PART_Luminosity");
        UpdateMaterial();
        UpdateBackdrop();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TintColorProperty ||
            change.Property == TintOpacityProperty ||
            change.Property == TintLuminosityOpacityProperty ||
            change.Property == FallbackColorProperty)
        {
            UpdateMaterial();
            UpdateBackdrop();
        }
        else if (change.Property == AlwaysUseFallbackProperty)
        {
            UpdateFallback();
            UpdateBackdrop();
        }
        else if (change.Property == BackdropSourceProperty ||
                 change.Property == BackdropBlurRadiusProperty)
        {
            UpdateBackdrop();
        }
    }

    private void UpdateMaterial()
    {
        var material = CreateMaterial();
        Material = material;
        if (_acrylic is not null)
            _acrylic.Material = material;
        UpdateFallback();
    }

    private ExperimentalAcrylicMaterial CreateMaterial() => new()
    {
        BackgroundSource = AcrylicBackgroundSource.Digger,
        TintColor = TintColor,
        TintOpacity = TintOpacity,
        MaterialOpacity = TintLuminosityOpacity,
        FallbackColor = FallbackColor,
    };

    private void UpdateFallback()
    {
        var useBackdrop = BackdropSource is not null && !AlwaysUseFallback;
        if (_acrylic is not null)
            _acrylic.IsVisible = !AlwaysUseFallback && !useBackdrop;
        if (_fallback is not null)
        {
            _fallback.IsVisible = AlwaysUseFallback;
            _fallback.Background = new SolidColorBrush(FallbackColor);
        }
    }

    private void UpdateBackdrop()
    {
        var useBackdrop = BackdropSource is not null && !AlwaysUseFallback;
        UpdateFallback();

        if (_backdropHost is not null)
            _backdropHost.IsVisible = useBackdrop;
        if (_tint is not null)
        {
            _tint.IsVisible = useBackdrop;
            if (useBackdrop)
            {
                var alpha = (byte)System.Math.Clamp(TintOpacity * 255d, 0, 255);
                _tint.Background = new SolidColorBrush(Color.FromArgb(alpha, TintColor.R, TintColor.G, TintColor.B));
            }
        }
        if (_luminosity is not null)
        {
            _luminosity.IsVisible = useBackdrop;
            if (useBackdrop)
            {
                var luminance = (0.2126 * TintColor.R + 0.7152 * TintColor.G + 0.0722 * TintColor.B) / 255d;
                var luminosityColor = luminance < 0.5 ? Colors.White : Colors.Black;
                var alpha = (byte)System.Math.Clamp(TintLuminosityOpacity * 38d, 0, 255);
                _luminosity.Background = new SolidColorBrush(Color.FromArgb(alpha, luminosityColor.R, luminosityColor.G, luminosityColor.B));
            }
        }
        if (_backdrop is not null)
        {
            if (useBackdrop)
            {
                _backdrop.Fill = new VisualBrush(BackdropSource!) { Stretch = Stretch.Fill };
                _backdrop.Effect = new BlurEffect { Radius = BackdropBlurRadius };
            }
            else
            {
                _backdrop.Fill = null;
                _backdrop.Effect = null;
            }
        }
    }
}
