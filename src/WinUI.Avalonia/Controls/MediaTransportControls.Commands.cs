using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LibVLCSharp.Shared;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

public partial class MediaTransportControls
{
    private FlyoutBase? _flyout;
    internal FlyoutBase? ActiveFlyout => _flyout;
    private global::Avalonia.Controls.Slider? _volumeSlider;
    private WindowState _previousState;
    private bool _fastForward;
    private double _normalSpeed = 1;

    private void OnButtonClick(object? sender, RoutedEventArgs e)
    {
        foreach (var (id, button) in _buttons)
        {
            if (button != sender) continue;
            e.Handled = true;
            RunCommand(id, button);
            return;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.KeyModifiers != KeyModifiers.None) return;
        _keyboardFocus = true;
        if (e.Key == Key.Escape && Owner?.IsFullWindow == true)
        {
            Owner.SetCurrentValue(MediaPlayerElement.IsFullWindowProperty, false);
            e.Handled = true;
            return;
        }
        if (MediaPlayer is not { } player) return;
        switch (e.Key)
        {
            case Key.Space when e.Source is not Button && IsPlayEnabled:
            case Key.MediaPlayPause when IsPlayEnabled:
                PlayPause(player);
                break;
            case Key.M when IsVolumeEnabled:
                ToggleMute(player);
                break;
            case Key.Left or Key.Right when CanSeek && IsSeekEnabled && e.Source != _timeline:
                player.Position += TimeSpan.FromSeconds(e.Key == Key.Right ? 5 : -5);
                break;
            case Key.Up or Key.Down when IsVolumeEnabled && e.Source != _timeline:
                player.Volume += e.Key == Key.Up ? 5 : -5;
                break;
            case Key.F when IsFullWindowEnabled:
                ToggleFullWindow();
                break;
            case Key.MediaStop when IsStopEnabled:
                player.Stop();
                break;
            case Key.MediaNextTrack when Status(ActionId.NextTrack).Enabled:
                MoveTrack(player, true);
                break;
            case Key.MediaPreviousTrack when Status(ActionId.PreviousTrack).Enabled:
                MoveTrack(player, false);
                break;
            default: return;
        }
        e.Handled = true;
        Show();
    }

    private void RunCommand(ActionId id, Button anchor)
    {
        var status = Status(id);
        if (!status.Enabled || !status.Visible) return;
        if (ShowAndHideAutomatically) Show();
        switch (id)
        {
            case ActionId.More:
                var menu = new MenuFlyout();
                foreach (var command in _overflow)
                {
                    var button = _buttons[command];
                    var item = new MenuFlyoutItem
                    {
                        Text = AutomationProperties.GetName(button),
                        IsEnabled = button.IsEnabled,
                        Icon = button.Content is FontIcon icon ? new FontIcon { Glyph = icon.Glyph } : null
                    };
                    item.Click += (_, _) =>
                    {
                        menu.Hide();
                        Dispatcher.UIThread.Post(() =>
                        {
                            if (anchor.IsEffectivelyVisible && anchor.IsAttachedToVisualTree() && !_hidden)
                                RunCommand(command, anchor);
                        });
                    };
                    menu.Items.Add(item);
                }
                OpenFlyout(menu, anchor);
                return;
            case ActionId.FullWindow:
                ToggleFullWindow();
                return;
            case ActionId.AspectRatio:
                AspectRatioRequested?.Invoke(this, Owner?.Stretch == Stretch.UniformToFill ?
                    Stretch.Uniform : Stretch.UniformToFill);
                return;
        }

        if (MediaPlayer is not { } player) return;
        switch (id)
        {
            case ActionId.Play:
                PlayPause(player);
                break;
            case ActionId.Stop:
                RestoreRate(player);
                player.Stop();
                break;
            case ActionId.Mute:
                ShowVolume(player, anchor);
                break;
            case ActionId.FastRewind:
            case ActionId.SkipBackward:
                RestoreRate(player);
                player.Position -= TimeSpan.FromSeconds(10);
                break;
            case ActionId.SkipForward:
                RestoreRate(player);
                player.Position += TimeSpan.FromSeconds(30);
                break;
            case ActionId.NextTrack:
            case ActionId.PreviousTrack:
                MoveTrack(player, id == ActionId.NextTrack);
                break;
            case ActionId.FastForward:
                if (!_fastForward) _normalSpeed = player.PlaybackRate;
                var speed = _fastForward ? player.PlaybackRate * 2 : 2;
                if (speed > 16) RestoreRate(player);
                else
                {
                    player.PlaybackRate = speed;
                    _fastForward = player.PlaybackRate == speed;
                    if (!_fastForward && FastPlayFallbackBehaviour == FastPlayFallbackBehaviour.Skip && CanSeek)
                        player.Position += TimeSpan.FromSeconds(30);
                    if (!player.IsPlaying) player.Play();
                }
                break;
            case ActionId.Repeat:
                player.IsLoopingEnabled = !player.IsLoopingEnabled;
                break;
            case ActionId.PlaybackRate:
                ShowChoices(anchor, new[] { 0.25, 0.5, 0.75, 1, 1.25, 1.5, 1.75, 2 }
                    .Select(rate => (rate, rate == 1 ? "Normal" : $"{rate:0.##}×")),
                    player.PlaybackRate, rate =>
                    {
                        _fastForward = false;
                        player.PlaybackRate = rate;
                    });
                break;
            case ActionId.Subtitle:
                ShowChoices(anchor, player.SubtitleTracks.Select(t => (t.Id, t.Name)).Prepend((-1, "Off")),
                    player.SelectedSubtitleTrack, track =>
                    {
                        if (Owner is not null) Owner.SetCurrentValue(MediaPlayerElement.SelectedSubtitleTrackProperty, track);
                        else player.SelectedSubtitleTrack = track;
                    });
                break;
            case ActionId.Audio:
                ShowChoices(anchor, player.AudioTracks.Select(t => (t.Id, t.Name)),
                    player.SelectedAudioTrack, track => player.SelectedAudioTrack = track);
                break;
            case ActionId.Cast:
                ShowRenderers(player, anchor);
                break;
        }
    }

    private void RestoreRate(MediaPlayer player)
    {
        if (!_fastForward) return;
        _fastForward = false;
        player.PlaybackRate = _normalSpeed;
    }

    private void PlayPause(MediaPlayer player)
    {
        if (_fastForward) RestoreRate(player);
        else player.TogglePlayPause();
    }

    private void ToggleMute(MediaPlayer player) =>
        player.Volume = player.Volume == 0 ? _volumeBeforeMute : 0;

    private void MoveTrack(MediaPlayer player, bool next)
    {
        var handler = next ? NextTrackRequested : PreviousTrackRequested;
        if (handler is not null) handler.Invoke(this, EventArgs.Empty);
        else if (next) player.NativePlayer?.NextChapter();
        else player.NativePlayer?.PreviousChapter();
    }

    private void ToggleFullWindow()
    {
        if (Owner is { } host)
        {
            host.SetCurrentValue(MediaPlayerElement.IsFullWindowProperty, !host.IsFullWindow);
            return;
        }
        if (TopLevel.GetTopLevel(this) is not Window window) return;
        if (window.WindowState == WindowState.FullScreen)
            window.WindowState = _previousState;
        else
        {
            _previousState = window.WindowState;
            window.WindowState = WindowState.FullScreen;
        }
    }

    private void OpenFlyout(FlyoutBase flyout, Button anchor)
    {
        CloseFlyout();
        _flyout = flyout;
        if (flyout is Primitives.FlyoutBase surface) surface.Placement = Primitives.FlyoutPlacementMode.Top;
        else if (flyout is PopupFlyoutBase popup) popup.Placement = PlacementMode.Top;
        flyout.Closed += OnFlyoutClosed;
        flyout.ShowAt(anchor);
    }

    private void OnFlyoutClosed(object? sender, EventArgs e)
    {
        if (sender is FlyoutBase f) f.Closed -= OnFlyoutClosed;
        if (_flyout != sender) return;
        _flyout = null;
        _volumeSlider = null;
        RestartTimer();
    }

    private void CloseFlyout()
    {
        var flyout = _flyout;
        _volumeSlider = null;
        _flyout = null;
        flyout?.Hide();
    }

    private void ShowChoices<T>(Button anchor, IEnumerable<(T Value, string Text)> choices,
        T selected, Action<T> choose)
    {
        var flyout = new MenuFlyout();
        foreach (var (value, text) in choices)
        {
            var item = new RadioMenuFlyoutItem { Text = text, IsChecked = EqualityComparer<T>.Default.Equals(value, selected) };
            item.Click += (_, _) => choose(value);
            flyout.Items.Add(item);
        }
        OpenFlyout(flyout, anchor);
    }

    private void ShowVolume(MediaPlayer player, Button anchor)
    {
        var slider = new global::Avalonia.Controls.Slider { Minimum = 0, Maximum = 100, Value = player.Volume, Width = 140 };
        AutomationProperties.SetName(slider, "Volume");
        var icon = new FontIcon { FontSize = 16 };
        var mute = new Button { Content = icon };
        mute.Classes.Add("mediaTransportButton");
        mute.Click += (_, _) => ToggleMute(player);
        var level = new AvTextBlock { Width = 32, VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center };
        void Sync()
        {
            var muted = player.Volume == 0;
            icon.Glyph = muted ? "\uE74F" : "\uE767";
            AutomationProperties.SetName(mute, muted ? "Unmute" : "Mute");
            level.Text = player.Volume.ToString();
        }
        Sync();
        slider.PropertyChanged += (_, e) =>
        {
            if (e.Property != RangeBase.ValueProperty) return;
            if (IsVolumeEnabled && player.Volume != (int)Math.Round(slider.Value))
                player.Volume = (int)Math.Round(slider.Value);
            Sync();
        };
        OpenFlyout(new Flyout
        {
            Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { mute, slider, level } }
        }, anchor);
        _volumeSlider = slider;
    }

    // Start discovery only on explicit user interaction. The lifetime of all
    // discovery subscriptions and native references is bounded by the flyout.
    private void ShowRenderers(MediaPlayer player, Button anchor)
    {
        var status = new AvTextBlock { Text = "Looking for devices…" };
        var panel = new StackPanel { Spacing = 6, MinWidth = 208, Children = { status } };
        var flyout = new Flyout { Content = panel };
        var discoverers = new List<RendererDiscoverer>();
        var devices = new Dictionary<string, (RendererItem Device, Button Button)>();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            if (devices.Count == 0) status.Text = "No cast devices found.";
        };
        void Select(RendererItem? device)
        {
            if (player.SelectRenderer(device)) flyout.Hide();
            else status.Text = "Couldn't switch playback device.";
        }
        if (player.RendererName is { } name)
        {
            var stop = new Button { Content = $"Disconnect {name}" };
            stop.Click += (_, _) => Select(null);
            panel.Children.Add(stop);
        }
        void Added(object? sender, RendererDiscovererItemAddedEventArgs e)
        {
            var device = e.RendererItem;
            Dispatcher.UIThread.Post(() =>
            {
                if (!flyout.IsOpen || devices.ContainsKey(device.Name))
                {
                    device.Dispose();
                    return;
                }
                status.Text = "Play on";
                var button = new Button { Content = device.Name };
                button.Click += (_, _) => Select(device);
                devices.Add(device.Name, (device, button));
                panel.Children.Add(button);
            });
        }
        void Deleted(object? sender, RendererDiscovererItemDeletedEventArgs e)
        {
            using var device = e.RendererItem;
            var name = device.Name;
            Dispatcher.UIThread.Post(() =>
            {
                if (!devices.Remove(name, out var row)) return;
                panel.Children.Remove(row.Button);
                row.Device.Dispose();
                if (devices.Count == 0) status.Text = "No cast devices found.";
            });
        }
        flyout.Closed += (_, _) =>
        {
            timer.Stop();
            foreach (var discovery in discoverers)
            {
                discovery.ItemAdded -= Added;
                discovery.ItemDeleted -= Deleted;
                discovery.Stop();
                discovery.Dispose();
            }
            foreach (var row in devices.Values) row.Device.Dispose();
            devices.Clear();
        };
        OpenFlyout(flyout, anchor);
        if (!flyout.IsOpen || MediaPlayer.Core is not { } core) return;
        foreach (var descriptor in core.RendererList)
        {
            var discovery = new RendererDiscoverer(core, descriptor.Name);
            discovery.ItemAdded += Added;
            discovery.ItemDeleted += Deleted;
            if (discovery.Start()) discoverers.Add(discovery);
            else discovery.Dispose();
        }
        if (discoverers.Count == 0) status.Text = "Device discovery is unavailable.";
        else timer.Start();
    }
}
