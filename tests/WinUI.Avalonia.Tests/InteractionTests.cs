using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using WinUI.Avalonia.Gallery;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class InteractionTests
{
    [AvaloniaFact]
    public void RadioButtonsTrackChangesAndClear()
    {
        var items = new ObservableCollection<string> { "Low", "High" };
        var group = new RadioButtons { ItemsSource = items, SelectedIndex = 1 };
        Assert.Equal("High", group.SelectedItem);
        items.Insert(0, "Automatic");
        Assert.Equal(2, group.SelectedIndex);
        group.SelectedItem = null;
        Assert.Equal(-1, group.SelectedIndex);
        group.SelectedItem = "Low";
        items.Remove("Low");
        Assert.Null(group.SelectedItem);
        Assert.Equal(-1, group.SelectedIndex);
    }

    [AvaloniaFact]
    public void ClosingInfoBarCanBeCanceled()
    {
        var bar = new InfoBar { IsOpen = true };
        var count = 0;
        var cancel = true;
        bar.Closing += (_, e) => e.Cancel = cancel;
        bar.Closed += (_, _) => count++;
        bar.IsOpen = false;
        Assert.True(bar.IsOpen);
        Assert.Equal(0, count);
        cancel = false;
        bar.IsOpen = false;
        Assert.False(bar.IsOpen);
        Assert.Equal(1, count);
    }

    [AvaloniaFact]
    public async Task DialogKeepsSessionUntilDismissal()
    {
        var button = new Button { Content = "Open" };
        var owner = new Window { Content = button, Width = 800, Height = 600 };
        owner.Show();
        try
        {
            button.Focus();
            var dialog = new ContentDialog { PrimaryButtonText = "Save", CloseButtonText = "Cancel" };
            ContentDialogDeferral? pending = null;
            dialog.PrimaryButtonClick += (_, args) => pending = args.GetDeferral();
            var result = dialog.ShowAsync(owner);
            Dispatcher.UIThread.RunJobs();
            dialog.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_PrimaryButton")
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.NotNull(pending);
            Assert.False(result.IsCompleted);
            Assert.Throws<InvalidOperationException>(() => { _ = new ContentDialog().ShowAsync(owner); });
            pending.Complete();
            pending.Complete();
            Assert.Equal(ContentDialogResult.Primary, await result.WaitAsync(TimeSpan.FromSeconds(4)));
            Assert.True(button.IsFocused);
            var second = dialog.ShowAsync(owner);
            dialog.Hide();
            Assert.Throws<InvalidOperationException>(() => { _ = dialog.ShowAsync(owner); });
            Assert.Equal(ContentDialogResult.None, await second.WaitAsync(TimeSpan.FromSeconds(4)));
        }
        finally { owner.Close(); }
    }

    [AvaloniaFact]
    public async Task ClosingWindowCompletesDialog()
    {
        var owner = new Window();
        owner.Show();
        var dialog = new ContentDialog { CloseButtonText = "OK" };
        var result = dialog.ShowAsync(owner);
        dialog.Closing += (_, e) => e.Cancel = true;
        dialog.Hide();
        Assert.False(result.IsCompleted);
        owner.Close();
        Assert.Equal(ContentDialogResult.None, await result.WaitAsync(TimeSpan.FromSeconds(4)));
    }

    [AvaloniaFact]
    public void PagerKeepsBoundedNumberOfButtons()
    {
        var pager = new PagerControl { DisplayMode = PagerControlDisplayMode.ButtonPanel, NumberOfPages = 100000, SelectedPageIndex = 12345 };
        var window = new Window { Content = pager };
        window.Show();
        try
        {
            var buttons = pager.GetVisualDescendants().OfType<Button>().Where(b => b.Tag is int);
            Assert.InRange(buttons.Count(), 5, 7);
            pager.ButtonPanelDisplayMode = PagerControlDisplayMode.None;
            Assert.Empty(buttons);
            pager.ButtonPanelDisplayMode = PagerControlDisplayMode.Number;
            pager.NumberOfPages = 3;
            Assert.Equal(2, pager.SelectedPageIndex);
            Assert.Equal(3, buttons.Count());
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ProgressRingsHaveIndependentColorMenusAndExpandableSource()
    {
        Assert.True(GalleryReferencePageFactory.TryCreate(GalleryCatalog.Find("progressring")!, out var page));
        var window = new Window { Content = page, Width = 1024, Height = 800 };
        window.Show();
        try
        {
            var examples = page.GetVisualDescendants().OfType<GalleryControlExample>().ToArray();
            Assert.Equal(2, examples.Length);
            var rings = page.GetVisualDescendants().OfType<ProgressRing>().ToArray();
            var menus = page.GetVisualDescendants().OfType<Controls.ComboBox>().ToArray();
            Assert.Equal(2, menus.Length);
            Assert.Equal(2, rings.Length);
            Assert.Null(rings[1].Background);
            for (var i = 0; i < menus.Length; i++)
            {
                menus[i].IsDropDownOpen = true;
                Dispatcher.UIThread.RunJobs();
                Assert.True(menus[i].IsDropDownOpen);
                Assert.Contains("SeaGreen", menus[i].Items.Cast<string>());
                menus[i].IsDropDownOpen = false;
                menus[i].SelectedItem = i == 0 ? "OrangeRed" : "SeaGreen";
            }
            Assert.Equal(global::Avalonia.Media.Colors.OrangeRed, ((global::Avalonia.Media.ISolidColorBrush)rings[0].Background!).Color);
            Assert.Equal(global::Avalonia.Media.Colors.SeaGreen, ((global::Avalonia.Media.ISolidColorBrush)rings[1].Background!).Color);
            var example = examples[1];
            Assert.Empty(example.GetVisualDescendants().OfType<SelectableTextBlock>());
            example.FindControl<Button>("SourceToggle")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(example.Source, example.GetVisualDescendants().OfType<SelectableTextBlock>().Single().Text);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void AnimationNavigationReleasesPlaybackAndCanStartAgain()
    {
        var window = new GalleryWindow();
        window.Show();
        try
        {
            var group = window.GetVisualDescendants().OfType<Button>().Single(b =>
                b.Tag is GalleryNavGroupModel model && model.Group.Id == "guides");
            group.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            void Navigate(string id)
            {
                var button = window.GetVisualDescendants().OfType<Button>().Single(b =>
                    b.Tag is GalleryNavItemModel model && model.Item.Id == id);
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(id, window.CurrentPage);
            }
            for (int i = 0; i < 3; i++)
            {
                Navigate("animatedvisualplayer");
                var player = window.GetVisualDescendants().OfType<AnimatedVisualPlayer>().Single();
                Assert.True(player.IsPlaying, player.Diagnostics);
                var pending = player.PlayAsync();
                player.Play();
                Assert.True(pending.IsCompleted);
                Navigate("xamlstyles");
                Assert.False(player.IsPlaying);
                Assert.False(player.IsAnimatedVisualLoaded);
            }
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void GalleryFavoritesNavigationAndRecentItemsAgree()
    {
        var window = new GalleryWindow();
        window.Show();
        try
        {
            var search = window.GetVisualDescendants().OfType<AutoSuggestBox>().First();
            var editor = search.GetVisualDescendants().OfType<global::Avalonia.Controls.TextBox>().First();
            Assert.True(editor.Focus());
            window.KeyTextInput("NumberBox");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("NumberBox", search.Text);
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("numberbox", window.CurrentPage);
            window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "FavoriteButton")
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "BackButton")
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            var home = window.GetVisualDescendants().OfType<GalleryHomePage>().Single();
            var model = Assert.IsType<GalleryHomeViewModel>(home.DataContext);
            Assert.Equal("numberbox", Assert.Single(model.RecentItems).Id);
            Assert.Equal("numberbox", Assert.Single(model.FavoriteItems).Id);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ChartChangesSelectionWithData()
    {
        var chart = new Chart { Series = { new("Values", [2, 5, -3], global::Avalonia.Media.Brushes.Teal) } };
        var owner = new Window { Content = chart };
        owner.Show();
        try
        {
            chart.Focus();
            owner.KeyPressQwerty(PhysicalKey.End, RawInputModifiers.None);
            Assert.Equal(2, chart.SelectedIndex);
            chart.Series.Clear();
            Assert.Equal(-1, chart.SelectedIndex);
        }
        finally { owner.Close(); }
    }

    [AvaloniaFact]
    public void TableGroupsAndFiltersSource()
    {
        var source = new TableViewSource(new[] { "a", "bb", "ccc" });
        source.View.Filter = entry => entry is string { Length: > 1 };
        Assert.Equal(2, source.View.Count);
        source.GroupBy("Length");
        Assert.Single(source.View.GroupDescriptions);
        source.GroupBy(null);
        Assert.Empty(source.View.GroupDescriptions);
    }

    [Fact]
    public void IndexContainsUniquePageIds()
    {
        var ids = GallerySearchIndex.Entries.Select(e => e.Id).ToArray();
        Assert.Equal(ids.Length, ids.Distinct().Count());
        var history = new GalleryPreferences();
        foreach (var id in ids) history.Visit(id);
        Assert.Equal(8, history.Recent.Count);
        var last = history.Recent[0];
        history.RememberVisits = false;
        history.Visit("numberbox");
        Assert.Equal(last, history.Recent[0]);
    }
}
