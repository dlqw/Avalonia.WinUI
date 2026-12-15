using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SkiaSharp;
using WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public partial class BoundDataView : UserControl
{
    public BoundDataView() => InitializeComponent();
}

public class ChartTests
{
    private static SKBitmap Frame(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        using var rendered = window.CaptureRenderedFrame();
        using var buffer = new MemoryStream();
        rendered!.Save(buffer);
        return SKBitmap.Decode(buffer.ToArray());
    }

    private static List<Point> Red(SKBitmap frame)
    {
        List<Point> result = [];
        for (var y = 0; y < frame.Height; y++)
        for (var x = 0; x < frame.Width; x++)
        {
            var c = frame.GetPixel(x, y);
            if (c.Red > 200 && c.Green < 60 && c.Blue < 60) result.Add(new(x, y));
        }
        return result;
    }

    [AvaloniaFact]
    public void AxamlBindsSeriesSamplesAndColumns()
    {
        var data = new ObservableCollection<double> { 22, 35, 52 };
        var view = new BoundDataView
        {
            DataContext = new
            {
                Labels = new Samples(new[] { "Mon", "Tue", "Wed" }), Usage = new Samples(data),
                Limit = new Samples(new[] { 80, 80, 80 }),
                Entries = new[] { new TableTests.Row(1, "Editor"), new TableTests.Row(2, "Browser") }
            }
        };
        var window = new Window { Content = view, Width = 640, Height = 500 };
        window.Show();
        try
        {
            using var frame = Frame(window);
            var chart = view.FindControl<Chart>("Trends")!;
            Assert.Same(data, chart.Series[0].YValues?.ItemsSource);
            chart.SelectedIndex = 2;
            Assert.Contains("Usage 52", AutomationProperties.GetHelpText(chart));
            data[2] = 63;
            Assert.Contains("Usage 63", AutomationProperties.GetHelpText(chart));
            chart.Series[0].IsVisible = false;
            Assert.DoesNotContain("Usage", AutomationProperties.GetHelpText(chart));
            chart.Series[1].IsVisible = false;
            Assert.Equal(-1, chart.SelectedIndex);
            var table = view.FindControl<TableView>("Records")!;
            Assert.Equal(2, table.Columns.Count);
            Assert.Contains(table.GetVisualDescendants().OfType<TextBlock>(), x => x.Text == "Editor");
            Assert.True(table.ToggleSortDirection(table.Columns[0]));
            table.Select(0);
            Assert.Equal(2, ((TableTests.Row)table.SelectedItem!).Id);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void CalendarPositionsAndIndependentPointOverridesReachTheFrame()
    {
        var first = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var series = new LineSeries
        {
            XValues = new Samples(new[] { first, first.AddDays(1), first.AddDays(10) }),
            YValues = new Samples(new double[] { 10, 40, 60 }), Stroke = Brushes.Blue,
            ShowDataMarkers = false, StrokeDashStyle = StrokeDashStyle.DashDot
        };
        series.DataMarkerOverrides[1] = new DataMarkerOverride { Brush = Brushes.Red, Shape = MarkerShape.Square };
        var chart = new Chart
        {
            Axes = { new DateTimeAxis { IntervalType = DateTimeIntervalType.Day, LabelFormat = "MM/dd" },
                new LinearAxis { Minimum = 0, Maximum = 80, Spacing = 20 } },
            Series = { series }, ShowLegend = false
        };
        var window = new Window { Content = chart, Width = 600, Height = 300 };
        window.Show();
        try
        {
            using var frame = Frame(window);
            var dots = Red(frame);
            Assert.InRange(dots.Count, 16, 80);
            Assert.InRange(dots.Average(p => p.X), 80, 125);
            var point = dots[0];
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            Assert.Equal(1, chart.SelectedIndex);
            series.DataMarkerOverrides[1].Brush = Brushes.Green;
            using var green = Frame(window);
            Assert.Empty(Red(green));
            series.DataLabelOverrides[2] = new DataLabelOverride { Text = "Peak", Brush = Brushes.Red };
            using var label = Frame(window);
            Assert.NotEmpty(Red(label));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void HorizontalBarsFollowZeroAndReverseWhenCategoriesChange()
    {
        var axis = new CategoryAxis();
        var bar = new BarSeries
        {
            Orientation = BarOrientation.Horizontal, Fill = Brushes.Red,
            XValues = new Samples(new[] { "First", "Second" }), YValues = new Samples(new[] { -5, 7 })
        };
        var chart = new Chart
        {
            Axes = { new LinearAxis { Minimum = -10, Maximum = 10 }, axis }, Series = { bar }, ShowLegend = false
        };
        var window = new Window { Width = 500, Height = 300, Content = chart };
        window.Show();
        try
        {
            using var frame = Frame(window);
            var points = Red(frame);
            Assert.True(points.Count > 1000);
            Assert.All(points.Where(p => p.Y < 120), p => Assert.True(p.X > 250));
            Assert.All(points.Where(p => p.Y > 180), p => Assert.True(p.X < 290));
            axis.SortOrder = SortOrder.Descending;
            using var reversed = Frame(window);
            var changed = Red(reversed);
            Assert.Contains(changed, p => p.Y < 120 && p.X < 245);
            Assert.Contains(changed, p => p.Y > 180 && p.X > 320);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void GapsDoNotConnectAndOldSampleSubscriptionsAreReleased()
    {
        var old = new ObservableCollection<double> { 5, double.NaN, 5 };
        var line = new LineSeries { Stroke = Brushes.Red, ShowDataMarkers = false, YValues = new Samples(old) };
        var chart = new Chart { Series = { line }, ShowLegend = false };
        var window = new Window { Width = 480, Height = 240, Content = chart };
        window.Show();
        try
        {
            using var missing = Frame(window);
            Assert.Empty(Red(missing));
            line.YValues = new Samples(new[] { 1, 3 });
            chart.SelectedIndex = 1;
            old.Clear();
            Assert.Equal(1, chart.SelectedIndex);
            using var valid = Frame(window);
            Assert.NotEmpty(Red(valid));
        }
        finally { window.Close(); }
    }
}
