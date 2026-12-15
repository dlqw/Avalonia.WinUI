using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using WinUI.Avalonia.Gallery;
using Xunit;

namespace WinUI.Avalonia.Tests;

using ScrollViewer = global::Avalonia.Controls.ScrollViewer;

public sealed class WindowTests : IDisposable
{
    private readonly Window _window = new() { Width = 1050, Height = 740 };

    public void Dispose() => _window.Close();

    private void Layout()
    {
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
    }

    [AvaloniaFact]
    public void TitleBarRespectsInteractiveDescendantsAndExplicitDragRegions()
    {
        var button = new Button { Content = "Sign in" };
        var badge = new Border { Width = 62, Height = 30 };
        var panel = new StackPanel { Children = { button, badge } };
        var bar = new TitleBar
        {
            Content = panel, Title = "Title", IsSystemCaptionButtonsVisible = true,
            IconSource = new SymbolIconSource { Symbol = Symbol.Find }
        };
        _window.Content = bar;
        _window.Show();
        Layout();
        Assert.NotNull(bar.TemplateSettings.IconElement);
        Assert.False(bar.CanDragFrom(button));
        Assert.True(bar.CanDragFrom(badge));
        TitleBar.SetIsDragRegion(panel, true);
        Assert.True(bar.CanDragFrom(button));
        TitleBar.SetIsDragRegion(badge, false);
        Assert.False(bar.CanDragFrom(badge));
        TitleBar.SetIsDragRegion(panel, null);
        TitleBar.SetIsDragRegion(button, null);
        Assert.False(bar.CanDragFrom(button));
        Assert.False(bar.CanDragFrom(bar.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_CloseButton")));
        var added = new Button { Content = "New action" };
        panel.Children.Add(added);
        bar.RecomputeDragRegions();
        Assert.False(bar.CanDragFrom(added));
        var count = 0;
        button.Click += (_, _) => count++;
        Click(button, _window);
        Assert.Equal(1, count);
        bar.IconSource = null;
        Layout();
        Assert.Null(bar.TemplateSettings.IconElement);
    }

    [AvaloniaFact]
    public void MaterialChangesTrackConfigurationAndRestoreOriginalProperties()
    {
        _window.Background = Brushes.Coral;
        _window.TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent };
        _window.Show();
        using var controller = new DesktopAcrylicController();
        controller.AddSystemBackdropTarget(_window);
        controller.AddSystemBackdropTarget(_window);
        Assert.Equal(WindowTransparencyLevel.AcrylicBlur, _window.TransparencyLevelHint[0]);
        controller.Kind = DesktopAcrylicKind.Thin;
        Assert.Equal(WindowTransparencyLevel.Blur, _window.TransparencyLevelHint[0]);
        controller.Configuration.IsEnergySaver = true;
        Assert.Same(Brushes.Coral, _window.Background);
        Assert.False(SystemBackdrop.GetStatus(_window).IsApplied);
        var old = controller.Configuration;
        controller.Configuration = new SystemBackdropConfiguration();
        Assert.Same(Brushes.Transparent, _window.Background);
        controller.Configuration.IsHighContrast = true;
        Assert.Same(Brushes.Coral, _window.Background);
        old.IsEnergySaver = false;
        controller.RemoveAllSystemBackdropTargets();
        Assert.Equal(WindowTransparencyLevel.Transparent, Assert.Single(_window.TransparencyLevelHint));
        Assert.Same(Brushes.Coral, _window.Background);
        controller.Configuration.IsHighContrast = false;
        Assert.Same(Brushes.Coral, _window.Background);
        controller.Dispose();
        Assert.Throws<ObjectDisposedException>(() => controller.AddSystemBackdropTarget(_window));
    }

    private void Click(Control target, Window owner)
    {
        var point = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), owner)!.Value;
        owner.MouseMove(point);
        owner.MouseDown(point, MouseButton.Left);
        owner.MouseUp(point, MouseButton.Left);
        Layout();
    }

    [AvaloniaTheory]
    [InlineData("titlebar", "TitleBar drag regions")]
    [InlineData("titlebar", "End to end TitleBar sample")]
    [InlineData("systembackdrops", "Backdrop types")]
    [InlineData("systembackdrops", "MicaController")]
    [InlineData("systembackdrops", "DesktopAcrylicController")]
    public void WindowExamplesOpenActivateCloseAndReopen(string pageId, string sample)
    {
        Assert.True(GalleryReferencePageFactory.TryCreate(GalleryCatalog.Find(pageId)!, out var page));
        _window.Content = page;
        _window.Show();
        Layout();
        var example = page.GetVisualDescendants().OfType<GalleryControlExample>().Single(c => c.Header == sample);
        var scroll = (ScrollViewer)((GalleryReferencePage)page).Content!;
        scroll.Offset = new Vector(0, example.Bounds.Y);
        Layout();
        var button = example.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == "Show window");
        Click(button, _window);
        var child = Assert.Single(_window.OwnedWindows);
        Assert.True(child.IsVisible);
        Click(button, _window);
        Assert.Same(child, Assert.Single(_window.OwnedWindows));
        if (pageId == "titlebar")
        {
            var bar = child.GetVisualDescendants().OfType<TitleBar>().Single();
            Assert.True(bar.IsSystemCaptionButtonsVisible);
            Click(bar.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_CloseButton"), child);
        }
        else
        {
            var buttons = child.GetVisualDescendants().OfType<Button>().ToArray();
            Click(buttons.Single(b => b.Content as string == "None"), child);
            Assert.False(SystemBackdrop.GetStatus(child).IsApplied);
            child.Close();
        }
        Layout();
        Assert.Empty(_window.OwnedWindows);
        Assert.Equal("Show window", button.Content);
        Click(button, _window);
        Assert.NotSame(child, Assert.Single(_window.OwnedWindows));
    }
}
