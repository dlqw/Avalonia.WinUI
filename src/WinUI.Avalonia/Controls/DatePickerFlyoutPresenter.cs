using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;

namespace WinUI.Avalonia.Controls;

/// <summary>Calendar-aware looping fields. Editing takes place on the presenter until confirmation.</summary>
public class DatePickerFlyoutPresenter : global::Avalonia.Controls.DatePickerPresenter
{
    public static readonly StyledProperty<bool> IsDefaultShadowEnabledProperty =
        AvaloniaProperty.Register<DatePickerFlyoutPresenter, bool>(nameof(IsDefaultShadowEnabled), true);
    public static readonly StyledProperty<string> CalendarIdentifierProperty =
        CalendarView.CalendarIdentifierProperty.AddOwner<DatePickerFlyoutPresenter>();
    public static readonly StyledProperty<string?> LanguageProperty =
        CalendarView.LanguageProperty.AddOwner<DatePickerFlyoutPresenter>();

    public bool IsDefaultShadowEnabled { get => GetValue(IsDefaultShadowEnabledProperty); set => SetValue(IsDefaultShadowEnabledProperty, value); }
    public string CalendarIdentifier { get => GetValue(CalendarIdentifierProperty); set => SetValue(CalendarIdentifierProperty, value); }
    public string? Language { get => GetValue(LanguageProperty); set => SetValue(LanguageProperty, value); }

    private Grid? _grid;
    private DatePickerFields? _fields;
    private readonly Dictionary<DateField, PickerColumn> _columns = new();
    private readonly Dictionary<DateField, List<DateTime>> _values = new();
    private bool _changing;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        _grid = e.NameScope.Find<Grid>("PART_DateColumns");
        // A consumer-supplied Avalonia template still uses Avalonia's required DateTimePickerPanel parts.
        if (_grid == null) { base.OnApplyTemplate(e); return; }
        if (e.NameScope.Find<Button>("PART_AcceptButton") is { } accept)
            accept.Click += (_, _) => OnConfirmed();
        if (e.NameScope.Find<Button>("PART_DismissButton") is { } dismiss)
            dismiss.Click += (_, _) => OnDismiss();
        BuildColumns();
        Dispatcher.UIThread.Post(() =>
        {
            if (IsLoaded) _columns.Values.FirstOrDefault()?.Focus();
        }, DispatcherPriority.Loaded);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (_grid == null) { base.OnKeyDown(e); return; }
        if (e.Handled) return;
        if (e.Key == Key.Enter) OnConfirmed();
        else if (e.Key == Key.Escape) OnDismiss();
        else if (e.Key is Key.Left or Key.Right)
        {
            var columns = _columns.Values.ToArray();
            int index = Array.FindIndex(columns, item => item.IsFocused);
            int next = index + (e.Key == Key.Left ? -1 : 1);
            if (next < 0 || next >= columns.Length) return;
            columns[next].Focus(NavigationMethod.Directional);
        }
        else return;
        e.Handled = true;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var property = change.Property;
        if (property == IsDefaultShadowEnabledProperty) PseudoClasses.Set(":no-shadow", !IsDefaultShadowEnabled);
        if (_grid == null || _changing) return;
        if (property == DateProperty) Fill();
        else if (property == DayVisibleProperty || property == MonthVisibleProperty || property == YearVisibleProperty ||
                 property == DayFormatProperty || property == MonthFormatProperty || property == YearFormatProperty ||
                 property == CalendarIdentifierProperty || property == LanguageProperty ||
                 property == MinYearProperty || property == MaxYearProperty) BuildColumns();
    }

    private void BuildColumns()
    {
        _columns.Clear();
        _values.Clear();
        _fields = new DatePickerFields(CalendarIdentifier, Language)
        {
            DayFormat = DayFormat, MonthFormat = MonthFormat, YearFormat = YearFormat
        };
        _fields.Arrange(_grid!, DayVisible, MonthVisible, YearVisible, Orientation.Horizontal, BuildColumn);
        Fill();
    }

    private Control BuildColumn(DateField field)
    {
        var column = new PickerColumn { Name = $"PART_{field}Column", Height = 360, ShouldLoop = field != DateField.Year };
        _columns.Add(field, column);
        _values.Add(field, new());
        AutomationProperties.SetName(column, _fields!.Text(field, null));
        column.SelectionChanged += (_, args) => ChangeField(field, args.SelectedIndex);
        RepeatButton Arrow(string glyph, VerticalAlignment alignment, int step)
        {
            var button = new RepeatButton { Content = glyph, Classes = { "pickerScroll" }, VerticalAlignment = alignment };
            AutomationProperties.SetName(button, (step < 0 ? "Previous " : "Next ") + field);
            button.Click += (_, _) => column.Scroll(step);
            return button;
        }
        return new Panel { Children = { column, Arrow("\uE70E", VerticalAlignment.Top, -1), Arrow("\uE70D", VerticalAlignment.Bottom, 1) } };
    }

    private void Fill(DateField? preserve = null)
    {
        if (_fields == null || _changing) return;
        var format = _fields.Format;
        var date = format.Clamp(Date.Date);
        var first = format.Clamp(MinYear.Date);
        var last = format.Clamp(MaxYear.Date);
        _changing = true;
        try
        {
            foreach (var (field, column) in _columns)
            {
                if (preserve == field) continue;
                var values = _values[field];
                if (field == DateField.Year && values.Count > 0)
                {
                    column.SetSelection(values.IndexOf(format.YearStart(date)), false);
                    continue;
                }
                var annual = field == DateField.Year;
                var cursor = field switch
                {
                    DateField.Day => format.MonthStart(date),
                    DateField.Month => format.YearStart(date),
                    _ => format.YearStart(first)
                };
                var selected = field == DateField.Year ? format.YearStart(date) :
                    field == DateField.Month ? format.MonthStart(date) : date;
                var end = annual ? last : field == DateField.Month
                    ? format.Shift(cursor, 1, true)?.AddDays(-1) ?? format.Maximum
                    : format.Shift(cursor, 1)?.AddDays(-1) ?? format.Maximum;
                values.Clear();
                while (cursor <= end && cursor <= last)
                {
                    values.Add(cursor);
                    if (cursor == format.Maximum) break;
                    DateTime? next = field == DateField.Day ? cursor.AddDays(1) : format.Shift(cursor, 1, annual);
                    if (next == null || next.Value <= cursor) break;
                    cursor = annual ? format.YearStart(next.Value) :
                        field == DateField.Month ? format.MonthStart(next.Value) : next.Value;
                }
                column.Items = values.Select(item => _fields.Text(field, item)).ToArray();
                column.SetSelection(Math.Max(0, values.IndexOf(selected)), false);
            }
        }
        finally { _changing = false; }
    }

    private void ChangeField(DateField field, int index)
    {
        if (_changing || _fields == null || !_values.TryGetValue(field, out var values) ||
            index < 0 || index >= values.Count) return;
        var format = _fields.Format;
        var previous = format.Clamp(Date.Date);
        var target = values[index];
        if (field == DateField.Year)
        {
            int month = format.Calendar.GetMonth(previous);
            var year = format.YearStart(target);
            for (int i = 1; i < month; i++)
            {
                if (format.Shift(target, 1) is not { } next || format.YearStart(next) != year) break;
                target = next;
            }
        }
        if (field != DateField.Day)
        {
            var end = format.Shift(target, 1)?.AddDays(-1) ?? format.Maximum;
            int desired = format.Calendar.GetDayOfMonth(previous) - 1;
            target = target.AddDays(Math.Min(desired, (end - target).Days));
        }
        _changing = true;
        try { SetCurrentValue(DateProperty, CalendarFormatting.WithOffset(target, Date.Offset)); }
        finally { _changing = false; }
        if (field != DateField.Day) Fill(field);
    }
}
