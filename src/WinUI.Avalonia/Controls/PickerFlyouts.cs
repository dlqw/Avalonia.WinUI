using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Metadata;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

public abstract class PickerFlyoutBase : PopupFlyoutBase
{
    public static readonly AttachedProperty<string?> TitleProperty =
        AvaloniaProperty.RegisterAttached<PickerFlyoutBase, AvaloniaObject, string?>("Title");

    public static string? GetTitle(AvaloniaObject element) => element.GetValue(TitleProperty);
    public static void SetTitle(AvaloniaObject element, string? value) => element.SetValue(TitleProperty, value);

    private TaskCompletionSource<object?>? _pending;
    private bool _accept;
    private readonly StackPanel _host = new() { Spacing = 8 };

    protected override Control CreatePresenter()
    {
        _host.AddHandler(InputElement.KeyDownEvent, (_, args) =>
        {
            if (args.Key != Key.Escape) return;
            args.Handled = true;
            Hide();
        }, global::Avalonia.Interactivity.RoutingStrategies.Tunnel);
        return _host;
    }

    protected Task<object?> ShowPickerAsync(Control target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (IsOpen && Target == target)
            return (_pending ??= NewCompletion()).Task;
        if (IsOpen) HideCore(false);

        var completion = _pending = NewCompletion();
        try
        {
            if (!ShowAtCore(target))
            {
                _pending = null;
                completion.TrySetResult(null);
            }
            return completion.Task;
        }
        catch
        {
            _pending = null;
            throw;
        }
    }

    private static TaskCompletionSource<object?> NewCompletion() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    protected override void OnOpening(CancelEventArgs args)
    {
        base.OnOpening(args);
        if (args.Cancel) return;
        _host.Children.Clear();
        var editor = CreateEditor();
        var title = GetTitle(this) ?? (Target is null ? null : GetTitle(Target));
        if (!string.IsNullOrWhiteSpace(title))
        {
            AutomationProperties.SetName(editor, title);
            var label = new AvTextBlock { Text = title, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
            if (editor is FlyoutPresenter { Content: StackPanel content })
                content.Children.Insert(0, label);
            else
                _host.Children.Add(new FlyoutPresenter { Content = label, Padding = new Thickness(12, 8) });
        }
        _host.Children.Add(editor);
    }

    protected abstract Control CreateEditor();
    protected abstract object? Commit();

    public void Confirm()
    {
        if (!IsOpen || _accept) return;
        _accept = true;
        try { Hide(); }
        finally { _accept = false; }
    }

    protected override void OnClosed()
    {
        var completion = _pending;
        _pending = null;
        var accepted = _accept;
        _accept = false;
        try
        {
            var result = accepted ? Commit() : null;
            completion?.TrySetResult(result);
        }
        catch (Exception error)
        {
            completion?.TrySetException(error);
            throw;
        }
        finally
        {
            _host.Children.Clear();
            base.OnClosed();
        }
    }

    protected Control AddActions(FlyoutPresenter presenter, Control editor, bool visible)
    {
        var panel = new StackPanel { Spacing = 12, MinWidth = 208, Children = { editor } };
        presenter.Content = panel;
        if (visible)
        {
            var buttons = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 8 };
            var ok = ActionButton("Accept", "\uE73E");
            var cancel = ActionButton("Cancel", "\uE711");
            Grid.SetColumn(cancel, 1);
            ok.Click += (_, _) => Confirm();
            cancel.Click += (_, _) => Hide();
            buttons.Children.Add(ok);
            buttons.Children.Add(cancel);
            panel.Children.Add(buttons);
        }
        return presenter;
    }

    private static Button ActionButton(string name, string glyph)
    {
        var button = new Button
        {
            Name = "PART_" + name + "Button",
            Content = new FontIcon { Glyph = glyph, FontSize = 16 },
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            Height = 36,
            Classes = { "subtle" }
        };
        AutomationProperties.SetName(button, name);
        return button;
    }
}

public sealed class PickerConfirmedEventArgs : EventArgs { }

public class PickerFlyout : PickerFlyoutBase
{
    public static readonly StyledProperty<Control?> ContentProperty =
        AvaloniaProperty.Register<PickerFlyout, Control?>(nameof(Content));
    public static readonly StyledProperty<bool> ConfirmationButtonsVisibleProperty =
        AvaloniaProperty.Register<PickerFlyout, bool>(nameof(ConfirmationButtonsVisible), true);

    public event EventHandler<PickerConfirmedEventArgs>? Confirmed;

    [Content]
    public Control? Content { get => GetValue(ContentProperty); set => SetValue(ContentProperty, value); }
    public bool ConfirmationButtonsVisible
    {
        get => GetValue(ConfirmationButtonsVisibleProperty);
        set => SetValue(ConfirmationButtonsVisibleProperty, value);
    }

    private StackPanel? _slot;
    public async Task<bool> ShowAtAsync(Control target) => await ShowPickerAsync(target) is true;

    protected override Control CreateEditor()
    {
        _slot = new StackPanel();
        if (Content != null) _slot.Children.Add(Content);
        return AddActions(new PickerFlyoutPresenter(), _slot, ConfirmationButtonsVisible);
    }

    protected override void OnClosed()
    {
        _slot?.Children.Clear();
        _slot = null;
        base.OnClosed();
    }

    protected override object Commit()
    {
        Confirmed?.Invoke(this, new PickerConfirmedEventArgs());
        return true;
    }
}

public sealed class DatePickedEventArgs(DateTimeOffset oldDate, DateTimeOffset newDate) : EventArgs
{
    public DateTimeOffset OldDate { get; } = oldDate;
    public DateTimeOffset NewDate { get; } = newDate;
}

public class DatePickerFlyout : PickerFlyoutBase
{
    public static readonly StyledProperty<DateTimeOffset> DateProperty =
        AvaloniaProperty.Register<DatePickerFlyout, DateTimeOffset>(nameof(Date), defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<DateTimeOffset> MinYearProperty = DatePicker.MinYearProperty.AddOwner<DatePickerFlyout>();
    public static readonly StyledProperty<DateTimeOffset> MaxYearProperty = DatePicker.MaxYearProperty.AddOwner<DatePickerFlyout>();
    public static readonly StyledProperty<bool> DayVisibleProperty = DatePicker.DayVisibleProperty.AddOwner<DatePickerFlyout>();
    public static readonly StyledProperty<bool> MonthVisibleProperty = DatePicker.MonthVisibleProperty.AddOwner<DatePickerFlyout>();
    public static readonly StyledProperty<bool> YearVisibleProperty = DatePicker.YearVisibleProperty.AddOwner<DatePickerFlyout>();
    public static readonly StyledProperty<string?> DayFormatProperty = DatePicker.DayFormatProperty.AddOwner<DatePickerFlyout>();
    public static readonly StyledProperty<string?> MonthFormatProperty = DatePicker.MonthFormatProperty.AddOwner<DatePickerFlyout>();
    public static readonly StyledProperty<string?> YearFormatProperty = DatePicker.YearFormatProperty.AddOwner<DatePickerFlyout>();

    public static readonly StyledProperty<string> CalendarIdentifierProperty = CalendarView.CalendarIdentifierProperty.AddOwner<DatePickerFlyout>();
    public static readonly StyledProperty<string?> LanguageProperty = CalendarView.LanguageProperty.AddOwner<DatePickerFlyout>();
    public string CalendarIdentifier { get => GetValue(CalendarIdentifierProperty); set => SetValue(CalendarIdentifierProperty, value); }
    public string? Language { get => GetValue(LanguageProperty); set => SetValue(LanguageProperty, value); }
    public DateTimeOffset Date { get => GetValue(DateProperty); set => SetValue(DateProperty, value); }
    public DateTimeOffset MinYear { get => GetValue(MinYearProperty); set => SetValue(MinYearProperty, value); }
    public DateTimeOffset MaxYear { get => GetValue(MaxYearProperty); set => SetValue(MaxYearProperty, value); }
    public bool DayVisible { get => GetValue(DayVisibleProperty); set => SetValue(DayVisibleProperty, value); }
    public bool MonthVisible { get => GetValue(MonthVisibleProperty); set => SetValue(MonthVisibleProperty, value); }
    public bool YearVisible { get => GetValue(YearVisibleProperty); set => SetValue(YearVisibleProperty, value); }
    public string? DayFormat { get => GetValue(DayFormatProperty); set => SetValue(DayFormatProperty, value); }
    public string? MonthFormat { get => GetValue(MonthFormatProperty); set => SetValue(MonthFormatProperty, value); }
    public string? YearFormat { get => GetValue(YearFormatProperty); set => SetValue(YearFormatProperty, value); }
    public event EventHandler<DatePickedEventArgs>? DatePicked;

    private DatePickerFlyoutPresenter? _presenter;
    public DatePickerFlyout() => SetCurrentValue(DateProperty, DateTimeOffset.Now);
    public async Task<DateTimeOffset?> ShowAtAsync(Control target) => (DateTimeOffset?)await ShowPickerAsync(target);

    protected override Control CreateEditor()
    {
        var limits = new DatePickerFields(CalendarIdentifier, Language).Bounds(MinYear, MaxYear);
        var picker = new DatePickerFlyoutPresenter
        {
            Language = Language, CalendarIdentifier = CalendarIdentifier,
            DayVisible = DayVisible, MonthVisible = MonthVisible, YearVisible = YearVisible,
            DayFormat = DayFormat ?? "dd", MonthFormat = MonthFormat ?? "MMMM", YearFormat = YearFormat ?? "yyyy",
            MinWidth = 296
        };
        if (limits.First > picker.MaxYear) picker.MaxYear = limits.Last;
        picker.MinYear = limits.First;
        picker.MaxYear = limits.Last;
        picker.Date = Date;
        picker.Confirmed += (_, _) => Confirm();
        picker.Dismissed += (_, _) => Hide();
        return _presenter = picker;
    }

    protected override object Commit()
    {
        var args = new DatePickedEventArgs(Date, _presenter!.Date);
        SetCurrentValue(DateProperty, args.NewDate);
        DatePicked?.Invoke(this, args);
        return args.NewDate;
    }
}

public sealed class TimePickedEventArgs(TimeSpan oldTime, TimeSpan newTime) : EventArgs
{
    public TimeSpan OldTime { get; } = oldTime;
    public TimeSpan NewTime { get; } = newTime;
}

public class TimePickerFlyout : PickerFlyoutBase
{
    public static readonly StyledProperty<TimeSpan> TimeProperty =
        AvaloniaProperty.Register<TimePickerFlyout, TimeSpan>(nameof(Time), defaultBindingMode: BindingMode.TwoWay,
            validate: time => time >= TimeSpan.Zero && time < TimeSpan.FromDays(1));
    public static readonly StyledProperty<int> MinuteIncrementProperty =
        AvaloniaProperty.Register<TimePickerFlyout, int>(nameof(MinuteIncrement), 1, validate: step => step is >= 1 and <= 59);
    public static readonly StyledProperty<string> ClockIdentifierProperty = TimePicker.ClockIdentifierProperty.AddOwner<TimePickerFlyout>();

    public TimeSpan Time { get => GetValue(TimeProperty); set => SetValue(TimeProperty, value); }
    public string ClockIdentifier { get => GetValue(ClockIdentifierProperty); set => SetValue(ClockIdentifierProperty, value); }
    public int MinuteIncrement { get => GetValue(MinuteIncrementProperty); set => SetValue(MinuteIncrementProperty, value); }
    public event EventHandler<TimePickedEventArgs>? TimePicked;

    private TimePickerFlyoutPresenter? _presenter;
    public TimePickerFlyout()
    {
        var now = DateTime.Now;
        SetCurrentValue(TimeProperty, new TimeSpan(now.Hour, now.Minute, 0));
        if (System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains('H'))
            SetCurrentValue(ClockIdentifierProperty, "24HourClock");
    }

    public async Task<TimeSpan?> ShowAtAsync(Control target) => (TimeSpan?)await ShowPickerAsync(target);

    protected override Control CreateEditor()
    {
        var picker = new TimePickerFlyoutPresenter
        {
            ClockIdentifier = ClockIdentifier, MinuteIncrement = MinuteIncrement, Time = Time, MinWidth = 242
        };
        picker.Confirmed += (_, _) => Confirm();
        picker.Dismissed += (_, _) => Hide();
        return _presenter = picker;
    }

    protected override object Commit()
    {
        var args = new TimePickedEventArgs(Time, _presenter!.Time);
        SetCurrentValue(TimeProperty, args.NewTime);
        TimePicked?.Invoke(this, args);
        return args.NewTime;
    }
}
