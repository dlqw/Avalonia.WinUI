using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Metadata;
using Avalonia.Threading;
using Avalonia.Utilities;

namespace WinUI.Avalonia.Controls;

public partial class Chart : Control, IWeakEventSubscriber<AvaloniaPropertyChangedEventArgs>,
    IWeakEventSubscriber<NotifyCollectionChangedEventArgs>
{
    public static readonly StyledProperty<bool> ShowLegendProperty =
        AvaloniaProperty.Register<Chart, bool>(nameof(ShowLegend), true);
    public static readonly StyledProperty<bool> ShowMarkersProperty =
        AvaloniaProperty.Register<Chart, bool>(nameof(ShowMarkers), true);
    public static readonly StyledProperty<bool> ShowDataLabelsProperty =
        AvaloniaProperty.Register<Chart, bool>(nameof(ShowDataLabels));
    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<Chart, double>(nameof(Minimum), double.NaN);
    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<Chart, double>(nameof(Maximum), double.NaN);
    public static readonly StyledProperty<int> SelectedIndexProperty =
        AvaloniaProperty.Register<Chart, int>(nameof(SelectedIndex), -1,
            defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay,
            coerce: (o, i) => Math.Clamp(i, -1, ((Chart)o).Count - 1));

    public bool ShowLegend { get => GetValue(ShowLegendProperty); set => SetValue(ShowLegendProperty, value); }
    public bool ShowMarkers { get => GetValue(ShowMarkersProperty); set => SetValue(ShowMarkersProperty, value); }
    public bool ShowDataLabels { get => GetValue(ShowDataLabelsProperty); set => SetValue(ShowDataLabelsProperty, value); }
    public double Minimum { get => GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public int SelectedIndex { get => GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }
    public static readonly StyledProperty<string> LegendTitleProperty =
        AvaloniaProperty.Register<Chart, string>(nameof(LegendTitle), string.Empty);
    public string LegendTitle { get => GetValue(LegendTitleProperty); set => SetValue(LegendTitleProperty, value); }

    [Content]
    public ObservableCollection<CartesianSeries> Series { get; } = [];
    public ObservableCollection<Axis> Axes { get; } = [];
    public ObservableCollection<Samples> Data { get; } = [];
    public ObservableCollection<string> Categories { get; } = [];

    private sealed record Trace(CartesianSeries Series, ChartScale X, ChartScale Y, object?[] Labels,
        object?[] Values, bool Horizontal)
    {
        public int Count => Math.Min(Labels.Length, Values.Length);
        public bool Bars => Series.Kind == ChartSeriesKind.Bar;
        public ChartScale Independent => Horizontal ? Y : X;
        public ChartScale Dependent => Horizontal ? X : Y;
    }

    private readonly HashSet<AvaloniaObject> _watched = [];
    private readonly HashSet<INotifyCollectionChanged> _collections = [];
    private readonly List<Trace> _traces = [];
    private readonly List<ChartScale> _horizontal = [];
    private readonly List<ChartScale> _vertical = [];
    private bool _rebuilding;
    private int Count => _traces.Select(s => s.Count).DefaultIfEmpty().Max();
    private Rect _plot;

    static Chart()
    {
        FocusableProperty.OverrideDefaultValue<Chart>(true);
        AffectsRender<Chart>(ShowLegendProperty, LegendTitleProperty, ShowMarkersProperty, ShowDataLabelsProperty,
            MinimumProperty, MaximumProperty, SelectedIndexProperty);
    }

    public Chart()
    {
        ClipToBounds = true;
        Data.CollectionChanged += CollectionChanged;
        Series.CollectionChanged += CollectionChanged;
        Axes.CollectionChanged += CollectionChanged;
        Categories.CollectionChanged += CollectionChanged;
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
    }

    private void CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => DataChanged();

    void IWeakEventSubscriber<AvaloniaPropertyChangedEventArgs>.OnEvent(object? sender, WeakEvent ev,
        AvaloniaPropertyChangedEventArgs e) => DataChanged();

    void IWeakEventSubscriber<NotifyCollectionChangedEventArgs>.OnEvent(object? sender, WeakEvent ev,
        NotifyCollectionChangedEventArgs e) => DataChanged();

    private void DataChanged()
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(DataChanged);
            return;
        }
        if (_rebuilding) return;
        _rebuilding = true;
        try
        {
            WatchInputs();
            CalculateScales();
            CoerceValue(SelectedIndexProperty);
            UpdateDescription();
            InvalidateVisual();
        }
        finally { _rebuilding = false; }
    }

    // Keep samples bindable in AXAML. Series can reference a shared sample without acquiring ownership.
    private void WatchInputs()
    {
        HashSet<AvaloniaObject> nodes = [.. Data, .. Axes, .. Series];
        HashSet<INotifyCollectionChanged> collections = [];
        foreach (var series in Series)
        {
            if (series.XValues is { } x) nodes.Add(x);
            if (series.YValues is { } y) nodes.Add(y);
            if (series.XAxis is { } xAxis) nodes.Add(xAxis);
            if (series.YAxis is { } yAxis) nodes.Add(yAxis);
            collections.Add(series.DataLabelOverrides);
            collections.Add(series.DataMarkerOverrides);
            nodes.UnionWith(series.DataLabelOverrides.Values);
            nodes.UnionWith(series.DataMarkerOverrides.Values);
        }
        foreach (var source in nodes.OfType<Samples>())
            if (source.ItemsSource is INotifyCollectionChanged observable) collections.Add(observable);
        foreach (var old in _collections.Except(collections).ToArray())
        {
            WeakEvents.CollectionChanged.Unsubscribe(old, this);
            _collections.Remove(old);
        }
        foreach (var collection in collections)
            if (_collections.Add(collection)) WeakEvents.CollectionChanged.Subscribe(collection, this);
        foreach (var old in _watched.Except(nodes).ToArray())
        {
            WeakEvents.AvaloniaPropertyChanged.Unsubscribe(old, this);
            if (old is StyledElement child && child.Parent == this) LogicalChildren.Remove(child);
            _watched.Remove(old);
        }
        foreach (var node in nodes)
        {
            if (!_watched.Add(node)) continue;
            if (node is StyledElement { Parent: null } child) LogicalChildren.Add(child);
            WeakEvents.AvaloniaPropertyChanged.Subscribe(node, this);
        }
    }

    private void CalculateScales()
    {
        _traces.Clear();
        _horizontal.Clear();
        _vertical.Clear();
        var categories = new CategoryAxis { GridLines = GridLines.None };
        var numbers = new LinearAxis
        {
            Minimum = double.IsFinite(Minimum) ? Minimum : null, Maximum = double.IsFinite(Maximum) ? Maximum : null
        };
        ChartScale Get(List<ChartScale> axes, CartesianAxis axis)
        {
            var scale = axes.FirstOrDefault(s => s.Axis == axis);
            if (scale is not null) return scale;
            axes.Add(scale = new ChartScale(axis));
            return scale;
        }
        Dictionary<Samples, object?[]> cache = [];
        object?[] Read(Samples? sample)
        {
            if (sample?.ItemsSource is null) return [];
            if (!cache.TryGetValue(sample, out var values))
                cache[sample] = values = sample.ItemsSource.Cast<object?>().ToArray();
            return values;
        }
        var defaults = Axes.OfType<CartesianAxis>().ToArray();
        foreach (var series in Series.Where(s => s.IsVisible))
        {
            var horizontal = series is BarSeries { Orientation: BarOrientation.Horizontal };
            var x = Get(_horizontal, series.XAxis ?? defaults.ElementAtOrDefault(0) ?? (horizontal ? (CartesianAxis)numbers : categories));
            var y = Get(_vertical, series.YAxis ?? defaults.ElementAtOrDefault(1) ?? (horizontal ? (CartesianAxis)categories : numbers));
            var swap = horizontal && series.XValues is not null && x.Axis is LinearAxis && y.Axis is CategoryAxis &&
                       Read(series.XValues).FirstOrDefault() is not string;
            var values = Read(swap ? series.XValues : series.YValues);
            var labelSource = swap ? series.YValues : series.XValues;
            var labels = labelSource is not null ? Read(labelSource) :
                Enumerable.Range(0, values.Length).Select(i => i < Categories.Count ? (object)Categories[i] : i + 1).ToArray();
            _traces.Add(new(series, x, y, labels, values, horizontal));
        }
        foreach (var scale in _horizontal.Concat(_vertical))
        {
            var independent = _traces.Where(s => s.Independent == scale).ToArray();
            var dependent = _traces.Where(s => s.Dependent == scale).ToArray();
            scale.SetRange(independent.SelectMany(t => t.Labels.Take(t.Count))
                .Concat(dependent.SelectMany(t => t.Values.Take(t.Count))),
                dependent.Length != 0, independent.Any(t => t.Bars));
        }
    }

    protected override Size MeasureOverride(Size availableSize) => new(420, 280);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedIndexProperty) UpdateDescription();
        else if (change.Property == MinimumProperty || change.Property == MaximumProperty) DataChanged();
    }

    private void UpdateDescription()
    {
        var i = SelectedIndex;
        var selected = _traces.Where(t => i >= 0 && i < t.Count && double.IsFinite(ChartScale.Number(t.Values[i]))).ToArray();
        var text = selected.Length == 0 ? "" : selected[0].Labels[i] + "   " + string.Join("   ", selected
            .Select(t => $"{t.Series.Title} {ChartScale.Number(t.Values[i]):0.##}"));
        AutomationProperties.SetHelpText(this, text);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var point = e.GetPosition(this);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || !_plot.Contains(point) || Count == 0) return;
        Focus();
        var trace = _traces.MaxBy(t => t.Count)!;
        var fraction = trace.Horizontal ? (_plot.Bottom - point.Y) / _plot.Height : (point.X - _plot.Left) / _plot.Width;
        var nearest = Enumerable.Range(0, trace.Count)
            .MinBy(i => Math.Abs(trace.Independent.Position(trace.Labels[i]) - fraction));
        SetCurrentValue(SelectedIndexProperty, nearest);
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        int? index = e.Key switch
        {
            Key.Left or Key.Down => Math.Max(0, SelectedIndex - 1),
            Key.Right or Key.Up => SelectedIndex + 1,
            Key.Home => 0,
            Key.End => Count - 1,
            Key.Escape => -1,
            _ => null
        };
        if (index is null) return;
        SetCurrentValue(SelectedIndexProperty, index.Value);
        e.Handled = true;
    }
}
