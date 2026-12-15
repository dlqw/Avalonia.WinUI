using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

public class DatePicker : ContentControl
{
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<DatePicker, object?>(nameof(Header));

    public static readonly StyledProperty<global::Avalonia.Controls.Templates.IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<DatePicker, global::Avalonia.Controls.Templates.IDataTemplate?>(nameof(HeaderTemplate));

    public static readonly StyledProperty<DatePickerFormat> SelectedDateFormatProperty =
        AvaloniaProperty.Register<DatePicker, DatePickerFormat>(nameof(SelectedDateFormat));

    public static readonly StyledProperty<DateTimeOffset?> SelectedDateProperty =
        AvaloniaProperty.Register<DatePicker, DateTimeOffset?>(
            nameof(SelectedDate), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> DayVisibleProperty =
        AvaloniaProperty.Register<DatePicker, bool>(nameof(DayVisible), true);

    public static readonly StyledProperty<bool> MonthVisibleProperty =
        AvaloniaProperty.Register<DatePicker, bool>(nameof(MonthVisible), true);

    public static readonly StyledProperty<bool> YearVisibleProperty =
        AvaloniaProperty.Register<DatePicker, bool>(nameof(YearVisible), true);

    public static readonly StyledProperty<DateTimeOffset> MinYearProperty =
        AvaloniaProperty.Register<DatePicker, DateTimeOffset>(nameof(MinYear), DateTimeOffset.Now.AddYears(-100));

    public static readonly StyledProperty<DateTimeOffset> MaxYearProperty =
        AvaloniaProperty.Register<DatePicker, DateTimeOffset>(nameof(MaxYear), DateTimeOffset.Now.AddYears(100));

    public static readonly StyledProperty<string?> DayFormatProperty =
        AvaloniaProperty.Register<DatePicker, string?>(nameof(DayFormat), "{day.integer}");

    public static readonly StyledProperty<string?> MonthFormatProperty =
        AvaloniaProperty.Register<DatePicker, string?>(nameof(MonthFormat), "{month.full}");

    public static readonly StyledProperty<string?> YearFormatProperty =
        AvaloniaProperty.Register<DatePicker, string?>(nameof(YearFormat), "{year.full}");

    public static readonly StyledProperty<DateTimeOffset?> DateProperty =
        AvaloniaProperty.Register<DatePicker, DateTimeOffset?>(nameof(Date), defaultBindingMode: BindingMode.TwoWay);

    private Grid? _fields;
    private Button? _button;
    private DatePickerFlyout? _flyout;
    private readonly PickerOverlay _overlay = new();
    private bool _syncingDate;

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public DateTimeOffset? SelectedDate
    {
        get => GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }

    public bool DayVisible
    {
        get => GetValue(DayVisibleProperty);
        set => SetValue(DayVisibleProperty, value);
    }

    public bool MonthVisible
    {
        get => GetValue(MonthVisibleProperty);
        set => SetValue(MonthVisibleProperty, value);
    }

    public bool YearVisible
    {
        get => GetValue(YearVisibleProperty);
        set => SetValue(YearVisibleProperty, value);
    }

    public DateTimeOffset MinYear
    {
        get => GetValue(MinYearProperty);
        set => SetValue(MinYearProperty, value);
    }

    public DateTimeOffset MaxYear
    {
        get => GetValue(MaxYearProperty);
        set => SetValue(MaxYearProperty, value);
    }

    public string? DayFormat
    {
        get => GetValue(DayFormatProperty);
        set => SetValue(DayFormatProperty, value);
    }

    public string? MonthFormat
    {
        get => GetValue(MonthFormatProperty);
        set => SetValue(MonthFormatProperty, value);
    }

    public string? YearFormat
    {
        get => GetValue(YearFormatProperty);
        set => SetValue(YearFormatProperty, value);
    }

    public global::Avalonia.Controls.Templates.IDataTemplate? HeaderTemplate
    {
        get => GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    public DatePickerFormat SelectedDateFormat
    {
        get => GetValue(SelectedDateFormatProperty);
        set => SetValue(SelectedDateFormatProperty, value);
    }

    public DateTimeOffset? Date
    {
        get => GetValue(DateProperty);
        set => SetValue(DateProperty, value);
    }

    public static readonly StyledProperty<string> CalendarIdentifierProperty = CalendarView.CalendarIdentifierProperty.AddOwner<DatePicker>();
    public static readonly StyledProperty<string?> LanguageProperty = CalendarView.LanguageProperty.AddOwner<DatePicker>();
    public static readonly StyledProperty<Orientation> OrientationProperty = AvaloniaProperty.Register<DatePicker, Orientation>(nameof(Orientation));
    public static readonly StyledProperty<LightDismissOverlayMode> LightDismissOverlayModeProperty =
        CalendarDatePicker.LightDismissOverlayModeProperty.AddOwner<DatePicker>();

    public string CalendarIdentifier { get => GetValue(CalendarIdentifierProperty); set => SetValue(CalendarIdentifierProperty, value); }
    public string? Language { get => GetValue(LanguageProperty); set => SetValue(LanguageProperty, value); }
    public Orientation Orientation { get => GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }
    public LightDismissOverlayMode LightDismissOverlayMode
    {
        get => GetValue(LightDismissOverlayModeProperty);
        set => SetValue(LightDismissOverlayModeProperty, value);
    }

    public event EventHandler? SelectedDateChanged;
    public event EventHandler? DateChanged;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_button != null) _button.Click -= OnOpen;
        _flyout?.Hide();
        base.OnApplyTemplate(e);
        _button = e.NameScope.Find<Button>("PART_FlyoutButton");
        _fields = e.NameScope.Find<Grid>("PART_FieldGrid");
        if (_button != null) _button.Click += OnOpen;
        UpdateFields();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (_syncingDate) return;
        if (change.Property == SelectedDateProperty || change.Property == DateProperty)
        {
            var date = change.GetNewValue<DateTimeOffset?>();
            _syncingDate = true;
            try { SetCurrentValue(change.Property == SelectedDateProperty ? DateProperty : SelectedDateProperty, date); }
            finally { _syncingDate = false; }
            UpdateFields();
            SelectedDateChanged?.Invoke(this, EventArgs.Empty);
            DateChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (change.Property.OwnerType == typeof(DatePicker) || change.Property == LanguageProperty ||
                 change.Property == CalendarIdentifierProperty) UpdateFields();
    }

    private DatePickerFields GetFields() => new(CalendarIdentifier, Language)
    {
        DayFormat = SelectedDateFormat == DatePickerFormat.Long && !IsSet(DayFormatProperty)
            ? "{dayofweek.full} {day.integer}" : DayFormat,
        MonthFormat = MonthFormat, YearFormat = YearFormat
    };

    private void UpdateFields()
    {
        if (_fields == null || _button == null) return;
        var fields = GetFields();
        DateTime? date = SelectedDate is { } value ? fields.Format.Clamp(value.Date) : null;
        var labels = new List<string>();
        fields.Arrange(_fields, DayVisible, MonthVisible, YearVisible, Orientation, field =>
        {
            var text = fields.Text(field, date);
            labels.Add(text);
            return new AvTextBlock
            {
                Name = $"PART_{field}Text", Text = text, TextTrimming = TextTrimming.CharacterEllipsis,
                HorizontalAlignment = field == DateField.Month ? HorizontalAlignment.Left : HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = field == DateField.Month ? new Thickness(12, 0) : new Thickness(4, 0)
            };
        });
        _button.IsEnabled = labels.Count > 0 && MinYear.Year <= MaxYear.Year;
        AutomationProperties.SetName(_button, string.Join(" ", labels));
    }

    private void OnOpen(object? sender, RoutedEventArgs args)
    {
        if (_button == null || _flyout?.IsOpen == true) return;
        var fields = GetFields();
        var flyout = new DatePickerFlyout
        {
            Date = SelectedDate ?? DateTimeOffset.Now, MinYear = MinYear, MaxYear = MaxYear,
            Language = Language, CalendarIdentifier = CalendarIdentifier, DayVisible = DayVisible,
            MonthVisible = MonthVisible, YearVisible = YearVisible, DayFormat = fields.DayFormat,
            MonthFormat = MonthFormat, YearFormat = YearFormat, Placement = PlacementMode.BottomEdgeAlignedLeft
        };
        flyout.DatePicked += (_, e) => SetCurrentValue(SelectedDateProperty, e.NewDate);
        flyout.Closed += (_, _) =>
        {
            _overlay.Hide();
            _flyout = null;
        };
        _flyout = flyout;
        _overlay.Show(this, LightDismissOverlayMode);
        flyout.ShowAt(_button);
        if (!flyout.IsOpen) _overlay.Hide();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _flyout?.Hide();
        _overlay.Hide();
        base.OnDetachedFromVisualTree(e);
    }
}
