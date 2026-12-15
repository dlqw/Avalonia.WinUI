using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.WindowsTests;

internal static class CalendarChecks
{
    public static void Run()
    {
        var target = new DateTimeOffset(2025, 2, 16, 12, 0, 0, TimeSpan.Zero);
        var calendar = new W.CalendarView { Language = "en-US", SelectionMode = W.CalendarViewSelectionMode.Multiple };
        calendar.SelectedDates.Add(target);
        calendar.SelectedDates.Add(target.AddDays(1));
        calendar.SetDisplayDate(target);
        var year = new W.CalendarView { Language = "en-US", DisplayMode = W.CalendarViewDisplayMode.Year };
        year.SetDisplayDate(target);
        var date = new W.DatePicker { Language = "zh-CN", SelectedDate = target };
        var picker = new W.CalendarDatePicker { Language = "zh-CN", Date = target };
        var time = new W.TimePicker { Language = "zh-CN", SelectedTime = TimeSpan.FromMinutes(850), ClockIdentifier = "12HourClock" };
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 20, Children = { calendar, year } };
        var panel = new StackPanel { Margin = new Thickness(20), Spacing = 8, Children = { row, picker, date, time } };
        var window = new Window { Width = 720, Height = 600, Content = panel, Opacity = 0,
            ShowInTaskbar = false, ShowActivated = false };
        window.Show();
        Program.ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            // 125% reference values were captured with the native Windows App SDK 2.7.2 controls.
            var onePixel = 1 / window.RenderScaling + 0.001;
            bool nativeScale = Math.Abs(window.RenderScaling - 1.25) < 0.01;
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                window.UpdateLayout();
                var days = calendar.GetVisualDescendants().OfType<W.CalendarViewDayItem>().ToArray();
                Program.Check(days.Length == 42 && days[0].Date.Date == new DateTime(2025, 1, 26) &&
                    days[^1].Date.Date == new DateTime(2025, 3, 8), $"{theme} February 2025 spans the expected six weeks");
                Program.Check(year.GetVisualDescendants().OfType<W.CalendarViewLargeItem>().Count() == 16,
                    $"{theme} year grid includes the first four months of 2026");
                if (!nativeScale) continue;
                void Size(Control control, double width, double height)
                {
                    var size = control.Bounds.Size;
                    Program.Check(Math.Abs(size.Width - width) <= onePixel && Math.Abs(size.Height - height) <= onePixel,
                        $"{theme} {control.GetType().Name} at 125% measures {size}, native {width} x {height}");
                }
                Size(calendar, 302.4, 354.4);
                Size(year, 302.4, 354.4);
                Size(picker, 108, 32);
                Size(date, 296, 29.6);
                Size(time, 242.4, 29.6);
                foreach (var (day, index) in days.Select((day, index) => (day, index)))
                {
                    var position = day.TranslatePoint(default, calendar)!.Value;
                    var bounds = new Rect(position, day.Bounds.Size);
                    var expected = new Rect(4 + index % 7 * 42.4, 97.6 + index / 7 * 42.4, 40, 40);
                    Program.Check(Math.Abs(bounds.X - expected.X) <= onePixel && Math.Abs(bounds.Y - expected.Y) <= onePixel &&
                        Math.Abs(bounds.Width - expected.Width) <= onePixel && Math.Abs(bounds.Height - expected.Height) <= onePixel,
                        $"{theme} {day.Date:yyyy-MM-dd} at {bounds}, native {expected}");
                }
            }
        }
        finally { window.Close(); }
    }
}
