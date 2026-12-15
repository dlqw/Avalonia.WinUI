using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

public class CalendarViewDayItemChangingEventArgs : EventArgs
{
    private Action<int, EventHandler<CalendarViewDayItemChangingEventArgs>>? _schedule;

    public CalendarViewDayItemChangingEventArgs(CalendarViewDayItem item, int phase)
    {
        Item = item;
        Phase = phase;
    }

    internal CalendarViewDayItemChangingEventArgs(CalendarViewDayItem item, int phase, bool recycle,
        Action<int, EventHandler<CalendarViewDayItemChangingEventArgs>>? schedule) : this(item, phase)
    {
        InRecycleQueue = recycle;
        _schedule = schedule;
    }

    public CalendarViewDayItem Item { get; }
    public int Phase { get; }
    public bool InRecycleQueue { get; }

    public void RegisterUpdateCallback(EventHandler<CalendarViewDayItemChangingEventArgs> callback) =>
        RegisterUpdateCallback(checked((uint)Phase + 1), callback);

    public void RegisterUpdateCallback(uint callbackPhase, EventHandler<CalendarViewDayItemChangingEventArgs> callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        if (callbackPhase <= Phase || callbackPhase > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(callbackPhase));
        if (_schedule == null) throw new InvalidOperationException("Only a live day preparation can schedule another phase.");
        _schedule((int)callbackPhase, callback);
    }

    internal void Complete() => _schedule = null;
}

public class CalendarViewDayItem : Button
{
    public static readonly StyledProperty<bool> IsBlackoutProperty =
        AvaloniaProperty.Register<CalendarViewDayItem, bool>(nameof(IsBlackout));

    public static readonly DirectProperty<CalendarViewDayItem, DateTimeOffset> DateProperty =
        AvaloniaProperty.RegisterDirect<CalendarViewDayItem, DateTimeOffset>(nameof(Date), item => item.Date);

    private DateTimeOffset _date;
    private bool _today, _outside, _selected;
    private string? _month;
    private string _number = "";
    private Border? _inner;
    private Border? _strike;
    private Border? _densityClip;
    private Grid? _density;
    private AvTextBlock? _label;
    internal CalendarView? Owner { get; set; }
    internal bool Prepared { get; set; }
    internal int Version { get; set; }
    public DateTimeOffset Date { get => _date; internal set => SetAndRaise(DateProperty, ref _date, value); }
    public bool IsBlackout
    {
        get => GetValue(IsBlackoutProperty);
        set => SetValue(IsBlackoutProperty, value);
    }

    public IList<Color> DensityColors { get; } = new List<Color>();

    public void SetDensityColors(IEnumerable<Color>? colors)
    {
        var next = colors?.Take(10).ToArray();
        DensityColors.Clear();
        if (next != null)
            foreach (var color in next) DensityColors.Add(color);
        UpdateDensity();
    }

    internal void SetSelected(bool selected)
    {
        _selected = selected;
        PseudoClasses.Set(":selected", selected);
        UpdateAppearance();
    }

    internal void UpdateState(string number, string? month, bool today, bool outside, bool selected, string name)
    {
        _number = number;
        _today = today;
        _outside = outside;
        _month = month;
        AutomationProperties.SetName(this, name);
        PseudoClasses.Set(":today", today);
        PseudoClasses.Set(":outofscope", outside);
        ApplyMetrics();
        SetSelected(selected);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _inner = e.NameScope.Find<Border>("PART_Inner");
        _strike = e.NameScope.Find<Border>("PART_Strike");
        _densityClip = e.NameScope.Find<Border>("PART_DensityClip");
        _density = e.NameScope.Find<Grid>("PART_Density");
        _label = e.NameScope.Find<AvTextBlock>("PART_MonthLabel");
        ApplyMetrics();
        UpdateAppearance();
        UpdateDensity();
    }

    private void UpdateDensity()
    {
        if (_density == null) return;
        _density.Children.Clear();
        _density.RowDefinitions.Clear();
        _density.IsVisible = DensityColors.Count > 0;
        for (var i = 0; i < DensityColors.Count; i++)
        {
            _density.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            var bar = new Border { Background = new SolidColorBrush(DensityColors[i]) };
            Grid.SetRow(bar, i);
            _density.Children.Add(bar);
        }
        _density.Height = DensityColors.Count * 4;
    }

    private void ApplyMetrics()
    {
        if (Owner is not { } view) return;
        Content = _number;
        // Reserve a two-DIP gutter between hit targets, independent of the inner text margin.
        Margin = new Thickness(1.25, 0.75, 0.75, 1.25);
        Padding = view.DayItemMargin;
        BorderThickness = view.CalendarItemBorderThickness;
        CornerRadius = view.CalendarItemCornerRadius;
        FontSize = view.DayItemFontSize;
        FontFamily = view.DayItemFontFamily ?? view.FontFamily;
        FontStyle = view.DayItemFontStyle;
        FontWeight = _today ? view.TodayFontWeight : view.DayItemFontWeight;
        HorizontalContentAlignment = view.HorizontalDayItemAlignment;
        VerticalContentAlignment = view.VerticalDayItemAlignment;
        if (_densityClip != null) _densityClip.CornerRadius = CornerRadius;
        if (_label == null) return;
        _label.IsVisible = _month != null;
        _label.Text = _month;
        _label.FontFamily = view.FirstOfMonthLabelFontFamily ?? view.FontFamily;
        _label.FontWeight = view.FirstOfMonthLabelFontWeight;
        _label.FontStyle = view.FirstOfMonthLabelFontStyle;
        _label.FontSize = view.FirstOfMonthLabelFontSize;
        _label.Margin = view.FirstOfMonthLabelMargin;
        _label.HorizontalAlignment = view.HorizontalFirstOfMonthLabelAlignment;
        _label.VerticalAlignment = view.VerticalFirstOfMonthLabelAlignment;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsBlackoutProperty)
        {
            PseudoClasses.Set(":blackout", IsBlackout);
            Owner?.SetBlackout(this);
            UpdateAppearance();
        }
        else if (change.Property == IsPointerOverProperty || change.Property == IsPressedProperty ||
                 change.Property == IsFocusedProperty || change.Property == IsEffectivelyEnabledProperty)
            UpdateAppearance();
    }

    private void UpdateAppearance()
    {
        if (Owner is not { } v) return;
        bool disabled = !IsEffectivelyEnabled;
        bool press = IsPressed && !IsBlackout;
        bool hover = IsPointerOver && !IsBlackout;
        BorderBrush = IsFocused ? v.FocusBorderBrush :
            _selected ? disabled ? v.SelectedDisabledBorderBrush : press ? v.SelectedPressedBorderBrush :
                hover ? v.SelectedHoverBorderBrush : v.SelectedBorderBrush :
            press ? v.PressedBorderBrush : hover ? v.HoverBorderBrush : v.CalendarItemBorderBrush;
        Foreground = disabled ? _selected ? v.SelectedDisabledForeground : v.DisabledForeground :
            _today ? IsBlackout ? v.TodayBlackoutForeground : v.TodayForeground :
            IsBlackout ? v.BlackoutForeground :
            _selected ? press ? v.SelectedPressedForeground : hover ? v.SelectedHoverForeground : v.SelectedForeground :
            _outside ? press ? v.OutOfScopePressedForeground : hover ? v.OutOfScopeHoverForeground : v.OutOfScopeForeground :
            press ? v.PressedForeground : v.CalendarItemForeground;
        Background = _today ? disabled ? v.TodayDisabledBackground : IsBlackout ? v.TodayBlackoutBackground :
            press ? v.TodayPressedBackground : hover ? v.TodayHoverBackground : v.TodayBackground :
            disabled ? v.CalendarItemDisabledBackground : IsBlackout ? v.BlackoutBackground :
            press ? v.CalendarItemPressedBackground : hover ? v.CalendarItemHoverBackground :
            _outside ? v.OutOfScopeBackground : v.CalendarItemBackground;
        if (_strike != null)
        {
            _strike.IsVisible = IsBlackout;
            _strike.Background = v.BlackoutStrikethroughBrush;
        }
        if (_inner != null)
        {
            _inner.IsVisible = _selected && _today;
            _inner.BorderBrush = v.TodaySelectedInnerBorderBrush;
        }
    }
}

public class CalendarViewLargeItem : Button
{
    public DateTimeOffset Date { get; internal set; }
    internal CalendarViewDisplayMode ItemMode { get; set; }
    internal void UpdateState(bool current, bool today, bool outside)
    {
        PseudoClasses.Set(":current", current);
        PseudoClasses.Set(":today", today);
        PseudoClasses.Set(":outofscope", outside);
    }
}
