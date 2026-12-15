using Avalonia;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.Gallery;

public partial class GalleryScrollViewerPage : UserControl
{
    private bool _syncingZoom;

    public GalleryScrollViewerPage()
    {
        InitializeComponent();
        BuildSchedule();
        ZoomValue.Text = "400%";
    }

    private void OnScrollViewerLoaded(object? sender, RoutedEventArgs e)
    {
        if (ScrollViewerControl.ZoomFactor == 1) ScrollViewerControl.ZoomToFactor(4);
        _syncingZoom = true;
        ZoomSlider.Value = ScrollViewerControl.ZoomFactor;
        _syncingZoom = false;
    }

    private void OnViewChanged(object? sender, ScrollViewerViewChangedEventArgs e)
    {
        ZoomValue.Text = $"{ScrollViewerControl.ZoomFactor * 100:0}%";
        if (_syncingZoom)
            return;
        _syncingZoom = true;
        ZoomSlider.Value = ScrollViewerControl.ZoomFactor;
        _syncingZoom = false;
    }

    private void OnZoomModeChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ScrollViewerControl is null)
            return;
        ScrollViewerControl.ZoomMode = ZoomModeComboBox.SelectedIndex == 1
            ? ZoomMode.Enabled
            : ZoomMode.Disabled;
        if (ZoomSlider is null || FitImage is null) return;
        ZoomSlider.IsEnabled = FitImage.IsEnabled = ScrollViewerControl.ZoomMode == ZoomMode.Enabled;
        if (!ZoomSlider.IsEnabled) ScrollViewerControl.ZoomToFactor(2);
    }

    private void OnZoomSliderChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (ScrollViewerControl is null || _syncingZoom)
            return;
        ScrollViewerControl.ChangeView(null, null, (float)e.NewValue, true);
    }

    private void OnHorizontalModeChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ScrollViewerControl is not null)
            ScrollViewerControl.HorizontalScrollMode = ToScrollMode(HorizontalModeComboBox.SelectedIndex);
    }

    private void OnVerticalModeChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ScrollViewerControl is not null)
            ScrollViewerControl.VerticalScrollMode = ToScrollMode(VerticalModeComboBox.SelectedIndex);
    }

    private void OnHorizontalBarChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ScrollViewerControl is not null)
            ScrollViewerControl.HorizontalScrollBarVisibility = ToBarVisibility(HorizontalBarComboBox.SelectedIndex);
    }

    private void OnVerticalBarChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ScrollViewerControl is not null)
            ScrollViewerControl.VerticalScrollBarVisibility = ToBarVisibility(VerticalBarComboBox.SelectedIndex);
    }

    private static ScrollMode ToScrollMode(int index) => index switch
    {
        1 => ScrollMode.Enabled,
        2 => ScrollMode.Auto,
        _ => ScrollMode.Disabled,
    };

    private static ScrollBarVisibility ToBarVisibility(int index) => index switch
    {
        1 => ScrollBarVisibility.Auto,
        2 => ScrollBarVisibility.Hidden,
        3 => ScrollBarVisibility.Visible,
        _ => ScrollBarVisibility.Disabled,
    };

    private void FitImageToViewer(object? sender, RoutedEventArgs e)
    {
        var view = ScrollViewerControl;
        if (view.Content is not Image { Source: { } source }) return;
        var scale = Math.Min(view.ViewportWidth / source.Size.Width, view.ViewportHeight / source.Size.Height);
        view.ChangeView(0, 0, (float)scale);
    }

    private void BuildSchedule()
    {
        const double day = 136, hour = 48;
        string[] days = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"];
        const int slots = 10;
        var times = new StackPanel();
        var dates = new StackPanel { Orientation = Orientation.Horizontal };
        var cells = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        foreach (var name in days) dates.Children.Add(Cell(name, day, 40, true));
        for (var row = 0; row < slots; row++)
        {
            times.Children.Add(Cell($"{9 + row:00}:00", 80, hour, true));
            var strip = new StackPanel { Orientation = Orientation.Horizontal };
            for (int column = 0; column < days.Length; column++)
            {
                var label = (row, column) switch
                {
                    (0, 0) => "Planning", (0, 3) => "Stand-up", (1, 1) => "Research",
                    (1, 4) => "Team sync", (2, 0) => "Prototype", (2, 2) => "Design review",
                    (2, 5) => "Workshop", (3, 3) => "Lunch", (4, 1) => "Testing",
                    (4, 4) => "Release", (5, 0) => "Interview", (5, 6) => "Open studio",
                    (6, 2) => "Review", (7, 1) => "Team sync", (8, 3) => "Demo",
                    (9, 4) => "Retrospective", (9, 6) => "Exhibition", _ => ""
                };
                strip.Children.Add(Cell(label, day, hour, false));
            }
            cells.Children.Add(strip);
        }
        Schedule.TopLeftHeader = Cell("Time", 80, 40, true);
        Schedule.LeftHeader = times;
        Schedule.TopHeader = dates;
        Schedule.Content = cells;
    }

    private static Border Cell(string text, double width, double height, bool header)
    {
        var cell = new Border { Width = width, Height = height, BorderThickness = new Thickness(0, 0, 1, 1) };
        cell.Bind(Border.BorderBrushProperty, new DynamicResourceExtension("CardStrokeColorDefaultBrush"));
        if (header) cell.Bind(Border.BackgroundProperty, new DynamicResourceExtension("SolidBackgroundFillColorBaseBrush"));
        if (text.Length == 0) return cell;
        var label = new TextBlock
        {
            Text = text, FontSize = 13, VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center, FontWeight = header ? FontWeight.SemiBold : FontWeight.Normal
        };
        if (header) cell.Child = label;
        else
        {
            var slot = new Border { Child = label, CornerRadius = new CornerRadius(4), Margin = new Thickness(4) };
            slot.Bind(Border.BackgroundProperty, new DynamicResourceExtension("AccentFillColorDefaultBrush"));
            label.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("TextOnAccentFillColorPrimaryBrush"));
            cell.Child = slot;
        }
        return cell;
    }
}
