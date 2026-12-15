using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class CalendarTests : IDisposable
{
    private readonly Window _window = new() { Width = 640, Height = 540 };
    private static DateTimeOffset Day(int day, int month = 2, int year = 2024) =>
        new(year, month, day, 0, 0, 0, TimeSpan.Zero);

    private void Layout()
    {
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
    }

    private void Show(Control control)
    {
        _window.Content = control;
        _window.Show();
        Layout();
    }

    private CalendarViewDayItem Cell(DateTimeOffset date) => _window.GetVisualDescendants()
        .OfType<CalendarViewDayItem>().Single(item => item.Prepared && item.Date.Date == date.Date);

    private void Press(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        _window.KeyPressQwerty(key, modifiers);
        _window.KeyReleaseQwerty(key, modifiers);
        Layout();
    }

    private void Click(Control control)
    {
        var point = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), _window)!.Value;
        _window.MouseMove(point);
        _window.MouseDown(point, MouseButton.Left);
        _window.MouseUp(point, MouseButton.Left);
        Layout();
    }

    public void Dispose() => _window.Close();

    [AvaloniaFact]
    public void SelectionUsesLocalCalendarDaysAndReportsOnlyChanges()
    {
        var calendar = new CalendarView { SelectionMode = CalendarViewSelectionMode.Multiple };
        calendar.SetDisplayDate(Day(10));
        var changes = new List<CalendarViewSelectedDatesChangedEventArgs>();
        calendar.SelectedDatesChanged += (_, e) => changes.Add(e);
        var utc = Day(10);
        var pacific = new DateTimeOffset(utc.Date, TimeSpan.FromHours(-8));
        calendar.SelectedDates.Add(utc);
        calendar.SelectedDates.Add(pacific);
        Assert.Single(calendar.SelectedDates);
        Assert.Single(changes);
        calendar.SelectDate(pacific);
        Assert.Empty(calendar.SelectedDates);
        Assert.Null(calendar.SelectedDate);
        Assert.Equal(utc, Assert.Single(changes[1].RemovedDates));
        calendar.SelectedDates.AddRange(new[] { Day(12), Day(13), Day(14) });
        calendar.MinDate = Day(13);
        Assert.Equal(Day(12), Assert.Single(changes[^1].RemovedDates));
        Assert.Empty(changes[^1].AddedDates);
        calendar.SelectionMode = CalendarViewSelectionMode.Single;
        Assert.Equal(Day(14), Assert.Single(calendar.SelectedDates));
        calendar.SelectionMode = CalendarViewSelectionMode.None;
        Assert.Empty(calendar.SelectedDates);
    }

    [AvaloniaFact]
    public void RangeSkipsBlackoutAndSelectionDoesNotReprepareCells()
    {
        var calendar = new CalendarView { SelectionMode = CalendarViewSelectionMode.Range };
        calendar.SetDisplayDate(Day(22));
        int count = 0;
        calendar.CalendarViewDayItemChanging += (_, e) =>
        {
            if (e.InRecycleQueue) return;
            count++;
            e.Item.IsBlackout = e.Item.Date.Date == Day(29).Date;
        };
        Show(calendar);
        Assert.Equal(42, count);
        Click(Cell(Day(29)));
        Assert.Empty(calendar.SelectedDates);
        Click(Cell(Day(28)));
        Click(Cell(Day(2, 3)));
        Assert.Equal(new[] { Day(28), Day(1, 3), Day(2, 3) }, calendar.SelectedDates.ToArray());
        Assert.Equal(42, count);
        Cell(Day(28)).IsBlackout = true;
        Assert.DoesNotContain(Day(28), calendar.SelectedDates);
    }

    [AvaloniaFact]
    public void ChangingPagesDropsStaleCallbacksAndDensityBars()
    {
        var calendar = new CalendarView();
        calendar.SetDisplayDate(Day(15));
        int recycled = 0;
        var updated = new List<DateTime>();
        calendar.CalendarViewDayItemChanging += (_, e) =>
        {
            if (e.InRecycleQueue) { recycled++; return; }
            var original = e.Item.Date;
            if (original.Month == 2) e.Item.SetDensityColors(Enumerable.Repeat(Colors.Red, 12));
            e.RegisterUpdateCallback(2, (_, later) =>
            {
                Assert.Equal(2, later.Phase);
                Assert.Equal(original, later.Item.Date);
                updated.Add(original.Date);
            });
        };
        Show(calendar);
        Assert.Equal(10, Cell(Day(12)).DensityColors.Count);
        updated.Clear();
        calendar.SetDisplayDate(Day(15, 6));
        calendar.SetDisplayDate(Day(15, 9));
        Layout();
        Assert.Equal(84, recycled);
        Assert.Equal(42, updated.Count);
        Assert.All(updated, date => Assert.InRange(date.Month, 8, 10));
        Assert.Empty(Cell(Day(12, 9)).DensityColors);
    }

    [AvaloniaFact]
    public void KeyboardMovesAcrossLeapDayAndZoomLevelsWithOneTabStopPerGrid()
    {
        var calendar = new CalendarView { Language = "en-US" };
        calendar.SetDisplayDate(Day(29));
        Show(calendar);
        Cell(Day(29)).Focus();
        Press(PhysicalKey.ArrowRight);
        Assert.True(Cell(Day(1, 3)).IsFocused);
        Press(PhysicalKey.End);
        Assert.True(Cell(Day(31, 3)).IsFocused);
        Press(PhysicalKey.PageUp);
        Assert.True(Cell(Day(29)).IsFocused);
        Press(PhysicalKey.Space);
        Assert.Equal(Day(29), calendar.SelectedDate);
        Press(PhysicalKey.ArrowUp, RawInputModifiers.Control);
        Assert.Equal(CalendarViewDisplayMode.Year, calendar.DisplayMode);
        var year = calendar.GetVisualDescendants().OfType<UniformGrid>().Single(g => g.Name == "PART_YearGrid");
        Assert.Equal(16, year.Children.Count);
        Assert.Single(year.Children, c => c.IsTabStop);
        Press(PhysicalKey.ArrowUp, RawInputModifiers.Control);
        Assert.Equal(CalendarViewDisplayMode.Decade, calendar.DisplayMode);
        Press(PhysicalKey.ArrowDown, RawInputModifiers.Control);
        Assert.Equal(CalendarViewDisplayMode.Year, calendar.DisplayMode);
        Press(PhysicalKey.Enter);
        Assert.Equal(CalendarViewDisplayMode.Month, calendar.DisplayMode);
        calendar.SetYearDecadeDisplayDimensions(3, 4);
        calendar.DisplayMode = CalendarViewDisplayMode.Year;
        Layout();
        Assert.Equal(12, year.Children.Count);
        Assert.Equal(3, year.Columns);
        Assert.Equal(4, year.Rows);
    }

    [AvaloniaTheory]
    [InlineData("HebrewCalendar", "he-IL")]
    [InlineData("JulianCalendar", "en-US")]
    [InlineData("UmAlQuraCalendar", "ar-SA")]
    [InlineData("JapaneseCalendar", "ja-JP")]
    [InlineData("PersianCalendar", "fa-IR")]
    [InlineData("GregorianCalendar", "fr-FR")]
    public void BoundariesAndEraChangesDoNotConstructInvalidDates(string identifier, string language)
    {
        var calendar = new CalendarView
        {
            Language = language, MinDate = DateTimeOffset.MinValue, MaxDate = DateTimeOffset.MaxValue,
            CalendarIdentifier = identifier
        };
        Show(calendar);
        foreach (var date in new[] { DateTimeOffset.MinValue, Day(30, 4, 2019), DateTimeOffset.MaxValue })
        {
            calendar.SetDisplayDate(date);
            Layout();
            var clamped = Math.Clamp(date.Date.Ticks, calendar.Calendar.MinSupportedDateTime.Date.Ticks,
                calendar.Calendar.MaxSupportedDateTime.Date.Ticks);
            Assert.True(Cell(new DateTimeOffset(clamped, TimeSpan.Zero)).Prepared);
            if (date == DateTimeOffset.MinValue) Assert.False(calendar.TemplateSettings.HasMoreContentBefore);
            if (date == DateTimeOffset.MaxValue) Assert.False(calendar.TemplateSettings.HasMoreContentAfter);
            calendar.DisplayMode = CalendarViewDisplayMode.Year;
            calendar.DisplayMode = CalendarViewDisplayMode.Decade;
            calendar.DisplayMode = CalendarViewDisplayMode.Month;
            Layout();
        }
    }

    [AvaloniaFact]
    public void CalendarChangeKeepsDisplayAnchorAndFormatsWeekdays()
    {
        var calendar = new CalendarView { Language = "en-US", DayOfWeekFormat = "{dayofweek.abbreviated(1)}",
            FirstDayOfWeek = DayOfWeek.Monday, NumberOfWeeksInView = 2 };
        calendar.SetDisplayDate(Day(29));
        Show(calendar);
        Assert.Equal("M", calendar.TemplateSettings.WeekDay1);
        Assert.Equal("February 2024", calendar.TemplateSettings.HeaderText);
        Assert.True(Cell(Day(29)).IsTabStop);
        calendar.CalendarIdentifier = "JulianCalendar";
        Layout();
        Assert.Equal("16", Cell(Day(29)).Content);
        calendar.Language = "fr-FR";
        Assert.Equal("L", calendar.TemplateSettings.WeekDay1.ToUpperInvariant());
    }

    [AvaloniaFact]
    public void CalendarPickerSynchronizesBeforeAttachmentAndReopensAfterEscape()
    {
        var picker = new Controls.CalendarDatePicker
        {
            Language = "en-US", DateFormat = "{day.integer(2)} {month.abbreviated} {year.full}",
            Date = Day(1), IsCalendarOpen = true, FirstDayOfWeek = DayOfWeek.Monday
        };
        var changes = new List<CalendarDatePickerDateChangedEventArgs>();
        var opened = 0;
        var closed = 0;
        picker.DateChanged += (_, args) => changes.Add(args);
        picker.Opened += (_, _) => opened++;
        picker.Closed += (_, _) => closed++;
        picker.CalendarViewDayItemChanging += (_, e) =>
        {
            if (!e.InRecycleQueue) e.Item.IsBlackout = e.Item.Date.Date == Day(2).Date;
        };
        Assert.Equal(picker.Date, picker.SelectedDate);
        Show(picker);
        var popup = picker.GetVisualDescendants().OfType<Popup>().Single(p => p.Name == "PART_Popup");
        Assert.True(popup.IsOpen);
        var calendar = popup.Child!.GetVisualDescendants().OfType<CalendarView>().Single();
        calendar.ApplyTemplate();
        calendar.UpdateLayout();
        Assert.Equal("Mo", calendar.TemplateSettings.WeekDay1);
        var label = picker.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PART_DateText");
        Assert.Equal("01 Feb 2024", label.Text);
        calendar.SelectDate(Day(2));
        Assert.True(popup.IsOpen);
        Assert.Empty(changes);
        calendar.RaiseEvent(new KeyEventArgs { Key = Key.Escape, RoutedEvent = InputElement.KeyDownEvent });
        Layout();
        Assert.False(popup.IsOpen);
        Assert.False(picker.IsCalendarOpen);
        Click(picker.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_Button"));
        Assert.True(popup.IsOpen);
        calendar.SelectDate(Day(29));
        Layout();
        Assert.Equal(Day(29), picker.Date);
        Assert.Equal("29 Feb 2024", label.Text);
        Assert.Equal(Day(1), Assert.Single(changes).OldDate);
        Assert.Equal(2, opened);
        Assert.Equal(2, closed);
        picker.IsCalendarOpen = true;
        _window.Content = null;
        Layout();
        Assert.False(picker.IsCalendarOpen);
    }

    private sealed class TestFlyout : DatePickerFlyout
    {
        public DatePickerFlyoutPresenter Editor => Popup.Child!.GetVisualDescendants().OfType<DatePickerFlyoutPresenter>().Single();
        public PickerColumn Column(string name) => Editor.GetVisualDescendants().OfType<PickerColumn>()
            .Single(column => column.Name == $"PART_{name}Column");
    }

    [AvaloniaFact]
    public async Task DateWheelClampsLeapDayOnYearChangeAndCommitsExactlyOnce()
    {
        var button = new Button { Content = "Pick" };
        Show(button);
        var flyout = new TestFlyout
        {
            Language = "en-US", Date = Day(29), MinYear = Day(3, 5, 2023), MaxYear = Day(1, 1, 2025),
            DayFormat = "{day.integer(2)} ({dayofweek.abbreviated})"
        };
        var result = flyout.ShowAtAsync(button);
        Layout();
        flyout.Editor.ApplyTemplate();
        var year = flyout.Column("Year");
        Assert.Equal(3, year.Items!.Count);
        Assert.Equal("29 (Thu)", flyout.Column("Day").Items![28]);
        year.Scroll(1);
        Assert.Equal(Day(28, 2, 2025), flyout.Editor.Date);
        Assert.Equal(28, flyout.Column("Day").Items!.Count);
        Assert.Equal(Day(29), flyout.Date);
        flyout.Hide();
        Assert.Null(await result);
        Assert.Equal(Day(29), flyout.Date);
        var next = flyout.ShowAtAsync(button);
        Layout();
        flyout.Column("Month").SetSelection(3, false);
        Assert.Equal(30, flyout.Column("Day").Items!.Count);
        flyout.Confirm();
        Assert.Equal(Day(29, 4), await next);
    }

    [AvaloniaFact]
    public void HebrewYearCanShowThirteenMonthsAndLanguageSwitchChangesFieldOrder()
    {
        var picker = new Controls.DatePicker { Language = "en-US", Date = Day(29) };
        Show(picker);
        TextBlock[] Fields() => picker.GetVisualDescendants().OfType<TextBlock>()
            .Where(text => text.Name is "PART_YearText" or "PART_DayText" or "PART_MonthText").ToArray();
        Assert.Equal(new[] { "February", "29", "2024" }, Fields().Select(t => t.Text));
        picker.Language = "zh-CN";
        Layout();
        Assert.Equal(new[] { "2024年", "2月", "29日" }, Fields().Select(t => t.Text));
        picker.YearVisible = false;
        picker.Orientation = global::Avalonia.Layout.Orientation.Vertical;
        Layout();
        Assert.Equal(2, Fields().Length);
        var flyout = new TestFlyout { Date = Day(29), CalendarIdentifier = "HebrewCalendar", Language = "he-IL" };
        flyout.ShowAt(picker);
        Layout();
        var months = flyout.Column("Month");
        Assert.Equal(13, months.Items!.Count);
        flyout.Column("Year").Scroll(1);
        Assert.Equal(12, months.Items!.Count);
        flyout.Hide();
    }

    [AvaloniaFact]
    public void TimePickerOrdersPeriodByLanguageAndIncludesLastUnevenIncrement()
    {
        var time = new Controls.TimePicker
        {
            Language = "zh-CN", Time = new TimeSpan(14, 56, 0), MinuteIncrement = 7, ClockIdentifier = "12HourClock"
        };
        Show(time);
        var period = time.GetVisualDescendants().OfType<TextBlock>().Single(b => b.Name == "PART_PeriodText");
        Assert.Equal("下午", period.Text);
        Assert.Equal(0, Grid.GetColumn((Control)period.Parent!));
        time.Language = "en-US";
        Assert.Equal("PM", period.Text);
        Assert.Equal(6, Grid.GetColumn((Control)period.Parent!));
        var button = time.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_FlyoutButton");
        Click(button);
        var editor = _window.GetVisualDescendants().OfType<TimePickerFlyoutContent>().Single();
        Assert.Equal("56", editor.MinuteColumn!.Items![^1]);
        Assert.Equal(8, editor.MinuteColumn.SelectedIndex);
        int changes = 0;
        time.TimeChanged += (_, _) => changes++;
        editor.MinuteColumn.Scroll(-1);
        var accept = editor.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_AcceptButton");
        accept.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(new TimeSpan(14, 49, 0), time.Time);
        Assert.Equal(1, changes);
    }
}
