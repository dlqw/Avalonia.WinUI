using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

public enum DatePickerFormat
{
    Short,
    Long
}

public class TimePicker : ContentControl
{
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<TimePicker, object?>(nameof(Header));

    public static readonly StyledProperty<global::Avalonia.Controls.Templates.IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<TimePicker, global::Avalonia.Controls.Templates.IDataTemplate?>(nameof(HeaderTemplate));

    public static readonly StyledProperty<TimeSpan?> SelectedTimeProperty =
        AvaloniaProperty.Register<TimePicker, TimeSpan?>(
            nameof(SelectedTime), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string> ClockIdentifierProperty =
        AvaloniaProperty.Register<TimePicker, string>(nameof(ClockIdentifier), "12HourClock");

    public static readonly StyledProperty<int> MinuteIncrementProperty =
        AvaloniaProperty.Register<TimePicker, int>(nameof(MinuteIncrement), 1, validate: value => value is >= 0 and <= 59);

    public static readonly StyledProperty<bool> UseSecondsProperty =
        AvaloniaProperty.Register<TimePicker, bool>(nameof(UseSeconds));

    public static readonly StyledProperty<TimeSpan?> TimeProperty =
        AvaloniaProperty.Register<TimePicker, TimeSpan?>(nameof(Time), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string?> LanguageProperty = CalendarView.LanguageProperty.AddOwner<TimePicker>();
    public static readonly StyledProperty<LightDismissOverlayMode> LightDismissOverlayModeProperty =
        CalendarDatePicker.LightDismissOverlayModeProperty.AddOwner<TimePicker>();
    public string? Language { get => GetValue(LanguageProperty); set => SetValue(LanguageProperty, value); }
    public LightDismissOverlayMode LightDismissOverlayMode
    {
        get => GetValue(LightDismissOverlayModeProperty);
        set => SetValue(LightDismissOverlayModeProperty, value);
    }

    private readonly PickerOverlay _overlay = new();
    private CultureInfo _culture = CultureInfo.CurrentCulture;
    private CultureInfo Culture => _culture;
    private bool PeriodFirst => Culture.DateTimeFormat.ShortTimePattern.StartsWith("tt", StringComparison.Ordinal) ||
        Culture.TwoLetterISOLanguageName is "zh" or "ko" or "ja";
    private string Period(bool pm)
    {
        var name = pm ? Culture.DateTimeFormat.PMDesignator : Culture.DateTimeFormat.AMDesignator;
        return string.IsNullOrWhiteSpace(name) ? (pm ? "PM" : "AM") : name;
    }

    private Button? _button;
    private bool _syncingTime;
    private AvTextBlock? _hourText;
    private AvTextBlock? _minuteText;
    private AvTextBlock? _secondText;
    private AvTextBlock? _periodText;
    private Grid? _fieldGrid;
    private Border? _secondSeparator;
    private Border? _periodSeparator;
    private Flyout? _flyout;
    private TimePickerFlyoutContent? _flyoutContent;
    private IReadOnlyList<string> _hourValues = Array.Empty<string>();
    private IReadOnlyList<string> _minuteValues = Array.Empty<string>();
    private IReadOnlyList<string> _secondValues = Array.Empty<string>();

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public TimeSpan? SelectedTime
    {
        get => GetValue(SelectedTimeProperty);
        set => SetValue(SelectedTimeProperty, value);
    }

    public string ClockIdentifier
    {
        get => GetValue(ClockIdentifierProperty);
        set => SetValue(ClockIdentifierProperty, value);
    }

    public int MinuteIncrement
    {
        get => GetValue(MinuteIncrementProperty);
        set => SetValue(MinuteIncrementProperty, value);
    }

    public bool UseSeconds
    {
        get => GetValue(UseSecondsProperty);
        set => SetValue(UseSecondsProperty, value);
    }

    public global::Avalonia.Controls.Templates.IDataTemplate? HeaderTemplate
    {
        get => GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    public TimeSpan? Time
    {
        get => GetValue(TimeProperty);
        set => SetValue(TimeProperty, value);
    }

    public event EventHandler? SelectedTimeChanged;
    public event EventHandler? TimeChanged;

    public TimePicker()
    {
        ClockIdentifier = Culture.DateTimeFormat.ShortTimePattern.Contains('H')
            ? "24HourClock"
            : "12HourClock";
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        if (_button is not null)
            _button.Click -= OnFlyoutButtonClick;

        _button = e.NameScope.Find<Button>("PART_FlyoutButton");
        _hourText = e.NameScope.Find<AvTextBlock>("PART_HourText");
        _minuteText = e.NameScope.Find<AvTextBlock>("PART_MinuteText");
        _secondText = e.NameScope.Find<AvTextBlock>("PART_SecondText");
        _periodText = e.NameScope.Find<AvTextBlock>("PART_PeriodText");
        _fieldGrid = e.NameScope.Find<Grid>("PART_FieldGrid");
        _secondSeparator = e.NameScope.Find<Border>("PART_SecondSeparator");
        _periodSeparator = e.NameScope.Find<Border>("PART_PeriodSeparator");

        if (_button is not null)
            _button.Click += OnFlyoutButtonClick;

        UpdateField();
        UpdateFieldLayout();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedTimeProperty || change.Property == TimeProperty)
        {
            if (_syncingTime) return;
            _syncingTime = true;
            try
            {
                SetCurrentValue(change.Property == TimeProperty ? SelectedTimeProperty : TimeProperty,
                    change.GetNewValue<TimeSpan?>());
            }
            finally { _syncingTime = false; }
            UpdateField();
            SelectedTimeChanged?.Invoke(this, EventArgs.Empty);
            TimeChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (change.Property == HeaderTemplateProperty)
            FluentHeader.SetHeaderTemplate(this, HeaderTemplate);
        else if (change.Property == LanguageProperty)
        {
            _culture = new CalendarFormatting(null, Language).Culture;
            UpdateField();
            UpdateFieldLayout();
        }
        else if (change.Property == ClockIdentifierProperty ||
                 change.Property == UseSecondsProperty ||
                 change.Property == MinuteIncrementProperty)
        {
            UpdateField();
            UpdateFieldLayout();
        }
    }

    private void UpdateFieldLayout()
    {
        if (_secondText is null || _periodText is null || _secondSeparator is null || _periodSeparator is null)
            return;

        var useSeconds = UseSeconds;
        var use24HourClock = Uses24HourClock;
        var usePeriod = !use24HourClock;

        _secondText.IsVisible = useSeconds;
        _secondSeparator.IsVisible = useSeconds;
        _periodText.IsVisible = usePeriod;
        _periodSeparator.IsVisible = usePeriod;

        if (_fieldGrid == null) return;
        var columns = _fieldGrid.ColumnDefinitions;
        bool periodFirst = usePeriod && PeriodFirst;
        var order = periodFirst ? new[] { 6, 5, 0, 1, 2, 3, 4 } : new[] { 0, 1, 2, 3, 4, 5, 6 };
        for (var i = 0; i < order.Length; i++)
        {
            var source = order[i];
            Grid.SetColumn(_fieldGrid.Children[source], i);
            bool visible = source switch { 3 or 4 => useSeconds, 5 or 6 => usePeriod, _ => true };
            columns[i].Width = !visible ? new GridLength(0) : source % 2 == 0 ? GridLength.Star : new GridLength(1);
        }
    }

    private void UpdateField()
    {
        if (_hourText is null || _minuteText is null || _secondText is null || _periodText is null)
            return;

        var time = SelectedTime ?? DateTime.Now.TimeOfDay;
        var use24HourClock = Uses24HourClock;
        var hour = time.Hours;
        if (!use24HourClock)
        {
            hour %= 12;
            if (hour == 0)
                hour = 12;
            _hourText.Text = hour.ToString(Culture);
        }
        else
        {
            _hourText.Text = hour.ToString("00", Culture);
        }

        _minuteText.Text = time.Minutes.ToString("00", Culture);
        _secondText.Text = time.Seconds.ToString("00", Culture);
        _periodText.Text = Period(time.Hours >= 12);
    }

    private void OnFlyoutButtonClick(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
    {
        EnsureFlyout();
        if (_flyout is null || _button is null)
            return;

        PrepareFlyoutValues();
        _overlay.Show(this, LightDismissOverlayMode);
        _flyout.ShowAt(_button);
        if (!_flyout.IsOpen) _overlay.Hide();
    }

    private void EnsureFlyout()
    {
        if (_flyout is not null)
            return;

        _flyoutContent = new TimePickerFlyoutContent();
        _flyoutContent.Accepted += (_, _) => CommitFlyout();
        _flyoutContent.Dismissed += (_, _) => _flyout?.Hide();
        _flyoutContent.KeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape)
            {
                _flyout?.Hide();
                args.Handled = true;
            }
            else if (args.Key == Key.Enter)
            {
                CommitFlyout();
                args.Handled = true;
            }
        };

        _flyout = new Flyout
        {
            Content = _flyoutContent,
            Placement = Primitives.FlyoutPlacementMode.BottomEdgeAlignedLeft
        };

        if (this.TryFindResource("WinUIPickerFlyoutPresenterTheme", out var resource) && resource is ControlTheme theme)
            _flyout.FlyoutPresenterTheme = theme;

        _flyout.Opened += OnFlyoutOpened;
        _flyout.Closed += (_, _) => _overlay.Hide();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _flyout?.Hide();
        _overlay.Hide();
        base.OnDetachedFromVisualTree(e);
    }

    private void PrepareFlyoutValues()
    {
        var time = SelectedTime ?? DateTime.Now.TimeOfDay;
        var increment = MinuteIncrement <= 0 ? 60 : Math.Clamp(MinuteIncrement, 1, 59);
        var use24HourClock = Uses24HourClock;

        _hourValues = (use24HourClock
                ? Enumerable.Range(0, 24)
                : Enumerable.Range(1, 12))
            .Select(value => value.ToString(use24HourClock ? "00" : "0", Culture))
            .ToArray();

        _minuteValues = Enumerable.Range(0, (59 / increment) + 1)
            .Select(index => (index * increment).ToString("00", Culture))
            .ToArray();

        _secondValues = UseSeconds
            ? Enumerable.Range(0, 60).Select(value => value.ToString("00", Culture)).ToArray()
            : Array.Empty<string>();

        if (_flyoutContent is null)
            return;

        _flyoutContent.ApplyTemplate();
        _flyoutContent.Configure(UseSeconds, use24HourClock, PeriodFirst);

        if (_flyoutContent.HourColumn is { } hourColumn)
        {
            hourColumn.Items = _hourValues;
            hourColumn.ShouldLoop = true;
        }
        if (_flyoutContent.MinuteColumn is { } minuteColumn)
        {
            minuteColumn.Items = _minuteValues;
            minuteColumn.ShouldLoop = true;
        }
        if (_flyoutContent.SecondColumn is { } secondColumn)
        {
            secondColumn.Items = _secondValues;
            secondColumn.ShouldLoop = true;
            secondColumn.IsVisible = UseSeconds;
        }
        if (_flyoutContent.PeriodColumn is { } periodColumn)
        {
            periodColumn.Items = new[] { Period(false), Period(true) };
            periodColumn.ShouldLoop = false;
            periodColumn.IsVisible = !use24HourClock;
        }

        var hourIndex = use24HourClock
            ? time.Hours
            : (time.Hours % 12) - 1;
        if (hourIndex < 0)
            hourIndex += 12;

        var minuteIndex = Math.Clamp((int)Math.Round(time.Minutes / (double)increment), 0, _minuteValues.Count - 1);
        _flyoutContent.SetSelection(hourIndex, minuteIndex, time.Seconds, time.Hours >= 12 ? 1 : 0);
    }

    private void CommitFlyout()
    {
        if (_flyoutContent is null)
            return;

        var use24HourClock = Uses24HourClock;
        var increment = MinuteIncrement <= 0 ? 60 : Math.Clamp(MinuteIncrement, 1, 59);
        var hourIndex = _flyoutContent.HourColumn?.SelectedIndex ?? 0;
        var minuteIndex = _flyoutContent.MinuteColumn?.SelectedIndex ?? 0;
        var second = UseSeconds ? _flyoutContent.SecondColumn?.SelectedIndex ?? 0 : 0;

        var hour = use24HourClock
            ? hourIndex
            : ((hourIndex + 1) % 12) + ((_flyoutContent.PeriodColumn?.SelectedIndex ?? 0) == 1 ? 12 : 0);
        var minute = Math.Clamp(minuteIndex * increment, 0, 59);

        SetCurrentValue(SelectedTimeProperty, new TimeSpan(hour, minute, second));
        _flyout?.Hide();
    }

    private void OnFlyoutOpened(object? sender, EventArgs e)
    {
        if (_flyoutContent is null)
            return;

        _flyoutContent.ApplyTemplate();
        PrepareFlyoutValues();

        var spline = new SplineEasing { X1 = 0, Y1 = 0, X2 = 0, Y2 = 1 };
        _flyoutContent.Transitions = new Transitions
        {
            new DoubleTransition
            {
                Property = OpacityProperty,
                Duration = TimeSpan.FromMilliseconds(250),
                Easing = spline
            }
        };
        _flyoutContent.Opacity = 0;
        _flyoutContent.RenderTransform = new TranslateTransform(0, 0);
        Dispatcher.UIThread.Post(() =>
        {
            if (_flyout?.IsOpen != true) return;
            _flyoutContent.Opacity = 1;
            _flyoutContent.HourColumn?.Focus();
        }, DispatcherPriority.Loaded);
    }

    private bool Uses24HourClock =>
        string.Equals(ClockIdentifier, "24HourClock", StringComparison.OrdinalIgnoreCase);

}
