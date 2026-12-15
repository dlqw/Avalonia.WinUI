using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

public sealed class MediaThumbnailDeferral : IDisposable
{
    private Action? _release;
    internal MediaThumbnailDeferral(Action release) => _release = release;
    public void Complete() => Interlocked.Exchange(ref _release, null)?.Invoke();
    public void Dispose() => Complete();
}

public sealed class MediaTransportControlsThumbnailRequestedEventArgs : EventArgs
{
    private int _pending = 1;
    private bool _sealed;
    private byte[]? _bytes;
    private readonly Action<byte[]> _present;

    internal MediaTransportControlsThumbnailRequestedEventArgs(TimeSpan position, Action<byte[]> present)
    {
        Position = position;
        _present = present;
    }

    public TimeSpan Position { get; }

    public void SetThumbnailImage(Stream source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (Volatile.Read(ref _pending) <= 0) throw new InvalidOperationException("The thumbnail request has completed.");
        using var buffer = new MemoryStream();
        source.CopyTo(buffer);
        _bytes = buffer.ToArray();
    }

    public MediaThumbnailDeferral GetDeferral()
    {
        if (_sealed) throw new InvalidOperationException("Request a deferral inside ThumbnailRequested.");
        Interlocked.Increment(ref _pending);
        return new MediaThumbnailDeferral(Release);
    }

    internal void Seal()
    {
        _sealed = true;
        Release();
    }

    private void Release()
    {
        if (Interlocked.Decrement(ref _pending) != 0 || _bytes is not { Length: > 0 } image) return;
        if (Dispatcher.UIThread.CheckAccess()) _present(image);
        else Dispatcher.UIThread.Post(() => _present(image));
    }
}

public partial class MediaTransportControls
{
    private Border? _preview;
    private OverlayLayer? _previewLayer;
    private double _previewX;
    private Bitmap? _thumbnail;
    internal Bitmap? Thumbnail => _thumbnail;
    private long _previewId;
    private int _previewSecond = -1;

    private void OnScrub(object? sender, PointerEventArgs e)
    {
        if (_timeline is not { IsEnabled: true } slider || MediaPlayer is not { } media || _hidden) return;
        double x = Math.Clamp(e.GetPosition(slider).X, 0, slider.Bounds.Width);
        var fraction = Math.Clamp((x - 10) / Math.Max(1, slider.Bounds.Width - 20), 0, 1);
        if (slider.FlowDirection == FlowDirection.RightToLeft ^ slider.IsDirectionReversed) fraction = 1 - fraction;
        var at = media.Duration * fraction;
        _previewX = x;
        if (_preview is not null && _previewSecond == (int)at.TotalSeconds)
        {
            PositionPreview();
            return;
        }
        ClearThumbnail();
        _previewSecond = (int)at.TotalSeconds;
        var id = _previewId;
        var image = new Image { IsVisible = false, MaxWidth = 160, MaxHeight = 90, Stretch = Stretch.Uniform };
        var time = new AvTextBlock { Text = Format(at), Foreground = Brushes.White, TextAlignment = TextAlignment.Center };
        if (OverlayLayer.GetOverlayLayer(slider) is not { } layer) return;
        _previewLayer = layer;
        _preview = new Border
        {
            Name = "MediaSeekPreview",
            IsHitTestVisible = false,
            CornerRadius = new CornerRadius(5),
            Padding = new Thickness(8, 5),
            Background = new SolidColorBrush(Color.FromArgb(238, 26, 26, 26)),
            Child = new StackPanel { Spacing = 5, Children = { image, time } }
        };
        layer.Children.Add(_preview);
        _preview.SizeChanged += OnPreviewSizeChanged;
        _preview.Measure(layer.Bounds.Size);
        PositionPreview();
        if (ThumbnailRequested is null) return;
        var args = new MediaTransportControlsThumbnailRequestedEventArgs(at, bytes =>
        {
            if (id != _previewId) return;
            using var stream = new MemoryStream(bytes, writable: false);
            try { _thumbnail = Bitmap.DecodeToWidth(stream, 160); }
            catch (ArgumentException) { return; }
            catch (InvalidDataException) { return; }
            image.Source = _thumbnail;
            image.IsVisible = true;
            _preview?.Measure(layer.Bounds.Size);
            PositionPreview();
        });
        try { ThumbnailRequested.Invoke(this, args); }
        finally { args.Seal(); }
    }

    private void OnPreviewSizeChanged(object? sender, SizeChangedEventArgs e) => PositionPreview();

    private void PositionPreview()
    {
        if (_previewLayer is not { } layer || _preview is not { } box || _timeline is not { } slider ||
            slider.TranslatePoint(new Point(_previewX, 0), layer) is not { } anchor) return;
        var size = box.DesiredSize;
        double left = Math.Clamp(anchor.X - size.Width / 2, 0, Math.Max(0, layer.Bounds.Width - size.Width));
        double top = anchor.Y - size.Height - 4;
        if (top < 0 && anchor.Y + slider.Bounds.Height + size.Height + 4 <= layer.Bounds.Height)
            top = anchor.Y + slider.Bounds.Height + 4;
        Canvas.SetLeft(box, left);
        Canvas.SetTop(box, Math.Clamp(top, 0, Math.Max(0, layer.Bounds.Height - size.Height)));
    }

    private void OnScrubExit(object? sender, PointerEventArgs e) => ClearThumbnail();

    private void ClearThumbnail()
    {
        ++_previewId;
        _previewSecond = -1;
        if (_preview is not null)
        {
            _preview.SizeChanged -= OnPreviewSizeChanged;
            _previewLayer?.Children.Remove(_preview);
        }
        _previewLayer = null;
        _preview = null;
        _thumbnail?.Dispose();
        _thumbnail = null;
    }
}
