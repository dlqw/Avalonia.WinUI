using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.Gallery;

internal static partial class ExtendedSamples
{
    private static GalleryExampleSpec Map()
    {
        var layer = new MapElementsLayer();
        var map = new MapControl { Height = 364, Layers = { layer } };
        var views = new (string Region, Geopoint Center, double Zoom, MapIcon[] Cities)[]
        {
            ("Asia Pacific", new(2, 126), 2.25,
            [
                new() { Title = "Singapore", Location = new(1.35, 103.82) },
                new() { Title = "Manila", Location = new(14.60, 120.98) },
                new() { Title = "Tokyo", Location = new(35.68, 139.69) },
                new() { Title = "Sydney", Location = new(-33.87, 151.21) },
                new() { Title = "Bangkok", Location = new(13.75, 100.50) }
            ]),
            ("Europe", new(50, 10), 3.65,
            [
                new() { Title = "London", Location = new(51.51, -0.13) },
                new() { Title = "Madrid", Location = new(40.42, -3.70) },
                new() { Title = "Rome", Location = new(41.90, 12.50) },
                new() { Title = "Berlin", Location = new(52.52, 13.40) },
                new() { Title = "Stockholm", Location = new(59.33, 18.07) }
            ]),
            ("North America", new(40, -99), 2.95,
            [
                new() { Title = "Seattle", Location = new(47.61, -122.33) },
                new() { Title = "Los Angeles", Location = new(34.05, -118.24) },
                new() { Title = "New York", Location = new(40.71, -74.01) },
                new() { Title = "Mexico City", Location = new(19.43, -99.13) }
            ])
        };
        var regions = new Controls.ComboBox { Width = 176, ItemsSource = views.Select(v => v.Region).ToArray() };
        var markers = new CheckBox { Content = "Markers", IsChecked = true };
        var buttons = new CheckBox { Content = "Zoom controls", IsChecked = true };
        var reset = new Button { Content = "Reset view" };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var zoom = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        var actions = new WrapPanel { Children = { regions, reset, markers, buttons, zoom } };
        foreach (var child in actions.Children) child.Margin = new Thickness(0, 0, 16, 8);
        void ChangeRegion()
        {
            if (regions.SelectedIndex < 0) return;
            var region = views[regions.SelectedIndex];
            map.Center = region.Center;
            map.ZoomLevel = region.Zoom;
            layer.MapElements.Clear();
            layer.MapElements.AddRange(region.Cities);
            status.Text = "Select a marker to see its location. Drag to pan or use the wheel to zoom.";
        }
        map.PropertyChanged += (_, e) =>
        {
            if (e.Property == MapControl.ZoomLevelProperty) zoom.Text = $"Zoom {map.ZoomLevel:0.##}";
        };
        markers.IsCheckedChanged += (_, _) =>
        {
            if (markers.IsChecked == true) map.Layers.Add(layer);
            else map.Layers.Remove(layer);
        };
        buttons.IsCheckedChanged += (_, _) => map.InteractiveControlsVisible = buttons.IsChecked == true;
        regions.SelectionChanged += (_, _) => ChangeRegion();
        reset.Click += (_, _) => ChangeRegion();
        map.MapElementClick += (_, e) => status.Text =
            $"{((MapIcon)e.Element).Title}    {e.Location.Position.Latitude:F2}°, {e.Location.Position.Longitude:F2}°";
        regions.SelectedIndex = 0;
        var sample = new StackPanel { Spacing = 8, Children = { actions, map, status } };
        return new("Explore cities on an offline map", sample, StretchSample: true, Source: """
            <winui:MapControl x:Name="Map" Height="364" ZoomLevel="2.25">
              <winui:MapElementsLayer x:Name="Cities" />
            </winui:MapControl>
            """);
    }
}
