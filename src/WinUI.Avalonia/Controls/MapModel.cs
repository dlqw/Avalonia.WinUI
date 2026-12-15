using Avalonia;
using Avalonia.Collections;
using Avalonia.Metadata;

namespace WinUI.Avalonia.Controls;

public readonly record struct BasicGeoposition(double Latitude, double Longitude, double Altitude = 0);

public sealed record Geopoint
{
    public BasicGeoposition Position { get; }

    public Geopoint(double latitude, double longitude) : this(new BasicGeoposition(latitude, longitude)) { }

    public Geopoint(BasicGeoposition position)
    {
        if (!double.IsFinite(position.Latitude) || Math.Abs(position.Latitude) > 90 ||
            !double.IsFinite(position.Longitude) || Math.Abs(position.Longitude) > 180 ||
            !double.IsFinite(position.Altitude))
            throw new ArgumentOutOfRangeException(nameof(position), "Expected finite WGS84 coordinates.");
        Position = position;
    }
}

public class MapLayer : AvaloniaObject { }
public class MapElement : AvaloniaObject { }

public class MapIcon : MapElement
{
    public static readonly StyledProperty<Geopoint?> LocationProperty =
        AvaloniaProperty.Register<MapIcon, Geopoint?>(nameof(Location));

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<MapIcon, string?>(nameof(Title));

    public Geopoint? Location { get => GetValue(LocationProperty); set => SetValue(LocationProperty, value); }
    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
}

public class MapElementsLayer : MapLayer
{
    [Content] public AvaloniaList<MapElement> MapElements { get; } = [];
    public event EventHandler<MapElementClickEventArgs>? MapElementClick;
    internal void RaiseClick(MapElementClickEventArgs args) => MapElementClick?.Invoke(this, args);
}

public sealed class MapElementClickEventArgs(MapElement element, Geopoint location) : EventArgs
{
    public MapElement Element { get; } = element;
    public Geopoint Location { get; } = location;
}

public sealed class MapControlMapServiceErrorOccurredEventArgs(string diagnosticMessage) : EventArgs
{
    public string DiagnosticMessage { get; } = diagnosticMessage;
}

// All projection calculations use normalized world coordinates until the final transform.
internal readonly record struct MapCamera(Geopoint Center, double Zoom, Size Size)
{
    private const double LatitudeLimit = 85.0511287798066;
    public double WorldSize => 256 * Math.Pow(2, Zoom);
    public Point Origin => Project(Center.Position) * WorldSize - new Point(Size.Width / 2, Size.Height / 2);

    public static Point Project(BasicGeoposition point)
    {
        double latitude = Math.Clamp(point.Latitude, -LatitudeLimit, LatitudeLimit) * Math.PI / 180;
        return new Point((point.Longitude + 180) / 360,
            Math.Clamp((1 - Math.Asinh(Math.Tan(latitude)) / Math.PI) / 2, 0, 1));
    }

    public static Geopoint Unproject(Point world, bool wrap = true)
    {
        var x = wrap ? world.X - Math.Floor(world.X) : Math.Clamp(world.X, 0, 1);
        var y = Math.Clamp(world.Y, 0, 1);
        return new Geopoint(Math.Atan(Math.Sinh(Math.PI * (1 - 2 * y))) * 180 / Math.PI, x * 360 - 180);
    }

    public Geopoint LocationAt(Point pixel) => Unproject((Origin + pixel) / WorldSize);

    public Geopoint Recenter(Point oldAnchor, Point newAnchor, double newZoom)
    {
        var center = new Point(Size.Width / 2, Size.Height / 2);
        return Unproject((Origin + oldAnchor) / WorldSize - (newAnchor - center) / (256 * Math.Pow(2, newZoom)));
    }

    public Point PixelAt(Geopoint location)
    {
        var p = Project(location.Position) * WorldSize - Origin;
        return p.WithX(p.X - WorldSize * Math.Round((p.X - Size.Width / 2) / WorldSize));
    }

    public IEnumerable<(MapTile Key, Rect Destination)> Tiles()
    {
        var zoom = (int)Math.Floor(Zoom);
        var count = 1 << zoom;
        var span = WorldSize / count;
        var origin = Origin;
        var firstRow = Math.Max(0, (int)Math.Floor(origin.Y / span));
        var lastRow = Math.Min(count, (int)Math.Ceiling((origin.Y + Size.Height) / span));
        var firstColumn = (int)Math.Floor(origin.X / span);
        var lastColumn = (int)Math.Ceiling((origin.X + Size.Width) / span);
        for (var row = firstRow; row < lastRow; row++)
        for (var col = firstColumn; col < lastColumn; col++)
            yield return (new MapTile(zoom, ((col % count) + count) % count, row),
                new Rect(col * span - origin.X, row * span - origin.Y, span, span));
    }
}

internal readonly record struct MapTile(int Zoom, int X, int Y);
