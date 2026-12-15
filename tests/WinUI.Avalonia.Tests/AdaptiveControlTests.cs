using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class AdaptiveControlTests : IDisposable
{
    private readonly Window _window = new() { Width = 720, Height = 600 };
    public void Dispose() => _window.Close();
    private void Layout()
    {
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        _window.UpdateLayout();
    }

    [AvaloniaFact]
    public void TwoPaneBreakpointsAreExclusiveAndWidthWinsWhenBothApply()
    {
        var a = new Border { MinWidth = 120, MinHeight = 80 };
        var b = new Border { MinWidth = 150, MinHeight = 100 };
        var p = new TwoPaneView { Pane1 = a, Pane2 = b, Width = 400, Height = 300, MinWideModeWidth = 400, MinTallModeHeight = 300 };
        var modes = new List<TwoPaneViewMode>();
        p.ModeChanged += (_, view) =>
        {
            Assert.Same(p, view);
            modes.Add(view.Mode);
        };
        _window.Content = p;
        _window.Show();
        Layout();
        Assert.Equal(GridLength.Auto,p.Pane1Length);
        Assert.Equal(TwoPaneViewMode.SinglePane,p.Mode);
        Assert.False(b.IsAttachedToVisualTree() && b.IsEffectivelyVisible);
        p.Width = 401;
        Layout();
        Assert.Equal(TwoPaneViewMode.Wide,p.Mode);
        Assert.Equal(120, a.Bounds.Width);
        Assert.Equal(281, b.Bounds.Width);
        p.Height = 480;
        p.Width = 430;
        Layout();
        Assert.Equal(TwoPaneViewMode.Wide,p.Mode);
        p.WideModeConfiguration = TwoPaneViewWideModeConfiguration.RightLeft;
        Layout();
        Assert.Equal(new Point(310,0),a.TranslatePoint(default,p));
        Assert.Equal(default(Point),b.TranslatePoint(default,p));
        p.WideModeConfiguration = TwoPaneViewWideModeConfiguration.SinglePane;
        Layout();
        Assert.Equal(TwoPaneViewMode.Tall,p.Mode);
        Assert.Equal(80,a.Bounds.Height);
        p.TallModeConfiguration = TwoPaneViewTallModeConfiguration.BottomTop;
        Layout();
        Assert.Equal(new Point(0,400),a.TranslatePoint(default,p));
        p.Height = 300;
        p.PanePriority = TwoPaneViewPriority.Pane2;
        Layout();
        Assert.True(b.IsAttachedToVisualTree() && b.IsEffectivelyVisible);
        Assert.False(a.IsAttachedToVisualTree() && a.IsEffectivelyVisible);
        Assert.Equal(new[]{TwoPaneViewMode.Wide, TwoPaneViewMode.Tall, TwoPaneViewMode.SinglePane},modes);
        p.MinTallModeHeight = -10;
        Assert.Equal(0,p.MinTallModeHeight);
    }

    [AvaloniaFact]
    public void TogglingSemanticZoomChangesHitTestingAndRespectsLockedViews()
    {
        var a = new Button { Content = "Detail" };
        var b = new Button { Content = "Overview" };
        var zoom = new SemanticZoom { ZoomedInView = a, ZoomedOutView = b };
        _window.Content = zoom;
        _window.Show();
        Layout();
        var events = new List<string>();
        zoom.ViewChangeStarted += (_,e) => events.Add("start:"+e.IsSourceZoomedInView);
        zoom.ViewChangeCompleted += (_,e) => events.Add("end:"+e.IsSourceZoomedInView);
        zoom.ToggleActiveView();
        Layout();
        Assert.False(a.IsEffectivelyEnabled);
        Assert.True(b.IsEffectivelyEnabled);
        zoom.CanChangeViews = false;
        zoom.ToggleActiveView();
        Assert.False(zoom.IsZoomedInViewActive);
        zoom.CanChangeViews = true;
        zoom.ToggleActiveView();
        Assert.Equal(new[]{"start:True","end:True","start:False","end:False"},events);
    }

    [AvaloniaFact]
    public void RatingDistinguishesProgrammaticChangesFromUserSelectionAndExcludesCaption()
    {
        var rating = new RatingControl { Caption = "312 ratings", InitialSetValue = 3 };
        _window.Content = rating;
        _window.Show();
        Layout();
        Assert.Equal(-1,rating.PlaceholderValue);
        Assert.Equal(-1,rating.Value);
        Assert.Equal(32,rating.Bounds.Height);
        Assert.True(rating.Bounds.Width > 124);
        var changed = new List<double>();
        rating.ValueChanged += (_,_) => changed.Add(rating.Value);
        rating.Value = 3.5;
        rating.PlaceholderValue = 0;
        Assert.Equal(1,rating.PlaceholderValue);
        rating.Value = -1;
        Assert.Empty(changed);
        rating.Focus();
        _window.KeyPressQwerty(PhysicalKey.Space,RawInputModifiers.None);
        _window.KeyReleaseQwerty(PhysicalKey.Space,RawInputModifiers.None);
        Assert.Equal(3,rating.Value);
        Point At(double x) => rating.TranslatePoint(new Point(x,16),_window)!.Value;
        void Click(double x)
        {
            var pt = At(x);
            _window.MouseMove(pt);
            _window.MouseDown(pt, MouseButton.Left);
            _window.MouseUp(pt, MouseButton.Left);
            Layout();
        }
        Click(132);
        Assert.Equal(3,rating.Value);
        Click(32);
        Assert.Equal(2,rating.Value);
        Click(32);
        Assert.Equal(-1,rating.Value);
        rating.FlowDirection = FlowDirection.RightToLeft;
        Layout();
        Click(rating.Bounds.Width - 80);
        Assert.Equal(4,rating.Value);
        rating.IsReadOnly = true;
        Click(rating.Bounds.Width - 8);
        Assert.Equal(new[]{3d,2d,-1d,4d},changed);
    }

    [AvaloniaFact]
    public void RatingHoverDoesNotCommitAndDragPastStartClears()
    {
        var rating = new RatingControl { Value = 3, HorizontalAlignment = HorizontalAlignment.Center };
        _window.Content = rating;
        _window.Show();
        Layout();
        Assert.Equal(112,rating.Bounds.Width);
        var start = rating.TranslatePoint(new Point(80,16),_window)!.Value;
        _window.MouseMove(start);
        Layout();
        Assert.Equal(3,rating.Value);
        _window.MouseDown(start,MouseButton.Left);
        Assert.Equal(3,rating.Value);
        _window.MouseMove(start.WithX(start.X - 96));
        _window.MouseUp(start.WithX(start.X - 96),MouseButton.Left);
        Assert.Equal(-1,rating.Value);
        rating.PlaceholderValue = 4.5;
        rating.MaxRating = 2;
        Assert.Equal(2,rating.PlaceholderValue);
        rating.PlaceholderValue = -2;
        Assert.Equal(-1,rating.PlaceholderValue);
    }

    [AvaloniaFact]
    public void ImageRatingsUseThePlaceholderAndHoverAssetsAndRestoreAfterExit()
    {
        static IImage Picture(IBrush brush) => new DrawingImage(new GeometryDrawing
        {
            Brush = brush, Geometry = new RectangleGeometry(new Rect(0,0,16,16))
        });
        var images = new RatingItemImageInfo
        {
            UnsetImage = Picture(Brushes.Gray), Image = Picture(Brushes.Red),
            PlaceholderImage = Picture(Brushes.Gold), PointerOverPlaceholderImage = Picture(Brushes.Lime),
            PointerOverImage = Picture(Brushes.Blue), DisabledImage = Picture(Brushes.Purple)
        };
        var rating = new RatingControl { ItemInfo = images, PlaceholderValue = 2.5, HorizontalAlignment = HorizontalAlignment.Center };
        _window.Content = rating;
        _window.Show();
        Layout();
        var pt = rating.TranslatePoint(new Point(8,16),_window)!.Value;
        Color Sample()
        {
            Layout();
            using var frame = _window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            using var data = new MemoryStream();
            frame.Save(data);
            using var bitmap = SkiaSharp.SKBitmap.Decode(data.ToArray());
            var pixel = bitmap.GetPixel((int)pt.X,(int)pt.Y);
            return Color.FromRgb(pixel.Red,pixel.Green,pixel.Blue);
        }
        Assert.Equal(Colors.Gold,Sample());
        _window.MouseMove(pt);
        Assert.Equal(Colors.Lime,Sample());
        _window.MouseMove(default);
        Assert.Equal(Colors.Gold,Sample());
        rating.Value = 2;
        Assert.Equal(Colors.Red,Sample());
        _window.MouseMove(pt);
        Assert.Equal(Colors.Blue,Sample());
        rating.IsEnabled = false;
        Assert.Equal(Colors.Purple,Sample());
    }
}

