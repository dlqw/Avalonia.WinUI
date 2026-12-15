using Avalonia.Threading;
using System;
using System.Buffers;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using VlcMedia = LibVLCSharp.Shared.Media;
using VlcMediaParseOptions = LibVLCSharp.Shared.MediaParseOptions;
using VlcMediaPlayer = LibVLCSharp.Shared.MediaPlayer;
using VlcCore = LibVLCSharp.Shared.LibVLC;
using VlcDiscoverer = LibVLCSharp.Shared.MediaDiscoverer;
using VlcDiscovererCategory = LibVLCSharp.Shared.MediaDiscovererCategory;
using VlcMetadata = LibVLCSharp.Shared.MetadataType;
using VlcSlaveType = LibVLCSharp.Shared.MediaSlaveType;

namespace WinUI.Avalonia.Controls;

public sealed record CaptureDevice(string Name, string Mrl, IReadOnlyList<string> Options);

public sealed record MediaAudioTrack(int Id, string Name);

public sealed record MediaSubtitleTrack(int Id, string Name);

public enum MediaPlaybackState
{
    None,
    Opening,
    Buffering,
    Playing,
    Paused,
    Stopped,
    Ended,
    Failed
}

/// <summary>
/// Thin WinUI-shaped media player over LibVLC. The native player is created
/// lazily and reports initialization failures through InitializationError so a
/// host without LibVLC binaries can still render the transport surface.
/// </summary>
public sealed class MediaPlayer : IDisposable
{
    private static readonly object CoreGate = new();
    private static VlcCore? _core;
    private static string? _initializationError;
    private static bool _initialized;

    private VlcMediaPlayer? _player;
    private VlcMedia? _media;
    private IntPtr _videoBuffer;
    private IntPtr _videoBufferRaw;
    private int _videoWidth;
    private int _videoHeight;
    private int _videoStride;
    private int _videoFramePending;
    private int _videoGeneration;
    private EventHandler<LibVLCSharp.Shared.MediaParsedChangedEventArgs>? _parsedHandler;
    private long _parsedDuration;
    private volatile bool _disposed;
    private int _playbackId;
    private TimeSpan? _pendingSeek;
    private double _playbackRate = 1;
    private int _volume = 100;
    private bool _volumeSet;
    private bool _pauseOnStart;
    private bool _playRequested;

    internal event Action<byte[], int, int, int>? SoftwareFrameArrived;

    public MediaPlayer()
    {
        EnsureInitialized();
        if (_core is null)
            return;

        _player = new VlcMediaPlayer(_core);
        _player.EnableKeyInput = false;
        _player.EnableMouseInput = false;
        _player.Playing += (_, _) => PublishState(MediaPlaybackState.Playing);
        _player.Paused += (_, _) => PublishState(MediaPlaybackState.Paused);
        _player.Stopped += (_, _) => PublishState(MediaPlaybackState.Stopped);
        _player.Opening += (_, _) => PublishState(MediaPlaybackState.Opening);
        _player.Buffering += (_, args) => Dispatch(() =>
        {
            if (args.Cache < 100 && State is MediaPlaybackState.Opening or MediaPlaybackState.Playing)
                PublishState(MediaPlaybackState.Buffering);
            else if (args.Cache >= 100 && State == MediaPlaybackState.Buffering)
                PublishState(MediaPlaybackState.Playing);
        });
        _player.EndReached += (_, _) => PublishState(MediaPlaybackState.Ended);
        _player.EncounteredError += (_, _) => PublishState(MediaPlaybackState.Failed);
        _player.TimeChanged += (_, args) => Dispatch(() =>
        {
            if (State == MediaPlaybackState.Buffering && IsPlaying) PublishState(MediaPlaybackState.Playing);
            PositionChanged?.Invoke(this, TimeSpan.FromMilliseconds(Math.Max(0, args.Time)));
        });
        _player.LengthChanged += (_, args) => Dispatch(() =>
        {
            if (args.Length <= 0) return;
            _parsedDuration = args.Length;
            DurationChanged?.Invoke(this, TimeSpan.FromMilliseconds(args.Length));
        });
        _player.VolumeChanged += (_, _) => Dispatch(() =>
        {
            // VLC events carry a fractional gain. Read the latest integer value after
            // leaving the native callback, including when several changes coalesce.
            if (_player?.Volume is >= 0 and var value && _volume != value)
            {
                _volume = value;
                VolumeChanged?.Invoke(this, value);
            }
        });
        _player.ESAdded += (_, _) => Dispatch(() => TracksChanged?.Invoke(this, EventArgs.Empty));
        _player.ESDeleted += (_, _) => Dispatch(() => TracksChanged?.Invoke(this, EventArgs.Empty));
        _player.SeekableChanged += (_, _) => Dispatch(() =>
        {
            ApplyPendingSeek();
            TracksChanged?.Invoke(this, EventArgs.Empty);
        });
        _player.SetVideoCallbacks(OnVideoLock, OnVideoUnlock, OnVideoDisplay);
        _player.SetVideoFormatCallbacks(OnVideoFormat, OnVideoCleanup);
    }

    public event EventHandler<MediaPlaybackState>? StateChanged;

    public event EventHandler<TimeSpan>? PositionChanged;

    public event EventHandler<TimeSpan>? DurationChanged;

    public event EventHandler<int>? VolumeChanged;

    public event EventHandler? TracksChanged;

    public event EventHandler? PlaybackSettingsChanged;

    public bool IsSeekable => _player?.IsSeekable == true;

    public bool IsLoopingEnabled
    {
        get => _looping;
        set
        {
            if (_looping == value) return;
            _looping = value;
            PlaybackSettingsChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    private bool _looping;

    public double PlaybackRate
    {
        get => _playbackRate;
        set
        {
            if (!double.IsFinite(value) || value is <= 0 or > 32)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_playbackRate == value || _player is null) return;
            if (_player.SetRate((float)value) < 0) return;
            _playbackRate = value;
            PlaybackSettingsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public string? InitializationError => _initializationError;

    public bool IsAvailable => _player is not null;

    internal VlcMediaPlayer? NativePlayer => _player;

    /// <summary>
    /// Enumerates VLC device discoverers. On Windows the direct show source
    /// exposes cameras, capture cards and microphones with their native MRLs.
    /// </summary>
    public static IReadOnlyList<CaptureDevice> DiscoverCaptureDevices()
    {
        EnsureInitialized();
        if (_core is null)
            return Array.Empty<CaptureDevice>();

        var result = new List<CaptureDevice>();
        try
        {
            foreach (var description in _core.MediaDiscoverers(VlcDiscovererCategory.Devices))
            {
                if (string.IsNullOrWhiteSpace(description.Name))
                    continue;
                using var discoverer = new VlcDiscoverer(_core, description.Name!);
                if (!discoverer.Start())
                    continue;
                System.Threading.Thread.Sleep(400);
                var mediaList = discoverer.MediaList;
                if (mediaList is not null)
                {
                    foreach (var media in mediaList)
                    {
                        var title = media.Meta(VlcMetadata.Title);
                        var name = string.IsNullOrWhiteSpace(title) ? description.LongName : title;
                        var mrl = media.Mrl;
                        if (string.IsNullOrWhiteSpace(mrl))
                            continue;
                        result.Add(new CaptureDevice(name ?? "Capture device", mrl, Array.Empty<string>()));
                    }
                }
                discoverer.Stop();
            }
        }
        catch
        {
            // Device discovery is best effort. The preview API remains usable
            // with an explicitly supplied MRL when discovery is unavailable.
        }
        return result;
    }

    public string? Source { get; private set; }

    public bool IsPlaying => _player?.IsPlaying == true;

    public MediaPlaybackState State { get; private set; }

    public TimeSpan Position
    {
        get => _pendingSeek ?? TimeSpan.FromMilliseconds(Math.Max(0, _player?.Time ?? 0));
        set
        {
            if (_player is null || _media is null) return;
            var duration = Duration;
            _pendingSeek = value < TimeSpan.Zero ? TimeSpan.Zero
                : duration > TimeSpan.Zero && value > duration ? duration : value;
            ApplyPendingSeek();
            PositionChanged?.Invoke(this, Position);
        }
    }

    private void ApplyPendingSeek()
    {
        if (_player is not { IsSeekable: true } player || _pendingSeek is not { } time) return;
        _pendingSeek = null;
        player.Time = (long)time.TotalMilliseconds;
    }

    public IReadOnlyList<MediaAudioTrack> AudioTracks =>
        _player?.AudioTrackDescription.Where(t => t.Id >= 0)
            .Select(t => new MediaAudioTrack(t.Id, t.Name ?? $"Track {t.Id}")).ToArray() ?? [];

    public int SelectedAudioTrack
    {
        get => _player?.AudioTrack ?? -1;
        set => _player?.SetAudioTrack(value);
    }

    public TimeSpan Duration
    {
        get
        {
            var length = _player?.Length ?? 0;
            return TimeSpan.FromMilliseconds(length > 0 ? length : _parsedDuration);
        }
    }

    public IReadOnlyList<MediaSubtitleTrack> SubtitleTracks
    {
        get
        {
            if (_player is null)
                return Array.Empty<MediaSubtitleTrack>();
            try
            {
                return _player.SpuDescription
                    .Where(track => track.Id >= 0)
                    .Select(track => new MediaSubtitleTrack(track.Id, track.Name ?? $"Subtitle {track.Id}"))
                    .ToArray();
            }
            catch
            {
                return Array.Empty<MediaSubtitleTrack>();
            }
        }
    }

    public int SelectedSubtitleTrack
    {
        get => _player?.Spu ?? -1;
        set
        {
            if (_player is not null)
                _player.SetSpu(value);
        }
    }

    public void AddSubtitleSource(string source)
    {
        if (_player is null || string.IsNullOrWhiteSpace(source))
            return;
        var uri = source.Contains("://", StringComparison.Ordinal)
            ? source
            : new Uri(Path.GetFullPath(source)).AbsoluteUri;
        _player.AddSlave(VlcSlaveType.Subtitle, uri, true);
    }

    public int Volume
    {
        get => _player is null ? 0 : _volume;
        set
        {
            if (_player is null) return;
            _volumeSet = true;
            var next = Math.Clamp(value, 0, 100);
            _player.Volume = next;
            if (_volume == next) return;
            _volume = next;
            VolumeChanged?.Invoke(this, next);
        }
    }

    public void Open(string source, params string[] options)
    {
        if (_player is null || string.IsNullOrWhiteSpace(source))
            return;

        Close();
        Source = source;
        Uri? uri = null;
        var hasUri = source.Contains("://", StringComparison.Ordinal)
            && Uri.TryCreate(source, UriKind.Absolute, out uri);
        _media = hasUri
            ? new VlcMedia(_core!, uri!)
            : new VlcMedia(_core!, Path.GetFullPath(source));
        foreach (var option in options)
        {
            if (!string.IsNullOrWhiteSpace(option))
                _media.AddOption(option);
        }
        _player.Media = _media;
        // The VLC event sender may be the native event manager. Capture the media
        // so a late completion from a replaced file cannot update the next file.
        var opened = _media;
        _parsedHandler = (_, _) => Dispatcher.UIThread.Post(() => OnMediaParsed(opened));
        opened.ParsedChanged += _parsedHandler;
        if (!hasUri || uri!.IsFile || File.Exists(source))
            _media.Parse(VlcMediaParseOptions.ParseLocal, 1000);
        else
            _media.Parse(VlcMediaParseOptions.ParseNetwork, 1000);
        PublishState(MediaPlaybackState.Opening);
    }

    public void Close()
    {
        if (_media is null || _player is null) return;
        Stop();
        _media.ParsedChanged -= _parsedHandler;
        _player.Media = null;
        _media.Dispose();
        _media = null;
        _parsedHandler = null;
        _parsedDuration = 0;
        Source = null;
        PublishState(MediaPlaybackState.None);
        DurationChanged?.Invoke(this, TimeSpan.Zero);
    }

    private void OnMediaParsed(VlcMedia current)
    {
        if (_disposed || !ReferenceEquals(current, _media))
            return;
        var duration = current.Duration;
        if (duration > 0)
        {
            _parsedDuration = duration;
            DurationChanged?.Invoke(this, TimeSpan.FromMilliseconds(duration));
        }
    }

    public void Play()
    {
        if (_player is null || _media is null) return;
        if (State == MediaPlaybackState.Ended)
        {
            _player.Stop();
            Interlocked.Increment(ref _playbackId);
        }
        _playRequested = true;
        if (!_player.Play()) PublishState(MediaPlaybackState.Failed);
    }

    public void Pause()
    {
        if (_player?.IsPlaying == true)
            _player.SetPause(true);
    }

    public void TogglePlayPause()
    {
        if (_player?.IsPlaying == true)
            Pause();
        else
            Play();
    }

    public void Stop()
    {
        _playRequested = false;
        _pauseOnStart = false;
        _pendingSeek = null;
        _player?.Stop();
        Interlocked.Increment(ref _playbackId);
        Interlocked.Increment(ref _videoGeneration);
        PublishState(MediaPlaybackState.Stopped);
        PositionChanged?.Invoke(this, TimeSpan.Zero);
    }

    public async Task<string?> TakeSnapshotAsync(string fileName, int width = 0, int height = 0)
    {
        if (_player is not { } player || !player.IsPlaying)
            return null;
        var completion = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnSnapshot(object? sender, LibVLCSharp.Shared.MediaPlayerSnapshotTakenEventArgs args)
        {
            if (File.Exists(fileName)) completion.TrySetResult(fileName);
        }
        player.SnapshotTaken += OnSnapshot;
        try
        {
            if (!player.TakeSnapshot(0, fileName, (uint)Math.Max(0, width), (uint)Math.Max(0, height)))
                return null;
            return await completion.Task.WaitAsync(TimeSpan.FromSeconds(8)).ConfigureAwait(false);
        }
        catch (TimeoutException) { return null; }
        finally { player.SnapshotTaken -= OnSnapshot; }
    }

    private void PublishState(MediaPlaybackState state)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatch(() => PublishState(state));
            return;
        }
        if (_disposed || _player is null) return;
        if (state == MediaPlaybackState.Playing)
        {
            if (!_playRequested || !_player.IsPlaying) return;
            if (_volumeSet && _player.Volume != _volume) _player.Volume = _volume;
            if (Math.Abs(_player.Rate - _playbackRate) > 0.001) _player.SetRate((float)_playbackRate);
            ApplyPendingSeek();
            if (_pauseOnStart)
            {
                _pauseOnStart = false;
                Pause();
            }
        }
        if (state == State) return;
        State = state;
        var id = _playbackId;
        StateChanged?.Invoke(this, state);
        if (state == MediaPlaybackState.Ended && _playRequested && IsLoopingEnabled &&
            State == state && id == _playbackId) Play();
    }

    private void Dispatch(Action action)
    {
        if (_disposed) return;
        var id = Volatile.Read(ref _playbackId);
        Dispatcher.UIThread.Post(() =>
        {
            if (!_disposed && id == Volatile.Read(ref _playbackId)) action();
        });
    }

    internal static VlcCore? Core => _core;
    internal string? RendererName { get; private set; }

    internal bool SelectRenderer(LibVLCSharp.Shared.RendererItem? item)
    {
        if (_player is null) return false;
        var active = IsPlaying;
        var paused = State == MediaPlaybackState.Paused;
        var position = Position;
        if (active || paused) Stop();
        bool selected = _player.SetRenderer(item);
        if (selected) RendererName = item?.Name;
        Position = position;
        if (active || paused)
        {
            _pauseOnStart = paused;
            Play();
        }
        return selected;
    }

    private static void EnsureInitialized()
    {
        lock (CoreGate)
        {
            if (_initialized)
                return;
            _initialized = true;
            try
            {
                LibVLCSharp.Shared.Core.Initialize();
                _core = new VlcCore("--no-video-title-show", "--quiet");
            }
            catch (Exception ex)
            {
                _initializationError = ex.Message;
                _core = null;
            }
        }
    }

    private uint OnVideoFormat(ref IntPtr opaque, IntPtr chroma, ref uint width, ref uint height, ref uint pitches, ref uint lines)
    {
        if (width == 0 || height == 0 || width > 32768 || height > 32768 ||
            (width * 4L + 31) * height > int.MaxValue - 31)
            return 0;

        ReleaseVideoBuffer();
        _videoWidth = (int)width;
        _videoHeight = (int)height;
        _videoStride = ((_videoWidth * 4) + 31) & ~31;
        pitches = (uint)_videoStride;
        lines = height;

        Marshal.WriteByte(chroma, 0, (byte)'R');
        Marshal.WriteByte(chroma, 1, (byte)'V');
        Marshal.WriteByte(chroma, 2, (byte)'3');
        Marshal.WriteByte(chroma, 3, (byte)'2');

        var size = _videoStride * _videoHeight;
        _videoBufferRaw = Marshal.AllocHGlobal(size + 31);
        _videoBuffer = new IntPtr((_videoBufferRaw.ToInt64() + 31) & ~31L);
        return 1;
    }

    private void OnVideoCleanup(ref IntPtr opaque) => ReleaseVideoBuffer();

    private IntPtr OnVideoLock(IntPtr opaque, IntPtr planes)
    {
        if (planes != IntPtr.Zero)
            Marshal.WriteIntPtr(planes, 0, _videoBuffer);
        return _videoBuffer;
    }

    private void OnVideoUnlock(IntPtr opaque, IntPtr picture, IntPtr planes)
    {
    }

    private void OnVideoDisplay(IntPtr opaque, IntPtr picture)
    {
        if (SoftwareFrameArrived is null || _videoBuffer == IntPtr.Zero || _videoStride <= 0 || _videoHeight <= 0)
            return;
        if (Interlocked.Exchange(ref _videoFramePending, 1) != 0)
            return;

        var generation = Volatile.Read(ref _videoGeneration);
        var length = _videoStride * _videoHeight;
        var buffer = ArrayPool<byte>.Shared.Rent(length);
        try
        {
            Marshal.Copy(_videoBuffer, buffer, 0, length);
            var width = _videoWidth;
            var height = _videoHeight;
            var stride = _videoStride;
            Dispatcher.UIThread.Post(() =>
            {
                try
                {
                    if (!_disposed && generation == Volatile.Read(ref _videoGeneration))
                        SoftwareFrameArrived?.Invoke(buffer, width, height, stride);
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(buffer);
                    Interlocked.Exchange(ref _videoFramePending, 0);
                }
            }, DispatcherPriority.Render);
        }
        catch
        {
            ArrayPool<byte>.Shared.Return(buffer);
            Interlocked.Exchange(ref _videoFramePending, 0);
            throw;
        }
    }

    private void ReleaseVideoBuffer()
    {
        if (_videoBufferRaw != IntPtr.Zero)
            Marshal.FreeHGlobal(_videoBufferRaw);
        _videoBufferRaw = IntPtr.Zero;
        _videoBuffer = IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        Interlocked.Increment(ref _videoGeneration);
        _player?.Stop();
        _player?.Dispose();
        if (_media != null)
        {
            _media.ParsedChanged -= _parsedHandler;
            _media.Dispose();
        }
        _parsedHandler = null;
        ReleaseVideoBuffer();
        _player = null;
        _media = null;
    }
}
