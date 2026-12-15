using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public class ExpanderTests
{
    private static Window Open(Control control)
    {
        var window = new Window { Width = 560, Height = 380, Content = control };
        window.Show();
        Pump(window);
        return window;
    }

    private static void Pump(Window window)
    {
        for (int i = 0; i < 4; i++)
        {
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
        }
    }

    private static void Click(Window window, Control target)
    {
        var center = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;
        window.MouseMove(center);
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        Pump(window);
    }

    private static T Part<T>(Control owner, string name) where T : Control =>
        owner.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SharedTemplateSupportsPointerAndKeyboardWithoutActivatingTheBody(bool wrapper)
    {
        var inner = new Button { Content = "Action" };
        Expander e = wrapper ? new W.Expander() : new Expander();
        e.Width = 284;
        e.Header = "Header";
        e.Content = inner;
        var window = Open(e);
        try
        {
            var header = Part<Button>(e, "HeaderButton");
            var clip = Part<Border>(e, "ContentClip");
            Assert.False(clip.IsVisible);
            Assert.Equal(48, e.Bounds.Height);
            Click(window, header);
            Assert.True(e.IsExpanded);
            await Task.Delay(420);
            Pump(window);
            Assert.True(clip.IsVisible);
            Assert.Equal(0, ((TranslateTransform)Part<Border>(e, "ContentBorder").RenderTransform!).Y);
            int clicked = 0;
            inner.Click += (_, _) => clicked++;
            Click(window, inner);
            Assert.Equal(1, clicked);
            Assert.True(e.IsExpanded);
            header.Focus();
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Assert.False(e.IsExpanded);
            await Task.Delay(270);
            Pump(window);
            Assert.False(clip.IsVisible);
            Assert.Equal(48, e.Bounds.Height);
        }
        finally { window.Close(); }
    }

    [AvaloniaTheory]
    [InlineData(ExpandDirection.Up)]
    [InlineData(ExpandDirection.Down)]
    [InlineData(ExpandDirection.Left)]
    [InlineData(ExpandDirection.Right)]
    public void HeaderAndBodyDoNotOverlap(ExpandDirection direction)
    {
        var e = new W.Expander { Header = "Header", Content = new Border { Height = 58, Width = 80 },
            Width = 360, IsExpanded = true, ExpandDirection = direction };
        var window = Open(e);
        try
        {
            var header = Part<Button>(e, "HeaderButton").Bounds;
            var clip = Part<Border>(e, "ContentClip").Bounds;
            Assert.True(clip.Height >= 58 && clip.Width >= 80);
            Assert.Equal(clip.Height, e.TemplateSettings.ContentHeight);
            Assert.Equal(-clip.Height, e.TemplateSettings.NegativeContentHeight);
            Assert.True(direction switch
            {
                ExpandDirection.Up => header.Y == clip.Bottom,
                ExpandDirection.Left => header.X == clip.Right,
                ExpandDirection.Right => clip.X == header.Right,
                _ => clip.Y == header.Bottom
            }, $"header {header} body {clip}");
            var expectedAngle = direction switch
            {
                ExpandDirection.Up => 360,
                ExpandDirection.Left => 270,
                ExpandDirection.Right => 90,
                _ => 180
            };
            var rotation = Assert.IsType<RotateTransform>(Part<W.FontIcon>(e, "Chevron").RenderTransform);
            Assert.Equal(expectedAngle, rotation.Angle);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task ReversalRestoresContentAndFiresOnlyTheFinalCollapse()
    {
        var inner = new Button { Content = "Action" };
        var e = new W.Expander { Header = "Header", Content = inner, Width = 284 };
        var window = Open(e);
        try
        {
            int opening = 0, closed = 0;
            e.Expanding += (_, _) => { Assert.True(e.IsExpanded); opening++; };
            e.Collapsed += (_, _) => { Assert.False(e.IsExpanded); closed++; };
            e.IsExpanded = true;
            Pump(window);
            await Task.Delay(65);
            e.IsExpanded = false;
            e.IsExpanded = true;
            await Task.Delay(410);
            Pump(window);
            Assert.Equal(2, opening);
            Assert.Equal(0, closed);
            double height = e.TemplateSettings.ContentHeight;
            Assert.True(height > 0);
            inner.Focus();
            e.IsExpanded = false;
            Pump(window);
            Assert.True(Part<Button>(e, "HeaderButton").IsFocused);
            Assert.Equal(1, closed);
            await Task.Delay(245);
            Pump(window);
            Assert.Equal(height, e.TemplateSettings.ContentHeight);
            Assert.False(Part<Border>(e, "ContentClip").IsVisible);
        }
        finally { window.Close(); }
    }

    private sealed class HeaderSelector : W.DataTemplateSelector
    {
        public override IDataTemplate SelectTemplate(object? item, Control? container)
        {
            Assert.IsType<ContentPresenter>(container);
            return new FuncDataTemplate<string>((value, _) => new TextBlock { Text = "Selected " + value });
        }
    }

    [AvaloniaFact]
    public void ExplicitHeaderTemplateTakesPrecedenceAndCanBeCleared()
    {
        var e = new W.Expander { Header = "April", HeaderTemplateSelector = new HeaderSelector() };
        var window = Open(e);
        try
        {
            var header = Part<ContentPresenter>(e, "HeaderPresenter");
            Assert.Equal("Selected April", Assert.IsType<TextBlock>(header.Child).Text);
            e.HeaderTemplate = new FuncDataTemplate<string>((_, _) => new TextBlock { Text = "Explicit" });
            Pump(window);
            Assert.Equal("Explicit", Assert.IsType<TextBlock>(header.Child).Text);
            e.HeaderTemplate = null;
            e.Header = "May";
            Pump(window);
            Assert.Equal("Selected May", Assert.IsType<TextBlock>(header.Child).Text);
        }
        finally { window.Close(); }
    }
}
