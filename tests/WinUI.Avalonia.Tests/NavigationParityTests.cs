using System.Windows.Input;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;
using W = WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.Tests;

public sealed class NavigationParityTests : IDisposable
{
    private readonly Window _window = new() { Width = 780, Height = 400 };
    private void Show(Control control)
    {
        _window.Content = control;
        _window.Show();
        Flush();
    }

    private void Flush()
    {
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
    }

    public void Dispose() => _window.Close();

    private T Part<T>(string name) where T : Control =>
        _window.GetVisualDescendants().OfType<T>().Single(x => x.Name == name);

    private void Click(Control control)
    {
        var point = control.TranslatePoint(new Rect(control.Bounds.Size).Center, _window)!.Value;
        _window.MouseMove(point);
        _window.MouseDown(point, MouseButton.Left);
        _window.MouseUp(point, MouseButton.Left);
        Flush();
    }

    [AvaloniaFact]
    public void PagerAutoModeUsesNativeThresholdAndInfiniteBatches()
    {
        var pager = new W.PagerControl { NumberOfPages = -1 };
        Show(pager);
        var number = Part<W.NumberBox>("NumberBoxDisplay");
        var combo = Part<W.ComboBox>("ComboBoxDisplay");
        var last = Part<Button>("PART_LastButton");
        Assert.Equal(W.PagerControlDisplayMode.Auto, pager.DisplayMode);
        Assert.True(number.IsVisible);
        Assert.False(combo.IsVisible);
        Assert.False(last.IsVisible);
        Assert.Equal(100, pager.TemplateSettings.Pages.Count);
        Assert.Equal(double.PositiveInfinity, number.Maximum);
        pager.NumberOfPages = 9;
        Assert.True(combo.IsVisible);
        Assert.False(number.IsVisible);
        Assert.True(last.IsVisible);
        Assert.Equal(Enumerable.Range(1, 9), pager.TemplateSettings.Pages);
        combo.SelectedIndex = 6;
        Assert.Equal(6, pager.SelectedPageIndex);
        pager.NumberOfPages = 10;
        Assert.True(number.IsVisible);
        Assert.False(combo.IsVisible);
        Assert.Equal(7, number.Value);
        number.Value = 10;
        Assert.Equal(9, pager.SelectedPageIndex);
        pager.DisplayMode = W.PagerControlDisplayMode.ComboBox;
        Assert.Equal(9, combo.SelectedIndex);
        pager.NumberOfPages = 200;
        pager.NumberOfPages = -1;
        Assert.Equal(Enumerable.Range(1, 200), pager.TemplateSettings.Pages);
        pager.SelectedPageIndex = 215;
        Assert.Equal(300, pager.TemplateSettings.Pages.Count);
        Assert.Equal(215, combo.SelectedIndex);
    }

    [AvaloniaFact]
    public void InitialSelectionAndClampingAreReportedOnce()
    {
        var pager = new W.PagerControl();
        var changes = new List<(int, int)>();
        pager.SelectedIndexChanged += (_, e) => changes.Add((e.PreviousPageIndex, e.NewPageIndex));
        Show(pager);
        Assert.Equal(0, pager.NumberOfPages);
        Assert.False(Part<Button>("PART_NextButton").IsEnabled);
        pager.NumberOfPages = 10;
        pager.SelectedPageIndex = 9;
        pager.SelectedPageIndex = 4;
        pager.SelectedPageIndex = 55;
        pager.NumberOfPages = 5;
        pager.NumberOfPages = 8;
        pager.SelectedPageIndex = -12;
        Assert.Equal(new[] { (-1, 0), (0, 9), (9, 4), (4, 9), (9, 4), (4, 0) }, changes);
        pager.NumberOfPages = int.MaxValue;
        pager.SelectedPageIndex = int.MaxValue;
        Assert.Equal(int.MaxValue - 1, pager.SelectedPageIndex);
        Assert.Equal(int.MaxValue, pager.TemplateSettings.Pages[^1]);
        Assert.False(Part<Button>("PART_NextButton").IsEnabled);
    }

    [AvaloniaFact]
    public void NumberPanelTracksStartMiddleEndAndIndicator()
    {
        var pager = new W.PagerControl { DisplayMode = W.PagerControlDisplayMode.ButtonPanel, NumberOfPages = 20 };
        Show(pager);
        void Panel(int page, string expected)
        {
            pager.SelectedPageIndex = page - 1;
            Flush();
            var items = pager.TemplateSettings.NumberPanelItems;
            Assert.Equal(expected, string.Join(",", items.Select(x => x is Button b ? b.Content : "...")));
            var button = items.OfType<Button>().Single(b => Equals(b.Content, page));
            var indicator = Part<Border>("NumberPanelCurrentPageIndicator");
            Assert.Equal(button.Bounds.Width, indicator.Bounds.Width, 1);
            Assert.InRange(Math.Abs(indicator.TranslatePoint(default, button)!.Value.X), 0, 1);
            Assert.Equal(page, AutomationProperties.GetPositionInSet(button));
            Assert.Equal(Math.Max(0, pager.NumberOfPages), AutomationProperties.GetSizeOfSet(button));
        }
        Panel(1, "1,2,3,4,5,...,20");
        var held = pager.TemplateSettings.NumberPanelItems[0];
        Panel(4, "1,2,3,4,5,...,20");
        Assert.Same(held, pager.TemplateSettings.NumberPanelItems[0]);
        Panel(11, "1,...,10,11,12,...,20");
        pager.ButtonPanelAlwaysShowFirstLastPageIndex = false;
        Panel(11, "10,11,12");
        Panel(4, "1,2,3,4,5");
        Panel(5, "4,5,6");
        Panel(16, "15,16,17");
        Panel(17, "16,17,18,19,20");
        Panel(20, "16,17,18,19,20");
        pager.ButtonPanelAlwaysShowFirstLastPageIndex = true;
        Panel(17, "1,...,16,17,18,19,20");
        pager.NumberOfPages = -1;
        Panel(4, "1,...,3,4,5");
        Panel(2, "1,2,3,4,5");
        pager.NumberOfPages = 3;
        Panel(1, "1,2,3");
    }

    private sealed class Command(Action execute) : ICommand
    {
        public bool Enabled { get; set; } = true;
        public bool CanExecute(object? parameter) => Enabled;
        public void Execute(object? parameter) { Assert.Null(parameter); execute(); }
        public event EventHandler? CanExecuteChanged;
        public void Refresh() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    [AvaloniaFact]
    public void CommandsRunAfterSelectionAndOnlyForTheirOwnInput()
    {
        var pager = new W.PagerControl { NumberOfPages = 10, SelectedPageIndex = 5 };
        var trace = new List<string>();
        Command Log(string name) => new(() => trace.Add(name + pager.SelectedPageIndex));
        pager.FirstButtonCommand = Log("first");
        pager.PreviousButtonCommand = Log("previous");
        var next = Log("next");
        pager.NextButtonCommand = next;
        pager.LastButtonCommand = Log("last");
        pager.PagerInputCommand = Log("input");
        Show(pager);
        pager.SelectedIndexChanged += (_, e) => trace.Add($"{e.PreviousPageIndex}>{e.NewPageIndex}");
        Click(Part<Button>("PART_FirstButton"));
        Click(Part<Button>("PART_NextButton"));
        Click(Part<Button>("PART_LastButton"));
        Click(Part<Button>("PART_PreviousButton"));
        Part<W.NumberBox>("NumberBoxDisplay").Value = 3;
        Assert.Equal(new[] { "5>0", "first0", "0>1", "next1", "1>9", "last9", "9>8", "previous8", "8>2", "input2" }, trace);
        next.Enabled = false;
        next.Refresh();
        Assert.False(Part<Button>("PART_NextButton").IsEnabled);
        pager.NextButtonCommand = null;
        Assert.True(Part<Button>("PART_NextButton").IsEnabled);
    }

    [AvaloniaFact]
    public void HiddenOnEdgePreservesLayoutAndDoesNotAcceptInput()
    {
        var pager = new W.PagerControl { NumberOfPages = 5, FirstButtonVisibility = W.PagerControlButtonVisibility.HiddenOnEdge };
        Show(pager);
        var first = Part<Button>("PART_FirstButton");
        var previous = Part<Button>("PART_PreviousButton");
        double x = previous.Bounds.X;
        Assert.True(first.IsVisible);
        Assert.False(first.IsHitTestVisible);
        Assert.Equal(0, first.Opacity);
        pager.SelectedPageIndex = 2;
        Flush();
        Assert.Equal(x, previous.Bounds.X);
        Assert.True(first.IsHitTestVisible);
        pager.FirstButtonVisibility = W.PagerControlButtonVisibility.Hidden;
        Flush();
        Assert.False(first.IsVisible);
        Assert.True(previous.Bounds.X < x);
    }

    [AvaloniaFact]
    public void PagerAutomationTracksOneSelectedPage()
    {
        var pager = new W.PagerControl { NumberOfPages = 5, DisplayMode = W.PagerControlDisplayMode.ButtonPanel };
        Show(pager);
        var peer = ControlAutomationPeer.CreatePeerForElement(pager);
        var provider = Assert.IsAssignableFrom<ISelectionProvider>(peer);
        Assert.Equal(AutomationLandmarkType.Navigation, peer.GetLandmarkType());
        Assert.True(provider.IsSelectionRequired);
        Assert.False(provider.CanSelectMultiple);
        var page = Assert.IsAssignableFrom<ISelectionItemProvider>(
            ControlAutomationPeer.CreatePeerForElement(pager.TemplateSettings.NumberPanelItems[2]));
        page.Select();
        Assert.Same(page, Assert.Single(provider.GetSelection()));
        Assert.True(page.IsSelected);
        Assert.Equal(2, pager.SelectedPageIndex);
        pager.DisplayMode = W.PagerControlDisplayMode.ComboBox;
        Assert.InRange(provider.GetSelection().Count, 0, 1);
        pager.DisplayMode = W.PagerControlDisplayMode.NumberBox;
        Assert.InRange(provider.GetSelection().Count, 0, 1);
    }

    private static W.Pivot CreatePivot()
    {
        var pivot = new W.Pivot
        {
            Width = 520, Height = 185, Title = "EMAIL", LeftHeader = "Left", RightHeader = "Right",
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top
        };
        foreach (var item in new[] { "Today", "Upcoming", "Calendar" })
            pivot.Items.Add(new W.PivotItem { Header = item, Content = new TextBlock { Text = "events " + item } });
        return pivot;
    }

    [AvaloniaFact]
    public void PivotLoadsAfterSelectionAndCancelsObsoleteRequests()
    {
        var pivot = CreatePivot();
        var trace = new List<string>();
        pivot.SelectionChanged += (_, _) => trace.Add("select " + pivot.SelectedIndex);
        pivot.PivotItemLoading += (_, e) => trace.Add("loading " + e.Item.Header);
        pivot.PivotItemLoaded += (_, e) => trace.Add("loaded " + e.Item.Header);
        pivot.PivotItemUnloading += (_, e) => trace.Add("unloading " + e.Item.Header);
        pivot.PivotItemUnloaded += (_, e) => trace.Add("unloaded " + e.Item.Header);
        Show(pivot);
        Assert.Equal(0, pivot.SelectedIndex);
        Assert.Equal(new[] { "loading Today", "loaded Today" }, trace.TakeLast(2));
        var presenter = Part<global::Avalonia.Controls.Presenters.ContentPresenter>("PART_SelectedContent");
        Assert.Same(((W.PivotItem)pivot.Items[0]!).Content, presenter.Content);
        trace.Clear();
        pivot.SelectedIndex = 1;
        pivot.SelectedIndex = 2;
        Flush();
        Assert.Equal(new[] { "select 1", "select 2", "unloading Today", "unloaded Today", "loading Calendar", "loaded Calendar" }, trace);
        Assert.Same(((W.PivotItem)pivot.Items[2]!).Content, presenter.Content);
        ((W.PivotItem)pivot.Items[2]!).Content = "New page";
        Flush();
        Assert.Equal("New page", presenter.Content);
        pivot.Items.Clear();
        Flush();
        Assert.Null(presenter.Content);
        Assert.Equal("unloaded Calendar", trace.Last());
    }

    [AvaloniaFact]
    public void PivotHeaderClickKeyboardLockAndCarousel()
    {
        var pivot = CreatePivot();
        Show(pivot);
        var first = (W.PivotItem)pivot.Items[0]!;
        var second = (W.PivotItem)pivot.Items[1]!;
        Click(second);
        Assert.Equal(1, pivot.SelectedIndex);
        pivot.IsLocked = true;
        Flush();
        Assert.False(first.IsHitTestVisible);
        Assert.True(second.IsHitTestVisible);
        Click(first);
        Assert.Equal(1, pivot.SelectedIndex);
        second.Focus(NavigationMethod.Directional);
        _window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
        Assert.Equal(1, pivot.SelectedIndex);
        pivot.IsLocked = false;
        Flush();
        first.Focus(NavigationMethod.Directional);
        pivot.SelectedIndex = 0;
        _window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.None);
        Flush();
        Assert.Equal(2, pivot.SelectedIndex);
        Assert.True(Part<Border>("PART_HeaderFocus").IsVisible);
        pivot.HeaderFocusVisualPlacement = W.PivotHeaderFocusVisualPlacement.SelectedItemHeader;
        pivot.IsHeaderItemsCarouselEnabled = false;
        _window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
        Flush();
        Assert.Equal(2, pivot.SelectedIndex);
        Assert.False(Part<Border>("PART_HeaderFocus").IsVisible);
    }

    [AvaloniaFact]
    public void HeaderAndContentTemplatesFollowTheSelectedData()
    {
        var pivot = new W.Pivot
        {
            HeaderTemplate = new FuncDataTemplate<string>((text, _) => new TextBlock { Text = "Title " + text }),
            ItemTemplate = new FuncDataTemplate<string>((text, _) => new TextBlock { Text = "Page " + text }),
            ItemsSource = new[] { "A", "B", "C" }
        };
        Show(pivot);
        pivot.SelectedIndex = 2;
        Flush();
        var labels = pivot.GetVisualDescendants().OfType<TextBlock>().Select(x => x.Text).ToArray();
        Assert.Contains("Title A", labels);
        Assert.Contains("Title C", labels);
        Assert.Contains("Page C", labels);
        Assert.DoesNotContain("Page A", labels);
    }

    [AvaloniaFact]
    public void NarrowPivotKeepsOverflowButtonsStable()
    {
        var pivot = CreatePivot();
        pivot.Width = 220;
        Show(pivot);
        var next = Part<Button>("PART_Next");
        Assert.True(next.IsVisible);
        Click(next);
        Assert.Equal(1, pivot.SelectedIndex);
        pivot.Width = 520;
        Flush();
        Assert.False(next.IsVisible);
        pivot.Width = 220;
        Flush();
        Assert.True(next.IsVisible);
        pivot.IsLocked = true;
        Flush();
        Assert.False(next.IsVisible);
    }

    [AvaloniaFact]
    public void PivotPanelReportsPageCentersAndRestoresUserTransforms()
    {
        var pivot = CreatePivot();
        var child = (TextBlock)((W.PivotItem)pivot.Items[1]!).Content!;
        var transform = new global::Avalonia.Media.TranslateTransform(2, 1);
        child.RenderTransform = transform;
        W.Pivot.SetSlideInAnimationGroup(child, W.PivotSlideInAnimationGroup.GroupTwo);
        Show(pivot);
        var panel = Part<W.PivotPanel>("PART_Pages");
        Assert.True(panel.AreHorizontalSnapPointsRegular);
        Assert.True(panel.AreVerticalSnapPointsRegular);
        Assert.Equal(520, panel.GetRegularSnapPoints(Orientation.Horizontal, global::Avalonia.Controls.Primitives.SnapPointsAlignment.Center, out var offset));
        Assert.Equal(260, offset);
        pivot.SelectedIndex = 1;
        Flush();
        Assert.Equal(W.PivotSlideInAnimationGroup.GroupTwo, W.Pivot.GetSlideInAnimationGroup(child));
        pivot.SelectedIndex = 0;
        Flush();
        Assert.Same(transform, child.RenderTransform);
        Assert.Equal(2, transform.X);
    }

    [AvaloniaFact]
    public void HoverAndFirstLastVisibilityNeverShiftThePips()
    {
        var pager = new W.PipsPager
        {
            NumberOfPages = 3,
            PreviousButtonVisibility = W.PipsPagerButtonVisibility.VisibleOnPointerOver,
            NextButtonVisibility = W.PipsPagerButtonVisibility.VisibleOnPointerOver
        };
        Show(pager);
        var back = Part<Button>("PreviousPageButton");
        var next = Part<Button>("NextPageButton");
        var pips = Part<StackPanel>("PART_Pips");
        Assert.Equal(new Size(84, 24), pager.Bounds.Size);
        var centers = pips.Children.Select(b => b.TranslatePoint(new Rect(b.Bounds.Size).Center, pager)!.Value).ToArray();
        Assert.Equal(new[] { new Point(30, 12), new Point(42, 12), new Point(54, 12) }, centers);
        for (int n = 0; n < 6; n++)
        {
            _window.MouseMove(new Point(2, 2));
            Flush();
            Assert.Equal(0, next.Opacity);
            _window.MouseMove(pager.TranslatePoint(centers[0], _window)!.Value);
            Flush();
            Assert.Equal(1, next.Opacity);
            Assert.Equal(0, back.Opacity);
            Assert.Equal(centers, pips.Children.Select(b => b.TranslatePoint(new Rect(b.Bounds.Size).Center, pager)!.Value));
        }
        Click(next);
        Assert.Equal(1, pager.SelectedPageIndex);
        Assert.Equal(1, back.Opacity);
        Click(next);
        Assert.Equal(2, pager.SelectedPageIndex);
        Assert.Equal(0, next.Opacity);
        Assert.False(next.IsHitTestVisible);
        Assert.Equal(centers, pips.Children.Select(b => b.TranslatePoint(new Rect(b.Bounds.Size).Center, pager)!.Value));
        pager.Orientation = Orientation.Vertical;
        Flush();
        Assert.Equal(new Size(24, 84), pager.Bounds.Size);
        Click(pips.Children[0]);
        Assert.Equal(0, pager.SelectedPageIndex);
    }

    [AvaloniaFact]
    public void PipsInfiniteWindowWrapAndCustomThemes()
    {
        var pager = new W.PipsPager();
        Show(pager);
        var pips = Part<StackPanel>("PART_Pips");
        Assert.Equal(-1, pager.NumberOfPages);
        Assert.Equal(5, pager.TemplateSettings.PipsPagerItems.Count);
        Assert.Equal(new Size(60, 24), pager.Bounds.Size);
        pager.SelectedPageIndex = 4;
        Assert.Equal(6, pager.TemplateSettings.PipsPagerItems.Count);
        pager.SelectedPageIndex = 9;
        Assert.Equal(10, pager.TemplateSettings.PipsPagerItems.Count);
        pager.SelectedPageIndex = 1;
        Assert.Equal(10, pager.TemplateSettings.PipsPagerItems.Count);
        pager.NumberOfPages = 13;
        pager.SelectedPageIndex = 8;
        Assert.Equal(13, pager.TemplateSettings.PipsPagerItems.Count);
        Assert.Equal(8, pips.Children[2].Tag);
        var custom = new global::Avalonia.Styling.ControlTheme(typeof(Button));
        pager.SelectedPipStyle = custom;
        Assert.Same(custom, pips.Children[2].Theme);
        pager.SelectedPipStyle = null;
        pager.SelectedPageIndex = 12;
        pager.WrapMode = W.PipsPagerWrapMode.Wrap;
        pager.Focus();
        _window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
        Assert.Equal(0, pager.SelectedPageIndex);
        _window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.None);
        Assert.Equal(12, pager.SelectedPageIndex);
        pager.MaxVisiblePips = 0;
        Flush();
        Assert.Empty(pips.Children);
        pager.MaxVisiblePips = 7;
        pager.NumberOfPages = 0;
        Flush();
        Assert.Equal(0, pager.SelectedPageIndex);
        Assert.Empty(pips.Children);
    }

    [AvaloniaFact]
    public void FlipViewRestoresHitTestingWhenReversedOrInterrupted()
    {
        var flip = new W.FlipView { Width = 420, Height = 260, ItemsSource = new[] { "One", "Two", "Three" } };
        Show(flip);
        var first = flip.ContainerFromIndex(0)!;
        var second = flip.ContainerFromIndex(1)!;
        Assert.True(flip.UseTouchAnimationsForAllNavigation);
        flip.SelectedIndex = 1;
        Assert.True(second.IsVisible);
        Assert.True(second.IsHitTestVisible);
        if (first.IsVisible) Assert.False(first.IsHitTestVisible);
        flip.SelectedIndex = 0;
        Assert.True(first.IsVisible);
        Assert.True(first.IsHitTestVisible);
        flip.UseTouchAnimationsForAllNavigation = false;
        Assert.False(second.IsVisible);
        Assert.True(second.IsHitTestVisible);
        flip.SelectedIndex = 2;
        Flush();
        Assert.False(first.IsVisible);
        Assert.True(flip.ContainerFromIndex(2)!.IsVisible);
        Assert.False(Part<Button>("PART_NextButton").IsVisible);
        flip.SelectedIndex = 0;
        Flush();
        _window.MouseMove(flip.TranslatePoint(new Point(50, 70), _window)!.Value);
        Flush();
        Assert.True(Part<Button>("PART_NextButton").IsHitTestVisible);
    }
}
