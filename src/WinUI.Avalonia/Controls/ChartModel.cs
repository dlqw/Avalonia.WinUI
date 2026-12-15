using System.Collections;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public enum CategorySortKey { Index, Value }
public enum SortOrder { Ascending, Descending }
public enum BarOrientation { Horizontal, Vertical }
public enum GridLines { None, Major, Minor }
public enum DateTimeIntervalType { Auto, Day, Week, Month, Year }
public enum MarkerShape { None, Square, Diamond, Triangle, X, Asterisk, ShortDash, LongDash, Circle, Plus }
public enum StrokeDashStyle { Solid, Dash, Dot, DashDot, DashDotDot }
public enum ChartSeriesKind { Line, Area, Bar }

public sealed class Samples : StyledElement
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<Samples, IEnumerable?>(nameof(ItemsSource));
    public IEnumerable? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }

    public Samples() { }
    public Samples(IEnumerable itemsSource) => ItemsSource = itemsSource;
}

public class Axis : StyledElement
{
    public static readonly StyledProperty<bool> IsVisibleProperty =
        AvaloniaProperty.Register<Axis, bool>(nameof(IsVisible), true);
    public bool IsVisible { get => GetValue(IsVisibleProperty); set => SetValue(IsVisibleProperty, value); }

    public static readonly StyledProperty<string> LabelProperty =
        AvaloniaProperty.Register<Axis, string>(nameof(Label), string.Empty);
    public string Label { get => GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
}

public class CartesianAxis : Axis
{
    public static readonly StyledProperty<bool> ShowTickLabelsProperty =
        AvaloniaProperty.Register<CartesianAxis, bool>(nameof(ShowTickLabels), true);
    public bool ShowTickLabels { get => GetValue(ShowTickLabelsProperty); set => SetValue(ShowTickLabelsProperty, value); }

    public static readonly StyledProperty<bool> ShowTickMarksProperty =
        AvaloniaProperty.Register<CartesianAxis, bool>(nameof(ShowTickMarks), true);
    public bool ShowTickMarks { get => GetValue(ShowTickMarksProperty); set => SetValue(ShowTickMarksProperty, value); }

    public static readonly StyledProperty<GridLines> GridLinesProperty =
        AvaloniaProperty.Register<CartesianAxis, GridLines>(nameof(GridLines), GridLines.Major);
    public GridLines GridLines { get => GetValue(GridLinesProperty); set => SetValue(GridLinesProperty, value); }

    public static readonly StyledProperty<IBrush?> GridLineMajorBrushProperty =
        AvaloniaProperty.Register<CartesianAxis, IBrush?>(nameof(GridLineMajorBrush));
    public IBrush? GridLineMajorBrush { get => GetValue(GridLineMajorBrushProperty); set => SetValue(GridLineMajorBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> GridLineMinorBrushProperty =
        AvaloniaProperty.Register<CartesianAxis, IBrush?>(nameof(GridLineMinorBrush));
    public IBrush? GridLineMinorBrush { get => GetValue(GridLineMinorBrushProperty); set => SetValue(GridLineMinorBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> TickBrushProperty =
        AvaloniaProperty.Register<CartesianAxis, IBrush?>(nameof(TickBrush));
    public IBrush? TickBrush { get => GetValue(TickBrushProperty); set => SetValue(TickBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> TickLabelBrushProperty =
        AvaloniaProperty.Register<CartesianAxis, IBrush?>(nameof(TickLabelBrush));
    public IBrush? TickLabelBrush { get => GetValue(TickLabelBrushProperty); set => SetValue(TickLabelBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> AxisLineBrushProperty =
        AvaloniaProperty.Register<CartesianAxis, IBrush?>(nameof(AxisLineBrush));
    public IBrush? AxisLineBrush { get => GetValue(AxisLineBrushProperty); set => SetValue(AxisLineBrushProperty, value); }
}

public sealed class CategoryAxis : CartesianAxis
{
    public static readonly StyledProperty<CategorySortKey> SortKeyProperty =
        AvaloniaProperty.Register<CategoryAxis, CategorySortKey>(nameof(SortKey));
    public CategorySortKey SortKey { get => GetValue(SortKeyProperty); set => SetValue(SortKeyProperty, value); }

    public static readonly StyledProperty<SortOrder> SortOrderProperty =
        AvaloniaProperty.Register<CategoryAxis, SortOrder>(nameof(SortOrder));
    public SortOrder SortOrder { get => GetValue(SortOrderProperty); set => SetValue(SortOrderProperty, value); }
}

public sealed class LinearAxis : CartesianAxis
{
    public static readonly StyledProperty<double?> MinimumProperty =
        AvaloniaProperty.Register<LinearAxis, double?>(nameof(Minimum));
    public double? Minimum { get => GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }

    public static readonly StyledProperty<double?> MaximumProperty =
        AvaloniaProperty.Register<LinearAxis, double?>(nameof(Maximum));
    public double? Maximum { get => GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }

    public static readonly StyledProperty<double?> SpacingProperty =
        AvaloniaProperty.Register<LinearAxis, double?>(nameof(Spacing));
    public double? Spacing { get => GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }
}

public sealed class DateTimeAxis : CartesianAxis
{
    public static readonly StyledProperty<DateTimeOffset?> MinimumProperty =
        AvaloniaProperty.Register<DateTimeAxis, DateTimeOffset?>(nameof(Minimum));
    public DateTimeOffset? Minimum { get => GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }

    public static readonly StyledProperty<DateTimeOffset?> MaximumProperty =
        AvaloniaProperty.Register<DateTimeAxis, DateTimeOffset?>(nameof(Maximum));
    public DateTimeOffset? Maximum { get => GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }

    public static readonly StyledProperty<DateTimeIntervalType> IntervalTypeProperty =
        AvaloniaProperty.Register<DateTimeAxis, DateTimeIntervalType>(nameof(IntervalType));
    public DateTimeIntervalType IntervalType { get => GetValue(IntervalTypeProperty); set => SetValue(IntervalTypeProperty, value); }

    public static readonly StyledProperty<string> LabelFormatProperty =
        AvaloniaProperty.Register<DateTimeAxis, string>(nameof(LabelFormat), string.Empty);
    public string LabelFormat { get => GetValue(LabelFormatProperty); set => SetValue(LabelFormatProperty, value); }
}

public sealed class DataLabelOverride : AvaloniaObject
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<DataLabelOverride, string?>(nameof(Text));
    public string? Text { get => GetValue(TextProperty); set => SetValue(TextProperty, value); }

    public static readonly StyledProperty<IBrush?> BrushProperty =
        AvaloniaProperty.Register<DataLabelOverride, IBrush?>(nameof(Brush));
    public IBrush? Brush { get => GetValue(BrushProperty); set => SetValue(BrushProperty, value); }
}

public sealed class DataMarkerOverride : AvaloniaObject
{
    public static readonly StyledProperty<MarkerShape> ShapeProperty =
        AvaloniaProperty.Register<DataMarkerOverride, MarkerShape>(nameof(Shape), MarkerShape.Circle);
    public MarkerShape Shape { get => GetValue(ShapeProperty); set => SetValue(ShapeProperty, value); }

    public static readonly StyledProperty<IBrush?> BrushProperty =
        AvaloniaProperty.Register<DataMarkerOverride, IBrush?>(nameof(Brush));
    public IBrush? Brush { get => GetValue(BrushProperty); set => SetValue(BrushProperty, value); }
}

public class CartesianSeries : StyledElement
{
    public static readonly StyledProperty<string> TitleProperty =
        AvaloniaProperty.Register<CartesianSeries, string>(nameof(Title), string.Empty);
    public string Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    public static readonly StyledProperty<bool> IsVisibleProperty =
        AvaloniaProperty.Register<CartesianSeries, bool>(nameof(IsVisible), true);
    public bool IsVisible { get => GetValue(IsVisibleProperty); set => SetValue(IsVisibleProperty, value); }

    public static readonly StyledProperty<Samples?> XValuesProperty =
        AvaloniaProperty.Register<CartesianSeries, Samples?>(nameof(XValues));
    public Samples? XValues { get => GetValue(XValuesProperty); set => SetValue(XValuesProperty, value); }

    public static readonly StyledProperty<Samples?> YValuesProperty =
        AvaloniaProperty.Register<CartesianSeries, Samples?>(nameof(YValues));
    public Samples? YValues { get => GetValue(YValuesProperty); set => SetValue(YValuesProperty, value); }

    public static readonly StyledProperty<IBrush?> StrokeProperty =
        AvaloniaProperty.Register<CartesianSeries, IBrush?>(nameof(Stroke));
    public IBrush? Stroke { get => GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }

    public static readonly StyledProperty<double> StrokeThicknessProperty =
        AvaloniaProperty.Register<CartesianSeries, double>(nameof(StrokeThickness), 2.5);
    public double StrokeThickness { get => GetValue(StrokeThicknessProperty); set => SetValue(StrokeThicknessProperty, value); }

    public static readonly StyledProperty<StrokeDashStyle> StrokeDashStyleProperty =
        AvaloniaProperty.Register<CartesianSeries, StrokeDashStyle>(nameof(StrokeDashStyle));
    public StrokeDashStyle StrokeDashStyle { get => GetValue(StrokeDashStyleProperty); set => SetValue(StrokeDashStyleProperty, value); }

    public static readonly StyledProperty<bool> ShowDataLabelsProperty =
        AvaloniaProperty.Register<CartesianSeries, bool>(nameof(ShowDataLabels));
    public bool ShowDataLabels { get => GetValue(ShowDataLabelsProperty); set => SetValue(ShowDataLabelsProperty, value); }

    public static readonly StyledProperty<bool> ShowDataMarkersProperty =
        AvaloniaProperty.Register<CartesianSeries, bool>(nameof(ShowDataMarkers), true);
    public bool ShowDataMarkers { get => GetValue(ShowDataMarkersProperty); set => SetValue(ShowDataMarkersProperty, value); }

    public static readonly StyledProperty<MarkerShape> MarkerShapeProperty =
        AvaloniaProperty.Register<CartesianSeries, MarkerShape>(nameof(MarkerShape), MarkerShape.Circle);
    public MarkerShape MarkerShape { get => GetValue(MarkerShapeProperty); set => SetValue(MarkerShapeProperty, value); }

    public static readonly StyledProperty<IBrush?> DataLabelBrushProperty =
        AvaloniaProperty.Register<CartesianSeries, IBrush?>(nameof(DataLabelBrush));
    public IBrush? DataLabelBrush { get => GetValue(DataLabelBrushProperty); set => SetValue(DataLabelBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> DataMarkerBrushProperty =
        AvaloniaProperty.Register<CartesianSeries, IBrush?>(nameof(DataMarkerBrush));
    public IBrush? DataMarkerBrush { get => GetValue(DataMarkerBrushProperty); set => SetValue(DataMarkerBrushProperty, value); }

    public static readonly StyledProperty<CartesianAxis?> XAxisProperty =
        AvaloniaProperty.Register<CartesianSeries, CartesianAxis?>(nameof(XAxis));
    public CartesianAxis? XAxis { get => GetValue(XAxisProperty); set => SetValue(XAxisProperty, value); }

    public static readonly StyledProperty<CartesianAxis?> YAxisProperty =
        AvaloniaProperty.Register<CartesianSeries, CartesianAxis?>(nameof(YAxis));
    public CartesianAxis? YAxis { get => GetValue(YAxisProperty); set => SetValue(YAxisProperty, value); }

    public static readonly StyledProperty<ChartSeriesKind> KindProperty =
        AvaloniaProperty.Register<CartesianSeries, ChartSeriesKind>(nameof(Kind));
    public ChartSeriesKind Kind { get => GetValue(KindProperty); set => SetValue(KindProperty, value); }

    public AvaloniaDictionary<uint, DataLabelOverride> DataLabelOverrides { get; } = new();
    public AvaloniaDictionary<uint, DataMarkerOverride> DataMarkerOverrides { get; } = new();

    public CartesianSeries() { }

    public CartesianSeries(string title, IReadOnlyList<double> values, IBrush brush, ChartSeriesKind kind = ChartSeriesKind.Line)
    {
        Title = title;
        YValues = new Samples(values);
        Stroke = brush;
        Kind = kind;
    }
}

public sealed class ChartSeries(string Title, IReadOnlyList<double> Values, IBrush Brush,
    ChartSeriesKind Kind = ChartSeriesKind.Line) : CartesianSeries(Title, Values, Brush, Kind)
{
    public IReadOnlyList<double> Values => YValues?.ItemsSource as IReadOnlyList<double> ?? [];
    public IBrush? Brush => Stroke;
}

public class LineSeries : CartesianSeries { }

public class AreaSeries : CartesianSeries
{
    public static readonly StyledProperty<IBrush?> FillProperty =
        AvaloniaProperty.Register<AreaSeries, IBrush?>(nameof(Fill));
    public IBrush? Fill { get => GetValue(FillProperty); set => SetValue(FillProperty, value); }

    public AreaSeries() => Kind = ChartSeriesKind.Area;
}

public class BarSeries : CartesianSeries
{
    public static readonly StyledProperty<IBrush?> FillProperty =
        AvaloniaProperty.Register<BarSeries, IBrush?>(nameof(Fill));
    public IBrush? Fill { get => GetValue(FillProperty); set => SetValue(FillProperty, value); }

    public static readonly StyledProperty<BarOrientation> OrientationProperty =
        AvaloniaProperty.Register<BarSeries, BarOrientation>(nameof(Orientation), BarOrientation.Vertical);
    public BarOrientation Orientation { get => GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }

    public BarSeries()
    {
        Kind = ChartSeriesKind.Bar;
        ShowDataMarkers = false;
    }
}

