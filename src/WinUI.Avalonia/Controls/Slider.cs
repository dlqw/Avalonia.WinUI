using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;
using ThumbPopup = Avalonia.Controls.Primitives.Popup;

namespace WinUI.Avalonia.Controls;

public enum SliderSnapsTo { StepValues, Ticks }
public enum TickPlacement { None, TopLeft, BottomRight, Outside, Inline }

public partial class Slider : RangeBase
{
    public static readonly StyledProperty<object?> HeaderProperty = FluentHeader.HeaderProperty.AddOwner<Slider>();
    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty = FluentHeader.HeaderTemplateProperty.AddOwner<Slider>();
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<Slider, Orientation>(nameof(Orientation), Orientation.Horizontal);
    public static readonly StyledProperty<bool> IsDirectionReversedProperty =
        AvaloniaProperty.Register<Slider, bool>(nameof(IsDirectionReversed));
    public static readonly StyledProperty<bool> IsThumbToolTipEnabledProperty =
        AvaloniaProperty.Register<Slider, bool>(nameof(IsThumbToolTipEnabled), true);
    public static readonly StyledProperty<IValueConverter?> ThumbToolTipValueConverterProperty =
        AvaloniaProperty.Register<Slider, IValueConverter?>(nameof(ThumbToolTipValueConverter));
    public static readonly StyledProperty<SliderSnapsTo> SnapsToProperty =
        AvaloniaProperty.Register<Slider, SliderSnapsTo>(nameof(SnapsTo));
    public static readonly StyledProperty<double> StepFrequencyProperty =
        AvaloniaProperty.Register<Slider, double>(nameof(StepFrequency), 1, validate: double.IsFinite);
    public static readonly StyledProperty<double> TickFrequencyProperty =
        AvaloniaProperty.Register<Slider, double>(nameof(TickFrequency), validate: double.IsFinite);
    public static readonly StyledProperty<TickPlacement> TickPlacementProperty =
        AvaloniaProperty.Register<Slider, TickPlacement>(nameof(TickPlacement), TickPlacement.Inline);
    public static readonly StyledProperty<double> IntermediateValueProperty =
        AvaloniaProperty.Register<Slider, double>(nameof(IntermediateValue), validate: double.IsFinite);

    static Slider()
    {
        FocusableProperty.OverrideDefaultValue<Slider>(true);
        ValueProperty.OverrideMetadata<Slider>(new StyledPropertyMetadata<double>(enableDataValidation: true));
    }

    public Slider() => UpdateOrientation();

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public IDataTemplate? HeaderTemplate
    {
        get => GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public bool IsDirectionReversed
    {
        get => GetValue(IsDirectionReversedProperty);
        set => SetValue(IsDirectionReversedProperty, value);
    }

    public bool IsThumbToolTipEnabled
    {
        get => GetValue(IsThumbToolTipEnabledProperty);
        set => SetValue(IsThumbToolTipEnabledProperty, value);
    }

    public IValueConverter? ThumbToolTipValueConverter
    {
        get => GetValue(ThumbToolTipValueConverterProperty);
        set => SetValue(ThumbToolTipValueConverterProperty, value);
    }

    public SliderSnapsTo SnapsTo
    {
        get => GetValue(SnapsToProperty);
        set => SetValue(SnapsToProperty, value);
    }

    public double StepFrequency
    {
        get => GetValue(StepFrequencyProperty);
        set => SetValue(StepFrequencyProperty, value);
    }

    public double TickFrequency
    {
        get => GetValue(TickFrequencyProperty);
        set => SetValue(TickFrequencyProperty, value);
    }

    public TickPlacement TickPlacement
    {
        get => GetValue(TickPlacementProperty);
        set => SetValue(TickPlacementProperty, value);
    }

    public double IntermediateValue
    {
        get => GetValue(IntermediateValueProperty);
        set => SetValue(IntermediateValueProperty, value);
    }

    private SliderPresenter? _presenter;
    private ThumbPopup? _popup;
    private ContentControl? _tip;
    private bool _keyboard;
    private bool _processingInput;

    internal bool Horizontal => Orientation == Orientation.Horizontal;
    internal bool Inverted => Horizontal ? IsDirectionReversed : !IsDirectionReversed;
    internal double Fraction => Maximum > Minimum ? Math.Clamp((IntermediateValue - Minimum) / (Maximum - Minimum), 0, 1) : 0;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        EndDrag();
        _popup?.Close();
        base.OnApplyTemplate(e);
        _presenter = e.NameScope.Find<SliderPresenter>("PART_Track");
        _popup = e.NameScope.Find<ThumbPopup>("PART_ThumbPopup");
        _tip = e.NameScope.Find<ContentControl>("PART_ToolTip");
        UpdateTip();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        var property = change.Property;
        if (property == ValueProperty && !_processingInput)
            SetCurrentValue(IntermediateValueProperty, Value);
        base.OnPropertyChanged(change);
        if (property == OrientationProperty)
        {
            EndDrag();
            UpdateOrientation();
            _presenter?.InvalidateMeasure();
        }
        if (property == IsEffectivelyEnabledProperty || property == IsVisibleProperty)
        {
            if (!IsEffectivelyEnabled || !IsVisible)
            {
                _keyboard = false;
                EndDrag();
            }
        }
        if (property == IntermediateValueProperty || property == MinimumProperty || property == MaximumProperty ||
            property == OrientationProperty || property == IsDirectionReversedProperty)
            _presenter?.InvalidateArrange();
        if (property == TickPlacementProperty || property == TickFrequencyProperty || property == IntermediateValueProperty ||
            property == MinimumProperty || property == MaximumProperty || property == IsDirectionReversedProperty ||
            property == OrientationProperty || property == ForegroundProperty || property == BackgroundProperty)
            InvalidateTrack();
        if (property == ValueProperty || property == IsThumbToolTipEnabledProperty || property == ThumbToolTipValueConverterProperty ||
            property == StepFrequencyProperty || property == OrientationProperty || property == IsEffectivelyEnabledProperty ||
            property == IsVisibleProperty)
            UpdateTip();
    }

    private void UpdateOrientation()
    {
        PseudoClasses.Set(":horizontal", Horizontal);
        PseudoClasses.Set(":vertical", !Horizontal);
    }

    protected void InvalidateTrack() => _presenter?.InvalidateVisual();

    protected override void UpdateDataValidation(AvaloniaProperty property, BindingValueType state, Exception? error)
    {
        if (property == ValueProperty) DataValidationErrors.SetError(this, error);
    }

    protected override void OnGotFocus(GotFocusEventArgs e)
    {
        base.OnGotFocus(e);
        _keyboard = e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional;
        UpdateTip();
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        _keyboard = false;
        UpdateTip();
        base.OnLostFocus(e);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _keyboard = false;
        EndDrag();
        _popup?.Close();
        base.OnDetachedFromVisualTree(e);
    }

    protected virtual string FormatValue(double value)
    {
        var frequency = Math.Abs(StepFrequency);
        int precision = 0;
        while (precision < 4 && Math.Abs(frequency - Math.Round(frequency)) > .00001)
        {
            frequency *= 10;
            precision++;
        }
        return value.ToString($"F{precision}", CultureInfo.CurrentCulture);
    }

    protected void UpdateTip()
    {
        if (_popup is null || _tip is null || _presenter?.Child is not { } thumb) return;
        if (!IsThumbToolTipEnabled || !IsEffectivelyEnabled || !IsEffectivelyVisible ||
            (_pointer is null && !_keyboard) || !this.IsAttachedToVisualTree())
        {
            _popup.Close();
            return;
        }

        _tip.Content = ThumbToolTipValueConverter is { } converter
            ? converter.Convert(Value, typeof(object), null, CultureInfo.CurrentCulture)
            : FormatValue(Value);
        _popup.PlacementTarget = thumb;
        _popup.Placement = Horizontal ? PlacementMode.Top : PlacementMode.Left;
        _popup.VerticalOffset = Horizontal ? -6 : 0;
        _popup.HorizontalOffset = Horizontal ? 0 : -6;
        _popup.Open();
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new SliderPeer(this);

    private sealed class SliderPeer(Slider owner) : RangeBaseAutomationPeer(owner), IValueProvider, IRangeValueProvider
    {
        protected override string GetClassNameCore() => owner.GetType().Name;
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Slider;
        protected override string? GetNameCore() => base.GetNameCore() ?? owner.Header as string;
        public override bool IsReadOnly => !owner.IsEffectivelyEnabled;
        string IValueProvider.Value => owner.FormatValue(owner.Value);

        void IRangeValueProvider.SetValue(double value)
        {
            if (!IsReadOnly && double.IsFinite(value))
                owner.SetCurrentValue(ValueProperty, value);
        }

        void IValueProvider.SetValue(string? value)
        {
            if (!IsReadOnly && double.TryParse(value, CultureInfo.CurrentCulture, out var number) && double.IsFinite(number))
                owner.SetCurrentValue(ValueProperty, number);
        }

        protected override void OwnerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            base.OwnerPropertyChanged(sender, e);
            if (e.Property == ValueProperty)
                RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty,
                    owner.FormatValue(e.GetOldValue<double>()), owner.FormatValue(e.GetNewValue<double>()));
        }
    }
}

public sealed class InkToolbarStrokeWidthSlider : Slider
{
    protected override Type StyleKeyOverride => typeof(Slider);
    protected override string FormatValue(double value) => $"{value:0.##} px";
}
