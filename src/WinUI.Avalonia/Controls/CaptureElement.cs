using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace WinUI.Avalonia.Controls;

/// <summary>
/// Camera or live source preview with photo capture. The preview is a
/// MediaPlayerElement; a host can pass a LibVLC capture MRL such as dshow:// or
/// any supported stream. Snapshot capture uses LibVLC's decoded frame pipeline.
/// </summary>
public sealed class CaptureFailedEventArgs : EventArgs
{
    public CaptureFailedEventArgs(string message, bool isPermissionDenied)
    {
        Message = message;
        IsPermissionDenied = isPermissionDenied;
    }

    public string Message { get; }

    public bool IsPermissionDenied { get; }
}

public class CaptureElement : ContentControl
{
    public static readonly StyledProperty<string?> SourceProperty =
        AvaloniaProperty.Register<CaptureElement, string?>(nameof(Source));

    public static readonly StyledProperty<bool> IsMirroringProperty =
        AvaloniaProperty.Register<CaptureElement, bool>(nameof(IsMirroring));

    public static readonly StyledProperty<Stretch> StretchProperty =
        AvaloniaProperty.Register<CaptureElement, Stretch>(nameof(Stretch), Stretch.Uniform);

    private bool _settingSource;
    private readonly ScaleTransform _mirrorTransform = new(-1, 1);

    public CaptureElement()
    {
        Preview = new MediaPlayerElement
        {
            AreTransportControlsEnabled = false,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Stretch,
            VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Stretch,
        };
        Content = Preview;
        HorizontalContentAlignment = global::Avalonia.Layout.HorizontalAlignment.Stretch;
        VerticalContentAlignment = global::Avalonia.Layout.VerticalAlignment.Stretch;
        Preview.MediaPlayer.Volume = 0;
        Preview.MediaPlayer.StateChanged += OnPreviewStateChanged;
    }

    public event EventHandler<CaptureFailedEventArgs>? PreviewFailed;

    private void OnPreviewStateChanged(object? sender, MediaPlaybackState state)
    {
        if (state != MediaPlaybackState.Failed)
            return;
        var message = Preview.MediaPlayer.InitializationError ?? "The capture device could not be opened.";
        var permission = message.Contains("permission", StringComparison.OrdinalIgnoreCase)
            || message.Contains("access", StringComparison.OrdinalIgnoreCase)
            || message.Contains("denied", StringComparison.OrdinalIgnoreCase);
        PreviewFailed?.Invoke(this, new CaptureFailedEventArgs(message, permission));
    }

    public MediaPlayerElement Preview { get; }

    public bool IsPreviewing => Preview.MediaPlayer.IsPlaying;

    public string? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public bool IsMirroring
    {
        get => GetValue(IsMirroringProperty);
        set => SetValue(IsMirroringProperty, value);
    }

    public Stretch Stretch
    {
        get => GetValue(StretchProperty);
        set => SetValue(StretchProperty, value);
    }

    public static IReadOnlyList<CaptureDevice> AvailableDevices => MediaPlayer.DiscoverCaptureDevices();

    public static bool OpenCameraPrivacySettings()
    {
        if (!OperatingSystem.IsWindows())
            return false;
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:privacy-webcam") { UseShellExecute = true });
            return true;
        }
        catch
        {
            return false;
        }
    }

    public void SwitchCamera(CaptureDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);
        StartPreview(device.Mrl, device.Options.ToArray());
    }

    public void StartPreview(string source, params string[] options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(source);
        _settingSource = true;
        try { SetCurrentValue(SourceProperty, source); }
        finally { _settingSource = false; }
        Preview.MediaPlayer.Open(source, options);
        Preview.MediaPlayer.Play();
        if (Preview.MediaPlayer.InitializationError is { } error)
        {
            PreviewFailed?.Invoke(this, new CaptureFailedEventArgs(
                error,
                error.Contains("permission", StringComparison.OrdinalIgnoreCase) ||
                error.Contains("access", StringComparison.OrdinalIgnoreCase) ||
                error.Contains("denied", StringComparison.OrdinalIgnoreCase)));
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopPreview();
        base.OnDetachedFromVisualTree(e);
    }

    public void StopPreview()
    {
        Preview.MediaPlayer.Stop();
    }

    public Task<string?> CapturePhotoAsync(string fileName) =>
        Preview.MediaPlayer.TakeSnapshotAsync(fileName);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SourceProperty && !_settingSource)
        {
            if (!string.IsNullOrWhiteSpace(Source)) StartPreview(Source);
            else StopPreview();
        }
        else if (change.Property == StretchProperty)
        {
            Preview.Stretch = change.GetNewValue<Stretch>();
        }
        else if (change.Property == IsMirroringProperty)
        {
            if (change.NewValue is true)
            {
                Preview.RenderTransform = _mirrorTransform;
                Preview.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
            }
            else
            {
                Preview.RenderTransform = null;
            }
        }
    }
}
