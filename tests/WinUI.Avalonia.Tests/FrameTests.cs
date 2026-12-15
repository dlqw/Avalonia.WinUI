using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using W = WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public class FrameTests
{
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void CancellingTraversalPreservesTheExactEntryForRetry(bool forward)
    {
        var frame = new W.Frame();
        var a = new Border();
        var b = new Border();
        frame.Navigate(a);
        frame.Navigate(b);
        if (forward) Assert.True(frame.GoBack());
        var history = forward ? frame.ForwardStack : frame.BackStack;
        var entry = Assert.Single(history);
        var stops = 0;
        var veto = true;
        frame.Navigating += (_, args) => args.Cancel = veto;
        frame.NavigationStopped += (_, _) => stops++;
        bool Travel() => forward ? frame.GoForward() : frame.GoBack();
        Assert.False(Travel());
        Assert.Equal(1, stops);
        Assert.Same(forward ? a : b, frame.Content);
        Assert.Same(entry, Assert.Single(history));
        veto = false;
        Assert.True(Travel());
        Assert.Same(forward ? b : a, frame.Content);
        Assert.Empty(history);
    }

    [AvaloniaFact]
    public void FailedConstructionDoesNotConsumeHistory()
    {
        var frame = new W.Frame();
        var current = new Border();
        frame.Navigate(current);
        var entry = new W.PageStackEntry(typeof(BrokenPage), 7, null);
        frame.BackStack.Add(entry);
        frame.NavigationFailed += (_, e) => e.Handled = true;
        Assert.False(frame.GoBack());
        Assert.Same(entry, Assert.Single(frame.BackStack));
        Assert.Same(current, frame.Content);
        Assert.Empty(frame.ForwardStack);
    }

    [AvaloniaFact]
    public void SourcePageTypeAndPageCallbacksReportTheSameFrame()
    {
        var frame = new W.Frame { SourcePageType = typeof(ProbePage) };
        var page = Assert.IsType<ProbePage>(frame.Content);
        Assert.Same(frame, page.Frame);
        Assert.Equal(typeof(ProbePage), frame.CurrentSourcePageType);
        Assert.Equal(W.NavigationMode.New, page.Arrived?.NavigationMode);
        page.Veto = true;
        W.NavigationEventArgs? stop = null;
        frame.NavigationStopped += (_, e) => stop = e;
        Assert.False(frame.Navigate(typeof(BrokenPage), true));
        Assert.True((bool)stop!.Parameter!);
        Assert.Null(page.Left);
        Assert.Same(page, frame.Content);
        page.Veto = false;
        frame.Navigated += (_, _) => Assert.Null(page.Left);
        var slide = new W.SlideNavigationTransitionInfo();
        Assert.True(frame.Navigate(typeof(W.Page), 4, slide));
        Assert.Same(slide, page.Left?.NavigationTransitionInfo);
        Assert.Same(frame.Content, page.Left?.Content);
        Assert.Equal(4, page.Left?.Parameter);
        Assert.Same(frame, page.Frame);
    }

    [AvaloniaFact]
    public void TransientViewsLeaveTheRecordedPageAndBothStacksIntact()
    {
        var frame = new W.Frame();
        var options = new W.FrameNavigationOptions { TransitionInfoOverride = new W.DrillInNavigationTransitionInfo() };
        Assert.True(frame.NavigateToType(typeof(W.Page), "A", options));
        Assert.Null(frame.CurrentSourcePageType);
        Assert.Equal("1,0", frame.GetNavigationState());
        Assert.IsType<W.DrillInPageTransition>(frame.PageTransition);
        frame.Navigate(typeof(ProbePage), 1);
        frame.Navigate(typeof(W.Page), 2);
        frame.Navigate(typeof(W.Page), 3);
        frame.GoBack();
        var state = frame.GetNavigationState();
        frame.NavigateToType(typeof(ProbePage), 5, options);
        Assert.Equal(typeof(W.Page), frame.SourcePageType);
        Assert.IsType<ProbePage>(frame.Content);
        Assert.Equal(state, frame.GetNavigationState());
        frame.IsNavigationStackEnabled = false;
        Assert.True(frame.GoBack());
        Assert.True(frame.GoForward());
        Assert.Equal(state, frame.GetNavigationState());
        frame.IsNavigationStackEnabled = true;
        Assert.True(frame.Navigate(typeof(W.Page), 6));
        Assert.Equal(2, frame.BackStackDepth);
        Assert.False(frame.CanGoForward);
    }

    [AvaloniaFact]
    public void NativeSnapshotCanBeRestoredImmediatelyOrOnFirstBack()
    {
        const string state = "1,2,0,31,Microsoft.UI.Xaml.Controls.Page,12,3,one,0,31,Microsoft.UI.Xaml.Controls.Page,4,1,2,0";
        var frame = new W.Frame();
        frame.Navigate(typeof(W.Page), "one");
        frame.Navigate(typeof(W.Page), 2);
        frame.GoBack();
        Assert.Equal(state, frame.GetNavigationState());
        var fresh = new W.Frame();
        var notifications = 0;
        fresh.Navigated += (_, _) => notifications++;
        fresh.SetNavigationState(state);
        Assert.Equal(0, notifications);
        Assert.Same(fresh, Assert.IsType<W.Page>(fresh.Content).Frame);
        Assert.Equal(2, Assert.Single(fresh.ForwardStack).Parameter);
        fresh.SetNavigationState(state, true);
        Assert.Null(fresh.Content);
        Assert.Equal("one", Assert.Single(fresh.BackStack).Parameter);
        Assert.Equal(state, fresh.GetNavigationState());
        Assert.True(fresh.GoBack());
        Assert.Equal(1, notifications);
        Assert.Equal(state, fresh.GetNavigationState());
        Assert.True(fresh.GoForward());
        Assert.Equal("one", Assert.Single(fresh.BackStack).Parameter);
        fresh.SetNavigationState("1,0");
        Assert.Null(fresh.Content);
        Assert.False(fresh.CanGoBack);
        Assert.Null(fresh.SourcePageType);
    }

    [AvaloniaFact]
    public void ParametersSurviveAcrossNestedTypesDelimitersAndForwardOrder()
    {
        object?[] data = [null, "", "中文, 😸\n", true, false, (byte)7, (short)-11, (ushort)22, -43, 8u,
            9003L, 555UL, 2.75f, 3.75002d, ',', Guid.NewGuid()];
        var frame = new W.Frame();
        foreach (var value in data) Assert.True(frame.Navigate(typeof(ProbePage), value));
        frame.GoBack();
        frame.GoBack();
        var state = frame.GetNavigationState();
        Assert.Equal(W.NavigationMode.Forward, Assert.IsType<ProbePage>(frame.Content).Left?.NavigationMode);
        var fresh = new W.Frame();
        fresh.SetNavigationState(state);
        Assert.Equal(state, fresh.GetNavigationState());
        var page = Assert.IsType<ProbePage>(fresh.Content);
        Assert.Equal(W.NavigationMode.Back, page.Arrived?.NavigationMode);
        Assert.Equal(data[..^3], fresh.BackStack.Select(entry => entry.Parameter));
        Assert.Equal(data[^3], page.Arrived?.Parameter);
        Assert.Equal(data[^1], fresh.ForwardStack[0].Parameter);
        Assert.Equal(data[^2], fresh.ForwardStack[1].Parameter);
        frame.Navigate(typeof(W.Page), new object());
        Assert.Throws<InvalidOperationException>(() => frame.GetNavigationState());
    }

    [AvaloniaTheory]
    [InlineData("1,0,")]
    [InlineData("2,0")]
    [InlineData("1,2147483647,5")]
    [InlineData("1,1,0,13,System.String,0,0")]
    [InlineData("1,1,0,31,Microsoft.UI.Xaml.Controls.Page,12,30,short,0")]
    [InlineData("1,1,0,31,Microsoft.UI.Xaml.Controls.Page,11,1,5,0")]
    [InlineData("1,1,1,31,Microsoft.UI.Xaml.Controls.Page,0,0")]
    public void RejectedSnapshotPreservesLiveState(string invalid)
    {
        var frame = new W.Frame { SourcePageType = typeof(W.Page) };
        frame.Navigate(typeof(ProbePage));
        var before = frame.Content;
        var saved = frame.GetNavigationState();
        Assert.Throws<FormatException>(() => frame.SetNavigationState(invalid));
        Assert.Equal(saved, frame.GetNavigationState());
        Assert.Same(before, frame.Content);
    }

    [AvaloniaFact]
    public void AThrowingLifecycleCallbackRollsBackTheActivePageAndHistory()
    {
        var frame = new W.Frame { SourcePageType = typeof(W.Page) };
        frame.Navigate(typeof(ProbePage));
        frame.GoBack();
        var saved = frame.GetNavigationState();
        var original = frame.Content;
        Assert.False(frame.Navigate(typeof(ThrowingPage)));
        Assert.Equal(saved, frame.GetNavigationState());
        Assert.Same(original, frame.Content);
        Assert.True(frame.GoForward());
    }

    [AvaloniaFact]
    public void CapacityCountsOnlyEnabledPagesAndEvictsLeastRecentlyUsed()
    {
        var frame = new W.Frame();
        Assert.Equal(10, frame.CacheSize);
        Assert.True(frame.Navigate(typeof(W.Page), null));
        frame.CacheSize = 2;
        T Visit<T>() where T : W.Page
        {
            Assert.True(frame.Navigate(typeof(T)));
            return Assert.IsType<T>(frame.Content);
        }
        var pinned = Visit<PinnedPage>();
        var a = Visit<CachedPage>();
        var b = Visit<SecondCachedPage>();
        Assert.Same(a, Visit<CachedPage>());
        Visit<ThirdCachedPage>();
        Assert.NotSame(b, Visit<SecondCachedPage>());
        frame.CacheSize = 0;
        Assert.Same(pinned, Visit<PinnedPage>());
        Assert.NotSame(a, Visit<CachedPage>());
        pinned.NavigationCacheMode = W.NavigationCacheMode.Disabled;
        Assert.NotSame(pinned, Visit<PinnedPage>());
    }

    [AvaloniaFact]
    public void AppBarsOccupySeparateRowsAroundPageContent()
    {
        var body = new Border();
        var page = new W.Page
        {
            Content = body, TopAppBar = new W.AppBar { Height = 50 }, BottomAppBar = new W.AppBar { Height = 60 }
        };
        var frame = new W.Frame();
        frame.Navigate(page);
        var window = new Window { Width = 440, Height = 320, Content = frame };
        window.Show();
        try
        {
            window.UpdateLayout();
            Assert.True(body.IsEffectivelyVisible);
            Assert.Equal(320, page.Bounds.Height);
            Assert.Equal(210, body.Bounds.Height);
            Assert.Equal(50, body.TranslatePoint(default, page)!.Value.Y);
            Assert.Equal(260, page.BottomAppBar.TranslatePoint(default, page)!.Value.Y);
        }
        finally { window.Close(); }
    }

    public sealed class PinnedPage : W.Page
    {
        public PinnedPage() => NavigationCacheMode = W.NavigationCacheMode.Required;
    }

    public class CachedPage : W.Page
    {
        public CachedPage() => NavigationCacheMode = W.NavigationCacheMode.Enabled;
    }

    public sealed class SecondCachedPage : CachedPage { }
    public sealed class ThirdCachedPage : CachedPage { }

    public sealed class ProbePage : W.Page
    {
        public W.NavigationEventArgs? Arrived { get; private set; }
        public W.NavigationEventArgs? Left { get; private set; }
        public bool Veto { get; set; }
        protected override void OnNavigatingFrom(W.NavigatingCancelEventArgs e) => e.Cancel = Veto;
        protected override void OnNavigatedTo(W.NavigationEventArgs e) => Arrived = e;
        protected override void OnNavigatedFrom(W.NavigationEventArgs e) => Left = e;
    }

    public sealed class ThrowingPage : W.Page
    {
        protected override void OnNavigatedTo(W.NavigationEventArgs e) => throw new InvalidOperationException();
    }

    public sealed class BrokenPage : W.Page
    {
        public BrokenPage() => throw new InvalidOperationException("Construction failed");
    }
}
