using System.Globalization;
using System.Text.RegularExpressions;
using Calendar = System.Globalization.Calendar;

namespace WinUI.Avalonia.Controls;

/// <summary>Shared calendar arithmetic and formatting for day cells and picker fields.</summary>
internal sealed partial class CalendarFormatting
{
    public Calendar Calendar { get; }
    public CultureInfo Culture { get; }
    public CultureInfo CalendarCulture { get; }
    public DateTime Minimum => Calendar.MinSupportedDateTime.Date;
    public DateTime Maximum => Calendar.MaxSupportedDateTime.Date;

    public CalendarFormatting(string? identifier, string? language)
    {
        try { Culture = string.IsNullOrWhiteSpace(language) ? CultureInfo.CurrentCulture : CultureInfo.GetCultureInfo(language); }
        catch (CultureNotFoundException) { Culture = CultureInfo.CurrentCulture; }
        Calendar = identifier switch
        {
            "HebrewCalendar" => new HebrewCalendar(),
            "HijriCalendar" => new HijriCalendar(),
            "JapaneseCalendar" => new JapaneseCalendar(),
            "JulianCalendar" => new JulianCalendar(),
            "KoreanCalendar" => new KoreanCalendar(),
            "TaiwanCalendar" => new TaiwanCalendar(),
            "ThaiBuddhistCalendar" or "ThaiCalendar" => new ThaiBuddhistCalendar(),
            "UmAlQuraCalendar" => new UmAlQuraCalendar(),
            "PersianCalendar" => new PersianCalendar(),
            _ => new GregorianCalendar()
        };
        var culture = (CultureInfo)Culture.Clone();
        if (!culture.OptionalCalendars.Any(c => c.GetType() == Calendar.GetType()))
        {
            culture = new CultureInfo(Calendar switch
            {
                HebrewCalendar => "he-IL", HijriCalendar or UmAlQuraCalendar => "ar-SA",
                JapaneseCalendar => "ja-JP", PersianCalendar => "fa-IR",
                ThaiBuddhistCalendar => "th-TH", TaiwanCalendar => "zh-TW", KoreanCalendar => "ko-KR",
                _ => Culture.Name
            });
        }
        if (culture.OptionalCalendars.Any(c => c.GetType() == Calendar.GetType()))
            culture.DateTimeFormat.Calendar = Calendar;
        CalendarCulture = culture;
    }

    public DateTime Clamp(DateTime date) => date < Minimum ? Minimum : date > Maximum ? Maximum : date.Date;

    public static DateTimeOffset WithOffset(DateTime date, TimeSpan offset)
    {
        var ticks = date.Date.Ticks - offset.Ticks;
        return new DateTimeOffset(DateTime.SpecifyKind(date.Date, DateTimeKind.Unspecified),
            ticks < 0 || ticks > DateTime.MaxValue.Ticks ? TimeSpan.Zero : offset);
    }

    // Subtraction stays in the source era, including months that span a Japanese era boundary.
    public DateTime MonthStart(DateTime date) => Start(date, Calendar.GetDayOfMonth(date));
    public DateTime YearStart(DateTime date) => Start(date, Calendar.GetDayOfYear(date));

    private DateTime Start(DateTime date, int ordinal) =>
        new(Math.Max(Minimum.Ticks, date.Date.Ticks - (ordinal - 1L) * TimeSpan.TicksPerDay));

    public DateTime? Shift(DateTime date, int amount, bool years = false)
    {
        try { return (years ? Calendar.AddYears(date, amount) : Calendar.AddMonths(date, amount)).Date; }
        catch (ArgumentException) { return null; }
    }

    public string Weekday(DayOfWeek day, string? format)
    {
        var names = Culture.DateTimeFormat;
        if (string.IsNullOrEmpty(format))
        {
            var shortName = names.GetShortestDayName(day);
            if (Culture.TwoLetterISOLanguageName != "en") return shortName;
            format = "{dayofweek.abbreviated(2)}";
        }
        return Format(new DateTime(2000, 1, 2).AddDays((int)day), format);
    }

    public string YearLabel(DateTime date)
    {
        var year = Calendar.GetYear(date).ToString(Culture);
        return Calendar is JapaneseCalendar or TaiwanCalendar
            ? CalendarCulture.DateTimeFormat.GetEraName(Calendar.GetEra(date)) + " " + year
            : year;
    }

    public string MonthLabel(DateTime date, bool full)
    {
        var month = Calendar.GetMonth(date);
        if (Calendar is JulianCalendar)
            return full ? Culture.DateTimeFormat.GetMonthName(month) : Culture.DateTimeFormat.GetAbbreviatedMonthName(month);
        return date.ToString(full ? "MMMM" : "MMM", CalendarCulture);
    }

    public string MonthHeader(DateTime date) => Calendar switch
    {
        JulianCalendar => $"{MonthLabel(date, true)} {YearLabel(date)}",
        JapaneseCalendar or TaiwanCalendar => $"{YearLabel(date)} {MonthLabel(date, true)}",
        _ => date.ToString("Y", CalendarCulture)
    };

    [GeneratedRegex(@"\{(?<name>dayofweek|day|month|year|era)(?:\.(?<kind>full|integer|abbreviated|solo\.full|solo\.abbreviated))?(?:\((?<digits>\d{1,2})\))?\}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Template();

    public string Format(DateTime value, string? format)
    {
        var date = Clamp(value);
        if (format?.StartsWith("{}", StringComparison.Ordinal) == true) format = format[2..];
        format = format switch
        {
            null or "" or "shortdate" => Culture.DateTimeFormat.ShortDatePattern,
            "longdate" => Culture.DateTimeFormat.LongDatePattern,
            "day" => "{day.integer}", "month" => "{month.full}", "month.numeric" => "{month.integer}",
            "year" => "{year.full}", "dayofweek" => "{dayofweek.full}",
            "year month" or "month year" => Culture.DateTimeFormat.YearMonthPattern,
            "day month year" or "month day year" or "year month day" => Culture.DateTimeFormat.LongDatePattern,
            _ => format
        };
        if (format.Contains('{')) return Template().Replace(format, m => FormatToken(date, m));
        if (Calendar is not JulianCalendar)
        {
            try { return date.ToString(format, CalendarCulture); }
            catch (FormatException) { return date.ToString("d", CalendarCulture); }
        }
        // JulianCalendar cannot be assigned to DateTimeFormatInfo on .NET.
        if (format == "d" || format == "D")
            format = format == "d" ? Culture.DateTimeFormat.ShortDatePattern : Culture.DateTimeFormat.LongDatePattern;
        return Regex.Replace(format, @"'[^']*'|y+|M+|d+|/", m => m.Value[0] switch
        {
            '\'' => m.Value.Trim('\''), '/' => Culture.DateTimeFormat.DateSeparator,
            'M' when m.Length >= 3 => MonthLabel(date, m.Length >= 4),
            'd' when m.Length >= 3 => m.Length == 3 ? Culture.DateTimeFormat.GetAbbreviatedDayName(date.DayOfWeek) :
                Culture.DateTimeFormat.GetDayName(date.DayOfWeek),
            'd' => Calendar.GetDayOfMonth(date).ToString($"D{m.Length}"),
            'M' => Calendar.GetMonth(date).ToString($"D{m.Length}"),
            _ => (m.Length == 2 ? Calendar.GetYear(date) % 100 : Calendar.GetYear(date)).ToString($"D{m.Length}")
        });
    }

    private string FormatToken(DateTime date, Match token)
    {
        string name = token.Groups["name"].Value.ToLowerInvariant();
        string kind = token.Groups["kind"].Value.ToLowerInvariant();
        bool shortForm = kind.EndsWith("abbreviated", StringComparison.Ordinal);
        int.TryParse(token.Groups["digits"].Value, out int digits);
        string Numeric(int number) => number.ToString($"D{Math.Clamp(digits, 1, 10)}", Culture);
        string label;
        switch (name)
        {
            case "day": return Numeric(Calendar.GetDayOfMonth(date));
            case "month" when kind == "integer": return Numeric(Calendar.GetMonth(date));
            case "month": label = MonthLabel(date, !shortForm); break;
            case "dayofweek":
                label = shortForm ? Culture.DateTimeFormat.GetAbbreviatedDayName(date.DayOfWeek)
                    : Culture.DateTimeFormat.GetDayName(date.DayOfWeek);
                break;
            case "year":
                var year = Calendar.GetYear(date);
                if (!shortForm) return Numeric(year);
                digits = digits == 0 ? 2 : Math.Min(digits, 9);
                return Numeric(year % (int)Math.Pow(10, digits));
            default: label = shortForm ? CalendarCulture.DateTimeFormat.GetAbbreviatedEraName(Calendar.GetEra(date))
                : CalendarCulture.DateTimeFormat.GetEraName(Calendar.GetEra(date)); break;
        }
        if (digits <= 0) return label;
        var elements = new StringInfo(label);
        return elements.LengthInTextElements > digits ? elements.SubstringByTextElements(0, digits) : label;
    }
}
