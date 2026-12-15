using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Gallery;
using W = WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class SplitViewTests : IDisposable
{
    private readonly Window _window = new() { Width = 520, Height = 300 };
    private readonly Button _pane = new() { Content = "Mail" };
    private readonly Button _body = new()
    {
        Content = "Document", HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch
    };

    private void Layout()
    {
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
    }

    private W.SplitView Show(bool open = false, W.SplitViewDisplayMode mode = W.SplitViewDisplayMode.Overlay)
    {
        var view = new W.SplitView
        {
            Pane = _pane, Content = _body, DisplayMode = mode, IsPaneOpen = open,
            HorizontalContentAlignment = global::Avalonia.Layout.HorizontalAlignment.Stretch
        };
        _window.Content = view;
        _window.Show();
        Layout();
        return view;
    }

    private static Border Part(Control view, string name) =>
        view.GetVisualDescendants().OfType<Border>().Single(b => b.Name == name);

    private void Click(double x, double y)
    {
        var pt = new Point(x, y);
        Assert.True(_body.Bounds.Width >= 180 && _body.Bounds.Height >= 295, $"Content area {_body.Bounds}");
        _window.MouseMove(pt);
        _window.MouseDown(pt, MouseButton.Left);
        _window.MouseUp(pt, MouseButton.Left);
        Layout();
    }

    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void ModesPreservePaneLayoutAndRespectTheContentInset(bool open, bool right)
    {
        var view = Show(open);
        view.PanePlacement = right ? W.SplitViewPanePlacement.Right : W.SplitViewPanePlacement.Left;
        view.OpenPaneLength = 280;
        var panel = Part(view, "PART_PaneRoot");
        var content = view.GetVisualDescendants().OfType<Panel>().Single(p => p.Name == "PART_ContentRoot");
        foreach (var mode in Enum.GetValues<W.SplitViewDisplayMode>())
        {
            view.DisplayMode = mode;
            Layout();
            bool compact = mode is W.SplitViewDisplayMode.CompactInline or W.SplitViewDisplayMode.CompactOverlay;
            bool overlay = mode is W.SplitViewDisplayMode.Overlay or W.SplitViewDisplayMode.CompactOverlay;
            var inset = open && !overlay ? 280 : compact ? 48 : 0;
            Assert.Equal(new Rect(right ? 0 : inset, 0, 520 - inset, 300), content.Bounds);
            Assert.Equal(open || compact, panel.IsVisible);
            Assert.Equal(open && overlay, Part(view, "PART_LightDismissLayer").IsVisible);
            if (!panel.IsVisible) continue;
            Assert.Equal(new Rect(right ? 240 : 0, 0, 280, 300), panel.Bounds);
            var clip = Assert.IsType<RectangleGeometry>(panel.Clip);
            Assert.Equal(new Rect(right && !open ? 232 : 0, 0, open ? 280 : 48, 300), clip.Rect);
        }
    }

    [AvaloniaFact]
    public void SettingsNotifyBindingsAndRemainLiveWhenLengthsCross()
    {
        var view = Show();
        var state = view.TemplateSettings;
        Assert.Equal((320d, -320d, 272d, -272d), (state.OpenPaneLength, state.NegativeOpenPaneLength,
            state.OpenPaneLengthMinusCompactLength, state.NegativeOpenPaneLengthMinusCompactLength));
        var changed = new HashSet<string>();
        state.PropertyChanged += (_, e) => changed.Add(e.Property.Name);
        view.CompactPaneLength = 56;
        view.OpenPaneLength = 38;
        Assert.Same(state, view.TemplateSettings);
        Assert.Equal(new GridLength(56), state.CompactPaneGridLength);
        Assert.Equal(new GridLength(38), state.OpenPaneGridLength);
        Assert.Equal(-18, state.OpenPaneLengthMinusCompactLength);
        Assert.Equal(18, state.NegativeOpenPaneLengthMinusCompactLength);
        Assert.Equal(6, changed.Count);
        Assert.Throws<ArgumentException>(() => view.OpenPaneLength = -12);
    }

    [AvaloniaFact]
    public async Task DismissalIsCancelableAndCannotPassThroughToUnderlyingContent()
    {
        var view = Show(true);
        int attempts = 0, clicks = 0, closed = 0;
        view.PaneClosing += (_, args) => args.Cancel = ++attempts == 1;
        view.PaneClosed += (_, _) => closed++;
        _body.Click += (_, _) => clicks++;
        var layer = Part(view, "PART_LightDismissLayer");
        Assert.Equal(0, Assert.IsAssignableFrom<ISolidColorBrush>(layer.Background).Color.A);
        view.LightDismissOverlayMode = W.LightDismissOverlayMode.On;
        Layout();
        Assert.Equal(153, Assert.IsAssignableFrom<ISolidColorBrush>(layer.Background).Color.A);
        Click(410, 150);
        Assert.True(view.IsPaneOpen);
        Assert.Equal(1, attempts);
        Click(410, 150);
        await Task.Delay(190);
        Layout();
        Assert.False(view.IsPaneOpen);
        Assert.Equal((2, 0, 1), (attempts, clicks, closed));
        Assert.False(layer.IsVisible);
        Click(410, 150);
        Assert.Equal(1, clicks);
    }

    [AvaloniaFact]
    public async Task ReversalDoesNotCompleteTheAbandonedTransitionAndEscapeReturnsFocus()
    {
        var view = Show();
        Assert.True(_body.Focus());
        var events = new List<string>();
        view.PaneOpening += (_, _) => events.Add("opening");
        view.PaneOpened += (_, _) => events.Add("opened");
        view.PaneClosing += (_, _) => events.Add("closing");
        view.PaneClosed += (_, _) => events.Add("closed");
        view.IsPaneOpen = true;
        await Task.Delay(45);
        view.IsPaneOpen = false;
        await Task.Delay(180);
        Assert.Equal(new[] { "opening", "closing", "closed" }, events);
        view.IsPaneOpen = true;
        await Task.Delay(300);
        Layout();
        Assert.True(_pane.IsFocused);
        _window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        _window.KeyRelease(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Assert.False(view.IsPaneOpen);
        Assert.True(_body.IsFocused);
        await Task.Delay(170);
        Assert.Equal(new[] { "opening", "closing", "closed", "opening", "opened", "closing", "closed" }, events);
    }

    [AvaloniaFact]
    public void CompactClipDoesNotInterceptClicksOnTheContent()
    {
        var view = Show(false, W.SplitViewDisplayMode.CompactInline);
        int clicks = 0;
        _body.Click += (_, _) => clicks++;
        Click(150, 150);
        view.PanePlacement = W.SplitViewPanePlacement.Right;
        Layout();
        Click(380, 150);
        Assert.Equal(2, clicks);
    }

    [AvaloniaFact]
    public void SampleShowsCurrentSelectionAndSynchronizesTheToggleAfterDismissal()
    {
        _window.Width = 1100;
        _window.Height = 780;
        Assert.True(GalleryReferencePageFactory.TryCreate(GalleryCatalog.Find("splitview")!, out var page));
        _window.Content = page;
        _window.Show();
        Layout();
        var example = page.GetVisualDescendants().OfType<GalleryControlExample>().Single();
        var view = Assert.IsType<W.SplitView>(example.Sample);
        var output = Assert.IsType<TextBlock>(example.Output);
        Assert.Contains("280", output.Text);
        view.DisplayMode = W.SplitViewDisplayMode.CompactOverlay;
        view.PanePlacement = W.SplitViewPanePlacement.Right;
        view.CompactPaneLength = 64;
        view.IsPaneOpen = false;
        Layout();
        Assert.Contains("Right", output.Text);
        Assert.Contains("64", output.Text);
        Assert.False(example.GetVisualDescendants().OfType<global::Avalonia.Controls.Primitives.ToggleButton>()
            .Single(b => Equals(b.Content, "IsPaneOpen")).IsChecked);
        var mail = view.GetVisualDescendants().OfType<Button>().Last();
        mail.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Assert.Contains("Mail", output.Text);
    }

    public void Dispose() => _window.Close();
}
