using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Media.Imaging;

namespace WinUI.Avalonia.Controls;

internal sealed class MapTileService(HttpClient client) : IDisposable
{
    private readonly Dictionary<MapTile, Bitmap> _cache = [];
    private readonly SemaphoreSlim _requests = new(6);
    private CancellationTokenSource? _pending;
    private string? _credential;
    private bool _dark;

    public string? Attribution { get; private set; }
    public Bitmap? GetTile(MapTile key) => Attribution is null ? null : _cache.GetValueOrDefault(key);

    public void Dispose()
    {
        _pending?.Cancel();
        _pending = null;
        foreach (var image in _cache.Values) image.Dispose();
        _cache.Clear();
        _credential = null;
        Attribution = null;
    }

    public async Task LoadAsync(MapCamera camera, string token, bool dark, Action onChanged, Action<string> onError)
    {
        if (_credential != token || _dark != dark)
        {
            Dispose();
            _credential = token;
            _dark = dark;
        }
        _pending?.Cancel();
        using var request = new CancellationTokenSource();
        _pending = request;
        var cancellation = request.Token;
        try
        {
            await Task.Delay(120, cancellation);
            var visible = camera.Tiles().Select(tile => tile.Key).ToHashSet();
            if (visible.Count == 0) return;
            var missing = visible.Where(key => !_cache.ContainsKey(key)).ToArray();
            if (missing.Length == 0 && Attribution is not null && _cache.Count == visible.Count) return;
            var layer = dark ? "microsoft.base.darkgrey" : "microsoft.base.road";
            var zoom = visible.First().Zoom;
            var count = 1 << zoom;
            var sw = MapCamera.Unproject(new Point(visible.Min(t => t.X), visible.Max(t => t.Y) + 1) / count, false).Position;
            var ne = MapCamera.Unproject(new Point(visible.Max(t => t.X) + 1, visible.Min(t => t.Y)) / count, false).Position;
            var bounds = FormattableString.Invariant($"{sw.Longitude},{sw.Latitude},{ne.Longitude},{ne.Latitude}");
            var options = $"api-version=2024-04-01&tilesetId={layer}&zoom={zoom}";
            using var info = await GetAsync($"attribution?{options}&bounds={bounds}", token, cancellation);
            using var json = JsonDocument.Parse(info);
            if (!json.RootElement.TryGetProperty("copyrights", out var notices) ||
                notices.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException("Missing map attribution.");
            var credits = notices.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String)
                .Select(e => WebUtility.HtmlDecode(Regex.Replace(e.GetString()!, "<[^>]*>", ""))).Distinct();
            var label = string.Join(" · ", credits);
            if (string.IsNullOrWhiteSpace(label)) throw new InvalidDataException("Empty map attribution.");
            cancellation.ThrowIfCancellationRequested();

            foreach (var stale in _cache.Keys.Except(visible).ToArray())
            {
                _cache[stale].Dispose();
                _cache.Remove(stale);
            }
            Attribution = label;
            onChanged();
            var tasks = missing.Select(async tile =>
            {
                await _requests.WaitAsync(cancellation);
                try
                {
                    using var data = await GetAsync($"tile?{options}&x={tile.X}&y={tile.Y}&tileSize=256", token, cancellation);
                    cancellation.ThrowIfCancellationRequested();
                    _cache[tile] = new Bitmap(data);
                    onChanged();
                }
                finally { _requests.Release(); }
            });
            await Task.WhenAll(tasks);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
        catch (Exception error) when (error is HttpRequestException or IOException or JsonException or
                                      InvalidDataException or ArgumentException or FormatException or OperationCanceledException)
        {
            if (!cancellation.IsCancellationRequested)
            {
                var message = error is HttpRequestException { StatusCode: { } status }
                    ? $"Azure Maps returned HTTP {(int)status}."
                    : "Azure Maps could not load the requested area.";
                onError(message);
            }
        }
        finally
        {
            if (ReferenceEquals(_pending, request)) _pending = null;
        }
    }

    private async Task<Stream> GetAsync(string path, string token, CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://atlas.microsoft.com/map/" + path);
        request.Headers.Add("subscription-key", token);
        using var response = await client.SendAsync(request, cancellation);
        response.EnsureSuccessStatusCode();
        return new MemoryStream(await response.Content.ReadAsByteArrayAsync(cancellation), writable: false);
    }
}
