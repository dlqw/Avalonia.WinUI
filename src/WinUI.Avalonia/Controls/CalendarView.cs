using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using GlobalizationCalendar = System.Globalization.Calendar;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

public enum CalendarViewSelectionMode
{
    None,
    Single,
    Multiple,
    Range
}

public enum CalendarViewDisplayMode
{
    Month,
    Year,
    Decade
}

public class CalendarViewSelectedDatesChangedEventArgs : EventArgs
{
    public CalendarViewSelectedDatesChangedEventArgs(
        IReadOnlyList<DateTimeOffset> addedDates,
        IReadOnlyList<DateTimeOffset> removedDates)
    {
        AddedDates = addedDates;
        RemovedDates = removedDates;
    }

    public IReadOnlyList<DateTimeOffset> AddedDates { get; }
    public IReadOnlyList<DateTimeOffset> RemovedDates { get; }
}

public partial class CalendarView : TemplatedControl
{
    public static readonly StyledProperty<DateTimeOffset?> SelectedDateProperty =
        AvaloniaProperty.Register<CalendarView, DateTimeOffset?>(nameof(SelectedDate));

    public static readonly StyledProperty<CalendarViewSelectionMode> SelectionModeProperty =
        AvaloniaProperty.Register<CalendarView, CalendarViewSelectionMode>(
            nameof(SelectionMode), CalendarViewSelectionMode.Single);

    public static readonly StyledProperty<CalendarViewDisplayMode> DisplayModeProperty =
        AvaloniaProperty.Register<CalendarView, CalendarViewDisplayMode>(
            nameof(DisplayMode), CalendarViewDisplayMode.Month);

    public static readonly StyledProperty<int> NumberOfWeeksInViewProperty =
        AvaloniaProperty.Register<CalendarView, int>(nameof(NumberOfWeeksInView), 6, coerce: (_, n) => Math.Clamp(n, 2, 8));

    public static readonly StyledProperty<string?> LanguageProperty =
        AvaloniaProperty.Register<CalendarView, string?>(nameof(Language));

    public static readonly StyledProperty<string> CalendarIdentifierProperty =
        AvaloniaProperty.Register<CalendarView, string>(nameof(CalendarIdentifier), "GregorianCalendar");

    public static readonly StyledProperty<DateTimeOffset> MinDateProperty =
        AvaloniaProperty.Register<CalendarView, DateTimeOffset>(
            nameof(MinDate), DefaultMinimum);

    public static readonly StyledProperty<DateTimeOffset> MaxDateProperty =
        AvaloniaProperty.Register<CalendarView, DateTimeOffset>(
            nameof(MaxDate), DefaultMaximum);

    public static readonly StyledProperty<bool> IsTodayHighlightedProperty =
        AvaloniaProperty.Register<CalendarView, bool>(nameof(IsTodayHighlighted), true);

    public static readonly StyledProperty<DayOfWeek> FirstDayOfWeekProperty =
        AvaloniaProperty.Register<CalendarView, DayOfWeek>(nameof(FirstDayOfWeek), DayOfWeek.Sunday);

    public static readonly StyledProperty<bool> IsGroupLabelVisibleProperty =
        AvaloniaProperty.Register<CalendarView, bool>(nameof(IsGroupLabelVisible));

    public static readonly StyledProperty<bool> IsOutOfScopeEnabledProperty =
        AvaloniaProperty.Register<CalendarView, bool>(nameof(IsOutOfScopeEnabled), true);

    private readonly AvaloniaList<DateTimeOffset> _selectedDates = new();
    private UniformGrid? _dayGrid;
    private UniformGrid? _weekDayGrid;
    private UniformGrid? _yearGrid;
    private UniformGrid? _decadeGrid;
    private Grid? _monthView;
    private AvTextBlock? _headerText;
    private Button? _headerButton;
    private DateTimeOffset _displayDate;
    private DateTimeOffset? _rangeAnchor;
    private bool _updatingSelection;
    internal static DateTimeOffset DefaultMinimum => new(DateTime.Today.Year - 100, 1, 1, 0, 0, 0, TimeSpan.Zero);
    internal static DateTimeOffset DefaultMaximum => new(DateTime.Today.Year + 100, 12, 31, 0, 0, 0, TimeSpan.Zero);
    private CalendarFormatting _format = new(null, null);
    private Button? _previous;
    private Button? _next;
    private int _columns = 4;
    private int _rows = 4;
    private DateTime First => _format.Clamp(MinDate.Date);
    private DateTime Last => _format.Clamp(MaxDate.Date);
    private DateTime Clamp(DateTime date) => date < First ? First : date > Last ? Last : date.Date;
    private bool InRange(DateTime date) => date >= First && date <= Last && date >= MinDate.Date && date <= MaxDate.Date;
    private DateTimeOffset LocalDate(DateTime date) => CalendarFormatting.WithOffset(date, _displayDate.Offset);
    private DateTime Display => _displayDate.Date;
    public CalendarViewTemplateSettings TemplateSettings { get; } = new();

    public CalendarView()
    {
        _displayDate = new DateTimeOffset(DateTime.Today);
        _selectedDates.CollectionChanged += OnSelectedDatesChanged;
        ActualThemeVariantChanged += (_, _) => RefreshStyles();
        AddHandler(KeyDownEvent, OnCalendarKey, RoutingStrategies.Tunnel);
    }

    public DateTimeOffset? SelectedDate
    {
        get => GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }

    public CalendarViewSelectionMode SelectionMode
    {
        get => GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    public CalendarViewDisplayMode DisplayMode
    {
        get => GetValue(DisplayModeProperty);
        set => SetValue(DisplayModeProperty, value);
    }

    public int NumberOfWeeksInView
    {
        get => Math.Clamp(GetValue(NumberOfWeeksInViewProperty), 2, 8);
        set => SetValue(NumberOfWeeksInViewProperty, Math.Clamp(value, 2, 8));
    }

    public string? Language
    {
        get => GetValue(LanguageProperty);
        set => SetValue(LanguageProperty, value);
    }

    public string CalendarIdentifier
    {
        get => GetValue(CalendarIdentifierProperty);
        set => SetValue(CalendarIdentifierProperty, value ?? "GregorianCalendar");
    }

    public GlobalizationCalendar Calendar => _format.Calendar;

    public DateTimeOffset MinDate
    {
        get => GetValue(MinDateProperty);
        set => SetValue(MinDateProperty, value);
    }

    public DateTimeOffset MaxDate
    {
        get => GetValue(MaxDateProperty);
        set => SetValue(MaxDateProperty, value);
    }

    public bool IsTodayHighlighted
    {
        get => GetValue(IsTodayHighlightedProperty);
        set => SetValue(IsTodayHighlightedProperty, value);
    }

    public DayOfWeek FirstDayOfWeek
    {
        get => GetValue(FirstDayOfWeekProperty);
        set => SetValue(FirstDayOfWeekProperty, value);
    }

    public bool IsGroupLabelVisible
    {
        get => GetValue(IsGroupLabelVisibleProperty);
        set => SetValue(IsGroupLabelVisibleProperty, value);
    }

    public bool IsOutOfScopeEnabled
    {
        get => GetValue(IsOutOfScopeEnabledProperty);
        set => SetValue(IsOutOfScopeEnabledProperty, value);
    }

    public AvaloniaList<DateTimeOffset> SelectedDates => _selectedDates;

    public event EventHandler<CalendarViewSelectedDatesChangedEventArgs>? SelectedDatesChanged;
    public event EventHandler<CalendarViewDayItemChangingEventArgs>? CalendarViewDayItemChanging;

    public void SetDisplayDate(DateTimeOffset date)
    {
        _displayDate = CalendarFormatting.WithOffset(Clamp(date.Date), date.Offset);
        _firstVisible = null;
        RenderCalendar();
    }

    public void SetYearDecadeDisplayDimensions(int columns, int rows)
    {
        if (columns < 1) throw new ArgumentOutOfRangeException(nameof(columns));
        if (rows < 1 || rows > int.MaxValue / columns) throw new ArgumentOutOfRangeException(nameof(rows));
        _columns = columns;
        _rows = rows;
        RenderCalendar();
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ReleaseDays();
        base.OnApplyTemplate(e);
        void Bind(ref Button? button, string name, EventHandler<RoutedEventArgs> handler)
        {
            if (button != null) button.Click -= handler;
            button = e.NameScope.Find<Button>(name);
            if (button != null) button.Click += handler;
        }
        Bind(ref _previous, "PART_PreviousButton", OnPreviousClick);
        Bind(ref _next, "PART_NextButton", OnNextClick);
        Bind(ref _headerButton, "PART_HeaderButton", OnHeaderClick);
        _headerText = e.NameScope.Find<AvTextBlock>("PART_HeaderText");
        _dayGrid = e.NameScope.Find<UniformGrid>("PART_DayGrid");
        _weekDayGrid = e.NameScope.Find<UniformGrid>("PART_WeekDayGrid");
        _yearGrid = e.NameScope.Find<UniformGrid>("PART_YearGrid");
        _decadeGrid = e.NameScope.Find<UniformGrid>("PART_DecadeGrid");
        _monthView = e.NameScope.Find<Grid>("PART_MonthView");
        BuildDayGrid();
        BuildWeekDayHeader();
        RenderCalendar();
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        TemplateSettings.SetBounds(e.NewSize);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var property = change.Property;
        if (property == SelectedDateProperty)
        {
            if (_updatingSelection) return;
            _rangeAnchor = null;
            var date = SelectedDate;
            if (date != null) SetDisplayDate(date.Value);
            SetSelection(date is { } selected ? [selected] : []);
        }
        else if (property == SelectionModeProperty || property == MinDateProperty ||
                 property == MaxDateProperty || property == CalendarIdentifierProperty)
        {
            _rangeAnchor = null;
            if (property == CalendarIdentifierProperty)
            {
                _format = new(CalendarIdentifier, Language);
                BuildWeekDayHeader();
            }
            SetDisplayDate(_displayDate);
            SetSelection(_selectedDates);
        }
        else if (property == LanguageProperty || property == FirstDayOfWeekProperty || property == DayOfWeekFormatProperty)
        {
            if (property == LanguageProperty) _format = new(CalendarIdentifier, Language);
            BuildWeekDayHeader();
            SetDisplayDate(_displayDate);
        }
        else if (property == DisplayModeProperty || property == NumberOfWeeksInViewProperty ||
                 property == IsTodayHighlightedProperty || property == IsOutOfScopeEnabledProperty ||
                 property == IsGroupLabelVisibleProperty)
        {
            if (property == NumberOfWeeksInViewProperty) BuildDayGrid();
            SetDisplayDate(_displayDate);
        }
        else if (property.OwnerType == typeof(CalendarView) && _dayGrid != null) RefreshStyles();
    }

    private void OnPreviousClick(object? sender, RoutedEventArgs e) => MoveDisplay(-1);
    private void OnNextClick(object? sender, RoutedEventArgs e) => MoveDisplay(1);

    private void OnHeaderClick(object? sender, RoutedEventArgs e)
    {
        if (DisplayMode != CalendarViewDisplayMode.Decade)
            SetCurrentValue(DisplayModeProperty, DisplayMode + 1);
    }

    private void OnLargeItemClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not CalendarViewLargeItem { IsEnabled: true } item) return;
        var keyboard = item.IsKeyboardFocusWithin;
        _displayDate = LocalDate(Clamp(item.Date.Date));
        SetCurrentValue(DisplayModeProperty, item.ItemMode - 1);
        if (keyboard) FocusDisplayDate();
    }

    private void OnDayClick(object? sender, RoutedEventArgs e)
    {
        if (sender is CalendarViewDayItem { IsBlackout: false, IsEffectivelyEnabled: true } day)
            SelectDate(day.Date);
    }
}
