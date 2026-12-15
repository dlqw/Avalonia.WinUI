using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;

namespace WinUI.Avalonia.Controls;

internal enum DateField { Day, Month, Year }

internal sealed class DatePickerFields
{
    public CalendarFormatting Format { get; }
    public string? DayFormat { get; init; }
    public string? MonthFormat { get; init; }
    public string? YearFormat { get; init; }

    public DatePickerFields(string identifier, string? language) => Format = new(identifier, language);

    public IEnumerable<DateField> Order(bool day, bool month, bool year)
    {
        var pattern = Regex.Replace(Format.Culture.DateTimeFormat.ShortDatePattern, "'[^']*'", "");
        var order = new[] { (DateField.Day, 'd', day), (DateField.Month, 'M', month), (DateField.Year, 'y', year) };
        return order.Where(part => part.Item3).OrderBy(part => pattern.IndexOf(part.Item2)).Select(part => part.Item1);
    }

    public string Text(DateField field, DateTime? value)
    {
        var locale = Format.Culture.TwoLetterISOLanguageName;
        bool eastern = locale is "zh" or "ja" or "ko";
        var label = field switch
        {
            DateField.Day => locale switch { "zh" or "ja" => "日", "ko" => "일", "fr" => "Jour", "de" => "Tag", "es" => "Día", _ => "Day" },
            DateField.Month => locale switch { "zh" or "ja" => "月", "ko" => "월", "fr" => "Mois", "de" => "Monat", "es" => "Mes", _ => "Month" },
            _ => locale switch { "zh" or "ja" => "年", "ko" => "년", "fr" => "Année", "de" => "Jahr", "es" => "Año", _ => "Year" },
        };
        if (value is not { } date) return label;
        var pattern = field switch
        {
            DateField.Day => DayFormat,
            DateField.Month => MonthFormat,
            _ => YearFormat
        };
        bool useLocale = eastern && (Format.Calendar is GregorianCalendar or JapaneseCalendar or TaiwanCalendar);
        if (field == DateField.Year && pattern is null or "" or "year" or "{year.full}")
            return Format.YearLabel(date) + (useLocale ? label : "");
        if (field == DateField.Month && pattern is null or "" or "month" or "{month.full}")
            return useLocale ? Format.Calendar.GetMonth(date) + label : Format.MonthLabel(date, true);
        if (field == DateField.Day && pattern is null or "" or "day" or "{day.integer}")
            return Format.Calendar.GetDayOfMonth(date).ToString(Format.Culture) + (useLocale ? label : "");
        return Format.Format(date, pattern);
    }

    public void Arrange(Grid grid, bool day, bool month, bool year, Orientation orientation, Func<DateField, Control> build)
    {
        grid.Children.Clear();
        grid.ColumnDefinitions.Clear();
        grid.RowDefinitions.Clear();
        var horizontal = orientation == Orientation.Horizontal;
        void Add(Control control, GridLength length)
        {
            if (horizontal)
            {
                Grid.SetColumn(control, grid.ColumnDefinitions.Count);
                grid.ColumnDefinitions.Add(new ColumnDefinition(length));
            }
            else
            {
                Grid.SetRow(control, grid.RowDefinitions.Count);
                grid.RowDefinitions.Add(new RowDefinition(length));
            }
            grid.Children.Add(control);
        }
        foreach (var field in Order(day, month, year))
        {
            if (grid.Children.Count != 0)
            {
                var separator = new Border();
                separator.Bind(Border.BackgroundProperty, new DynamicResourceExtension("ControlStrokeColorDefaultBrush"));
                Add(separator, new GridLength(1));
            }
            var weight = field == DateField.Month ? 1.7 : field == DateField.Day &&
                (DayFormat?.Contains("dayofweek", StringComparison.OrdinalIgnoreCase) == true ||
                    DayFormat?.Contains("ddd", StringComparison.Ordinal) == true) ? 1.5 : 1;
            Add(build(field), horizontal ? new GridLength(weight, GridUnitType.Star) : new GridLength(30));
        }
    }

    public (DateTimeOffset First, DateTimeOffset Last) Bounds(DateTimeOffset minimum, DateTimeOffset maximum)
    {
        var first = Format.YearStart(Format.Clamp(minimum.Date));
        var last = Format.YearStart(Format.Clamp(maximum.Date));
        var nextYear = Format.Shift(last, 1, true);
        var end = nextYear == null ? Format.Maximum : Format.YearStart(nextYear.Value).AddDays(-1);
        if (first > end) throw new ArgumentException("MinYear must not exceed MaxYear.");
        var lastTick = end.Ticks + TimeSpan.TicksPerDay - 1;
        return (new DateTimeOffset(first.Ticks, TimeSpan.Zero), new DateTimeOffset(lastTick, TimeSpan.Zero));
    }
}
