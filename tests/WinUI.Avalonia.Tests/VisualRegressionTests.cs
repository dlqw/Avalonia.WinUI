using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using System.Runtime.InteropServices;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using System.Windows.Input;
using WinUI.Avalonia.Gallery;
using W = WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class VisualRegressionTests
{
    private sealed class BrushProbe : W.FluentBrushTransition
    {
        public IBrush? Frame(IBrush from, IBrush to, double progress) => Interpolate(progress, from, to);
        public Color Sample(IBrush from, IBrush to, double progress) =>
            ((ISolidColorBrush)Interpolate(progress, from, to)!).Color;
    }

    [AvaloniaFact]
    public void TransparentWhiteNeverFlashesAcrossDarkSurfaces()
    {
        var transition = new BrushProbe();
        var dark = new SolidColorBrush(Color.Parse("#2F2F2F"));
        for (var i = 1; i < 100; i++)
        {
            var entering = transition.Sample(Brushes.Transparent, dark, i / 100d);
            var leaving = transition.Sample(dark, Brushes.Transparent, 1 - i / 100d);
            Assert.Equal(47, entering.R);
            Assert.Equal(47, leaving.B);
            Assert.InRange(entering.A, i * 2.55 - 0.51, i * 2.55 + 0.51);
            Assert.InRange(Math.Abs(leaving.A - entering.A), 0, 1);
        }
    }

    [AvaloniaFact]
    public async Task ADelayedCompositorCannotLeaveAHoverHalfPaintedOrReverseTheNextState()
    {
        var transition = new BrushProbe { Duration = TimeSpan.FromMilliseconds(83), EnsureCompletion = true };
        var background = new SolidColorBrush(Color.Parse("#2F2F2F"));
        var highlight = new SolidColorBrush(Color.Parse("#48B4FF"));
        var first = Assert.IsType<SolidColorBrush>(transition.Frame(background, highlight, .4));
        var frozen = first.Color;
        var reverse = Assert.IsType<SolidColorBrush>(transition.Frame(first, background, .2));
        var other = Assert.IsType<SolidColorBrush>(transition.Frame(Brushes.Transparent, highlight, 0));
        await Task.Delay(180);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(frozen, first.Color);
        Assert.Equal(background.Color, reverse.Color);
        Assert.Equal(highlight.Color, other.Color);
        Assert.Equal(Color.Parse("#2F2F2F"), background.Color);
        Assert.Equal(Color.Parse("#48B4FF"), highlight.Color);
    }

    private static void Pump(int count = 1)
    {
        for (var i = 0; i < count; i++)
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(12);
        }
    }

    private static Point Center(Control control, Window window) =>
        control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

    private static void Click(Window window, Point point)
    {
        window.MouseMove(point);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Pump(3);
    }

    [AvaloniaFact]
    public async Task SelectedFilterAndMotionCardsKeepHoverAcrossChildElements()
    {
        var window = new Window { RequestedThemeVariant = ThemeVariant.Dark, Width = 900, Height = 760, Content = new GalleryHomePage() };
        window.Show();
        try
        {
            await Task.Delay(150);
            async Task Check(Button button, bool selected)
            {
                var presenter = button.GetVisualDescendants().OfType<ContentPresenter>().First(p => p.Name == "PART_ContentPresenter");
                var label = button.GetVisualDescendants().OfType<TextBlock>().First();
                var foreground = ((ISolidColorBrush)label.Foreground!).Color;
                var original = ((ISolidColorBrush)presenter.Background!).Color;
                var center = Center(button, window);
                var icon = button.GetVisualDescendants().First(v => v is W.IconElement or Image or global::Avalonia.Controls.Shapes.Path);
                if (button.Classes.Contains("home-filter"))
                {
                    var path = Assert.IsType<global::Avalonia.Controls.Shapes.Path>(icon);
                    Assert.Equal(1.25, path.StrokeThickness);
                    Assert.Equal(foreground, ((ISolidColorBrush)path.Stroke!).Color);
                    Assert.Equal(FontWeight.SemiBold, label.FontWeight);
                }
                var hovered = Color.Parse(selected ? "#45B3ED" :
                    button.Classes.Contains("section-card") ? "#333333" : "#393939");
                async Task WaitForColor(Color target)
                {
                    for (var tick = 0; tick < 120; tick++)
                    {
                        await Task.Delay(16);
                        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                        var actual = ((ISolidColorBrush)presenter.Background!).Color;
                        if (actual == target) return;
                        // Even interrupted transitions must not flash brighter than either endpoint.
                        if (actual.A > 0) Assert.True(actual.R <= Math.Max(hovered.R, original.A == 0 ? 0 : original.R));
                    }
                    Assert.Equal(target, ((ISolidColorBrush)presenter.Background!).Color);
                }
                for (var cycle = 0; cycle < 2; cycle++)
                {
                    window.MouseMove(Center((Control)icon, window));
                    await WaitForColor(hovered);
                    for (var i = 0; i < 18; i++)
                    {
                        if (i < 8) window.MouseMove(center.WithX(center.X + i));
                        await Task.Delay(16);
                        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                        Assert.True(button.IsPointerOver);
                        Assert.Equal(foreground, ((ISolidColorBrush)label.Foreground!).Color);
                        Assert.Equal(hovered, ((ISolidColorBrush)presenter.Background!).Color);
                    }
                    window.MouseMove(new Point(1, 1));
                    await WaitForColor(original);
                    Assert.False(button.IsPointerOver);
                    Assert.Equal(original, ((ISolidColorBrush)presenter.Background!).Color);
                }
            }
            var buttons = window.GetVisualDescendants().OfType<Button>();
            await Check(buttons.Single(b => b.Name == "RecentFilterButton"), true);
            await Check(buttons.Single(b => b.Name == "FavoritesFilterButton"), false);
            window.Content = new GallerySectionPage("Motion", null, GalleryCatalog.FindGroup("motion")!.Items);
            await Task.Delay(150);
            await Check(window.GetVisualDescendants().OfType<Button>().First(b => b.Classes.Contains("section-card")), false);
        }
        finally { window.Close(); }
    }

    private sealed class Counter : ICommand
    {
        public int Calls { get; private set; }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => Calls++;
        public event EventHandler? CanExecuteChanged { add { } remove { } }
    }

    [AvaloniaFact]
    public void GridSlidersMatchTheirLabelsAndChangeTheCorrectAxis()
    {
        var window = new Window { Width = 940, Height = 700, Content = Page("grid") };
        try
        {
            window.Show();
            Pump(3);
            var example = window.GetVisualDescendants().OfType<GalleryControlExample>().Single();
            var options = Assert.IsType<StackPanel>(example.Options);
            var sample = Assert.IsType<Grid>(example.Sample);
            var grid = Assert.IsType<Grid>(sample.Children.Single());
            var red = grid.Children[0];
            var columns = new List<double>();
            foreach (var label in options.GetVisualDescendants().OfType<TextBlock>())
            {
                if (label.Parent is not Grid pair) continue;
                var index = Grid.GetColumn(label);
                var slider = pair.Children.OfType<Slider>().Single(s => Grid.GetColumn(s) == index);
                Assert.True(label.TextLayout.Width <= label.Bounds.Width + 1);
                Assert.True(Center(label, window).Y < Center(slider, window).Y);
                columns.Add(Center(slider, window).X);
                slider.Value = label.Text switch
                {
                    "ColumnSpacing" => 12, "RowSpacing" => 18, "GridColumn" => 2, "GridRow" => 1,
                    _ => throw new InvalidOperationException(label.Text)
                };
            }
            Assert.Equal(4, columns.Count);
            Assert.True(columns[0] < columns[1]);
            Assert.Equal(columns[0], columns[2]);
            Assert.Equal(columns[1], columns[3]);
            Assert.Equal(12, grid.ColumnSpacing);
            Assert.Equal(18, grid.RowSpacing);
            Assert.Equal(2, Grid.GetColumn(red));
            Assert.Equal(1, Grid.GetRow(red));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void TabCloseButtonOnlyAcceptsInputWhileShownAndStripReflows()
    {
        var tabs = new W.TabView { IsAddTabButtonVisible = false,
            CloseButtonOverlayMode = W.TabCloseButtonOverlayMode.OnPointerOver };
        var first = new W.TabViewItem { Header = "Home", IsClosable = true };
        var next = new W.TabViewItem { Header = "Document 1", IsClosable = true };
        tabs.Items.Add(first);
        tabs.Items.Add(next);
        tabs.SelectedIndex = 0;
        var window = new Window { Width = 440, Height = 240, Content = tabs };
        try
        {
            window.Show();
            Pump(4);
            var close = next.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_CloseButton");
            window.MouseMove(new Point(10, 180));
            Pump(2);
            Assert.Equal(0, close.Opacity);
            Assert.False(close.IsHitTestVisible);
            var width = first.Bounds.Width;
            tabs.TabStripHeader = new Border { Width = 100 };
            Pump(4);
            Assert.True(first.Bounds.Width < width - 40);
            tabs.TabStripHeader = null;
            Pump(4);
            Assert.Equal(width, first.Bounds.Width);
            window.MouseMove(Center(next, window));
            Pump(2);
            Assert.Equal(1, close.Opacity);
            Assert.True(close.IsHitTestVisible);
            window.MouseMove(Center(close, window));
            Pump(4);
            Assert.True(close.IsPointerOver);
            Assert.Equal(1, close.Opacity);
            window.MouseMove(new Point(10, 180));
            Pump(2);
            Assert.Equal(0, close.Opacity);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void NavigationPaneTargetsSurviveQuickReversalsAndReleaseContent()
    {
        var clicks = 0;
        var body = new Button { Content = "Page action", HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Right };
        body.Click += (_, _) => clicks++;
        var nav = new W.NavigationView { PaneTitle = "Pane Title", Content = body, IsPaneOpen = true,
            PaneDisplayMode = W.NavigationViewPaneDisplayMode.LeftCompact };
        var window = new Window { Width = 620, Height = 480, Content = nav };
        try
        {
            window.Show();
            Pump(3);
            var title = nav.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PART_PaneTitle");
            var smoke = nav.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PART_Smoke");
            foreach (var mode in new[] { W.NavigationViewPaneDisplayMode.LeftCompact, W.NavigationViewPaneDisplayMode.LeftMinimal })
            {
                nav.PaneDisplayMode = mode;
                nav.IsPaneOpen = true;
                Pump();
                Assert.True(title.IsVisible && smoke.IsVisible);
                nav.IsPaneOpen = false;
                Pump();
                nav.IsPaneOpen = true;
                Pump();
                nav.IsPaneOpen = false;
                nav.PaneTitle = "Revised title";
                Assert.False(title.IsVisible);
                Assert.False(smoke.IsVisible);
                Pump(15);
                Assert.False(title.IsVisible);
                Click(window, Center(body, window));
            }
            Assert.Equal(2, clicks);
        }
        finally { window.Close(); }
    }

    private static Control Page(string id)
    {
        Assert.True(GalleryReferencePageFactory.TryCreate(GalleryCatalog.Find(id)!, out var page));
        return page;
    }

    [AvaloniaFact]
    public void TeachingTipReopensAfterCloseActionAndLightDismiss()
    {
        var window = new Window { Width = 880, Height = 800, Content = Page("teachingtip") };
        window.Show();
        try
        {
            Pump(5);
            var tip = window.GetVisualDescendants().OfType<W.TeachingTip>().First();
            var popup = tip.GetVisualDescendants().OfType<Popup>().Single();
            var action = new Counter();
            var close = new Counter();
            tip.ActionButtonCommand = action;
            tip.CloseButtonCommand = close;
            int opened = 0, closed = 0;
            tip.Opened += (_, _) => opened++;
            tip.Closed += (_, _) => closed++;
            foreach (var name in new[] { "PART_CloseButton", "PART_ActionButton", null, "PART_CloseButton" })
            {
                Click(window, Center(tip.Target!, window));
                Assert.True(tip.IsOpen && popup.IsOpen);
                var parts = popup.Child!.GetVisualDescendants().OfType<Control>().ToArray();
                var surface = parts.Single(p => p.Name == "PART_Surface");
                var tail = parts.Single(p => p.Name == "PART_Beak");
                Assert.True(surface.Bounds.Right < popup.Child!.Bounds.Width);
                Assert.True(surface.Bounds.Bottom < popup.Child!.Bounds.Height);
                Assert.True(tail.VerticalAlignment == global::Avalonia.Layout.VerticalAlignment.Top,
                    $"Target {Center(tip.Target!, window)}, tail {Center(tail, window)}, surface {surface.Bounds}, {tail.VerticalAlignment}");
                Assert.InRange(Math.Abs(Center(tail, window).Y - surface.TranslatePoint(default, window)!.Value.Y), 0, 1);
                Click(window, name is null ? new Point(8, 8) : Center(parts.Single(p => p.Name == name), window));
                Assert.False(tip.IsOpen || popup.IsOpen);
            }
            Assert.Equal(4, opened);
            Assert.Equal(4, closed);
            Assert.Equal(1, action.Calls);
            Assert.Equal(2, close.Calls);
        }
        finally { window.Close(); }
    }

    [AvaloniaTheory]
    [InlineData(1.25)]
    [InlineData(1.5)]
    public void TeachingTipTextIsDrawnAtItsMeasuredPosition(double scale)
    {
        var window = new Window
        {
            Width = 900, Height = 760, RequestedThemeVariant = ThemeVariant.Dark,
            Content = Page("teachingtip")
        };
        window.Show();
        try
        {
            Pump(5);
            var tip = window.GetVisualDescendants().OfType<W.TeachingTip>().First();
            Click(window, Center(tip.Target!, window));
            var popup = tip.GetVisualDescendants().OfType<Popup>().Single();
            using var frame = new RenderTargetBitmap(PixelSize.FromSize(window.ClientSize, scale),
                new Vector(96 * scale, 96 * scale));
            frame.Render(window);
            var labels = popup.Child!.GetVisualDescendants().OfType<TextBlock>()
                .Where(t => t.IsEffectivelyVisible && !string.IsNullOrEmpty(t.Text)).ToArray();
            Assert.Equal(4, labels.Length);
            foreach (var label in labels)
            {
                var origin = label.TranslatePoint(default, window)!.Value;
                var area = new PixelRect((int)(origin.X * scale), (int)(origin.Y * scale),
                    (int)(label.Bounds.Width * scale), (int)(label.Bounds.Height * scale));
                var pixels = new int[area.Width * area.Height];
                var pin = GCHandle.Alloc(pixels, GCHandleType.Pinned);
                try { frame.CopyPixels(area, pin.AddrOfPinnedObject(), pixels.Length * 4, area.Width * 4); }
                finally { pin.Free(); }
                // Layout alone cannot detect text displaced by the render transform of a shadow.
                Assert.True(pixels.Count(p => ((p >> 8) & 255) >= 140) > 20, label.Text);
            }
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void BoundMenuUpdatesDoNotDuplicateSettings()
    {
        var names = new System.Collections.ObjectModel.ObservableCollection<string> { "First", "Second" };
        var nav = new W.NavigationView { MenuItemsSource = names, IsSettingsVisible = true, SelectedItem = "First" };
        var window = new Window { Width = 800, Height = 600, Content = nav };
        window.Show();
        try
        {
            Pump(3);
            var parts = nav.GetVisualDescendants().OfType<StackPanel>().ToArray();
            var menu = parts.Single(p => p.Name == "PART_MenuPanel");
            var settings = parts.Single(p => p.Name == "PART_SettingsPanel");
            Assert.Equal(2, menu.Children.Count);
            names.Add("Third");
            names.Add("Fourth");
            names.RemoveAt(1);
            Assert.Equal(3, menu.Children.Count);
            Assert.True(((W.NavigationViewItem)menu.Children[0]).IsSelected);
            Assert.Single(settings.Children.OfType<W.NavigationViewItem>());
            nav.MenuItemsSource = new[] { "Replacement" };
            names.Clear();
            Assert.Single(menu.Children);
            Assert.Single(settings.Children.OfType<W.NavigationViewItem>());
            nav.IsSettingsVisible = false;
            Assert.Empty(settings.Children);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void PageTransitionButtonsNavigateAndRestoreContent()
    {
        var window = new Window { Width = 960, Height = 800, Content = Page("pagetransition") };
        window.Show();
        try
        {
            Pump(5);
            var elements = window.GetVisualDescendants().ToArray();
            var frame = elements.OfType<W.Frame>().Single();
            var modes = elements.OfType<W.RadioButtons>().Single();
            var original = frame.Content;
            var forward = elements.OfType<Button>().Single(b => Equals(b.Content, "Navigate Forward"));
            var back = elements.OfType<Button>().Single(b => Equals(b.Content, "Navigate Backward"));
            Assert.False(back.IsEnabled);
            modes.SelectedIndex = 3;
            forward.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.True(back.IsEnabled);
            Assert.NotSame(original, frame.Content);
            Assert.Null(frame.PageTransition);
            back.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.Same(original, frame.Content);
            Assert.False(back.IsEnabled);
        }
        finally { window.Close(); }
    }

    [AvaloniaTheory]
    [InlineData(620)]
    [InlineData(860)]
    public void NavigationExamplesKeepWrappedBodyWithinViewport(double width)
    {
        var window = new Window { Width = width, Height = 760, Content = Page("navigationview") };
        window.Show();
        try
        {
            Pump(8);
            var navs = window.GetVisualDescendants().OfType<W.NavigationView>().ToArray();
            Assert.Equal(8, navs.Length);
            foreach (var nav in navs)
            {
                var body = nav.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text?.StartsWith("Lorem ipsum") == true);
                var end = body.TranslatePoint(new Point(0, body.TextLayout.Height), nav)!.Value;
                Assert.InRange(end.Y, 1, nav.Bounds.Height - 4);
            }
        }
        finally { window.Close(); }
    }
}

