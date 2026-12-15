using System.Net;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using WinUI.Avalonia.Gallery;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class PlatformControlTests
{
    [AvaloniaFact]
    public void SwapChainRetainsLastFrameOnFailureAndKeepsOverlayInteractive()
    {
        var action = new Button { Content = "Pause", Margin = new Thickness(8) };
        int clicks = 0;
        action.Click += (_, _) => clicks++;
        var panel = new SwapChainBackgroundPanel { Width = 320, Height = 180, Children = { action } };
        var window = new Window { Width = 400, Height = 260, Content = panel };
        window.Show();
        try
        {
            window.UpdateLayout();
            using var mouse = panel.CreateCoreIndependentInputSource(InputPointerSourceDeviceKinds.Mouse);
            using var pen = panel.CreateCoreIndependentInputSource(InputPointerSourceDeviceKinds.Pen);
            Assert.Equal(new PixelSize(320, 180), panel.PixelSize);
            panel.Present(frame =>
            {
                var bytes = Enumerable.Repeat((byte)0xFF, frame.RowBytes * frame.Size.Height).ToArray();
                System.Runtime.InteropServices.Marshal.Copy(bytes, 0, frame.Address, bytes.Length);
            });
            Assert.Throws<ArithmeticException>(() => panel.Present(_ => throw new ArithmeticException()));
            using var snapshot = new global::Avalonia.Media.Imaging.RenderTargetBitmap(new PixelSize(320, 180));
            snapshot.Render(panel);
            var pixel = System.Runtime.InteropServices.Marshal.AllocHGlobal(4);
            try
            {
                snapshot.CopyPixels(new PixelRect(280, 140, 1, 1), pixel, 4, 4);
                Assert.Equal(-1, System.Runtime.InteropServices.Marshal.ReadInt32(pixel));
            }
            finally { System.Runtime.InteropServices.Marshal.FreeHGlobal(pixel); }
            var point = action.TranslatePoint(new Point(14, 12), window)!.Value;
            window.MouseMove(point);
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            Assert.Equal(1, clicks);
            var events = new List<InputPointerEventKind>();
            while (mouse.Samples.TryRead(out var sample)) events.Add(sample.Kind);
            Assert.Contains(InputPointerEventKind.Pressed, events);
            Assert.Contains(InputPointerEventKind.Released, events);
            Assert.False(pen.Samples.TryRead(out _));
            var changes = 0;
            panel.CompositionScaleChanged += (_, _) => changes++;
            panel.RenderTransform = new global::Avalonia.Media.ScaleTransform(0.5, 0.75);
            panel.Width = 288;
            window.UpdateLayout();
            Assert.Equal(1, changes);
            Assert.Equal(new PixelSize(144, 135), panel.PixelSize);
            window.Content = null;
            window.UpdateLayout();
            Assert.True(pen.Samples.Completion.IsCompleted);
            Assert.Throws<InvalidOperationException>(() => panel.Present(_ => { }));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void VideoPresenterCopiesEachPaddedRowAndReusesItsSurface()
    {
        var presenter = new MediaPlayerPresenter();
        var frame = new byte[64];
        frame[0] = 9;
        frame[32] = 27;
        presenter.Present(frame, 3, 2, 32);
        var bitmap = Assert.IsType<global::Avalonia.Media.Imaging.WriteableBitmap>(presenter.Source);
        using (var pixels = bitmap.Lock())
        {
            Assert.Equal(9, System.Runtime.InteropServices.Marshal.ReadByte(pixels.Address));
            Assert.Equal(27, System.Runtime.InteropServices.Marshal.ReadByte(pixels.Address + pixels.RowBytes));
        }
        presenter.Present(frame, 3, 2, 32);
        Assert.Same(bitmap, presenter.Source);
        presenter.Present(frame, 4, 2, 32);
        Assert.NotSame(bitmap, presenter.Source);
        ((IDisposable)presenter.Source!).Dispose();
    }

    [AvaloniaFact]
    public async Task LocalVideoDeliversFramesAfterPresenterAttachment()
    {
        var player = new MediaPlayerElement { Source = Path.Combine(AppContext.BaseDirectory, "Assets", "sample.mp4") };
        var window = new Window { Width = 400, Height = 280, Content = player };
        window.Show();
        try
        {
            var presenter = window.GetVisualDescendants().OfType<MediaPlayerPresenter>().Single();
            Assert.Same(player.MediaPlayer, presenter.MediaPlayer);
            player.MediaPlayer.Volume = 0;
            player.MediaPlayer.Play();
            for (int i = 0; i < 120 && presenter.Source is null; i++) await Task.Delay(50);
            Assert.NotNull(presenter.Source);
            player.MediaPlayer.Stop();
            Assert.Null(presenter.Source);
        }
        finally
        {
            window.Close();
            player.MediaPlayer.Dispose();
        }
    }

    [AvaloniaFact]
    public void AllCatalogImagesDecode()
    {
        foreach (var item in GalleryCatalog.Groups.SelectMany(group => group.Items))
        {
            var image = GalleryAssets.LoadControlImage(item);
            Assert.True(image?.PixelSize is { Width: > 0, Height: > 0 }, item.Image);
        }
    }

    [AvaloniaFact]
    public async Task WebViewInitializationReportsUnsupportedHostAndHonorsClose()
    {
        var browser = new WebView2();
        Exception? reported = null;
        browser.CoreWebView2Initialized += (_, e) => reported = e.Exception;
        var pending = browser.EnsureCoreWebView2Async();
        Assert.Same(pending, browser.EnsureCoreWebView2Async());
        var owner = new Window { Content = browser };
        owner.Show();
        try
        {
            var error = await Assert.ThrowsAsync<PlatformNotSupportedException>(() => pending);
            Assert.Same(error, reported);
            Assert.Null(browser.CoreWebView2);
            browser.Close();
            browser.Close();
            Assert.Throws<ObjectDisposedException>(() => browser.NavigateToString("<p>Closed</p>"));
        }
        finally { owner.Close(); }
    }

    [AvaloniaFact]
    public async Task ClosingAnUnattachedWebViewCancelsItsPendingController()
    {
        var browser = new WebView2();
        Assert.Throws<ArgumentException>(() => browser.Source = new Uri("relative", UriKind.Relative));
        var request = browser.EnsureCoreWebView2Async();
        browser.Close();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => request);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(35.68, 139.69)]
    [InlineData(-33.87, 151.21)]
    [InlineData(-82.25, -179.50)]
    public void ProjectionAndCursorAnchoredZoomAreReversible(double latitude, double longitude)
    {
        var camera = new MapCamera(new Geopoint(10, 179), 2.5, new Size(660, 400));
        var place = new Geopoint(latitude, longitude);
        var point = camera.PixelAt(place);
        var restored = camera.LocationAt(point).Position;
        Assert.Equal(latitude, restored.Latitude, 8);
        Assert.Equal(longitude, restored.Longitude, 8);
        var anchor = new Point(480, 190);
        var zoomed = camera with { Center = camera.Recenter(anchor, anchor, 5), Zoom = 5 };
        var stable = zoomed.PixelAt(camera.LocationAt(anchor));
        Assert.Equal(anchor.X, stable.X, 8);
        Assert.Equal(anchor.Y, stable.Y, 8);
        Assert.Contains(camera.Tiles(), t => t.Key.X == 0);
        Assert.Contains(camera.Tiles(), t => t.Key.X == 3);
    }

    [AvaloniaFact]
    public void MapsTrackLayerChangesAndPointerInput()
    {
        var layer = new MapElementsLayer();
        var map = new MapControl { Center = new Geopoint(10, 12), ZoomLevel = 3, Layers = { layer } };
        var window = new Window { Width = 600, Height = 360, Content = map };
        window.Show();
        try
        {
            var icon = new MapIcon { Location = map.Center, Title = "Center" };
            var events = new List<string>();
            map.MapElementClick += (_, e) => { Assert.Same(icon, e.Element); events.Add("map"); };
            layer.MapElementClick += (_, e) => { Assert.Equal(icon.Location, e.Location); events.Add("layer"); };
            layer.MapElements.Add(icon);
            window.UpdateLayout();
            var pin = map.GetVisualDescendants().OfType<Button>().Single(b => b.Tag == icon);
            var center = pin.TranslatePoint(new Point(16, 16), window)!.Value;
            Assert.Equal(300, center.X, 1);
            Assert.Equal(180, center.Y, 1);
            window.MouseDown(center, MouseButton.Left);
            window.MouseUp(center, MouseButton.Left);
            Assert.Equal(["layer", "map"], events);
            icon.Location = new Geopoint(10, 20);
            window.UpdateLayout();
            Assert.True(pin.TranslatePoint(default, window)!.Value.X > center.X);
            var original = map.Center;
            window.MouseDown(new Point(100, 150), MouseButton.Left);
            window.MouseMove(new Point(170, 150));
            window.MouseUp(new Point(170, 150), MouseButton.Left);
            Assert.True(map.Center.Position.Longitude < original.Position.Longitude);
            map.Focus();
            window.KeyPressQwerty(PhysicalKey.Equal, RawInputModifiers.None);
            Assert.Equal(4, map.ZoomLevel);
            map.Layers.Clear();
            Assert.DoesNotContain(map.GetVisualDescendants().OfType<Button>(), b => b.Tag == icon);
            map.InteractiveControlsVisible = false;
            using var pixels = window.CaptureRenderedFrame();
            Assert.NotNull(pixels);
        }
        finally { window.Close(); }
    }

    private sealed class TileHandler : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];
        public bool Fail { get; set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var uri = request.RequestUri!;
            Assert.Equal("atlas.microsoft.com", uri.Host);
            Assert.DoesNotContain("sample-secret", uri.ToString());
            Assert.Equal("sample-secret", request.Headers.GetValues("subscription-key").Single());
            Requests.Add(uri.PathAndQuery);
            if (Fail) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden));
            HttpContent content = uri.AbsolutePath.EndsWith("/attribution", StringComparison.Ordinal)
                ? new StringContent("""{"copyrights":["<a>&copy; Atlas</a>"]}""")
                : new StreamContent(AssetLoader.Open(new Uri("avares://WinUI.Avalonia.Gallery/Assets/ControlImages/Canvas.png")));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }

    [AvaloniaFact]
    public async Task MapServiceLoadsAttributionBeforeTilesAndCancelsObsoleteViews()
    {
        var handler = new TileHandler();
        using var client = new HttpClient(handler);
        using var service = new MapTileService(client);
        var camera = new MapCamera(new Geopoint(0, 0), 0, new Size(200, 160));
        string? error = null;
        var canceled = service.LoadAsync(camera with { Zoom = 6 }, "sample-secret", false, () => { }, e => error = e);
        await service.LoadAsync(camera, "sample-secret", true, () => { }, e => error = e);
        await canceled;
        Assert.Null(error);
        Assert.Equal("© Atlas", service.Attribution);
        Assert.Equal(2, handler.Requests.Count);
        Assert.StartsWith("/map/attribution?", handler.Requests[0]);
        Assert.Contains("microsoft.base.darkgrey", handler.Requests[1]);
        Assert.NotNull(service.GetTile(new MapTile(0, 0, 0)));
        await service.LoadAsync(camera, "sample-secret", true, () => { }, e => error = e);
        Assert.Equal(2, handler.Requests.Count);
        handler.Fail = true;
        await service.LoadAsync(camera, "sample-secret", false, () => { }, e => error = e);
        Assert.Contains("403", error);
        Assert.DoesNotContain("sample-secret", error);
        Assert.Null(service.GetTile(new MapTile(0, 0, 0)));
    }
}
