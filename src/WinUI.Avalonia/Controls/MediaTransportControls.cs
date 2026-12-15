using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

/// <summary>Playback, navigation and presentation commands shared by video and audio hosts.</summary>
public partial class MediaTransportControls : TemplatedControl
{
    private enum ActionId
    {
        Play, Mute, FullWindow, SkipBackward, SkipForward, PreviousTrack, NextTrack,
        FastRewind, FastForward, PlaybackRate, Stop, Repeat, Subtitle, Audio, AspectRatio, Cast, More
    }

    private readonly Dictionary<ActionId, Button> _buttons = new();
    private readonly List<ActionId> _overflow = new();
    private readonly DispatcherTimer _idle = new() { Interval = TimeSpan.FromSeconds(3) };
    private MediaPlayer? _subscribedPlayer;
    private Border? _panel;
    private Grid? _seekPanel;
    private Grid? _timeLabels;
    private StackPanel? _center;
    private global::Avalonia.Controls.Slider? _timeline;
    private AvTextBlock? _positionText;
    private AvTextBlock? _durationText;
    private bool _settingPosition;
    private bool _hidden;
    private bool _keyboardFocus;
    private int _volumeBeforeMute = 80;

    public MediaTransportControls()
    {
        _idle.Tick += OnIdle;
        SizeChanged += (_, _) => UpdateLayoutMode();
        AddHandler(PointerMovedEvent, OnMovement, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(PointerPressedEvent, OnMovement, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    public event EventHandler<Stretch>? AspectRatioRequested;
    public event EventHandler? NextTrackRequested;
    public event EventHandler? PreviousTrackRequested;
    public event EventHandler<MediaTransportControlsThumbnailRequestedEventArgs>? ThumbnailRequested;

    internal MediaPlayerElement? Owner { get; set; }

    public void Show()
    {
        _hidden = false;
        ApplyVisibility();
        RestartTimer();
    }

    public void Hide()
    {
        _hidden = true;
        _idle.Stop();
        CloseFlyout();
        ClearThumbnail();
        ApplyVisibility();
    }

    private void ApplyVisibility()
    {
        if (_panel is null) return;
        if (_hidden && _panel.IsKeyboardFocusWithin) Focus();
        _panel.IsHitTestVisible = !_hidden;
        _panel.IsEnabled = !_hidden;
        _panel.Opacity = _hidden ? 0 : 1;
    }

    private void RestartTimer()
    {
        _idle.Stop();
        if (!_hidden && ShowAndHideAutomatically && this.IsAttachedToVisualTree() && IsEffectivelyVisible &&
            MediaPlayer?.IsPlaying == true)
            _idle.Start();
    }

    private void OnIdle(object? sender, EventArgs e)
    {
        if (_panel is { IsPointerOver: true } || (_keyboardFocus && IsKeyboardFocusWithin) || _flyout?.IsOpen == true) return;
        Hide();
    }

    private void OnMovement(object? sender, PointerEventArgs e)
    {
        if (ShowAndHideAutomatically) Show();
    }

    protected override void OnGotFocus(GotFocusEventArgs e)
    {
        base.OnGotFocus(e);
        _keyboardFocus = e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional;
        if (!_hidden && ShowAndHideAutomatically) RestartTimer();
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        CloseFlyout();
        ClearThumbnail();
        foreach (var button in _buttons.Values) button.Click -= OnButtonClick;
        _buttons.Clear();
        if (_timeline is not null)
        {
            _timeline.PropertyChanged -= OnTimelineChanged;
            _timeline.RemoveHandler(PointerMovedEvent, OnScrub);
            _timeline.PointerExited -= OnScrubExit;
        }
        base.OnApplyTemplate(e);
        foreach (var id in Enum.GetValues<ActionId>())
        {
            if (e.NameScope.Find<Button>($"PART_{id}Button") is not { } button) continue;
            _buttons[id] = button;
            button.Click += OnButtonClick;
        }
        _panel = e.NameScope.Find<Border>("PART_TransportPanel");
        _center = e.NameScope.Find<StackPanel>("PART_Center");
        _seekPanel = e.NameScope.Find<Grid>("PART_SeekPanel");
        _timeLabels = e.NameScope.Find<Grid>("PART_TimeLabels");
        _timeline = e.NameScope.Find<global::Avalonia.Controls.Slider>("PART_Timeline");
        _positionText = e.NameScope.Find<AvTextBlock>("PART_PositionText");
        _durationText = e.NameScope.Find<AvTextBlock>("PART_DurationText");
        if (_timeline is not null)
        {
            _timeline.PropertyChanged += OnTimelineChanged;
            _timeline.AddHandler(PointerMovedEvent, OnScrub, RoutingStrategies.Tunnel, handledEventsToo: true);
            _timeline.PointerExited += OnScrubExit;
        }
        UpdateAll();
        ApplyVisibility();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == MediaPlayerProperty)
        {
            CloseFlyout();
            ClearThumbnail();
            _fastForward = false;
            if (this.IsAttachedToVisualTree()) AttachPlayer(MediaPlayer);
            UpdateAll();
            if (ShowAndHideAutomatically) Show();
        }
        else if (change.Property == ShowAndHideAutomaticallyProperty || change.Property == IsVisibleProperty)
        {
            if (IsVisible) Show();
            else
            {
                _idle.Stop();
                CloseFlyout();
                ClearThumbnail();
            }
        }
        else if (change.Property.OwnerType == typeof(MediaTransportControls))
            UpdateLayoutMode();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        AttachPlayer(MediaPlayer);
        UpdateAll();
        RestartTimer();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        AttachPlayer(null);
        _idle.Stop();
        CloseFlyout();
        ClearThumbnail();
        base.OnDetachedFromVisualTree(e);
    }

    private void AttachPlayer(MediaPlayer? player)
    {
        if (_subscribedPlayer == player) return;
        if (_subscribedPlayer is { } old)
        {
            old.StateChanged -= OnState;
            old.PositionChanged -= OnPosition;
            old.DurationChanged -= OnDuration;
            old.VolumeChanged -= OnVolume;
            old.TracksChanged -= OnSettings;
            old.PlaybackSettingsChanged -= OnSettings;
        }
        _subscribedPlayer = player;
        if (player is null) return;
        player.StateChanged += OnState;
        player.PositionChanged += OnPosition;
        player.DurationChanged += OnDuration;
        player.VolumeChanged += OnVolume;
        player.TracksChanged += OnSettings;
        player.PlaybackSettingsChanged += OnSettings;
    }

    private void OnState(object? sender, MediaPlaybackState state)
    {
        UpdateAll();
        if (ShowAndHideAutomatically && state is not MediaPlaybackState.Buffering) Show();
    }

    private void OnPosition(object? sender, TimeSpan position) => UpdatePosition(position);
    private void OnDuration(object? sender, TimeSpan duration) => UpdateAll();
    private void OnVolume(object? sender, int volume) => UpdateVolume(volume);
    private void OnSettings(object? sender, EventArgs e) => UpdateAll();

    private void UpdateAll()
    {
        SetIcon(ActionId.Play, MediaPlayer?.IsPlaying == true ? "\uE769" : "\uE768",
            MediaPlayer?.IsPlaying == true ? "Pause" : "Play");
        var loop = MediaPlayer?.IsLoopingEnabled == true;
        SetIcon(ActionId.Repeat, loop ? "\uE8ED" : "\uE8EE", loop ? "Turn off repeat" : "Repeat");
        if (_buttons.TryGetValue(ActionId.Repeat, out var repeat))
            repeat.Classes.Set("selected", loop);
        SetIcon(ActionId.FullWindow, Owner?.IsFullWindow == true ? "\uE73F" : "\uE740",
            Owner?.IsFullWindow == true ? "Exit full screen" : "Full screen");
        UpdateVolume(MediaPlayer?.Volume ?? 0);
        UpdatePosition(MediaPlayer?.Position ?? TimeSpan.Zero);
        UpdateLayoutMode();
    }

    internal void RefreshPresentation() => UpdateAll();

    private void SetIcon(ActionId id, string glyph, string name)
    {
        if (!_buttons.TryGetValue(id, out var button)) return;
        if (button.Content is FontIcon icon) icon.Glyph = glyph;
        if (AutomationProperties.GetName(button) == name) return;
        AutomationProperties.SetName(button, name);
        ToolTip.SetTip(button, name);
    }

    private void UpdateVolume(int volume)
    {
        if (volume > 0) _volumeBeforeMute = volume;
        if (_volumeSlider is { } slider && (int)Math.Round(slider.Value) != volume)
            slider.Value = volume;
        SetIcon(ActionId.Mute, volume <= 0 ? "\uE74F" : volume < 34 ? "\uE993" : "\uE767",
            volume <= 0 ? "Volume (muted)" : "Volume");
    }

    private void UpdatePosition(TimeSpan position)
    {
        var duration = MediaPlayer?.Duration ?? TimeSpan.Zero;
        if (_positionText is not null) _positionText.Text = Format(position);
        if (_durationText is not null) _durationText.Text = Format(duration - position);
        if (_timeline is null) return;
        _settingPosition = true;
        try
        {
            _timeline.Value = duration > TimeSpan.Zero
                ? Math.Clamp(position.TotalSeconds / duration.TotalSeconds, 0, 1) : 0;
        }
        finally { _settingPosition = false; }
    }

    private static string Format(TimeSpan time) => time < TimeSpan.Zero ? "0:00" :
        time.TotalHours >= 1 ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}" :
        $"{time.Minutes}:{time.Seconds:00}";

    private void OnTimelineChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (_settingPosition || e.Property != RangeBase.ValueProperty ||
            _timeline is not { IsEnabled: true } || !IsSeekEnabled || MediaPlayer is not { } player) return;
        player.Position = player.Duration * _timeline.Value;
    }

    private bool CanSeek => MediaPlayer is { } p && p.Duration > TimeSpan.Zero &&
        (p.IsSeekable || p.State is MediaPlaybackState.Opening or MediaPlaybackState.Stopped or MediaPlaybackState.Ended);

    private void UpdateLayoutMode()
    {
        if (_panel is null || _buttons.Count == 0) return;
        var width = Math.Max(0, Bounds.Width - 2);
        var compact = IsCompact && (!IsSeekBarVisible || width >= 152);
        if (_seekPanel is not null)
        {
            _seekPanel.IsVisible = IsSeekBarVisible;
            Grid.SetRow(_seekPanel, compact ? 1 : 0);
            Grid.SetColumn(_seekPanel, compact ? 2 : 0);
            Grid.SetColumnSpan(_seekPanel, compact ? 1 : 4);
        }
        if (_timeLabels is not null) _timeLabels.IsVisible = !compact;
        if (_timeline is not null)
        {
            _timeline.IsVisible = IsSeekBarVisible;
            _timeline.IsEnabled = IsSeekEnabled && CanSeek;
            if (!_timeline.IsEnabled || !_timeline.IsVisible) ClearThumbnail();
        }

        // Reserve space before assigning commands. No layout pass writes back into
        // IsCompact, so bindings and the focus order survive crossing a breakpoint.
        var slots = (int)Math.Max(1, (width - (compact && IsSeekBarVisible ? 72 : 0)) / 40);
        var available = new List<ActionId>();
        foreach (var (id, button) in _buttons)
        {
            if (id == ActionId.More) continue;
            var (visible, enabled) = Status(id);
            if (visible) available.Add(id);
            button.IsEnabled = enabled;
        }
        var overflow = _buttons.ContainsKey(ActionId.More) && available.Count > slots;
        var count = overflow ? slots - 1 : slots;
        _overflow.Clear();
        if (overflow) _overflow.AddRange(available.Skip(count));
        foreach (var (id, button) in _buttons)
            button.IsVisible = id == ActionId.More ? overflow :
                available.Contains(id) && !_overflow.Contains(id);

        int WidthOf(params ActionId[] ids) =>
            40 * ids.Count(id => _buttons.TryGetValue(id, out var b) && b.IsVisible);
        if (_center is not null)
        {
            var left = WidthOf(ActionId.Mute, ActionId.Audio, ActionId.Subtitle);
            var right = WidthOf(ActionId.Repeat, ActionId.AspectRatio, ActionId.Cast, ActionId.FullWindow, ActionId.More);
            var before = WidthOf(ActionId.Stop, ActionId.SkipBackward, ActionId.PreviousTrack, ActionId.FastRewind);
            var center = before + WidthOf(ActionId.Play, ActionId.FastForward, ActionId.NextTrack,
                ActionId.SkipForward, ActionId.PlaybackRate);
            var offset = compact ? 0 : Math.Clamp(width / 2 - left - before - 20, 0,
                Math.Max(0, width - left - center - right));
            _center.Margin = new Thickness(Math.Floor(offset), 0, 0, 0);
        }
    }

    private (bool Visible, bool Enabled) Status(ActionId id)
    {
        var canSeek = IsSeekEnabled && CanSeek;
        var source = MediaPlayer?.Source is not null;
        var chapters = MediaPlayer?.NativePlayer?.ChapterCount > 1;
        return id switch
        {
            ActionId.Play => (IsPlayEnabled, source),
            ActionId.Mute => (IsVolumeButtonVisible, IsVolumeEnabled && MediaPlayer is not null),
            ActionId.FullWindow => (IsFullWindowEnabled, true),
            ActionId.Stop => (IsStopButtonVisible, IsStopEnabled && source),
            ActionId.SkipForward => (IsSkipForwardButtonVisible, IsSkipForwardEnabled && canSeek),
            ActionId.SkipBackward => (IsSkipBackwardButtonVisible, IsSkipBackwardEnabled && canSeek),
            ActionId.NextTrack => (IsNextTrackButtonVisible, NextTrackRequested is not null || chapters),
            ActionId.PreviousTrack => (IsPreviousTrackButtonVisible, PreviousTrackRequested is not null || chapters),
            ActionId.FastForward => (IsFastForwardButtonVisible, IsFastForwardEnabled && source),
            // VLC 3 does not implement reverse playback. Respect the chosen fallback.
            ActionId.FastRewind => (IsFastRewindButtonVisible && FastPlayFallbackBehaviour != FastPlayFallbackBehaviour.Hide,
                IsFastRewindEnabled && canSeek && FastPlayFallbackBehaviour == FastPlayFallbackBehaviour.Skip),
            ActionId.PlaybackRate => (IsPlaybackRateButtonVisible, IsPlaybackRateEnabled && source),
            ActionId.Repeat => (IsRepeatButtonVisible, IsRepeatEnabled && source),
            ActionId.Subtitle => (MediaPlayer?.SubtitleTracks.Count > 0, true),
            ActionId.Audio => (MediaPlayer?.AudioTracks.Count > 1, true),
            ActionId.AspectRatio => (IsZoomButtonVisible, IsZoomEnabled),
            ActionId.Cast => (true, MediaPlayer?.IsAvailable == true),
            _ => (true, true)
        };
    }
}
