using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Input;
using Avalonia.VisualTree;
using System;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

/// <summary>
/// WinUI MediaPlayerElement host. Video decoding is provided by LibVLC through
/// the MediaPlayer wrapper, while the transport surface and state semantics are
/// owned by <see cref="MediaTransportControls"/>.
/// </summary>
public class MediaPlayerElement : TemplatedControl
{
    public static readonly StyledProperty<string?> SourceProperty =
        AvaloniaProperty.Register<MediaPlayerElement, string?>(nameof(Source));

    public static readonly StyledProperty<bool> AutoPlayProperty =
        AvaloniaProperty.Register<MediaPlayerElement, bool>(nameof(AutoPlay));

    public static readonly StyledProperty<bool> AreTransportControlsEnabledProperty =
        AvaloniaProperty.Register<MediaPlayerElement, bool>(nameof(AreTransportControlsEnabled));

    public static readonly StyledProperty<Stretch> StretchProperty =
        AvaloniaProperty.Register<MediaPlayerElement, Stretch>(nameof(Stretch), Stretch.Uniform);

    public static readonly StyledProperty<bool> IsFullWindowProperty =
        AvaloniaProperty.Register<MediaPlayerElement, bool>(nameof(IsFullWindow));

    public static readonly StyledProperty<IImage?> PosterSourceProperty =
        AvaloniaProperty.Register<MediaPlayerElement, IImage?>(nameof(PosterSource));

    public static readonly StyledProperty<string?> SubtitleSourceProperty =
        AvaloniaProperty.Register<MediaPlayerElement, string?>(nameof(SubtitleSource));

    public static readonly DirectProperty<MediaPlayerElement, MediaTransportControls> TransportControlsProperty =
        AvaloniaProperty.RegisterDirect<MediaPlayerElement, MediaTransportControls>(
            nameof(TransportControls), o => o.TransportControls, (o, v) => o.TransportControls = v);

    public static readonly DirectProperty<MediaPlayerElement, MediaPlayer> MediaPlayerProperty =
        AvaloniaProperty.RegisterDirect<MediaPlayerElement, MediaPlayer>(
            nameof(MediaPlayer), o => o.MediaPlayer);

    public static readonly DirectProperty<MediaPlayerElement, IReadOnlyList<MediaSubtitleTrack>> SubtitleTracksProperty =
        AvaloniaProperty.RegisterDirect<MediaPlayerElement, IReadOnlyList<MediaSubtitleTrack>>(
            nameof(SubtitleTracks), o => o.SubtitleTracks);

    public static readonly StyledProperty<int> SelectedSubtitleTrackProperty =
        AvaloniaProperty.Register<MediaPlayerElement, int>(nameof(SelectedSubtitleTrack), -1);

    private MediaPlayerPresenter? _videoFrame;
    private AvTextBlock? _errorText;
    private Border? _errorHost;
    private MediaTransportControls _transportControls;
    private ContentPresenter? _transportHost;
    private Image? _poster;
    private Window? _window;
    private WindowState _previousWindowState = WindowState.Normal;
    private IReadOnlyList<MediaSubtitleTrack> _subtitleTracks = Array.Empty<MediaSubtitleTrack>();

    private MediaPlayer _mediaPlayer;
    private bool _ownsPlayer = true;
    private OverlayLayer? _overlay;
    private Grid? _surface;
    private Image? _fullVideo;
    private Image? _fullPoster;
    private IInputElement? _previousFocus;
    private bool _changedWindowState;
    private bool _syncingSource;

    public MediaPlayerElement()
    {
        _mediaPlayer = CreatePlayer();
        _transportControls = new MediaTransportControls();
        BindTransport();
    }

    private static MediaPlayer CreatePlayer() => new() { Volume = 80 };

    public MediaPlayer MediaPlayer => _mediaPlayer;

    /// <summary>The caller retains ownership of an injected player. Null restores a fresh, owned player.</summary>
    public void SetMediaPlayer(MediaPlayer? player)
    {
        if (ReferenceEquals(player, MediaPlayer)) return;
        var previous = MediaPlayer;
        var dispose = _ownsPlayer;
        Unsubscribe();
        _ownsPlayer = player is null;
        SetAndRaise(MediaPlayerProperty, ref _mediaPlayer, player ?? CreatePlayer());
        if (this.IsAttachedToVisualTree()) Subscribe();
        if (_videoFrame is not null) _videoFrame.MediaPlayer = MediaPlayer;
        TransportControls.SetCurrentValue(MediaTransportControls.MediaPlayerProperty, MediaPlayer);
        SyncSource();
        if (dispose) previous.Dispose();
        Refresh();
    }

    private void SyncSource()
    {
        _syncingSource = true;
        try { SetCurrentValue(SourceProperty, MediaPlayer.Source); }
        finally { _syncingSource = false; }
    }

    public MediaTransportControls TransportControls
    {
        get => _transportControls;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (_transportControls == value) return;
            if (value.Owner is not null)
                throw new InvalidOperationException("This transport already has a media host.");
            _surface?.Children.Remove(_transportControls);
            _transportControls.AspectRatioRequested -= OnAspectRatio;
            _transportControls.Owner = null;
            _transportControls.SetCurrentValue(MediaTransportControls.MediaPlayerProperty, null);
            SetAndRaise(TransportControlsProperty, ref _transportControls, value);
            BindTransport();
            AttachTransport();
        }
    }

    private void BindTransport()
    {
        TransportControls.Owner = this;
        TransportControls.SetCurrentValue(MediaTransportControls.MediaPlayerProperty, MediaPlayer);
        TransportControls.AspectRatioRequested += OnAspectRatio;
    }

    private void AttachTransport()
    {
        if (_transportHost is not null)
        {
            _transportHost.Content = _surface is null ? TransportControls : null;
            _transportHost.IsVisible = AreTransportControlsEnabled && _surface is null;
            _transportHost.UpdateChild();
        }
        TransportControls.SetCurrentValue(IsVisibleProperty, AreTransportControlsEnabled);
        if (_surface is not null && !_surface.Children.Contains(TransportControls))
            _surface.Children.Add(TransportControls);
        TransportControls.RefreshPresentation();
    }

    private void OnAspectRatio(object? sender, Stretch stretch) => SetCurrentValue(StretchProperty, stretch);

    private void Subscribe()
    {
        MediaPlayer.StateChanged += OnPlaybackChanged;
        MediaPlayer.TracksChanged += OnTracksChanged;
    }

    private void Unsubscribe()
    {
        MediaPlayer.StateChanged -= OnPlaybackChanged;
        MediaPlayer.TracksChanged -= OnTracksChanged;
    }

    private void OnPlaybackChanged(object? sender, MediaPlaybackState state)
    {
        if (MediaPlayer.Source != Source) SyncSource();
        Refresh();
    }

    private void OnTracksChanged(object? sender, EventArgs e) => UpdateSubtitleTracks();

    public IReadOnlyList<MediaSubtitleTrack> SubtitleTracks
    {
        get => _subtitleTracks;
        private set => SetAndRaise(SubtitleTracksProperty, ref _subtitleTracks, value);
    }

    public int SelectedSubtitleTrack
    {
        get => GetValue(SelectedSubtitleTrackProperty);
        set => SetValue(SelectedSubtitleTrackProperty, value);
    }

    public string? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public bool AutoPlay
    {
        get => GetValue(AutoPlayProperty);
        set => SetValue(AutoPlayProperty, value);
    }

    public bool AreTransportControlsEnabled
    {
        get => GetValue(AreTransportControlsEnabledProperty);
        set => SetValue(AreTransportControlsEnabledProperty, value);
    }

    public Stretch Stretch
    {
        get => GetValue(StretchProperty);
        set => SetValue(StretchProperty, value);
    }

    public bool IsFullWindow
    {
        get => GetValue(IsFullWindowProperty);
        set => SetValue(IsFullWindowProperty, value);
    }

    public string? SubtitleSource
    {
        get => GetValue(SubtitleSourceProperty);
        set => SetValue(SubtitleSourceProperty, value);
    }

    public IImage? PosterSource
    {
        get => GetValue(PosterSourceProperty);
        set => SetValue(PosterSourceProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_videoFrame is not null) _videoFrame.PropertyChanged -= OnFrameChanged;
        if (_transportHost is not null)
        {
            _transportHost.Content = null;
            _transportHost.UpdateChild();
        }
        base.OnApplyTemplate(e);
        _videoFrame = e.NameScope.Find<MediaPlayerPresenter>("PART_VideoFrame");
        if (_videoFrame is not null)
        {
            _videoFrame.MediaPlayer = MediaPlayer;
            _videoFrame.PropertyChanged += OnFrameChanged;
        }
        _transportHost = e.NameScope.Find<ContentPresenter>("PART_TransportHost");
        AttachTransport();

        _errorText = e.NameScope.Find<AvTextBlock>("PART_ErrorText");
        _errorHost = e.NameScope.Find<Border>("PART_ErrorHost");
        _poster = e.NameScope.Find<Image>("PART_Poster");

        Refresh();
    }

    private void OnFrameChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != Image.SourceProperty) return;
        if (_fullVideo is not null) _fullVideo.Source = _videoFrame?.Source;
        UpdatePoster(MediaPlayer.State);
    }

    private void Refresh()
    {
        if (_errorText is not null)
        {
            _errorText.Text = MediaPlayer.InitializationError is { } error
                ? $"Media engine unavailable. {error}"
                : null;
            _errorText.IsVisible = MediaPlayer.InitializationError is not null;
        }
        if (_errorHost is not null)
            _errorHost.IsVisible = MediaPlayer.InitializationError is not null;
        UpdatePoster(MediaPlayer.State);
        UpdateSubtitleTracks();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SourceProperty && !_syncingSource)
        {
            if (string.IsNullOrWhiteSpace(Source))
            {
                MediaPlayer.Close();
                return;
            }
            MediaPlayer.Open(Source);
            ApplySubtitleSource();
            if (AutoPlay)
                MediaPlayer.Play();
        }
        else if (change.Property == AutoPlayProperty && change.NewValue is true && Source is not null)
        {
            MediaPlayer.Play();
        }
        else if (change.Property == AreTransportControlsEnabledProperty)
        {
            AttachTransport();
        }
        else if (change.Property == StretchProperty && _fullVideo is not null)
        {
            _fullVideo.Stretch = Stretch;
        }
        else if (change.Property == SubtitleSourceProperty)
        {
            ApplySubtitleSource();
        }
        else if (change.Property == PosterSourceProperty)
        {
            UpdatePoster(MediaPlayer.State);
        }
        else if (change.Property == IsFullWindowProperty)
        {
            ApplyFullWindow(IsFullWindow);
        }
        else if (change.Property == SelectedSubtitleTrackProperty)
        {
            MediaPlayer.SelectedSubtitleTrack = SelectedSubtitleTrack;
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _window = TopLevel.GetTopLevel(this) as Window;
        Subscribe();
        Refresh();
        if (IsFullWindow) ApplyFullWindow(true);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Unsubscribe();
        if (_surface is not null) ApplyFullWindow(false);
        _window = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void ApplyFullWindow(bool full)
    {
        if (_window is null || full == (_surface is not null)) return;
        if (full)
        {
            if (OverlayLayer.GetOverlayLayer(this) is not { } layer) return;
            _overlay = layer;
            _previousFocus = _window.FocusManager?.GetFocusedElement();
            _previousWindowState = _window.WindowState;
            _changedWindowState = _previousWindowState != WindowState.FullScreen;
            _fullVideo = new Image { Source = _videoFrame?.Source, Stretch = Stretch };
            _fullPoster = new Image { Source = PosterSource, Stretch = Stretch.Uniform };
            _surface = new Grid
            {
                Background = Brushes.Black, Width = layer.Bounds.Width, Height = layer.Bounds.Height,
                ClipToBounds = true, Focusable = true, Children = { _fullVideo, _fullPoster }
            };
            // The presenter keeps decoding into the same bitmap while the overlay
            // mirrors it. Paused content therefore survives entry and exit.
            if (_videoFrame is not null) _videoFrame.FramePresented += InvalidateFullVideo;
            layer.SizeChanged += OnLayerSizeChanged;
            layer.Children.Add(_surface);
            AttachTransport();
            UpdatePoster(MediaPlayer.State);
            _window.AddHandler(KeyDownEvent, OnFullWindowKey, global::Avalonia.Interactivity.RoutingStrategies.Tunnel);
            if (_changedWindowState) _window.WindowState = WindowState.FullScreen;
            if (!AreTransportControlsEnabled || !TransportControls.Focus()) _surface.Focus();
        }
        else
        {
            _window.RemoveHandler(KeyDownEvent, OnFullWindowKey);
            if (_videoFrame is not null) _videoFrame.FramePresented -= InvalidateFullVideo;
            _overlay!.SizeChanged -= OnLayerSizeChanged;
            _surface!.Children.Remove(TransportControls);
            _overlay.Children.Remove(_surface);
            _surface = null;
            _overlay = null;
            _fullVideo = null;
            _fullPoster = null;
            AttachTransport();
            if (_changedWindowState && _window.WindowState == WindowState.FullScreen)
                _window.WindowState = _previousWindowState;
            _previousFocus?.Focus();
            _previousFocus = null;
        }
    }

    private void InvalidateFullVideo() => _fullVideo?.InvalidateVisual();

    private void OnLayerSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (_surface is null) return;
        _surface.Width = e.NewSize.Width;
        _surface.Height = e.NewSize.Height;
    }

    private void OnFullWindowKey(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || e.Handled) return;
        SetCurrentValue(IsFullWindowProperty, false);
        e.Handled = true;
    }

    private void UpdateSubtitleTracks()
    {
        SubtitleTracks = MediaPlayer.SubtitleTracks;
        if (SelectedSubtitleTrack < -1)
            SelectedSubtitleTrack = -1;
    }

    private void ApplySubtitleSource()
    {
        if (!string.IsNullOrWhiteSpace(SubtitleSource))
            MediaPlayer.AddSubtitleSource(SubtitleSource);
    }

    private void UpdatePoster(MediaPlaybackState state)
    {
        var visible = PosterSource is not null && _videoFrame?.Source is null;
        if (_poster is not null) _poster.IsVisible = visible;
        if (_fullPoster is not null)
        {
            _fullPoster.Source = PosterSource;
            _fullPoster.IsVisible = visible;
        }
    }
}
