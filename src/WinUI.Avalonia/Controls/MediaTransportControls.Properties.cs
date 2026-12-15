using Avalonia;

namespace WinUI.Avalonia.Controls;

public enum FastPlayFallbackBehaviour
{
    Skip,
    Hide,
    Disable
}

public partial class MediaTransportControls
{
    public static readonly StyledProperty<MediaPlayer?> MediaPlayerProperty =
        AvaloniaProperty.Register<MediaTransportControls, MediaPlayer?>(nameof(MediaPlayer));

    public MediaPlayer? MediaPlayer
    {
        get => GetValue(MediaPlayerProperty);
        set => SetValue(MediaPlayerProperty, value);
    }

    public static readonly StyledProperty<bool> IsCompactProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsCompact));

    public bool IsCompact
    {
        get => GetValue(IsCompactProperty);
        set => SetValue(IsCompactProperty, value);
    }

    public static readonly StyledProperty<bool> IsPlayEnabledProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsPlayEnabled), true);

    public bool IsPlayEnabled
    {
        get => GetValue(IsPlayEnabledProperty);
        set => SetValue(IsPlayEnabledProperty, value);
    }

    public static readonly StyledProperty<bool> IsSeekBarVisibleProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsSeekBarVisible), true);

    public bool IsSeekBarVisible
    {
        get => GetValue(IsSeekBarVisibleProperty);
        set => SetValue(IsSeekBarVisibleProperty, value);
    }

    public static readonly StyledProperty<bool> IsSeekEnabledProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsSeekEnabled), true);

    public bool IsSeekEnabled
    {
        get => GetValue(IsSeekEnabledProperty);
        set => SetValue(IsSeekEnabledProperty, value);
    }

    public static readonly StyledProperty<bool> IsVolumeButtonVisibleProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsVolumeButtonVisible), true);

    public bool IsVolumeButtonVisible
    {
        get => GetValue(IsVolumeButtonVisibleProperty);
        set => SetValue(IsVolumeButtonVisibleProperty, value);
    }

    public static readonly StyledProperty<bool> IsVolumeEnabledProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsVolumeEnabled), true);

    public bool IsVolumeEnabled
    {
        get => GetValue(IsVolumeEnabledProperty);
        set => SetValue(IsVolumeEnabledProperty, value);
    }

    public static readonly StyledProperty<bool> IsFullWindowEnabledProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsFullWindowEnabled), true);

    public bool IsFullWindowEnabled
    {
        get => GetValue(IsFullWindowEnabledProperty);
        set => SetValue(IsFullWindowEnabledProperty, value);
    }

    public static readonly StyledProperty<bool> IsNextTrackButtonVisibleProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsNextTrackButtonVisible));

    public bool IsNextTrackButtonVisible
    {
        get => GetValue(IsNextTrackButtonVisibleProperty);
        set => SetValue(IsNextTrackButtonVisibleProperty, value);
    }

    public static readonly StyledProperty<bool> IsPreviousTrackButtonVisibleProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsPreviousTrackButtonVisible));

    public bool IsPreviousTrackButtonVisible
    {
        get => GetValue(IsPreviousTrackButtonVisibleProperty);
        set => SetValue(IsPreviousTrackButtonVisibleProperty, value);
    }

    public static readonly StyledProperty<bool> ShowAndHideAutomaticallyProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(ShowAndHideAutomatically), true);

    public bool ShowAndHideAutomatically
    {
        get => GetValue(ShowAndHideAutomaticallyProperty);
        set => SetValue(ShowAndHideAutomaticallyProperty, value);
    }

    public static readonly StyledProperty<FastPlayFallbackBehaviour> FastPlayFallbackBehaviourProperty =
        AvaloniaProperty.Register<MediaTransportControls, FastPlayFallbackBehaviour>(nameof(FastPlayFallbackBehaviour));

    public FastPlayFallbackBehaviour FastPlayFallbackBehaviour
    {
        get => GetValue(FastPlayFallbackBehaviourProperty);
        set => SetValue(FastPlayFallbackBehaviourProperty, value);
    }

    public static readonly StyledProperty<bool> IsSkipForwardButtonVisibleProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsSkipForwardButtonVisible));

    public bool IsSkipForwardButtonVisible
    {
        get => GetValue(IsSkipForwardButtonVisibleProperty);
        set => SetValue(IsSkipForwardButtonVisibleProperty, value);
    }

    public static readonly StyledProperty<bool> IsSkipForwardEnabledProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsSkipForwardEnabled));

    public bool IsSkipForwardEnabled
    {
        get => GetValue(IsSkipForwardEnabledProperty);
        set => SetValue(IsSkipForwardEnabledProperty, value);
    }

    public static readonly StyledProperty<bool> IsSkipBackwardButtonVisibleProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsSkipBackwardButtonVisible));

    public bool IsSkipBackwardButtonVisible
    {
        get => GetValue(IsSkipBackwardButtonVisibleProperty);
        set => SetValue(IsSkipBackwardButtonVisibleProperty, value);
    }

    public static readonly StyledProperty<bool> IsSkipBackwardEnabledProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsSkipBackwardEnabled));

    public bool IsSkipBackwardEnabled
    {
        get => GetValue(IsSkipBackwardEnabledProperty);
        set => SetValue(IsSkipBackwardEnabledProperty, value);
    }

    public static readonly StyledProperty<bool> IsStopButtonVisibleProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsStopButtonVisible));

    public bool IsStopButtonVisible
    {
        get => GetValue(IsStopButtonVisibleProperty);
        set => SetValue(IsStopButtonVisibleProperty, value);
    }

    public static readonly StyledProperty<bool> IsStopEnabledProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsStopEnabled));

    public bool IsStopEnabled
    {
        get => GetValue(IsStopEnabledProperty);
        set => SetValue(IsStopEnabledProperty, value);
    }

    public static readonly StyledProperty<bool> IsFastForwardButtonVisibleProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsFastForwardButtonVisible));

    public bool IsFastForwardButtonVisible
    {
        get => GetValue(IsFastForwardButtonVisibleProperty);
        set => SetValue(IsFastForwardButtonVisibleProperty, value);
    }

    public static readonly StyledProperty<bool> IsFastForwardEnabledProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsFastForwardEnabled));

    public bool IsFastForwardEnabled
    {
        get => GetValue(IsFastForwardEnabledProperty);
        set => SetValue(IsFastForwardEnabledProperty, value);
    }

    public static readonly StyledProperty<bool> IsFastRewindButtonVisibleProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsFastRewindButtonVisible));

    public bool IsFastRewindButtonVisible
    {
        get => GetValue(IsFastRewindButtonVisibleProperty);
        set => SetValue(IsFastRewindButtonVisibleProperty, value);
    }

    public static readonly StyledProperty<bool> IsFastRewindEnabledProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsFastRewindEnabled));

    public bool IsFastRewindEnabled
    {
        get => GetValue(IsFastRewindEnabledProperty);
        set => SetValue(IsFastRewindEnabledProperty, value);
    }

    public static readonly StyledProperty<bool> IsRepeatButtonVisibleProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsRepeatButtonVisible));

    public bool IsRepeatButtonVisible
    {
        get => GetValue(IsRepeatButtonVisibleProperty);
        set => SetValue(IsRepeatButtonVisibleProperty, value);
    }

    public static readonly StyledProperty<bool> IsRepeatEnabledProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsRepeatEnabled));

    public bool IsRepeatEnabled
    {
        get => GetValue(IsRepeatEnabledProperty);
        set => SetValue(IsRepeatEnabledProperty, value);
    }

    public static readonly StyledProperty<bool> IsPlaybackRateButtonVisibleProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsPlaybackRateButtonVisible));

    public bool IsPlaybackRateButtonVisible
    {
        get => GetValue(IsPlaybackRateButtonVisibleProperty);
        set => SetValue(IsPlaybackRateButtonVisibleProperty, value);
    }

    public static readonly StyledProperty<bool> IsPlaybackRateEnabledProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsPlaybackRateEnabled));

    public bool IsPlaybackRateEnabled
    {
        get => GetValue(IsPlaybackRateEnabledProperty);
        set => SetValue(IsPlaybackRateEnabledProperty, value);
    }

    public static readonly StyledProperty<bool> IsZoomButtonVisibleProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsZoomButtonVisible), true);

    public bool IsZoomButtonVisible
    {
        get => GetValue(IsZoomButtonVisibleProperty);
        set => SetValue(IsZoomButtonVisibleProperty, value);
    }

    public static readonly StyledProperty<bool> IsZoomEnabledProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsZoomEnabled), true);

    public bool IsZoomEnabled
    {
        get => GetValue(IsZoomEnabledProperty);
        set => SetValue(IsZoomEnabledProperty, value);
    }
}
