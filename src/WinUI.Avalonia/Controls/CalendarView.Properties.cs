using Avalonia;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace WinUI.Avalonia.Controls;

public partial class CalendarView
{
    public static readonly StyledProperty<IBrush?> FocusBorderBrushProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(FocusBorderBrush));
    public IBrush? FocusBorderBrush { get => GetValue(FocusBorderBrushProperty); set => SetValue(FocusBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectedBorderBrushProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(SelectedBorderBrush));
    public IBrush? SelectedBorderBrush { get => GetValue(SelectedBorderBrushProperty); set => SetValue(SelectedBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> TodayBackgroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(TodayBackground));
    public IBrush? TodayBackground { get => GetValue(TodayBackgroundProperty); set => SetValue(TodayBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectedHoverBorderBrushProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(SelectedHoverBorderBrush));
    public IBrush? SelectedHoverBorderBrush { get => GetValue(SelectedHoverBorderBrushProperty); set => SetValue(SelectedHoverBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> TodayHoverBackgroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(TodayHoverBackground));
    public IBrush? TodayHoverBackground { get => GetValue(TodayHoverBackgroundProperty); set => SetValue(TodayHoverBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectedPressedBorderBrushProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(SelectedPressedBorderBrush));
    public IBrush? SelectedPressedBorderBrush { get => GetValue(SelectedPressedBorderBrushProperty); set => SetValue(SelectedPressedBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> TodayPressedBackgroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(TodayPressedBackground));
    public IBrush? TodayPressedBackground { get => GetValue(TodayPressedBackgroundProperty); set => SetValue(TodayPressedBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectedDisabledBorderBrushProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(SelectedDisabledBorderBrush));
    public IBrush? SelectedDisabledBorderBrush { get => GetValue(SelectedDisabledBorderBrushProperty); set => SetValue(SelectedDisabledBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> TodayDisabledBackgroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(TodayDisabledBackground));
    public IBrush? TodayDisabledBackground { get => GetValue(TodayDisabledBackgroundProperty); set => SetValue(TodayDisabledBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> TodaySelectedInnerBorderBrushProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(TodaySelectedInnerBorderBrush));
    public IBrush? TodaySelectedInnerBorderBrush { get => GetValue(TodaySelectedInnerBorderBrushProperty); set => SetValue(TodaySelectedInnerBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> TodayForegroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(TodayForeground));
    public IBrush? TodayForeground { get => GetValue(TodayForegroundProperty); set => SetValue(TodayForegroundProperty, value); }

    public static readonly StyledProperty<IBrush?> TodayBlackoutForegroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(TodayBlackoutForeground));
    public IBrush? TodayBlackoutForeground { get => GetValue(TodayBlackoutForegroundProperty); set => SetValue(TodayBlackoutForegroundProperty, value); }

    public static readonly StyledProperty<IBrush?> BlackoutStrikethroughBrushProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(BlackoutStrikethroughBrush));
    public IBrush? BlackoutStrikethroughBrush { get => GetValue(BlackoutStrikethroughBrushProperty); set => SetValue(BlackoutStrikethroughBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> BlackoutForegroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(BlackoutForeground));
    public IBrush? BlackoutForeground { get => GetValue(BlackoutForegroundProperty); set => SetValue(BlackoutForegroundProperty, value); }

    public static readonly StyledProperty<IBrush?> OutOfScopeForegroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(OutOfScopeForeground));
    public IBrush? OutOfScopeForeground { get => GetValue(OutOfScopeForegroundProperty); set => SetValue(OutOfScopeForegroundProperty, value); }

    public static readonly StyledProperty<IBrush?> OutOfScopePressedForegroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(OutOfScopePressedForeground));
    public IBrush? OutOfScopePressedForeground { get => GetValue(OutOfScopePressedForegroundProperty); set => SetValue(OutOfScopePressedForegroundProperty, value); }

    public static readonly StyledProperty<IBrush?> PressedForegroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(PressedForeground));
    public IBrush? PressedForeground { get => GetValue(PressedForegroundProperty); set => SetValue(PressedForegroundProperty, value); }

    public static readonly StyledProperty<IBrush?> CalendarItemForegroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(CalendarItemForeground));
    public IBrush? CalendarItemForeground { get => GetValue(CalendarItemForegroundProperty); set => SetValue(CalendarItemForegroundProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectedForegroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(SelectedForeground));
    public IBrush? SelectedForeground { get => GetValue(SelectedForegroundProperty); set => SetValue(SelectedForegroundProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectedHoverForegroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(SelectedHoverForeground));
    public IBrush? SelectedHoverForeground { get => GetValue(SelectedHoverForegroundProperty); set => SetValue(SelectedHoverForegroundProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectedPressedForegroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(SelectedPressedForeground));
    public IBrush? SelectedPressedForeground { get => GetValue(SelectedPressedForegroundProperty); set => SetValue(SelectedPressedForegroundProperty, value); }

    public static readonly StyledProperty<IBrush?> OutOfScopeHoverForegroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(OutOfScopeHoverForeground));
    public IBrush? OutOfScopeHoverForeground { get => GetValue(OutOfScopeHoverForegroundProperty); set => SetValue(OutOfScopeHoverForegroundProperty, value); }

    public static readonly StyledProperty<IBrush?> DisabledForegroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(DisabledForeground));
    public IBrush? DisabledForeground { get => GetValue(DisabledForegroundProperty); set => SetValue(DisabledForegroundProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectedDisabledForegroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(SelectedDisabledForeground));
    public IBrush? SelectedDisabledForeground { get => GetValue(SelectedDisabledForegroundProperty); set => SetValue(SelectedDisabledForegroundProperty, value); }

    public static readonly StyledProperty<IBrush?> CalendarItemBorderBrushProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(CalendarItemBorderBrush));
    public IBrush? CalendarItemBorderBrush { get => GetValue(CalendarItemBorderBrushProperty); set => SetValue(CalendarItemBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> HoverBorderBrushProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(HoverBorderBrush));
    public IBrush? HoverBorderBrush { get => GetValue(HoverBorderBrushProperty); set => SetValue(HoverBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> PressedBorderBrushProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(PressedBorderBrush));
    public IBrush? PressedBorderBrush { get => GetValue(PressedBorderBrushProperty); set => SetValue(PressedBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> BlackoutBackgroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(BlackoutBackground));
    public IBrush? BlackoutBackground { get => GetValue(BlackoutBackgroundProperty); set => SetValue(BlackoutBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> OutOfScopeBackgroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(OutOfScopeBackground));
    public IBrush? OutOfScopeBackground { get => GetValue(OutOfScopeBackgroundProperty); set => SetValue(OutOfScopeBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> CalendarItemBackgroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(CalendarItemBackground));
    public IBrush? CalendarItemBackground { get => GetValue(CalendarItemBackgroundProperty); set => SetValue(CalendarItemBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> CalendarItemDisabledBackgroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(CalendarItemDisabledBackground));
    public IBrush? CalendarItemDisabledBackground { get => GetValue(CalendarItemDisabledBackgroundProperty); set => SetValue(CalendarItemDisabledBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> CalendarItemHoverBackgroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(CalendarItemHoverBackground));
    public IBrush? CalendarItemHoverBackground { get => GetValue(CalendarItemHoverBackgroundProperty); set => SetValue(CalendarItemHoverBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> CalendarItemPressedBackgroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(CalendarItemPressedBackground));
    public IBrush? CalendarItemPressedBackground { get => GetValue(CalendarItemPressedBackgroundProperty); set => SetValue(CalendarItemPressedBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> TodayBlackoutBackgroundProperty =
        AvaloniaProperty.Register<CalendarView, IBrush?>(nameof(TodayBlackoutBackground));
    public IBrush? TodayBlackoutBackground { get => GetValue(TodayBlackoutBackgroundProperty); set => SetValue(TodayBlackoutBackgroundProperty, value); }

    public static readonly StyledProperty<FontFamily?> DayItemFontFamilyProperty =
        AvaloniaProperty.Register<CalendarView, FontFamily?>(nameof(DayItemFontFamily));
    public FontFamily? DayItemFontFamily { get => GetValue(DayItemFontFamilyProperty); set => SetValue(DayItemFontFamilyProperty, value); }

    public static readonly StyledProperty<double> DayItemFontSizeProperty =
        AvaloniaProperty.Register<CalendarView, double>(nameof(DayItemFontSize), 14, validate: size => double.IsFinite(size) && size > 0);
    public double DayItemFontSize { get => GetValue(DayItemFontSizeProperty); set => SetValue(DayItemFontSizeProperty, value); }

    public static readonly StyledProperty<FontStyle> DayItemFontStyleProperty =
        AvaloniaProperty.Register<CalendarView, FontStyle>(nameof(DayItemFontStyle), FontStyle.Normal);
    public FontStyle DayItemFontStyle { get => GetValue(DayItemFontStyleProperty); set => SetValue(DayItemFontStyleProperty, value); }

    public static readonly StyledProperty<FontWeight> DayItemFontWeightProperty =
        AvaloniaProperty.Register<CalendarView, FontWeight>(nameof(DayItemFontWeight), FontWeight.Normal);
    public FontWeight DayItemFontWeight { get => GetValue(DayItemFontWeightProperty); set => SetValue(DayItemFontWeightProperty, value); }

    public static readonly StyledProperty<Thickness> DayItemMarginProperty =
        AvaloniaProperty.Register<CalendarView, Thickness>(nameof(DayItemMargin));
    public Thickness DayItemMargin { get => GetValue(DayItemMarginProperty); set => SetValue(DayItemMarginProperty, value); }

    public static readonly StyledProperty<FontFamily?> FirstOfMonthLabelFontFamilyProperty =
        AvaloniaProperty.Register<CalendarView, FontFamily?>(nameof(FirstOfMonthLabelFontFamily));
    public FontFamily? FirstOfMonthLabelFontFamily { get => GetValue(FirstOfMonthLabelFontFamilyProperty); set => SetValue(FirstOfMonthLabelFontFamilyProperty, value); }

    public static readonly StyledProperty<double> FirstOfMonthLabelFontSizeProperty =
        AvaloniaProperty.Register<CalendarView, double>(nameof(FirstOfMonthLabelFontSize), 10, validate: size => double.IsFinite(size) && size > 0);
    public double FirstOfMonthLabelFontSize { get => GetValue(FirstOfMonthLabelFontSizeProperty); set => SetValue(FirstOfMonthLabelFontSizeProperty, value); }

    public static readonly StyledProperty<FontStyle> FirstOfMonthLabelFontStyleProperty =
        AvaloniaProperty.Register<CalendarView, FontStyle>(nameof(FirstOfMonthLabelFontStyle), FontStyle.Normal);
    public FontStyle FirstOfMonthLabelFontStyle { get => GetValue(FirstOfMonthLabelFontStyleProperty); set => SetValue(FirstOfMonthLabelFontStyleProperty, value); }

    public static readonly StyledProperty<FontWeight> FirstOfMonthLabelFontWeightProperty =
        AvaloniaProperty.Register<CalendarView, FontWeight>(nameof(FirstOfMonthLabelFontWeight), FontWeight.Normal);
    public FontWeight FirstOfMonthLabelFontWeight { get => GetValue(FirstOfMonthLabelFontWeightProperty); set => SetValue(FirstOfMonthLabelFontWeightProperty, value); }

    public static readonly StyledProperty<Thickness> FirstOfMonthLabelMarginProperty =
        AvaloniaProperty.Register<CalendarView, Thickness>(nameof(FirstOfMonthLabelMargin));
    public Thickness FirstOfMonthLabelMargin { get => GetValue(FirstOfMonthLabelMarginProperty); set => SetValue(FirstOfMonthLabelMarginProperty, value); }

    public static readonly StyledProperty<FontFamily?> MonthYearItemFontFamilyProperty =
        AvaloniaProperty.Register<CalendarView, FontFamily?>(nameof(MonthYearItemFontFamily));
    public FontFamily? MonthYearItemFontFamily { get => GetValue(MonthYearItemFontFamilyProperty); set => SetValue(MonthYearItemFontFamilyProperty, value); }

    public static readonly StyledProperty<double> MonthYearItemFontSizeProperty =
        AvaloniaProperty.Register<CalendarView, double>(nameof(MonthYearItemFontSize), 14, validate: size => double.IsFinite(size) && size > 0);
    public double MonthYearItemFontSize { get => GetValue(MonthYearItemFontSizeProperty); set => SetValue(MonthYearItemFontSizeProperty, value); }

    public static readonly StyledProperty<FontStyle> MonthYearItemFontStyleProperty =
        AvaloniaProperty.Register<CalendarView, FontStyle>(nameof(MonthYearItemFontStyle), FontStyle.Normal);
    public FontStyle MonthYearItemFontStyle { get => GetValue(MonthYearItemFontStyleProperty); set => SetValue(MonthYearItemFontStyleProperty, value); }

    public static readonly StyledProperty<FontWeight> MonthYearItemFontWeightProperty =
        AvaloniaProperty.Register<CalendarView, FontWeight>(nameof(MonthYearItemFontWeight), FontWeight.Normal);
    public FontWeight MonthYearItemFontWeight { get => GetValue(MonthYearItemFontWeightProperty); set => SetValue(MonthYearItemFontWeightProperty, value); }

    public static readonly StyledProperty<Thickness> MonthYearItemMarginProperty =
        AvaloniaProperty.Register<CalendarView, Thickness>(nameof(MonthYearItemMargin));
    public Thickness MonthYearItemMargin { get => GetValue(MonthYearItemMarginProperty); set => SetValue(MonthYearItemMarginProperty, value); }

    public static readonly StyledProperty<FontFamily?> FirstOfYearDecadeLabelFontFamilyProperty =
        AvaloniaProperty.Register<CalendarView, FontFamily?>(nameof(FirstOfYearDecadeLabelFontFamily));
    public FontFamily? FirstOfYearDecadeLabelFontFamily { get => GetValue(FirstOfYearDecadeLabelFontFamilyProperty); set => SetValue(FirstOfYearDecadeLabelFontFamilyProperty, value); }

    public static readonly StyledProperty<double> FirstOfYearDecadeLabelFontSizeProperty =
        AvaloniaProperty.Register<CalendarView, double>(nameof(FirstOfYearDecadeLabelFontSize), 10, validate: size => double.IsFinite(size) && size > 0);
    public double FirstOfYearDecadeLabelFontSize { get => GetValue(FirstOfYearDecadeLabelFontSizeProperty); set => SetValue(FirstOfYearDecadeLabelFontSizeProperty, value); }

    public static readonly StyledProperty<FontStyle> FirstOfYearDecadeLabelFontStyleProperty =
        AvaloniaProperty.Register<CalendarView, FontStyle>(nameof(FirstOfYearDecadeLabelFontStyle), FontStyle.Normal);
    public FontStyle FirstOfYearDecadeLabelFontStyle { get => GetValue(FirstOfYearDecadeLabelFontStyleProperty); set => SetValue(FirstOfYearDecadeLabelFontStyleProperty, value); }

    public static readonly StyledProperty<FontWeight> FirstOfYearDecadeLabelFontWeightProperty =
        AvaloniaProperty.Register<CalendarView, FontWeight>(nameof(FirstOfYearDecadeLabelFontWeight), FontWeight.Normal);
    public FontWeight FirstOfYearDecadeLabelFontWeight { get => GetValue(FirstOfYearDecadeLabelFontWeightProperty); set => SetValue(FirstOfYearDecadeLabelFontWeightProperty, value); }

    public static readonly StyledProperty<Thickness> FirstOfYearDecadeLabelMarginProperty =
        AvaloniaProperty.Register<CalendarView, Thickness>(nameof(FirstOfYearDecadeLabelMargin));
    public Thickness FirstOfYearDecadeLabelMargin { get => GetValue(FirstOfYearDecadeLabelMarginProperty); set => SetValue(FirstOfYearDecadeLabelMarginProperty, value); }

    public static readonly StyledProperty<HorizontalAlignment> HorizontalDayItemAlignmentProperty =
        AvaloniaProperty.Register<CalendarView, HorizontalAlignment>(nameof(HorizontalDayItemAlignment), HorizontalAlignment.Center);
    public HorizontalAlignment HorizontalDayItemAlignment { get => GetValue(HorizontalDayItemAlignmentProperty); set => SetValue(HorizontalDayItemAlignmentProperty, value); }

    public static readonly StyledProperty<HorizontalAlignment> HorizontalFirstOfMonthLabelAlignmentProperty =
        AvaloniaProperty.Register<CalendarView, HorizontalAlignment>(nameof(HorizontalFirstOfMonthLabelAlignment), HorizontalAlignment.Center);
    public HorizontalAlignment HorizontalFirstOfMonthLabelAlignment { get => GetValue(HorizontalFirstOfMonthLabelAlignmentProperty); set => SetValue(HorizontalFirstOfMonthLabelAlignmentProperty, value); }

    public static readonly StyledProperty<VerticalAlignment> VerticalDayItemAlignmentProperty =
        AvaloniaProperty.Register<CalendarView, VerticalAlignment>(nameof(VerticalDayItemAlignment), VerticalAlignment.Center);
    public VerticalAlignment VerticalDayItemAlignment { get => GetValue(VerticalDayItemAlignmentProperty); set => SetValue(VerticalDayItemAlignmentProperty, value); }

    public static readonly StyledProperty<VerticalAlignment> VerticalFirstOfMonthLabelAlignmentProperty =
        AvaloniaProperty.Register<CalendarView, VerticalAlignment>(nameof(VerticalFirstOfMonthLabelAlignment), VerticalAlignment.Top);
    public VerticalAlignment VerticalFirstOfMonthLabelAlignment { get => GetValue(VerticalFirstOfMonthLabelAlignmentProperty); set => SetValue(VerticalFirstOfMonthLabelAlignmentProperty, value); }

    public static readonly StyledProperty<string?> DayOfWeekFormatProperty =
        AvaloniaProperty.Register<CalendarView, string?>(nameof(DayOfWeekFormat));
    public string? DayOfWeekFormat { get => GetValue(DayOfWeekFormatProperty); set => SetValue(DayOfWeekFormatProperty, value); }

    public static readonly StyledProperty<FontWeight> TodayFontWeightProperty =
        AvaloniaProperty.Register<CalendarView, FontWeight>(nameof(TodayFontWeight), FontWeight.SemiBold);
    public FontWeight TodayFontWeight { get => GetValue(TodayFontWeightProperty); set => SetValue(TodayFontWeightProperty, value); }

    public static readonly StyledProperty<Thickness> CalendarItemBorderThicknessProperty =
        AvaloniaProperty.Register<CalendarView, Thickness>(nameof(CalendarItemBorderThickness), new Thickness(1));
    public Thickness CalendarItemBorderThickness { get => GetValue(CalendarItemBorderThicknessProperty); set => SetValue(CalendarItemBorderThicknessProperty, value); }

    public static readonly StyledProperty<CornerRadius> CalendarItemCornerRadiusProperty =
        AvaloniaProperty.Register<CalendarView, CornerRadius>(nameof(CalendarItemCornerRadius), new CornerRadius(100));
    public CornerRadius CalendarItemCornerRadius { get => GetValue(CalendarItemCornerRadiusProperty); set => SetValue(CalendarItemCornerRadiusProperty, value); }

    public static readonly StyledProperty<ControlTheme?> CalendarViewDayItemStyleProperty =
        AvaloniaProperty.Register<CalendarView, ControlTheme?>(nameof(CalendarViewDayItemStyle));
    public ControlTheme? CalendarViewDayItemStyle { get => GetValue(CalendarViewDayItemStyleProperty); set => SetValue(CalendarViewDayItemStyleProperty, value); }
}
