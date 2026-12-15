using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

/// <summary>Displays video from a player owned by the application or MediaPlayerElement.</summary>
public class MediaPlayerPresenter : Image
{
    public static readonly StyledProperty<MediaPlayer?> MediaPlayerProperty =
        AvaloniaProperty.Register<MediaPlayerPresenter, MediaPlayer?>(nameof(MediaPlayer));

    public static readonly StyledProperty<bool> IsFullWindowProperty =
        AvaloniaProperty.Register<MediaPlayerPresenter, bool>(nameof(IsFullWindow));

    public MediaPlayer? MediaPlayer
    {
        get => GetValue(MediaPlayerProperty);
        set => SetValue(MediaPlayerProperty, value);
    }

    public bool IsFullWindow
    {
        get => GetValue(IsFullWindowProperty);
        set => SetValue(IsFullWindowProperty, value);
    }

    private WriteableBitmap? _frame;
    private MediaPlayer? _listening;
    private Window? _window;
    private WindowState _before;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == MediaPlayerProperty && this.IsAttachedToVisualTree())
            Subscribe(MediaPlayer);
        if (change.Property == IsFullWindowProperty)
            SetFullWindow(IsFullWindow);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Subscribe(MediaPlayer);
        SetFullWindow(IsFullWindow);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Subscribe(null);
        SetFullWindow(false);
        base.OnDetachedFromVisualTree(e);
    }

    private void SetFullWindow(bool full)
    {
        if (full && _window is null && TopLevel.GetTopLevel(this) is Window window && window.WindowState != WindowState.FullScreen)
        {
            _window = window;
            _before = window.WindowState;
            window.WindowState = WindowState.FullScreen;
        }
        else if (!full && _window is { } previous)
        {
            _window = null;
            if (previous.WindowState == WindowState.FullScreen) previous.WindowState = _before;
        }
    }

    private void Subscribe(MediaPlayer? player)
    {
        if (_listening == player) return;
        if (_listening is not null)
        {
            _listening.SoftwareFrameArrived -= Present;
            _listening.StateChanged -= PlaybackChanged;
        }
        ClearFrame();
        _listening = player;
        if (player is not null)
        {
            player.SoftwareFrameArrived += Present;
            player.StateChanged += PlaybackChanged;
        }
    }

    private void PlaybackChanged(object? sender, MediaPlaybackState state)
    {
        if (state is MediaPlaybackState.Opening or MediaPlaybackState.Stopped or MediaPlaybackState.Failed)
            ClearFrame();
    }

    private void ClearFrame()
    {
        Source = null;
        _frame?.Dispose();
        _frame = null;
    }

    internal event Action? FramePresented;

    internal void Present(byte[] buffer, int width, int height, int stride)
    {
        if (width <= 0 || height <= 0 || stride < width * 4L ||
            (height - 1L) * stride + width * 4L > buffer.LongLength) return;
        if (_frame is null || _frame.PixelSize.Width != width || _frame.PixelSize.Height != height)
        {
            ClearFrame();
            _frame = new WriteableBitmap(new PixelSize(width, height), new Vector(96, 96),
                PixelFormat.Bgra8888, AlphaFormat.Opaque);
        }

        using (var pixels = _frame.Lock())
        {
            var rowBytes = width * 4;
            if (rowBytes == stride && stride == pixels.RowBytes)
                Marshal.Copy(buffer, 0, pixels.Address, rowBytes * height);
            else
                for (var y = 0; y < height; y++)
                    Marshal.Copy(buffer, y * stride, pixels.Address + y * pixels.RowBytes, rowBytes);
        }

        if (Source != _frame) Source = _frame;
        InvalidateVisual();
        FramePresented?.Invoke();
    }
}
