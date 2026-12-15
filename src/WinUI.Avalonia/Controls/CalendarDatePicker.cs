using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

public sealed class CalendarDatePickerDateChangedEventArgs(DateTimeOffset? oldDate, DateTimeOffset? newDate) : EventArgs
{
    public DateTimeOffset? OldDate { get; } = oldDate;
    public DateTimeOffset? NewDate { get; } = newDate;
}

public class CalendarDatePicker : ContentControl
{
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<CalendarDatePicker, object?>(nameof(Header));

    public static readonly StyledProperty<global::Avalonia.Controls.Templates.IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<CalendarDatePicker, global::Avalonia.Controls.Templates.IDataTemplate?>(nameof(HeaderTemplate));

    public static readonly StyledProperty<bool> IsCalendarOpenProperty =
        AvaloniaProperty.Register<CalendarDatePicker, bool>(nameof(IsCalendarOpen), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string?> PlaceholderTextProperty =
        AvaloniaProperty.Register<CalendarDatePicker, string?>(nameof(PlaceholderText), "Select a date");

    public static readonly StyledProperty<DateTimeOffset?> SelectedDateProperty =
        AvaloniaProperty.Register<CalendarDatePicker, DateTimeOffset?>(
            nameof(SelectedDate), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<DateTimeOffset?> DisplayDateStartProperty =
        AvaloniaProperty.Register<CalendarDatePicker, DateTimeOffset?>(nameof(DisplayDateStart));

    public static readonly StyledProperty<DateTimeOffset?> DisplayDateEndProperty =
        AvaloniaProperty.Register<CalendarDatePicker, DateTimeOffset?>(nameof(DisplayDateEnd));

    public static readonly StyledProperty<bool> IsTodayHighlightedProperty =
        AvaloniaProperty.Register<CalendarDatePicker, bool>(nameof(IsTodayHighlighted), true);

    public static readonly StyledProperty<DateTimeOffset?> DateProperty =
        AvaloniaProperty.Register<CalendarDatePicker, DateTimeOffset?>(nameof(Date), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<DateTimeOffset?> MinDateProperty =
        AvaloniaProperty.Register<CalendarDatePicker, DateTimeOffset?>(nameof(MinDate));

    public static readonly StyledProperty<DateTimeOffset?> MaxDateProperty =
        AvaloniaProperty.Register<CalendarDatePicker, DateTimeOffset?>(nameof(MaxDate));

    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<CalendarDatePicker, string?>(nameof(Description));


    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public global::Avalonia.Controls.Templates.IDataTemplate? HeaderTemplate
    {
        get => GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    public bool IsCalendarOpen
    {
        get => GetValue(IsCalendarOpenProperty);
        set => SetValue(IsCalendarOpenProperty, value);
    }

    public string? PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public DateTimeOffset? SelectedDate
    {
        get => GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }

    public DateTimeOffset? DisplayDateStart
    {
        get => GetValue(DisplayDateStartProperty);
        set => SetValue(DisplayDateStartProperty, value);
    }

    public DateTimeOffset? DisplayDateEnd
    {
        get => GetValue(DisplayDateEndProperty);
        set => SetValue(DisplayDateEndProperty, value);
    }

    public bool IsTodayHighlighted
    {
        get => GetValue(IsTodayHighlightedProperty);
        set => SetValue(IsTodayHighlightedProperty, value);
    }

    public DateTimeOffset? Date
    {
        get => GetValue(DateProperty);
        set => SetValue(DateProperty, value);
    }

    public DateTimeOffset? MinDate
    {
        get => GetValue(MinDateProperty);
        set => SetValue(MinDateProperty, value);
    }

    public DateTimeOffset? MaxDate
    {
        get => GetValue(MaxDateProperty);
        set => SetValue(MaxDateProperty, value);
    }

    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public static readonly StyledProperty<string?> DateFormatProperty =
        AvaloniaProperty.Register<CalendarDatePicker, string?>(nameof(DateFormat));
    public string? DateFormat { get => GetValue(DateFormatProperty); set => SetValue(DateFormatProperty, value); }

    public static readonly StyledProperty<ControlTheme?> CalendarViewStyleProperty =
        AvaloniaProperty.Register<CalendarDatePicker, ControlTheme?>(nameof(CalendarViewStyle));
    public ControlTheme? CalendarViewStyle { get => GetValue(CalendarViewStyleProperty); set => SetValue(CalendarViewStyleProperty, value); }

    public static readonly StyledProperty<LightDismissOverlayMode> LightDismissOverlayModeProperty =
        AvaloniaProperty.Register<CalendarDatePicker, LightDismissOverlayMode>(nameof(LightDismissOverlayMode));
    public LightDismissOverlayMode LightDismissOverlayMode { get => GetValue(LightDismissOverlayModeProperty); set => SetValue(LightDismissOverlayModeProperty, value); }

    public static readonly StyledProperty<string?> LanguageProperty =
        CalendarView.LanguageProperty.AddOwner<CalendarDatePicker>();
    public string? Language { get => GetValue(LanguageProperty); set => SetValue(LanguageProperty, value); }

    public static readonly StyledProperty<CalendarViewDisplayMode> DisplayModeProperty =
        CalendarView.DisplayModeProperty.AddOwner<CalendarDatePicker>();
    public CalendarViewDisplayMode DisplayMode { get => GetValue(DisplayModeProperty); set => SetValue(DisplayModeProperty, value); }

    public static readonly StyledProperty<DayOfWeek> FirstDayOfWeekProperty =
        CalendarView.FirstDayOfWeekProperty.AddOwner<CalendarDatePicker>();
    public DayOfWeek FirstDayOfWeek { get => GetValue(FirstDayOfWeekProperty); set => SetValue(FirstDayOfWeekProperty, value); }

    public static readonly StyledProperty<string?> DayOfWeekFormatProperty =
        CalendarView.DayOfWeekFormatProperty.AddOwner<CalendarDatePicker>();
    public string? DayOfWeekFormat { get => GetValue(DayOfWeekFormatProperty); set => SetValue(DayOfWeekFormatProperty, value); }

    public static readonly StyledProperty<string> CalendarIdentifierProperty =
        CalendarView.CalendarIdentifierProperty.AddOwner<CalendarDatePicker>();
    public string CalendarIdentifier { get => GetValue(CalendarIdentifierProperty); set => SetValue(CalendarIdentifierProperty, value); }

    public static readonly StyledProperty<bool> IsOutOfScopeEnabledProperty =
        CalendarView.IsOutOfScopeEnabledProperty.AddOwner<CalendarDatePicker>();
    public bool IsOutOfScopeEnabled { get => GetValue(IsOutOfScopeEnabledProperty); set => SetValue(IsOutOfScopeEnabledProperty, value); }

    public static readonly StyledProperty<bool> IsGroupLabelVisibleProperty =
        CalendarView.IsGroupLabelVisibleProperty.AddOwner<CalendarDatePicker>();
    public bool IsGroupLabelVisible { get => GetValue(IsGroupLabelVisibleProperty); set => SetValue(IsGroupLabelVisibleProperty, value); }

    private Button? _button;
    private AvTextBlock? _dateText;
    private Popup? _popup;
    private CalendarView? _calendar;
    private DateTimeOffset? _displayDate;
    private bool _syncingDate;
    private int _columns = 4, _rows = 4;
    private readonly PickerOverlay _overlay = new();

    public event EventHandler? SelectedDateChanged;
    public event EventHandler<CalendarDatePickerDateChangedEventArgs>? DateChanged;
    public event EventHandler? Opened;
    public event EventHandler? Closed;
    public event EventHandler<CalendarViewDayItemChangingEventArgs>? CalendarViewDayItemChanging;

    public void SetDisplayDate(DateTimeOffset date)
    {
        _displayDate = date;
        _calendar?.SetDisplayDate(date);
    }

    public void SetYearDecadeDisplayDimensions(int columns, int rows)
    {
        if (columns < 1) throw new ArgumentOutOfRangeException(nameof(columns));
        if (rows < 1 || rows > int.MaxValue / columns) throw new ArgumentOutOfRangeException(nameof(rows));
        _columns = columns;
        _rows = rows;
        _calendar?.SetYearDecadeDisplayDimensions(columns, rows);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_button != null) _button.Click -= ToggleCalendar;
        if (_calendar != null)
        {
            _calendar.SelectedDatesChanged -= OnSelection;
            _calendar.CalendarViewDayItemChanging -= OnDayChanging;
            _calendar.KeyDown -= OnPopupKey;
        }
        if (_popup != null)
        {
            _popup.Opened -= OnOpened;
            _popup.Closed -= OnClosed;
            _popup.IsOpen = false;
            _overlay.Hide();
        }
        base.OnApplyTemplate(e);
        _button = e.NameScope.Find<Button>("PART_Button");
        _dateText = e.NameScope.Find<AvTextBlock>("PART_DateText");
        _popup = e.NameScope.Find<Popup>("PART_Popup");
        _calendar = e.NameScope.Find<CalendarView>("PART_Calendar");
        if (_button != null) _button.Click += ToggleCalendar;
        if (_calendar != null)
        {
            _calendar.SelectedDatesChanged += OnSelection;
            _calendar.CalendarViewDayItemChanging += OnDayChanging;
            _calendar.KeyDown += OnPopupKey;
            _calendar.SetYearDecadeDisplayDimensions(_columns, _rows);
        }
        if (_popup != null)
        {
            _popup.PlacementTarget = _button;
            _popup.Opened += OnOpened;
            _popup.Closed += OnClosed;
        }
        Refresh();
        if (IsCalendarOpen) Dispatcher.UIThread.Post(UpdateOpen, DispatcherPriority.Loaded);
    }

    private void ToggleCalendar(object? sender, RoutedEventArgs e) =>
        SetCurrentValue(IsCalendarOpenProperty, !IsCalendarOpen);

    private void OnDayChanging(object? sender, CalendarViewDayItemChangingEventArgs e) =>
        CalendarViewDayItemChanging?.Invoke(this, e);

    private void OnSelection(object? sender, CalendarViewSelectedDatesChangedEventArgs e)
    {
        if (_syncingDate || !IsCalendarOpen || _calendar == null) return;
        SetCurrentValue(DateProperty, _calendar.SelectedDate);
        SetCurrentValue(IsCalendarOpenProperty, false);
        _button?.Focus();
    }

    private void OnPopupKey(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape && !(e.Key == Key.Up && e.KeyModifiers.HasFlag(KeyModifiers.Alt))) return;
        e.Handled = true;
        SetCurrentValue(IsCalendarOpenProperty, false);
        _button?.Focus();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || IsCalendarOpen) return;
        if (e.Key == Key.F4 || e.Key == Key.Down && e.KeyModifiers.HasFlag(KeyModifiers.Alt))
            SetCurrentValue(IsCalendarOpenProperty, true);
        else if (e.Key is Key.Delete or Key.Back)
            SetCurrentValue(DateProperty, null);
        else return;
        e.Handled = true;
    }

    private void OnOpened(object? sender, EventArgs e)
    {
        SetCurrentValue(IsCalendarOpenProperty, true);
        Dispatcher.UIThread.Post(() =>
        {
            if (IsCalendarOpen) _calendar?.FocusDisplayDate();
        }, DispatcherPriority.Loaded);
        Opened?.Invoke(this, EventArgs.Empty);
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _overlay.Hide();
        SetCurrentValue(IsCalendarOpenProperty, false);
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateOpen()
    {
        if (_popup == null || IsCalendarOpen == _popup.IsOpen) return;
        if (IsCalendarOpen)
        {
            if (!this.IsAttachedToVisualTree()) return;
            Refresh();
            _calendar?.SetDisplayDate(_displayDate ?? Date ?? DateTimeOffset.Now);
            _overlay.Show(this, LightDismissOverlayMode);
        }
        _popup.IsOpen = IsCalendarOpen;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (IsCalendarOpen) Dispatcher.UIThread.Post(UpdateOpen, DispatcherPriority.Loaded);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_popup != null) _popup.IsOpen = false;
        _overlay.Hide();
        base.OnDetachedFromVisualTree(e);
    }

    private void Refresh()
    {
        if (_dateText == null || _calendar == null || _syncingDate) return;
        var format = new CalendarFormatting(CalendarIdentifier, Language);
        string? text = Date is { } value ? format.Format(value.Date, DateFormat) : PlaceholderText;
        _dateText.Text = text;
        if (_button != null) AutomationProperties.SetName(_button, text ?? string.Empty);
        _syncingDate = true;
        try
        {
            if (CalendarViewStyle != null) _calendar.Theme = CalendarViewStyle;
            else _calendar.ClearValue(ThemeProperty);
            _calendar.Language = Language;
            _calendar.CalendarIdentifier = CalendarIdentifier;
            _calendar.MinDate = MinDate ?? DisplayDateStart ?? CalendarView.DefaultMinimum;
            _calendar.MaxDate = MaxDate ?? DisplayDateEnd ?? CalendarView.DefaultMaximum;
            _calendar.FirstDayOfWeek = FirstDayOfWeek;
            _calendar.DayOfWeekFormat = DayOfWeekFormat;
            _calendar.IsOutOfScopeEnabled = IsOutOfScopeEnabled;
            _calendar.IsGroupLabelVisible = IsGroupLabelVisible;
            _calendar.IsTodayHighlighted = IsTodayHighlighted;
            _calendar.DisplayMode = DisplayMode;
            _calendar.SelectedDate = Date;
        }
        finally { _syncingDate = false; }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (_syncingDate) return;
        var property = change.Property;
        if (property == DateProperty || property == SelectedDateProperty)
        {
            var date = change.GetNewValue<DateTimeOffset?>();
            _syncingDate = true;
            try { SetCurrentValue(property == DateProperty ? SelectedDateProperty : DateProperty, date); }
            finally { _syncingDate = false; }
            _displayDate = null;
            Refresh();
            SelectedDateChanged?.Invoke(this, EventArgs.Empty);
            DateChanged?.Invoke(this, new(change.GetOldValue<DateTimeOffset?>(), date));
        }
        else if (property == IsCalendarOpenProperty) UpdateOpen();
        else if (property.OwnerType == typeof(CalendarDatePicker) || property.OwnerType == typeof(CalendarView))
            Refresh();
    }
}

internal sealed class PickerOverlay
{
    private OverlayLayer? _layer;
    private Border? _shade;

    public void Show(Control owner, LightDismissOverlayMode mode)
    {
        Hide();
        if (mode != LightDismissOverlayMode.On || OverlayLayer.GetOverlayLayer(owner) is not { } layer) return;
        _layer = layer;
        _shade = new Border { Background = Brush.Parse("#54000000"), IsHitTestVisible = false,
            Width = layer.Bounds.Width, Height = layer.Bounds.Height };
        layer.Children.Add(_shade);
        layer.SizeChanged += OnSizeChanged;
    }

    private void OnSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (_shade == null) return;
        _shade.Width = e.NewSize.Width;
        _shade.Height = e.NewSize.Height;
    }

    public void Hide()
    {
        if (_layer == null || _shade == null) return;
        _layer.Children.Remove(_shade);
        _layer.SizeChanged -= OnSizeChanged;
        _layer = null;
        _shade = null;
    }
}
