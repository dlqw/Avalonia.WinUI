using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using WinUI.Avalonia.Gallery;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class IconTests : IDisposable
{
    private readonly Window _window = new() { Width = 940, Height = 820 };

    public void Dispose() => _window.Close();

    private void Layout()
    {
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    }

    [AvaloniaFact]
    public void NativeSymbolIdentifiersAndFluentGlyphCodesAreIndependent()
    {
        var icon = new SymbolIcon();
        Assert.Equal(Symbol.Emoji, icon.Symbol);
        Assert.Equal("\uE899", icon.Glyph);
        Assert.Equal(Symbol.Emoji, new SymbolIconSource().Symbol);
        foreach (var (id, symbol, glyph) in new[]
        {
            (0xE102, Symbol.Play, "\uE768"), (0xE132, Symbol.Page, "\uE729"),
            (0xE139, Symbol.MapPin, "\uE7B7"), (0xE1C4, Symbol.Map, "\uE707"),
            (0xE168, Symbol.Account, "\uE910"), (0xE1A7, Symbol.Admin, "\uE7EF"),
            (0xE161, Symbol.CalendarDay, "\uE8BF"), (0xE700, Symbol.GlobalNavigationButton, "\uE700")
        })
        {
            Assert.Equal(id, (int)symbol);
            icon.Symbol = (Symbol)id;
            Assert.Equal(glyph, icon.Glyph);
        }
        Assert.Equal(Symbol.UnPin, Symbol.Unpin);
        Assert.Equal(Symbol.SlideShow, Symbol.Slideshow);
        Assert.Equal("\U0001F3B5", ((Symbol)0x1F3B5).ToGlyph());
        Assert.Empty(((Symbol)0xD800).ToGlyph());
        Assert.Empty(Symbol.None.ToGlyph());
    }

    [AvaloniaFact]
    public void FontSizeInheritsAccessibilityFactorAndReactsToOptOut()
    {
        var icon = new FontIcon { Glyph = "\uE700", FontSize = 16 };
        var stack = new StackPanel { Children = { icon } };
        FontIcon.SetTextScaleFactor(stack, 1.5);
        _window.Content = stack;
        _window.Show();
        Layout();
        Assert.Equal(24, icon.DesiredSize.Height);
        icon.IsTextScaleFactorEnabled = false;
        Layout();
        Assert.Equal(16, icon.DesiredSize.Height);
        FontIcon.SetTextScaleFactor(stack, 2);
        icon.IsTextScaleFactorEnabled = true;
        icon.Glyph = null;
        Layout();
        Assert.Equal(new Size(0, 32), icon.DesiredSize);
        Assert.Throws<ArgumentException>(() => FontIcon.SetTextScaleFactor(stack, 0));
    }

    [AvaloniaFact]
    public void ChangingSharedSourceUpdatesAttachedHostsAndReattachingPicksUpTheLatestGlyph()
    {
        var source = new FontIconSource
        {
            Glyph = "B", FontStyle = FontStyle.Italic, IsTextScaleFactorEnabled = false,
            MirroredWhenRightToLeft = true, Foreground = Brushes.Tomato
        };
        var host = new IconSourceElement { IconSource = source };
        var other = new IconSourceElement { Source = source };
        var row = new StackPanel { Children = { host, other } };
        _window.Content = row;
        _window.Show();
        Layout();
        var first = Assert.IsType<FontIcon>(host.Child);
        Assert.True(first.MirroredWhenRightToLeft);
        Assert.False(first.IsTextScaleFactorEnabled);
        Assert.Equal(FontStyle.Italic, first.FontStyle);
        Assert.Same(Brushes.Tomato, first.Foreground);
        row.Children.Remove(other);
        source.Glyph = "C";
        Assert.Equal("C", Assert.IsType<FontIcon>(host.Child).Glyph);
        Assert.Equal("B", Assert.IsType<FontIcon>(other.Child).Glyph);
        row.Children.Add(other);
        Layout();
        Assert.Equal("C", Assert.IsType<FontIcon>(other.Child).Glyph);
        host.Source = new SymbolIconSource { Symbol = Symbol.Account };
        source.Glyph = "D";
        Assert.Equal(Symbol.Account, Assert.IsType<SymbolIcon>(host.Child).Symbol);
        host.IconSource = null;
        Assert.Null(host.Child);
    }

    [AvaloniaFact]
    public void ChangingAnimatedSourceRestoresTheFallbackAndRespectsReadingDirection()
    {
        IconSource source = new AnimatedIconSource
        {
            Source = new AnimatedBackVisualSource(),
            FallbackIconSource = new SymbolIconSource { Symbol = Symbol.Admin },
            MirroredWhenRightToLeft = true
        };
        var icon = Assert.IsType<AnimatedIcon>(source.CreateIconElement());
        icon.IsPlaying = false;
        _window.Content = icon;
        _window.Show();
        Layout();
        var host = icon.GetVisualDescendants().OfType<IconSourceElement>().Single();
        Assert.Equal(Symbol.Back, Assert.IsType<SymbolIcon>(host.Child).Symbol);
        var transforms = Assert.IsType<TransformGroup>(host.RenderTransform);
        var scale = transforms.Children.OfType<ScaleTransform>().Single();
        Assert.Equal(1, scale.ScaleX);
        icon.FlowDirection = FlowDirection.RightToLeft;
        Assert.Equal(-1, scale.ScaleX);
        icon.MirroredWhenRightToLeft = false;
        Assert.Equal(1, scale.ScaleX);
        icon.Source = null;
        Assert.Equal(Symbol.Admin, Assert.IsType<SymbolIcon>(host.Child).Symbol);
    }

    [AvaloniaFact]
    public void IconBrowserMatchesSnippetsByGlyphAndKeepsDetailsAccessibleAtNarrowWidths()
    {
        var page = GallerySupplementalCatalog.Find("iconography")!.Create();
        _window.Content = page;
        _window.Show();
        Layout();
        var search = page.GetVisualDescendants().OfType<AutoSuggestBox>().Single();
        var results = page.GetVisualDescendants().OfType<ItemsView>().Single();
        IEnumerable<string?> Labels() => page.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text);
        search.Text = "E707";
        Layout();
        Assert.Equal(1, results.ItemCount);
        Assert.Contains("<SymbolIcon Symbol=\"Map\" />", Labels());
        Assert.DoesNotContain("<SymbolIcon Symbol=\"MapPin\" />", Labels());
        search.Text = "GlobalNavigationButton";
        Layout();
        Assert.Equal(1, results.ItemCount);
        Assert.Contains("GlobalNavButton", Labels());
        search.Text = "invalid-xyz-0000000";
        Layout();
        Assert.Equal(0, results.ItemCount);
        Assert.Contains("No icon selected.", Labels());
        search.Text = "E7B7";
        _window.Width = 520;
        Layout();
        Layout();
        Assert.Contains("<SymbolIcon Symbol=\"MapPin\" />", Labels());
        var preview = page.GetVisualDescendants().OfType<FontIcon>().Single(c => c.FontSize == 48);
        Assert.True(preview.TranslatePoint(default, _window)!.Value.Y >=
            results.TranslatePoint(new Point(0, results.Bounds.Height), _window)!.Value.Y);
    }
}
