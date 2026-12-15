using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public partial class CalendarView
{
    private DateTime? PageTarget(int offset)
    {
        if (First > Last) return null;
        bool month = DisplayMode == CalendarViewDisplayMode.Month;
        var start = DisplayMode switch
        {
            CalendarViewDisplayMode.Month => _format.MonthStart(Display),
            CalendarViewDisplayMode.Year => _format.YearStart(Display),
            _ => DecadeStart(Display)
        };
        int step = DisplayMode == CalendarViewDisplayMode.Decade ? 10 : 1;
        if (offset < 0 && start <= First) return null;
        var target = _format.Shift(start, offset * step, !month);
        if (target == null) return offset < 0 && start > First ? First : null;
        if (target > Last) return null;
        return Clamp(target.Value);
    }

    private void MoveDisplay(int direction)
    {
        if (PageTarget(direction) is { } date) SetDisplayDate(LocalDate(date));
    }

    internal void FocusDisplayDate()
    {
        var grid = DisplayMode switch
        {
            CalendarViewDisplayMode.Year => _yearGrid,
            CalendarViewDisplayMode.Decade => _decadeGrid,
            _ => _dayGrid
        };
        grid?.Children.OfType<Button>().FirstOrDefault(b => b.IsTabStop && b.IsEffectivelyEnabled)?.Focus(NavigationMethod.Directional);
    }

    private void OnCalendarKey(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.Source is not Visual source || e.KeyModifiers.HasFlag(KeyModifiers.Alt)) return;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control) && e.Key == Key.Up)
        {
            if (DisplayMode == CalendarViewDisplayMode.Decade) return;
            if (source.FindAncestorOfType<CalendarViewDayItem>(true) is { } day)
                _displayDate = day.Date;
            SetCurrentValue(DisplayModeProperty, DisplayMode + 1);
            FocusDisplayDate();
            e.Handled = true;
            return;
        }
        if (source.FindAncestorOfType<Button>(true) is not { } button) return;
        if (button is not (CalendarViewDayItem or CalendarViewLargeItem)) return;
        if (e.Key == Key.Down && e.KeyModifiers.HasFlag(KeyModifiers.Control) && button is CalendarViewLargeItem large)
        {
            OnLargeItemClick(large, e);
            e.Handled = true;
            return;
        }
        int horizontal = FlowDirection == FlowDirection.RightToLeft ? -1 : 1;
        var month = DisplayMode == CalendarViewDisplayMode.Month;
        int stride = month ? 7 : _columns;
        var date = button is CalendarViewDayItem cell ? cell.Date.Date : ((CalendarViewLargeItem)button).Date.Date;
        var mode = DisplayMode;
        DateTime? target;
        if (e.Key is Key.Home or Key.End)
        {
            var start = mode switch
            {
                CalendarViewDisplayMode.Month => _format.MonthStart(date),
                CalendarViewDisplayMode.Year => _format.YearStart(date),
                _ => DecadeStart(date)
            };
            target = e.Key == Key.Home ? start : _format.Shift(start, mode == CalendarViewDisplayMode.Decade ? 10 : 1,
                !month)?.AddDays(-1) ?? Last;
        }
        else if (e.Key is Key.PageDown or Key.PageUp)
        {
            int step = e.Key == Key.PageUp ? -1 : 1;
            target = _format.Shift(date, mode == CalendarViewDisplayMode.Decade ? step * 10 : step, !month)
                ?? (step > 0 ? Last : First);
        }
        else
        {
            int delta = e.Key switch
            {
                Key.Left => -horizontal, Key.Right => horizontal, Key.Up => -stride, Key.Down => stride, _ => 0
            };
            if (delta == 0) return;
            target = month
                ? DateOnly.FromDayNumber(Math.Clamp(DayNumber(date) + delta, 0, DateOnly.MaxValue.DayNumber)).ToDateTime(TimeOnly.MinValue)
                : _format.Shift(date, delta, mode == CalendarViewDisplayMode.Decade);
        }
        e.Handled = true;
        if (target == null || First > Last) return;
        _displayDate = LocalDate(Clamp(target.Value));
        if (month && _format.MonthStart(Display) != _format.MonthStart(date)) _firstVisible = null;
        RenderCalendar();
        FocusDisplayDate();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (e.Handled || e.Delta.Y == 0 || e.KeyModifiers != KeyModifiers.None) return;
        int direction = e.Delta.Y < 0 ? 1 : -1;
        if (DisplayMode != CalendarViewDisplayMode.Month || _firstVisible == null)
        {
            if (PageTarget(direction) == null) return;
            MoveDisplay(direction);
        }
        else
        {
            int first = _firstVisible.Value;
            int limit = WeekStart(Last) - (NumberOfWeeksInView - 1) * 7;
            if (direction < 0 && first <= WeekStart(First) || direction > 0 && first >= limit) return;
            _firstVisible = first + direction * 7;
            int middle = Math.Clamp(_firstVisible.Value + NumberOfWeeksInView * 7 / 2, 0, DateOnly.MaxValue.DayNumber);
            _displayDate = LocalDate(Clamp(DateOnly.FromDayNumber(middle).ToDateTime(TimeOnly.MinValue)));
            RenderCalendar();
        }
        e.Handled = true;
    }
}
