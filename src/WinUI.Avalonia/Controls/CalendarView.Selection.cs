using System.Collections.Specialized;

namespace WinUI.Avalonia.Controls;

public partial class CalendarView
{
    private DateTimeOffset[] _snapshot = [];
    private readonly HashSet<DateTime> _blackouts = new();

    public void SelectDate(DateTimeOffset date)
    {
        if (!Selectable(date.Date)) return;
        date = CalendarFormatting.WithOffset(date.Date, date.Offset);
        bool selected = _snapshot.Any(item => item.Date == date.Date);
        switch (SelectionMode)
        {
            case CalendarViewSelectionMode.Single:
                SetSelection(selected ? [] : [date]);
                break;
            case CalendarViewSelectionMode.Multiple:
                SetSelection(selected ? _snapshot.Where(d => d.Date != date.Date) : _snapshot.Append(date));
                break;
            case CalendarViewSelectionMode.Range:
                if (_rangeAnchor is not { } anchor)
                {
                    _rangeAnchor = date;
                    SetSelection([date]);
                }
                else
                {
                    _rangeAnchor = null;
                    var first = anchor.Date < date.Date ? anchor.Date : date.Date;
                    var days = Math.Abs((date.Date - anchor.Date).Days);
                    SetSelection(Enumerable.Range(0, days + 1)
                        .Select(i => CalendarFormatting.WithOffset(first.AddDays(i), anchor.Offset)));
                }
                break;
        }
    }

    private bool Selectable(DateTime date) =>
        SelectionMode != CalendarViewSelectionMode.None && InRange(date) && !_blackouts.Contains(date);

    internal void SetBlackout(CalendarViewDayItem day)
    {
        if (!day.Prepared) return;
        if (day.IsBlackout)
        {
            _blackouts.Add(day.Date.Date);
            if (_snapshot.Any(d => d.Date == day.Date.Date)) SetSelection(_snapshot);
        }
        else _blackouts.Remove(day.Date.Date);
    }

    private void SetSelection(IEnumerable<DateTimeOffset> requested)
    {
        if (_updatingSelection) return;
        var dates = requested.Where(date => Selectable(date.Date)).DistinctBy(date => date.Date);
        if (SelectionMode == CalendarViewSelectionMode.Single) dates = dates.TakeLast(1);
        var next = dates.ToArray();
        var added = next.ExceptBy(_snapshot.Select(d => d.Date), d => d.Date).ToArray();
        var removed = _snapshot.ExceptBy(next.Select(d => d.Date), d => d.Date).ToArray();
        _updatingSelection = true;
        try
        {
            _snapshot = next;
            if (!_selectedDates.SequenceEqual(next))
            {
                _selectedDates.Clear();
                _selectedDates.AddRange(next);
            }
            SetCurrentValue(SelectedDateProperty, next.Length == 0 ? null : next[^1]);
        }
        finally { _updatingSelection = false; }
        if (added.Length == 0 && removed.Length == 0) return;
        if (_dayGrid != null)
        {
            var selected = next.Select(d => d.Date).ToHashSet();
            foreach (var cell in _dayGrid.Children.OfType<CalendarViewDayItem>())
                cell.SetSelected(selected.Contains(cell.Date.Date));
        }
        SelectedDatesChanged?.Invoke(this, new CalendarViewSelectedDatesChangedEventArgs(added, removed));
    }

    private void OnSelectedDatesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_updatingSelection) return;
        _rangeAnchor = null;
        SetSelection(_selectedDates);
    }
}
