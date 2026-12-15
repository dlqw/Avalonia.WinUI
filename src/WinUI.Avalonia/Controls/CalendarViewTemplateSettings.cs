using Avalonia;

namespace WinUI.Avalonia.Controls;

public sealed class CalendarViewTemplateSettings : AvaloniaObject
{
    internal void SetBounds(Size size)
    {
        CenterX = size.Width / 2;
        CenterY = size.Height / 2;
        ClipRect = new Rect(size);
    }

    internal void SetWeekdays(string[] days)
    {
        WeekDay1 = days[0];
        WeekDay2 = days[1];
        WeekDay3 = days[2];
        WeekDay4 = days[3];
        WeekDay5 = days[4];
        WeekDay6 = days[5];
        WeekDay7 = days[6];
    }

    public static readonly DirectProperty<CalendarViewTemplateSettings, double> MinViewWidthProperty =
        AvaloniaProperty.RegisterDirect<CalendarViewTemplateSettings, double>(nameof(MinViewWidth), value => value.MinViewWidth);
    private double _minViewWidth;
    public double MinViewWidth { get => _minViewWidth; internal set => SetAndRaise(MinViewWidthProperty, ref _minViewWidth, value); }

    public static readonly DirectProperty<CalendarViewTemplateSettings, double> CenterXProperty =
        AvaloniaProperty.RegisterDirect<CalendarViewTemplateSettings, double>(nameof(CenterX), value => value.CenterX);
    private double _centerX;
    public double CenterX { get => _centerX; internal set => SetAndRaise(CenterXProperty, ref _centerX, value); }

    public static readonly DirectProperty<CalendarViewTemplateSettings, double> CenterYProperty =
        AvaloniaProperty.RegisterDirect<CalendarViewTemplateSettings, double>(nameof(CenterY), value => value.CenterY);
    private double _centerY;
    public double CenterY { get => _centerY; internal set => SetAndRaise(CenterYProperty, ref _centerY, value); }

    public static readonly DirectProperty<CalendarViewTemplateSettings, string> HeaderTextProperty =
        AvaloniaProperty.RegisterDirect<CalendarViewTemplateSettings, string>(nameof(HeaderText), value => value.HeaderText);
    private string _headerText = string.Empty;
    public string HeaderText { get => _headerText; internal set => SetAndRaise(HeaderTextProperty, ref _headerText, value); }

    public static readonly DirectProperty<CalendarViewTemplateSettings, string> WeekDay1Property =
        AvaloniaProperty.RegisterDirect<CalendarViewTemplateSettings, string>(nameof(WeekDay1), value => value.WeekDay1);
    private string _weekDay1 = string.Empty;
    public string WeekDay1 { get => _weekDay1; internal set => SetAndRaise(WeekDay1Property, ref _weekDay1, value); }

    public static readonly DirectProperty<CalendarViewTemplateSettings, string> WeekDay2Property =
        AvaloniaProperty.RegisterDirect<CalendarViewTemplateSettings, string>(nameof(WeekDay2), value => value.WeekDay2);
    private string _weekDay2 = string.Empty;
    public string WeekDay2 { get => _weekDay2; internal set => SetAndRaise(WeekDay2Property, ref _weekDay2, value); }

    public static readonly DirectProperty<CalendarViewTemplateSettings, string> WeekDay3Property =
        AvaloniaProperty.RegisterDirect<CalendarViewTemplateSettings, string>(nameof(WeekDay3), value => value.WeekDay3);
    private string _weekDay3 = string.Empty;
    public string WeekDay3 { get => _weekDay3; internal set => SetAndRaise(WeekDay3Property, ref _weekDay3, value); }

    public static readonly DirectProperty<CalendarViewTemplateSettings, string> WeekDay4Property =
        AvaloniaProperty.RegisterDirect<CalendarViewTemplateSettings, string>(nameof(WeekDay4), value => value.WeekDay4);
    private string _weekDay4 = string.Empty;
    public string WeekDay4 { get => _weekDay4; internal set => SetAndRaise(WeekDay4Property, ref _weekDay4, value); }

    public static readonly DirectProperty<CalendarViewTemplateSettings, string> WeekDay5Property =
        AvaloniaProperty.RegisterDirect<CalendarViewTemplateSettings, string>(nameof(WeekDay5), value => value.WeekDay5);
    private string _weekDay5 = string.Empty;
    public string WeekDay5 { get => _weekDay5; internal set => SetAndRaise(WeekDay5Property, ref _weekDay5, value); }

    public static readonly DirectProperty<CalendarViewTemplateSettings, string> WeekDay6Property =
        AvaloniaProperty.RegisterDirect<CalendarViewTemplateSettings, string>(nameof(WeekDay6), value => value.WeekDay6);
    private string _weekDay6 = string.Empty;
    public string WeekDay6 { get => _weekDay6; internal set => SetAndRaise(WeekDay6Property, ref _weekDay6, value); }

    public static readonly DirectProperty<CalendarViewTemplateSettings, string> WeekDay7Property =
        AvaloniaProperty.RegisterDirect<CalendarViewTemplateSettings, string>(nameof(WeekDay7), value => value.WeekDay7);
    private string _weekDay7 = string.Empty;
    public string WeekDay7 { get => _weekDay7; internal set => SetAndRaise(WeekDay7Property, ref _weekDay7, value); }

    public static readonly DirectProperty<CalendarViewTemplateSettings, bool> HasMoreContentBeforeProperty =
        AvaloniaProperty.RegisterDirect<CalendarViewTemplateSettings, bool>(nameof(HasMoreContentBefore), value => value.HasMoreContentBefore);
    private bool _hasMoreContentBefore;
    public bool HasMoreContentBefore { get => _hasMoreContentBefore; internal set => SetAndRaise(HasMoreContentBeforeProperty, ref _hasMoreContentBefore, value); }

    public static readonly DirectProperty<CalendarViewTemplateSettings, bool> HasMoreContentAfterProperty =
        AvaloniaProperty.RegisterDirect<CalendarViewTemplateSettings, bool>(nameof(HasMoreContentAfter), value => value.HasMoreContentAfter);
    private bool _hasMoreContentAfter;
    public bool HasMoreContentAfter { get => _hasMoreContentAfter; internal set => SetAndRaise(HasMoreContentAfterProperty, ref _hasMoreContentAfter, value); }

    public static readonly DirectProperty<CalendarViewTemplateSettings, bool> HasMoreViewsProperty =
        AvaloniaProperty.RegisterDirect<CalendarViewTemplateSettings, bool>(nameof(HasMoreViews), value => value.HasMoreViews);
    private bool _hasMoreViews;
    public bool HasMoreViews { get => _hasMoreViews; internal set => SetAndRaise(HasMoreViewsProperty, ref _hasMoreViews, value); }

    public static readonly DirectProperty<CalendarViewTemplateSettings, Rect> ClipRectProperty =
        AvaloniaProperty.RegisterDirect<CalendarViewTemplateSettings, Rect>(nameof(ClipRect), value => value.ClipRect);
    private Rect _clipRect;
    public Rect ClipRect { get => _clipRect; internal set => SetAndRaise(ClipRectProperty, ref _clipRect, value); }
}
