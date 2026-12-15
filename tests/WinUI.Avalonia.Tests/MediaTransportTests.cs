using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class MediaTransportTests : IDisposable
{
    private readonly Window _window = new() { Width = 820, Height = 460 };
    private readonly W.MediaPlayerElement _host = new() { Width = 640, Height = 360 };
    private W.MediaTransportControls Bar => _host.TransportControls;
    private static string Sample => Path.Combine(AppContext.BaseDirectory, "Assets", "ladybug.mp4");

    private void Show()
    {
        _host.AreTransportControlsEnabled = true;
        _window.Content = _host;
        _window.Show();
        Layout();
    }

    private void Layout()
    {
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
    }

    private T Part<T>(string name) where T : Control =>
        Bar.GetVisualDescendants().OfType<T>().Single(c => c.Name == "PART_" + name);

    private Button FindButton(string action) => Part<Button>(action + "Button");

    private void Click(string action)
    {
        var button = FindButton(action);
        Assert.True(button.IsEffectivelyVisible && button.IsEffectivelyEnabled, action);
        var point = button.TranslatePoint(new Point(20, 20), _window)!.Value;
        _window.MouseMove(point);
        _window.MouseDown(point, MouseButton.Left);
        _window.MouseUp(point, MouseButton.Left);
        Layout();
    }

    private void Press(PhysicalKey key)
    {
        _window.KeyPressQwerty(key, RawInputModifiers.None);
        _window.KeyReleaseQwerty(key, RawInputModifiers.None);
        Layout();
    }

    private static async Task Until(Func<bool> condition)
    {
        for (int i = 0; i < 160 && !condition(); i++) await Task.Delay(50);
        Assert.True(condition());
    }

    [AvaloniaFact]
    public void DefaultVisibilityIsIndependentFromCommandsAndAutoHide()
    {
        Assert.False(_host.AreTransportControlsEnabled);
        Assert.True(Bar.ShowAndHideAutomatically && Bar.IsSeekBarVisible && Bar.IsZoomEnabled);
        Assert.False(Bar.IsCompact || Bar.IsStopButtonVisible || Bar.IsFastRewindEnabled);
        Show();
        var panel = Part<Border>("TransportPanel");
        Assert.InRange(panel.Bounds.Height, 99, 105);
        Assert.Equal(320, FindButton("Play").TranslatePoint(new Point(20, 20), Bar)!.Value.X, 1);
        Bar.IsVolumeEnabled = false;
        Bar.IsZoomEnabled = false;
        Bar.IsSeekEnabled = false;
        Assert.True(FindButton("Mute").IsVisible && !FindButton("Mute").IsEnabled);
        Assert.True(FindButton("AspectRatio").IsVisible && !FindButton("AspectRatio").IsEnabled);
        Assert.True(Part<Slider>("Timeline").IsVisible && !Part<Slider>("Timeline").IsEnabled);
        Bar.IsVolumeButtonVisible = Bar.IsSeekBarVisible = Bar.IsZoomButtonVisible = false;
        Layout();
        Assert.False(FindButton("Mute").IsVisible || Part<Slider>("Timeline").IsVisible || FindButton("AspectRatio").IsVisible);
        Assert.InRange(panel.Bounds.Height, 46, 50);
        Bar.ShowAndHideAutomatically = false;
        Bar.Hide();
        _window.MouseMove(new Point(380, 380));
        Assert.False(panel.IsHitTestVisible);
        Bar.Show();
        Assert.True(panel.IsHitTestVisible);
    }

    [AvaloniaFact]
    public void CompactAndExpandedCommandsNeverCoverTheSliderOrEachOther()
    {
        Show();
        foreach (var property in typeof(W.MediaTransportControls).GetProperties()
                     .Where(p => p.Name.EndsWith("ButtonVisible", StringComparison.Ordinal)))
            property.SetValue(Bar, true);
        foreach (var compact in new[] { true, false })
        {
            Bar.IsCompact = compact;
            foreach (var width in new[] { 728, 515, 362, 320, 250, 169, 120, 90, 728 })
            {
                _host.Width = width;
                Layout();
                Assert.Equal(compact, Bar.IsCompact);
                var rects = new List<Rect>();
                foreach (var item in Bar.GetVisualDescendants().OfType<Control>()
                             .Where(c => c is Button or Slider && c.IsEffectivelyVisible && c.TemplatedParent == Bar))
                {
                    var rect = new Rect(item.TranslatePoint(default, Bar)!.Value, item.Bounds.Size);
                    Assert.True(rect.Left >= 0 && rect.Right <= width, $"{width} {item.Name} {rect}");
                    Assert.DoesNotContain(rects, r => r.Intersects(rect));
                    rects.Add(rect);
                }
                Assert.True(FindButton("Play").IsVisible);
                Assert.Equal(width < 728, FindButton("More").IsVisible);
            }
        }
        Bar.FastPlayFallbackBehaviour = W.FastPlayFallbackBehaviour.Hide;
        Assert.False(FindButton("FastRewind").IsVisible);
        Bar.FastPlayFallbackBehaviour = W.FastPlayFallbackBehaviour.Disable;
        Assert.True(FindButton("FastRewind").IsVisible && !FindButton("FastRewind").IsEnabled);
    }

    [AvaloniaFact]
    public void ReplacingTheHostAndPlayerDoesNotDisposeBorrowedPlayback()
    {
        Show();
        var original = _host.MediaPlayer;
        using var other = new W.MediaPlayer();
        _host.SetMediaPlayer(other);
        Assert.False(original.IsAvailable);
        var old = Bar;
        _host.TransportControls = new W.MediaTransportControls { IsCompact = true };
        Layout();
        Assert.Null(old.MediaPlayer);
        Assert.False(old.IsAttachedToVisualTree());
        Assert.Same(other, Bar.MediaPlayer);
        Assert.Same(other, _host.GetVisualDescendants().OfType<W.MediaPlayerPresenter>().Single().MediaPlayer);
        Click("AspectRatio");
        Assert.Equal(Stretch.UniformToFill, _host.Stretch);
        _host.SetMediaPlayer(null);
        Assert.NotSame(other, Bar.MediaPlayer);
        Assert.True(other.IsAvailable);
    }

    [AvaloniaFact]
    public void FullWindowUsesTheWindowSurfaceAndRestoresFocusOnEscape()
    {
        Show();
        for (var n = 0; n < 2; n++)
        {
            Click("FullWindow");
            Assert.True(_host.IsFullWindow);
            Assert.NotNull(Bar.FindAncestorOfType<OverlayLayer>());
            Assert.Equal(_window.ClientSize.Width, Bar.Bounds.Width, 1);
            Press(PhysicalKey.Escape);
            Assert.False(_host.IsFullWindow);
            Assert.Equal(WindowState.Normal, _window.WindowState);
            Assert.Same(_host, Bar.FindAncestorOfType<W.MediaPlayerElement>());
            Assert.Equal(640, Bar.Bounds.Width);
        }
    }

    [AvaloniaFact]
    public async Task PlaybackCommandsUseTheCurrentPlayerAndRespectDisabledKeys()
    {
        var player = _host.MediaPlayer;
        _host.Source = Sample;
        Bar.IsRepeatButtonVisible = Bar.IsRepeatEnabled = true;
        Bar.IsFastForwardButtonVisible = Bar.IsFastForwardEnabled = true;
        Bar.IsStopButtonVisible = Bar.IsStopEnabled = true;
        Bar.IsPreviousTrackButtonVisible = Bar.IsNextTrackButtonVisible = true;
        int next = 0, previous = 0;
        Bar.PreviousTrackRequested += (_, _) => previous++;
        Bar.NextTrackRequested += (_, _) => next++;
        Show();
        await Until(() => player.Duration.TotalSeconds > 10);
        Layout();
        Click("NextTrack");
        Click("PreviousTrack");
        Assert.Equal((1, 1), (next, previous));
        player.Volume = 42;
        Bar.Focus();
        Press(PhysicalKey.M);
        Assert.Equal(0, player.Volume);
        Press(PhysicalKey.M);
        Assert.Equal(42, player.Volume);
        Bar.IsVolumeEnabled = false;
        Press(PhysicalKey.ArrowDown);
        Assert.Equal(42, player.Volume);
        player.Volume = 0;
        Click("Repeat");
        Assert.True(player.IsLoopingEnabled);
        Click("Play");
        await Until(() => player.State == W.MediaPlaybackState.Playing && player.IsSeekable && player.Position.TotalSeconds > 0);
        Click("FastForward");
        Assert.Equal(2, player.PlaybackRate);
        Click("Play");
        Assert.Equal(1, player.PlaybackRate);
        Click("Play");
        await Until(() => player.State == W.MediaPlaybackState.Paused);
        Bar.Focus();
        var position = player.Position;
        Press(PhysicalKey.ArrowRight);
        await Until(() => player.Position > position + TimeSpan.FromSeconds(4));
        Bar.IsSeekEnabled = false;
        position = player.Position;
        Press(PhysicalKey.ArrowLeft);
        Assert.Equal(position, player.Position);
        Click("Stop");
        Assert.Equal(W.MediaPlaybackState.Stopped, player.State);
        _host.Source = null;
        Assert.Null(player.Source);
        Assert.False(FindButton("Play").IsEnabled);
    }

    [AvaloniaFact]
    public async Task DeferredScrubbingSkipsOutdatedThumbnailsAndAcceptsMultipleDeferrals()
    {
        _host.Source = Sample;
        Show();
        await Until(() => _host.MediaPlayer.Duration.TotalSeconds > 10);
        Layout();
        var requests = new List<(W.MediaTransportControlsThumbnailRequestedEventArgs Args,
            W.MediaThumbnailDeferral First, W.MediaThumbnailDeferral Second)>();
        Bar.ThumbnailRequested += (_, e) => requests.Add((e, e.GetDeferral(), e.GetDeferral()));
        var slider = Part<Slider>("Timeline");
        foreach (var x in new[] { 120, 460 })
            _window.MouseMove(slider.TranslatePoint(new Point(x, 16), _window)!.Value);
        Assert.Equal(2, requests.Count);
        Assert.True(requests[0].Args.Position < requests[1].Args.Position);
        Assert.Throws<InvalidOperationException>(() => requests[0].Args.GetDeferral());
        global::Avalonia.Media.Imaging.Bitmap? latest = null;
        foreach (var (args, first, second) in requests.AsEnumerable().Reverse())
        {
            using var inputStream = global::Avalonia.Platform.AssetLoader.Open(
                new Uri("avares://WinUI.Avalonia.Gallery/Assets/MediaThumbnails/ladybug-00.jpg"));
            args.SetThumbnailImage(inputStream);
            first.Complete();
            first.Dispose();
            second.Complete();
            Assert.NotNull(Bar.Thumbnail);
            latest ??= Bar.Thumbnail;
            Assert.Same(latest, Bar.Thumbnail);
            Assert.Throws<InvalidOperationException>(() => args.SetThumbnailImage(inputStream));
        }
        Layout();
        var layer = OverlayLayer.GetOverlayLayer(slider)!;
        var preview = layer.Children.OfType<Border>().Single(c => c.Name == "MediaSeekPreview");
        Assert.True(preview.Bounds.Width >= 160 && preview.Bounds.Height >= 90);
        Assert.True(preview.Bounds.Bottom <= slider.TranslatePoint(default, layer)!.Value.Y);
        Assert.False(preview.IsHitTestVisible);
        _window.MouseMove(new Point(4, 4));
        Layout();
        Assert.Null(Bar.Thumbnail);
        Assert.DoesNotContain(preview, layer.Children);
    }

    [AvaloniaFact]
    public void OpenCloseAndReopenVolumeSpeedAndOverflowMenus()
    {
        _host.Source = Sample;
        Bar.IsPlaybackRateButtonVisible = Bar.IsPlaybackRateEnabled = true;
        Show();
        for (int i = 0; i < 3; i++)
        {
            Click("Mute");
            var volume = Assert.IsType<W.Flyout>(Bar.ActiveFlyout);
            var panel = Assert.IsType<StackPanel>(volume.Content);
            var slider = panel.Children.OfType<Slider>().Single();
            slider.Value = 20 + i;
            Assert.Equal(20 + i, _host.MediaPlayer.Volume);
            volume.Hide();
            Layout();
            Assert.Null(Bar.ActiveFlyout);
            Click("PlaybackRate");
            var rates = Assert.IsType<W.MenuFlyout>(Bar.ActiveFlyout);
            var rate = rates.Items.OfType<W.RadioMenuFlyoutItem>().ElementAt(4 + i);
            rate.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
            Assert.Equal(1.25 + 0.25 * i, _host.MediaPlayer.PlaybackRate);
            rates.Hide();
            Layout();
            _host.Width = 180;
            Layout();
            Click("More");
            var overflow = Assert.IsType<W.MenuFlyout>(Bar.ActiveFlyout);
            var speed = overflow.Items.OfType<W.MenuFlyoutItem>().Single(item => item.Text == "Playback speed");
            speed.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
            Layout();
            var opened = Assert.IsType<W.MenuFlyout>(Bar.ActiveFlyout);
            Assert.NotSame(overflow, opened);
            Assert.True(opened.IsOpen);
            Bar.Hide();
            Assert.False(opened.IsOpen);
            Bar.Show();
            _host.Width = 640;
            Layout();
        }
    }

    [AvaloniaFact]
    public async Task AutoHideDoesNotInterruptHoverAndRecoversOnMovementAndPause()
    {
        _host.Source = Sample;
        _host.MediaPlayer.Volume = 0;
        Show();
        var panel = Part<Border>("TransportPanel");
        Click("Play");
        await Until(() => _host.MediaPlayer.IsPlaying && _host.MediaPlayer.Position.TotalSeconds > 0);
        await Task.Delay(3250);
        Assert.True(panel.IsHitTestVisible && panel.IsPointerOver);
        _window.MouseMove(new Point(320, 120));
        await Until(() => !panel.IsHitTestVisible);
        _window.MouseMove(new Point(322, 121));
        Assert.True(panel.IsHitTestVisible);
        Bar.Hide();
        _host.MediaPlayer.Pause();
        await Until(() => panel.IsHitTestVisible);
    }

    [AvaloniaFact]
    public async Task RepeatRestartsAtEndAndCloseClearsPendingNotifications()
    {
        var player = _host.MediaPlayer;
        _host.Source = Sample;
        player.Volume = 0;
        player.IsLoopingEnabled = true;
        int ends = 0;
        player.StateChanged += (_, state) => { if (state == W.MediaPlaybackState.Ended) ends++; };
        Show();
        player.Play();
        await Until(() => player.IsSeekable && player.Duration.TotalSeconds > 10 && player.Position.TotalSeconds > 0);
        player.Position = player.Duration - TimeSpan.FromMilliseconds(800);
        await Until(() => ends == 1 && player.IsPlaying && player.Position.TotalSeconds is > 0 and < 4);
        player.Close();
        await Task.Delay(300);
        Assert.Equal(W.MediaPlaybackState.None, player.State);
        Assert.Equal(TimeSpan.Zero, player.Duration);
        Assert.Null(_host.Source);
    }

    public void Dispose()
    {
        _window.Close();
        _host.MediaPlayer.Dispose();
    }
}
