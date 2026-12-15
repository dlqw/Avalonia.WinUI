using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class ContentDialogTests
{
    private static Window Show(Control child)
    {
        var window = new Window { Width = 800, Height = 600, Content = child };
        window.Show();
        return window;
    }

    private static void Layout(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private static T Part<T>(Visual root, string name) where T : Control =>
        root.GetVisualDescendants().OfType<T>().Single(x => x.Name == name && x.IsEffectivelyVisible);

    [AvaloniaTheory]
    [InlineData(ContentDialogPlacement.InPlace)]
    [InlineData(ContentDialogPlacement.Popup)]
    [InlineData(ContentDialogPlacement.UnconstrainedPopup)]
    public async Task DeclarationStaysInPageAcrossPlacements(ContentDialogPlacement placement)
    {
        var editor = new Avalonia.Controls.TextBox { Text = "Document" };
        var dialog = new ContentDialog { Title = "Save", Content = editor, PrimaryButtonText = "Save",
            DefaultButton = ContentDialogButton.Primary, CloseButtonText = "Cancel" };
        var origin = new Button { Content = "Open" };
        var host = new Grid { Width = 460, Height = 350, HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left,
            Children = { origin, dialog } };
        var window = Show(host);
        try
        {
            Assert.Equal(default, dialog.Bounds.Size);
            var count = 0;
            dialog.Opened += (_, args) => { Assert.IsType<ContentDialogOpenedEventArgs>(args); count++; };
            foreach (var mode in new[] { placement, ContentDialogPlacement.InPlace, ContentDialogPlacement.Popup })
            {
                origin.Focus();
                var pending = dialog.ShowAsync(mode);
                Layout(window);
                Assert.True(ContentDialog.IsOpen(window));
                Assert.Throws<InvalidOperationException>(() => { _ = new ContentDialog().ShowAsync(window); });
                Assert.Same(host, dialog.Parent);
                Assert.True(editor.IsFocused);
                var card = Part<Border>(window, "PART_Dialog");
                var center = card.TranslatePoint(new Point(card.Bounds.Width / 2, card.Bounds.Height / 2), window)!.Value;
                Assert.Equal(mode == ContentDialogPlacement.InPlace ? 230 : 400, center.X, 0);
                window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
                Assert.Equal(ContentDialogResult.None, await pending.WaitAsync(TimeSpan.FromSeconds(3)));
                Layout(window);
                Assert.True(origin.IsFocused);
                Assert.Equal(default, dialog.Bounds.Size);
                Assert.False(ContentDialog.IsOpen(window));
                Assert.Same(host, dialog.Parent);
            }
            Assert.Equal(3, count);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task InlineWithoutParentUsesModalOverlayAndRestoresDimensions()
    {
        var window = Show(new Grid());
        var dialog = new ContentDialog { Content = "Body", CloseButtonText = "Close", FullSizeDesired = true };
        try
        {
            var task = dialog.ShowAsync(window, ContentDialogPlacement.InPlace);
            Layout(window);
            Assert.IsType<OverlayLayer>(dialog.Parent);
            var card = Part<Border>(window, "PART_Dialog");
            Assert.Equal(320, card.Bounds.Width);
            Assert.Equal(window.ClientSize.Height, card.Bounds.Height);
            Assert.True(Part<Button>(dialog, "PART_CloseButton").IsFocused);
            dialog.Hide();
            await task.WaitAsync(TimeSpan.FromSeconds(2));
            Assert.Null(dialog.Parent);
            Assert.True(double.IsNaN(dialog.Width));
            Assert.True(double.IsNaN(dialog.Height));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task RemovingTheDeclarationReleasesTheOverlayAndItsPendingCommand()
    {
        var dialog = new ContentDialog { PrimaryButtonText = "Submit" };
        var panel = new Grid { Children = { dialog } };
        var window = Show(panel);
        try
        {
            ContentDialogButtonClickDeferral? pending = null;
            dialog.PrimaryButtonClick += (_, e) => pending = e.GetDeferral();
            var first = dialog.ShowAsync();
            Layout(window);
            Part<Button>(window, "PART_PrimaryButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.NotNull(pending);
            panel.Children.Remove(dialog);
            Assert.Equal(ContentDialogResult.None, await first.WaitAsync(TimeSpan.FromSeconds(2)));
            Assert.False(ContentDialog.IsOpen(window));
            Assert.Empty(OverlayLayer.GetOverlayLayer(window)!.Children);
            var next = dialog.ShowAsync(window);
            pending.Complete();
            Layout(window);
            Assert.False(next.IsCompleted);
            dialog.Hide();
            await next.WaitAsync(TimeSpan.FromSeconds(2));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task CancelAfterTwoClosingDeferralsCanRetry()
    {
        var window = Show(new Grid());
        var dialog = new ContentDialog { CloseButtonText = "Close" };
        try
        {
            ContentDialogClosingDeferral? first = null, second = null;
            ContentDialogClosingEventArgs? args = null;
            dialog.Closing += (_, e) =>
            {
                if (args != null) return;
                args = e;
                first = e.GetDeferral();
                second = e.GetDeferral();
            };
            var result = dialog.ShowAsync(window);
            Layout(window);
            dialog.Hide();
            first!.Complete();
            first.Complete();
            Assert.False(result.IsCompleted);
            Assert.Throws<InvalidOperationException>(() => args!.GetDeferral());
            args!.Cancel = true;
            second!.Complete();
            await Task.Delay(50);
            Assert.False(result.IsCompleted);
            dialog.Hide();
            Assert.Equal(ContentDialogResult.None, await result.WaitAsync(TimeSpan.FromSeconds(2)));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task InlineFocusRevealsEntireDialogNearViewportEdge()
    {
        var editor = new Avalonia.Controls.TextBox();
        var dialog = new ContentDialog { Title = "Rename document", PrimaryButtonText = "Rename", Content = editor };
        var trigger = new Button { Content = "Rename", VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center };
        var host = new Grid { Height = 304, Children = { trigger, dialog } };
        var scroll = new global::Avalonia.Controls.ScrollViewer { Height = 392, Content = new StackPanel
        {
            Children = { new Border { Height = 520 }, host, new Border { Height = 90 } }
        } };
        var window = Show(scroll);
        try
        {
            trigger.BringIntoView();
            Layout(window);
            var result = dialog.ShowAsync(ContentDialogPlacement.InPlace);
            Layout(window);
            await Task.Delay(200);
            Layout(window);
            var action = Part<Button>(dialog, "PART_PrimaryButton");
            var bottom = action.TranslatePoint(new Point(0, action.Bounds.Height), scroll)!.Value.Y;
            Assert.InRange(bottom, 32, scroll.Viewport.Height);
            Assert.True(editor.IsFocused);
            dialog.Hide();
            await result.WaitAsync(TimeSpan.FromSeconds(2));
        }
        finally { window.Close(); }
    }
}
