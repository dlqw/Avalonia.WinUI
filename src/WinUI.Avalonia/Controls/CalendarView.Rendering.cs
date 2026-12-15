using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

public partial class CalendarView
{
    private int? _firstVisible;
    private bool _rendering, _renderAgain;
    private readonly PriorityQueue<Work, (int Phase, long Sequence)> _work = new();
    private long _sequence;
    private bool _scheduled;
    private record Work(CalendarViewDayItem Item, int Version, EventHandler<CalendarViewDayItemChangingEventArgs> Callback);

    private void ReleaseDays()
    {
        if (_dayGrid == null) return;
        foreach (var day in _dayGrid.Children.OfType<CalendarViewDayItem>())
        {
            Recycle(day);
            day.Click -= OnDayClick;
            day.Owner = null;
        }
        _dayGrid.Children.Clear();
    }

    private void BuildDayGrid()
    {
        if (_dayGrid == null) return;
        ReleaseDays();
        _dayGrid.MinHeight = 42.4 * NumberOfWeeksInView;
        for (var i = 0; i < NumberOfWeeksInView * 7; i++)
        {
            var day = new CalendarViewDayItem
            {
                Owner = this, IsTabStop = false, Padding = default,
                HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch
            };
            day.Click += OnDayClick;
            _dayGrid.Children.Add(day);
        }
    }

    private void BuildWeekDayHeader()
    {
        if (_weekDayGrid == null) return;
        _weekDayGrid.Children.Clear();
        var labels = new string[7];
        for (int i = 0; i < labels.Length; i++)
        {
            var day = (DayOfWeek)(((int)FirstDayOfWeek + i) % 7);
            labels[i] = _format.Weekday(day, DayOfWeekFormat);
            var text = new AvTextBlock
            {
                Text = labels[i], FontSize = 12, FontWeight = FontWeight.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
            };
            AutomationProperties.SetName(text, _format.Culture.DateTimeFormat.GetDayName(day));
            _weekDayGrid.Children.Add(text);
        }
        TemplateSettings.SetWeekdays(labels);
    }

    private void RefreshStyles()
    {
        if (_rendering || _dayGrid == null) return;
        RenderCalendar();
    }

    private void RenderCalendar()
    {
        if (_dayGrid == null || _monthView == null || _headerText == null) return;
        if (_rendering) { _renderAgain = true; return; }
        _rendering = true;
        try
        {
            bool month = DisplayMode == CalendarViewDisplayMode.Month;
            bool year = DisplayMode == CalendarViewDisplayMode.Year;
            _monthView.IsVisible = month;
            if (_yearGrid != null) _yearGrid.IsVisible = year;
            if (_decadeGrid != null) _decadeGrid.IsVisible = !month && !year;
            var state = TemplateSettings;
            state.MinViewWidth = 302;
            state.HasMoreViews = month || year;
            if (_headerButton != null) _headerButton.IsEnabled = state.HasMoreViews;
            if (month)
            {
                state.HeaderText = _format.MonthHeader(Display);
                RenderMonthDays();
            }
            else if ((year ? _yearGrid : _decadeGrid) is { } grid)
                RenderPeriods(grid, year);
            _headerText.Text = state.HeaderText;
            state.HasMoreContentBefore = PageTarget(-1) != null;
            state.HasMoreContentAfter = PageTarget(1) != null;
            if (_previous != null) _previous.IsEnabled = state.HasMoreContentBefore;
            if (_next != null) _next.IsEnabled = state.HasMoreContentAfter;
        }
        finally { _rendering = false; }
        if (_renderAgain)
        {
            _renderAgain = false;
            Dispatcher.UIThread.Post(RenderCalendar, DispatcherPriority.Loaded);
        }
    }

    private static int DayNumber(DateTime date) => DateOnly.FromDateTime(date).DayNumber;
    private int WeekStart(DateTime date) => DayNumber(date) - ((int)date.DayOfWeek - (int)FirstDayOfWeek + 7) % 7;

    private void RenderMonthDays()
    {
        var first = _format.MonthStart(Display);
        var start = _firstVisible ?? WeekStart(first);
        var cells = _dayGrid!.Children;
        if (DayNumber(Display) < start) start = WeekStart(Display);
        if (DayNumber(Display) >= start + cells.Count) start = WeekStart(Display) - cells.Count + 7;
        _firstVisible = start;
        var selected = _snapshot.Select(d => d.Date).ToHashSet();
        var now = DateTime.Today;
        int min = DayNumber(_format.Minimum), max = DayNumber(_format.Maximum);
        for (int i = 0; i < cells.Count; i++)
        {
            var day = (CalendarViewDayItem)cells[i];
            int number = start + i;
            bool supported = number >= min && number <= max;
            var date = supported ? DateOnly.FromDayNumber(number).ToDateTime(TimeOnly.MinValue) : default;
            bool visible = supported && InRange(date);
            bool changed = !day.Prepared || !visible || day.Date.Date != date;
            if (changed) Recycle(day);
            // Keep empty cells in the uniform grid at both calendar boundaries.
            day.Opacity = visible ? 1 : 0;
            day.IsHitTestVisible = day.Focusable = visible;
            day.IsTabStop = visible && date == Display;
            if (!visible) continue;
            if (CalendarViewDayItemStyle != null) day.Theme = CalendarViewDayItemStyle;
            else if (day.IsSet(ThemeProperty)) day.ClearValue(ThemeProperty);
            day.Date = LocalDate(date);
            var ordinal = Calendar.GetDayOfMonth(date);
            day.UpdateState(ordinal.ToString(_format.Culture),
                IsGroupLabelVisible && ordinal == 1 ? _format.MonthLabel(date, false) : null,
                IsTodayHighlighted && date == now, IsOutOfScopeEnabled && _format.MonthStart(date) != first,
                selected.Contains(date), _format.Format(date, "longdate"));
            if (changed)
            {
                // Retire a previous blackout only when preparing that date again, not when
                // a recycled slot still points to a date now shown in a different row.
                _blackouts.Remove(date);
                day.Prepared = true;
                Prepare(day, 0, CalendarViewDayItemChanging);
            }
        }
    }

    private void Recycle(CalendarViewDayItem item)
    {
        if (!item.Prepared) return;
        item.Prepared = false;
        item.Version++;
        CalendarViewDayItemChanging?.Invoke(this, new(item, 0, true, null));
        item.SetCurrentValue(CalendarViewDayItem.IsBlackoutProperty, false);
        item.SetDensityColors(null);
    }

    private void Prepare(CalendarViewDayItem item, int phase, EventHandler<CalendarViewDayItemChangingEventArgs>? handler)
    {
        if (handler == null) return;
        var args = new CalendarViewDayItemChangingEventArgs(item, phase, false, (next, callback) =>
        {
            _work.Enqueue(new(item, item.Version, callback), (next, _sequence++));
            if (_scheduled) return;
            _scheduled = true;
            Dispatcher.UIThread.Post(Drain, DispatcherPriority.Background);
        });
        try { handler(this, args); }
        finally { args.Complete(); }
    }

    private void Drain()
    {
        _scheduled = false;
        if (!_work.TryPeek(out _, out var first)) return;
        while (_work.TryPeek(out _, out var key) && key.Phase == first.Phase)
        {
            var work = _work.Dequeue();
            if (work.Item.Prepared && work.Item.Version == work.Version && work.Item.Owner == this)
                Prepare(work.Item, key.Phase, work.Callback);
        }
        if (_work.Count == 0 || _scheduled) return;
        _scheduled = true;
        Dispatcher.UIThread.Post(Drain, DispatcherPriority.Background);
    }

    private DateTime DecadeStart(DateTime date) =>
        _format.Shift(_format.YearStart(date), -(Calendar.GetYear(date) % 10), true) ?? _format.Minimum;

    private void RenderPeriods(UniformGrid grid, bool year)
    {
        grid.Columns = _columns;
        grid.Rows = _rows;
        var period = year ? _format.YearStart(Display) : DecadeStart(Display);
        var selected = year ? _format.MonthStart(Display) : _format.YearStart(Display);
        var current = year ? _format.MonthStart(DateTime.Today) : _format.YearStart(DateTime.Today);
        var end = _format.Shift(period, year ? 1 : 10, true);
        var lastYear = _format.Shift(period, 9, true) ?? _format.Maximum;
        TemplateSettings.HeaderText = year ? _format.YearLabel(Display) :
            $"{_format.YearLabel(period)} – {_format.YearLabel(lastYear)}";
        int count = _columns * _rows;
        int position = 0;
        for (var cursor = period; cursor < selected && _format.Shift(cursor, 1, !year) is { } next; cursor = next)
            position++;
        int firstIndex = position / count * count;
        int i = 0;
        for (; i < count && _format.Shift(period, firstIndex + i, !year) is { } date; i++)
        {
            var next = _format.Shift(date, 1, !year);
            bool enabled = date <= Last && (next == null || next > First);
            CalendarViewLargeItem item;
            if (i < grid.Children.Count) item = (CalendarViewLargeItem)grid.Children[i];
            else
            {
                item = new CalendarViewLargeItem { HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Stretch };
                item.Click += OnLargeItemClick;
                grid.Children.Add(item);
            }
            item.ItemMode = DisplayMode;
            item.Date = LocalDate(date);
            item.IsEnabled = enabled;
            item.IsTabStop = selected == date;
            item.Margin = MonthYearItemMargin;
            item.FontFamily = MonthYearItemFontFamily ?? FontFamily;
            item.FontStyle = MonthYearItemFontStyle;
            item.FontWeight = MonthYearItemFontWeight;
            item.FontSize = MonthYearItemFontSize;
            var content = year ? _format.MonthLabel(date, false) : _format.YearLabel(date);
            bool outside = end != null && date >= end;
            bool label = IsGroupLabelVisible && (year ? Calendar.GetMonth(date) == 1 : Calendar.GetYear(date) % 10 == 0);
            if (label)
            {
                var group = new AvTextBlock
                {
                    FontFamily = FirstOfYearDecadeLabelFontFamily ?? FontFamily,
                    FontWeight = FirstOfYearDecadeLabelFontWeight, FontSize = FirstOfYearDecadeLabelFontSize,
                    FontStyle = FirstOfYearDecadeLabelFontStyle, Margin = FirstOfYearDecadeLabelMargin,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Text = year ? _format.YearLabel(date) : $"{_format.YearLabel(date)} – {_format.YearLabel(_format.Shift(date, 9, true) ?? _format.Maximum)}"
                };
                item.Content = new StackPanel { Children = { group,
                    new AvTextBlock { Text = content, HorizontalAlignment = HorizontalAlignment.Center } } };
            }
            else item.Content = content;
            item.UpdateState(selected == date, current == date && IsTodayHighlighted, outside && IsOutOfScopeEnabled);
        }
        while (grid.Children.Count > i) grid.Children.RemoveAt(grid.Children.Count - 1);
    }
}
