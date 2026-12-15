using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;

namespace WinUI.Avalonia.Controls;

public enum TwoPaneViewMode
{
    SinglePane,
    Wide,
    Tall,
    LeftRight = Wide,
    TopBottom = Tall
}

public enum TwoPaneViewWideModeConfiguration { SinglePane, LeftRight, RightLeft }
public enum TwoPaneViewTallModeConfiguration { SinglePane, TopBottom, BottomTop }

public enum TwoPaneViewPriority
{
    Pane1,
    Pane2
}

public class TwoPaneView : TemplatedControl
{
    public static readonly StyledProperty<object?> Pane1Property =
        AvaloniaProperty.Register<TwoPaneView, object?>(nameof(Pane1));

    public static readonly StyledProperty<object?> Pane2Property =
        AvaloniaProperty.Register<TwoPaneView, object?>(nameof(Pane2));

    public static readonly StyledProperty<IDataTemplate?> Pane1TemplateProperty =
        AvaloniaProperty.Register<TwoPaneView, IDataTemplate?>(nameof(Pane1Template));

    public static readonly StyledProperty<IDataTemplate?> Pane2TemplateProperty =
        AvaloniaProperty.Register<TwoPaneView, IDataTemplate?>(nameof(Pane2Template));

    public static readonly StyledProperty<GridLength> Pane1LengthProperty =
        AvaloniaProperty.Register<TwoPaneView, GridLength>(nameof(Pane1Length), GridLength.Auto);

    public static readonly StyledProperty<GridLength> Pane2LengthProperty =
        AvaloniaProperty.Register<TwoPaneView, GridLength>(nameof(Pane2Length), new GridLength(1, GridUnitType.Star));

    public static readonly StyledProperty<TwoPaneViewWideModeConfiguration> WideModeConfigurationProperty =
        AvaloniaProperty.Register<TwoPaneView, TwoPaneViewWideModeConfiguration>(nameof(WideModeConfiguration), TwoPaneViewWideModeConfiguration.LeftRight);

    public static readonly StyledProperty<TwoPaneViewTallModeConfiguration> TallModeConfigurationProperty =
        AvaloniaProperty.Register<TwoPaneView, TwoPaneViewTallModeConfiguration>(nameof(TallModeConfiguration), TwoPaneViewTallModeConfiguration.TopBottom);

    public static readonly StyledProperty<TwoPaneViewPriority> PanePriorityProperty =
        AvaloniaProperty.Register<TwoPaneView, TwoPaneViewPriority>(nameof(PanePriority));

    public static readonly StyledProperty<double> MinWideModeWidthProperty =
        AvaloniaProperty.Register<TwoPaneView, double>(nameof(MinWideModeWidth), 641, coerce: (_, value) => double.IsNaN(value) ? 641 : Math.Max(0, value));

    public static readonly StyledProperty<double> MinTallModeHeightProperty =
        AvaloniaProperty.Register<TwoPaneView, double>(nameof(MinTallModeHeight), 641, coerce: (_, value) => double.IsNaN(value) ? 641 : Math.Max(0, value));

    public static readonly DirectProperty<TwoPaneView, TwoPaneViewMode> CurrentModeProperty =
        AvaloniaProperty.RegisterDirect<TwoPaneView, TwoPaneViewMode>(nameof(CurrentMode), o => o._currentMode);

    public static readonly DirectProperty<TwoPaneView, TwoPaneViewMode> ModeProperty =
        AvaloniaProperty.RegisterDirect<TwoPaneView, TwoPaneViewMode>(nameof(Mode), o => o.Mode);

    private Grid? _layout;
    private ContentPresenter? _pane1;
    private ContentPresenter? _pane2;
    private TwoPaneViewMode _currentMode;

    public object? Pane1
    {
        get => GetValue(Pane1Property);
        set => SetValue(Pane1Property, value);
    }

    public object? Pane2
    {
        get => GetValue(Pane2Property);
        set => SetValue(Pane2Property, value);
    }

    public IDataTemplate? Pane1Template
    {
        get => GetValue(Pane1TemplateProperty);
        set => SetValue(Pane1TemplateProperty, value);
    }

    public IDataTemplate? Pane2Template
    {
        get => GetValue(Pane2TemplateProperty);
        set => SetValue(Pane2TemplateProperty, value);
    }

    public GridLength Pane1Length
    {
        get => GetValue(Pane1LengthProperty);
        set => SetValue(Pane1LengthProperty, value);
    }

    public GridLength Pane2Length
    {
        get => GetValue(Pane2LengthProperty);
        set => SetValue(Pane2LengthProperty, value);
    }

    public TwoPaneViewWideModeConfiguration WideModeConfiguration
    {
        get => GetValue(WideModeConfigurationProperty);
        set => SetValue(WideModeConfigurationProperty, value);
    }

    public TwoPaneViewTallModeConfiguration TallModeConfiguration
    {
        get => GetValue(TallModeConfigurationProperty);
        set => SetValue(TallModeConfigurationProperty, value);
    }

    public TwoPaneViewPriority PanePriority
    {
        get => GetValue(PanePriorityProperty);
        set => SetValue(PanePriorityProperty, value);
    }

    public double MinWideModeWidth
    {
        get => GetValue(MinWideModeWidthProperty);
        set => SetValue(MinWideModeWidthProperty, value);
    }

    public double MinTallModeHeight
    {
        get => GetValue(MinTallModeHeightProperty);
        set => SetValue(MinTallModeHeightProperty, value);
    }

    public TwoPaneViewMode Mode => _currentMode;
    public TwoPaneViewMode CurrentMode => Mode;
    public event EventHandler<TwoPaneView>? ModeChanged;

    private (TwoPaneViewMode Mode, bool Reverse, GridLength First, GridLength Second)? _arrangement;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _arrangement = null;
        _layout = e.NameScope.Find<Grid>("PART_Layout");
        _pane1 = e.NameScope.Find<ContentPresenter>("PART_Pane1");
        _pane2 = e.NameScope.Find<ContentPresenter>("PART_Pane2");
        ApplyLayout();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == Pane1Property || change.Property == Pane2Property ||
            change.Property == Pane1TemplateProperty || change.Property == Pane2TemplateProperty ||
            change.Property == Pane1LengthProperty || change.Property == Pane2LengthProperty ||
            change.Property == WideModeConfigurationProperty || change.Property == TallModeConfigurationProperty ||
            change.Property == PanePriorityProperty || change.Property == MinWideModeWidthProperty ||
            change.Property == MinTallModeHeightProperty)
        {
            ApplyLayout();
        }
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        ApplyLayout();
    }

    private void ApplyLayout()
    {
        if (_layout is null || _pane1 is null || _pane2 is null)
            return;

        var mode = TwoPaneViewMode.SinglePane;
        bool reverse = false;
        // WinUI gives the wide configuration priority, including in a portrait window.
        if (Bounds.Width > MinWideModeWidth && WideModeConfiguration != TwoPaneViewWideModeConfiguration.SinglePane)
        {
            mode = TwoPaneViewMode.Wide;
            reverse = WideModeConfiguration == TwoPaneViewWideModeConfiguration.RightLeft;
        }
        else if (Bounds.Height > MinTallModeHeight && TallModeConfiguration != TwoPaneViewTallModeConfiguration.SinglePane)
        {
            mode = TwoPaneViewMode.Tall;
            reverse = TallModeConfiguration == TwoPaneViewTallModeConfiguration.BottomTop;
        }

        _pane1.IsVisible = mode != TwoPaneViewMode.SinglePane || PanePriority == TwoPaneViewPriority.Pane1;
        _pane2.IsVisible = mode != TwoPaneViewMode.SinglePane || PanePriority == TwoPaneViewPriority.Pane2;
        var layout = (mode, reverse, Pane1Length, Pane2Length);
        if (_arrangement == layout) return;
        _arrangement = layout;
        _layout.ColumnDefinitions.Clear();
        _layout.RowDefinitions.Clear();
        var first = reverse ? Pane2Length : Pane1Length;
        var second = reverse ? Pane1Length : Pane2Length;
        var main = reverse ? _pane2 : _pane1;
        var other = reverse ? _pane1 : _pane2;
        Grid.SetColumn(main, 0);
        Grid.SetRow(main, 0);
        Grid.SetColumn(other, mode == TwoPaneViewMode.Wide ? 1 : 0);
        Grid.SetRow(other, mode == TwoPaneViewMode.Tall ? 1 : 0);
        _layout.ColumnDefinitions.Add(new ColumnDefinition(mode == TwoPaneViewMode.Wide ? first : GridLength.Star));
        _layout.RowDefinitions.Add(new RowDefinition(mode == TwoPaneViewMode.Tall ? first : GridLength.Star));
        if (mode == TwoPaneViewMode.Wide) _layout.ColumnDefinitions.Add(new ColumnDefinition(second));
        if (mode == TwoPaneViewMode.Tall) _layout.RowDefinitions.Add(new RowDefinition(second));

        var previous = _currentMode;
        if (SetAndRaise(ModeProperty, ref _currentMode, mode))
        {
            RaisePropertyChanged(CurrentModeProperty, previous, mode);
            ModeChanged?.Invoke(this, this);
        }
    }
}
