using System.Collections.Specialized;
using System.Text.Json;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Metadata;
using Avalonia.Styling;
using Avalonia.Utilities;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

public class MapControl : Control, IWeakEventSubscriber<NotifyCollectionChangedEventArgs>,
    IWeakEventSubscriber<AvaloniaPropertyChangedEventArgs>
{
    private static readonly HttpClient Maps = new(new HttpClientHandler { AllowAutoRedirect = false })
        { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = 4 * 1024 * 1024 };
    private static readonly Lazy<Geometry> Coastlines = new(BuildLand);
    private const string OfflineCredit = "Natural Earth";
    private readonly MapTileService _service;
    private readonly Canvas _pins = new();
    private readonly StackPanel _buttons = new()
    {
        Spacing = 4, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Right,
        Margin = new Thickness(12)
    };
    private readonly AvTextBlock _attribution = new()
    {
        FontSize = 11, Padding = new Thickness(6, 2), TextWrapping = TextWrapping.Wrap,
        Text = OfflineCredit, Foreground = Brushes.White, Background = Brush.Parse("#C91A2434"),
        VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Right,
        IsHitTestVisible = false
    };
    private readonly List<(MapElementsLayer Layer, MapIcon Icon, Button Pin)> _markers = [];
    private readonly HashSet<MapElementsLayer> _layers = [];
    private readonly HashSet<MapIcon> _icons = [];
    private readonly Dictionary<IPointer, Point> _contacts = [];
    private MapCamera Camera => new(Center, ZoomLevel, Bounds.Size);

    public static readonly StyledProperty<Geopoint> CenterProperty =
        AvaloniaProperty.Register<MapControl, Geopoint>(nameof(Center), new Geopoint(0, 0),
            defaultBindingMode: BindingMode.TwoWay, validate: value => value is not null);

    public static readonly StyledProperty<double> ZoomLevelProperty =
        AvaloniaProperty.Register<MapControl, double>(nameof(ZoomLevel), 1,
            defaultBindingMode: BindingMode.TwoWay, validate: double.IsFinite,
            coerce: (_, value) => Math.Clamp(value, 0, 22));

    public static readonly StyledProperty<bool> InteractiveControlsVisibleProperty =
        AvaloniaProperty.Register<MapControl, bool>(nameof(InteractiveControlsVisible), true);

    public static readonly StyledProperty<string?> MapServiceTokenProperty =
        AvaloniaProperty.Register<MapControl, string?>(nameof(MapServiceToken),
            validate: token => token is null || !token.Any(char.IsControl));

    public Geopoint Center { get => GetValue(CenterProperty); set => SetValue(CenterProperty, value); }
    public double ZoomLevel { get => GetValue(ZoomLevelProperty); set => SetValue(ZoomLevelProperty, value); }
    public string? MapServiceToken { get => GetValue(MapServiceTokenProperty); set => SetValue(MapServiceTokenProperty, value); }
    public bool InteractiveControlsVisible
    {
        get => GetValue(InteractiveControlsVisibleProperty);
        set => SetValue(InteractiveControlsVisibleProperty, value);
    }

    [Content] public AvaloniaList<MapLayer> Layers { get; } = [];
    public event EventHandler<MapElementClickEventArgs>? MapElementClick;
    public event EventHandler<MapControlMapServiceErrorOccurredEventArgs>? MapServiceErrorOccurred;

    public MapControl() : this(Maps) { }

    internal MapControl(HttpClient client)
    {
        _service = new MapTileService(client);
        ClipToBounds = true;
        Focusable = true;
        foreach (var child in new Control[] { _pins, _buttons, _attribution })
        {
            LogicalChildren.Add(child);
            VisualChildren.Add(child);
        }
        foreach (var (label, symbol, delta) in new[] { ("Zoom in", "+", 1), ("Zoom out", "−", -1) })
        {
            var button = new Button
            {
                Content = symbol, Width = 34, Height = 34, MinWidth = 0,
                Padding = default, FontSize = 20, FontWeight = FontWeight.SemiBold
            };
            AutomationProperties.SetName(button, label);
            ToolTip.SetTip(button, label);
            button.Click += (_, _) => SetCurrentValue(ZoomLevelProperty, ZoomLevel + delta);
            _buttons.Children.Add(button);
        }
        Layers.CollectionChanged += (_, _) => RebuildMarkers();
        ActualThemeVariantChanged += (_, _) => Refresh();
        SizeChanged += (_, _) => Refresh();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Refresh();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _contacts.Clear();
        _service.Dispose();
        _attribution.Text = OfflineCredit;
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == CenterProperty || change.Property == ZoomLevelProperty || change.Property == MapServiceTokenProperty)
            Refresh();
        else if (change.Property == InteractiveControlsVisibleProperty)
            _buttons.IsVisible = InteractiveControlsVisible;
    }

    private void RebuildMarkers()
    {
        foreach (var layer in _layers) WeakEvents.CollectionChanged.Unsubscribe(layer.MapElements, this);
        foreach (var icon in _icons) WeakEvents.AvaloniaPropertyChanged.Unsubscribe(icon, this);
        _layers.Clear();
        _icons.Clear();
        _pins.Children.Clear();
        _markers.Clear();
        foreach (var layer in Layers.OfType<MapElementsLayer>())
        {
            if (_layers.Add(layer)) WeakEvents.CollectionChanged.Subscribe(layer.MapElements, this);
            foreach (var icon in layer.MapElements.OfType<MapIcon>())
            {
                if (_icons.Add(icon)) WeakEvents.AvaloniaPropertyChanged.Subscribe(icon, this);
                var pin = new Button
                {
                    Classes = { "accent" }, Content = new SymbolIcon { Symbol = Symbol.MapPin, FontSize = 16 },
                    Width = 32, Height = 32, Padding = default, MinWidth = 0, CornerRadius = new CornerRadius(16),
                    Tag = icon
                };
                pin.Click += (_, _) =>
                {
                    if (icon.Location is not { } location) return;
                    var args = new MapElementClickEventArgs(icon, location);
                    layer.RaiseClick(args);
                    MapElementClick?.Invoke(this, args);
                };
                _markers.Add((layer, icon, pin));
                _pins.Children.Add(pin);
            }
        }
        UpdatePins();
    }

    void IWeakEventSubscriber<NotifyCollectionChangedEventArgs>.OnEvent(object? sender, WeakEvent ev,
        NotifyCollectionChangedEventArgs e) => RebuildMarkers();

    void IWeakEventSubscriber<AvaloniaPropertyChangedEventArgs>.OnEvent(object? sender, WeakEvent ev,
        AvaloniaPropertyChangedEventArgs e) => UpdatePins();

    private void UpdatePins()
    {
        var camera = Camera;
        foreach (var (_, icon, pin) in _markers)
        {
            if (icon.Location is not { } location)
            {
                pin.IsVisible = false;
                continue;
            }
            var p = camera.PixelAt(location);
            pin.IsVisible = new Rect(Bounds.Size).Inflate(16).Contains(p);
            Canvas.SetLeft(pin, p.X - 16);
            Canvas.SetTop(pin, p.Y - 16);
            var name = icon.Title ?? FormattableString.Invariant($"{location.Position.Latitude:F4}, {location.Position.Longitude:F4}");
            AutomationProperties.SetName(pin, name);
            ToolTip.SetTip(pin, name);
        }
    }

    private void Refresh()
    {
        InvalidateVisual();
        UpdatePins();
        _buttons.Children[0].IsEnabled = ZoomLevel < 22;
        _buttons.Children[1].IsEnabled = ZoomLevel > 0;
        if (!this.IsAttachedToVisualTree() || string.IsNullOrWhiteSpace(MapServiceToken) ||
            Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            _service.Dispose();
            _attribution.Text = OfflineCredit;
            return;
        }
        _ = _service.LoadAsync(Camera, MapServiceToken, ActualThemeVariant == ThemeVariant.Dark,
            () =>
            {
                _attribution.Text = $"{OfflineCredit} · {_service.Attribution}";
                InvalidateVisual();
            },
            message => MapServiceErrorOccurred?.Invoke(this, new(message)));
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in VisualChildren.Cast<Control>()) child.Measure(availableSize);
        return new Size(Math.Min(320, availableSize.Width), Math.Min(240, availableSize.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in VisualChildren.Cast<Control>()) child.Arrange(new Rect(finalSize));
        return finalSize;
    }

    private static Geometry BuildLand()
    {
        using var resource = typeof(MapControl).Assembly.GetManifestResourceStream("WinUI.Avalonia.Land")!;
        using var document = JsonDocument.Parse(resource);
        var geometry = new StreamGeometry();
        using var path = geometry.Open();
        path.SetFillRule(FillRule.EvenOdd);
        foreach (var feature in document.RootElement.GetProperty("features").EnumerateArray())
        foreach (var ring in feature.GetProperty("geometry").GetProperty("coordinates").EnumerateArray())
        {
            var start = true;
            foreach (var point in ring.EnumerateArray())
            {
                var p = MapCamera.Project(new BasicGeoposition(point[1].GetDouble(), point[0].GetDouble())) * 4096;
                if (start) path.BeginFigure(p, true);
                else path.LineTo(p);
                start = false;
            }
            if (!start) path.EndFigure(true);
        }
        return geometry;
    }

    public override void Render(DrawingContext context)
    {
        var camera = Camera;
        var dark = ActualThemeVariant == ThemeVariant.Dark;
        var ocean = Brush.Parse(dark ? "#142D45" : "#B5D8F2");
        var land = Brush.Parse(dark ? "#375464" : "#E8F1E1");
        var outline = Brush.Parse(dark ? "#668693" : "#A5BEB2");
        var rect = new Rect(Bounds.Size);
        using var clip = context.PushClip(rect);
        context.FillRectangle(ocean, rect);
        var origin = camera.Origin;
        var span = camera.WorldSize;
        var scale = span / 4096;
        for (var turn = Math.Floor(origin.X / span); turn * span < origin.X + rect.Width; turn++)
        {
            using var transform = context.PushTransform(Matrix.CreateScale(scale, scale) *
                Matrix.CreateTranslation(turn * span - origin.X, -origin.Y));
            context.DrawGeometry(land, new Pen(outline, 0.6 / scale), Coastlines.Value);
        }
        if (_service.Attribution is null) return;
        foreach (var (tile, destination) in camera.Tiles())
            if (_service.GetTile(tile) is { } image) context.DrawImage(image, destination);
    }

    public Geopoint GetLocationFromOffset(Point point) => Camera.LocationAt(point);
    public Point GetOffsetFromLocation(Geopoint location) => Camera.PixelAt(location);

    private void ChangeView(Point from, Point to, double zoom)
    {
        zoom = Math.Clamp(zoom, 0, 22);
        var next = Camera.Recenter(from, to, zoom);
        SetCurrentValue(ZoomLevelProperty, zoom);
        SetCurrentValue(CenterProperty, next);
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (e.Handled || e.Delta.Y == 0) return;
        var anchor = e.GetPosition(this);
        ChangeView(anchor, anchor, ZoomLevel + e.Delta.Y);
        e.Handled = true;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Handled || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || _contacts.Count >= 2) return;
        Focus();
        var p = e.GetPosition(this);
        if (e.ClickCount == 2) ChangeView(p, p, ZoomLevel + 1);
        _contacts[e.Pointer] = p;
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_contacts.TryGetValue(e.Pointer, out var old)) return;
        var point = e.GetPosition(this);
        _contacts[e.Pointer] = point;
        if (_contacts.Count == 1) ChangeView(old, point, ZoomLevel);
        else
        {
            var other = _contacts.First(kv => kv.Key != e.Pointer).Value;
            var distance = Math.Max(1, ((Vector)(point - other)).Length);
            var previous = Math.Max(1, ((Vector)(old - other)).Length);
            ChangeView((old + other) / 2, (point + other) / 2, ZoomLevel + Math.Log2(distance / previous));
        }
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_contacts.Remove(e.Pointer)) return;
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        _contacts.Remove(e.Pointer);
        base.OnPointerCaptureLost(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled) return;
        var center = new Rect(Bounds.Size).Center;
        switch (e.Key)
        {
            case Key.Add or Key.OemPlus: ChangeView(center, center, ZoomLevel + 1); break;
            case Key.Subtract or Key.OemMinus: ChangeView(center, center, ZoomLevel - 1); break;
            case Key.Left: ChangeView(center, center + new Point(64, 0), ZoomLevel); break;
            case Key.Right: ChangeView(center, center - new Point(64, 0), ZoomLevel); break;
            case Key.Up: ChangeView(center, center + new Point(0, 64), ZoomLevel); break;
            case Key.Down: ChangeView(center, center - new Point(0, 64), ZoomLevel); break;
            default: return;
        }
        e.Handled = true;
    }
}
