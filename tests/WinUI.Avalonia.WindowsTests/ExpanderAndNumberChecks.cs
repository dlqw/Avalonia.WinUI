using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.WindowsTests;

internal static class ExpanderAndNumberChecks
{
    internal static async Task RunAsync()
    {
        var number = new W.NumberBox { Width = 248, Value = 32, Header = "Width", Description = "Canvas",
            SpinButtonPlacementMode = W.NumberBoxSpinButtonPlacementMode.Inline };
        var expander = new W.Expander { Width = 284, Header = "Header", Content = new TextBlock { Text = "Content" } };
        var panel = new StackPanel { Spacing = 60, Margin = new Thickness(48), Children = { number, expander } };
        var window = new Window { Width = 500, Height = 510, Opacity = 0, Content = panel,
            ShowActivated = false, ShowInTaskbar = false };
        window.Show();
        Program.ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            bool Near(double actual, double reference) => Math.Abs(actual - reference) <=
                (Math.Abs(window.RenderScaling - 1.25) < .01 ? .81 : 3.1);
            var header = expander.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "HeaderButton");
            var body = expander.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "ContentBorder");
            var editor = number.GetVisualDescendants().OfType<W.TextBox>().Single();
            var up = number.GetVisualDescendants().OfType<RepeatButton>().Single(b => b.Name == "PART_UpButton");
            var popup = number.GetVisualDescendants().OfType<Popup>().Single(b => b.Name == "PART_SpinPopup");
            popup.ShouldUseOverlayLayer = true;
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                window.UpdateLayout();
                var origin = up.TranslatePoint(default, number)!.Value;
                Program.Check(Near(number.Bounds.Height, 79.2) && Near(editor.Bounds.Height, 32.8) &&
                    Near(up.Bounds.Width, 32) && Near(up.Bounds.Height, 24.8) && Near(origin.X, 176) && Near(origin.Y, 31.2),
                    $"{theme} NumberBox field={number.Bounds.Size} input={editor.Bounds.Size} spin={up.Bounds.Size} offset={origin}");
                number.SpinButtonPlacementMode = W.NumberBoxSpinButtonPlacementMode.Compact;
                editor.Focus();
                await Task.Delay(110);
                var surface = popup.Child!;
                var buttons = surface.GetVisualDescendants().OfType<RepeatButton>().ToArray();
                var position = surface.TranslatePoint(default, editor);
                Program.Check(popup.IsOpen && Near(surface.Bounds.Height,89.6) && Near(surface.Bounds.Width,49.6) &&
                    position is { } p && Near(p.X,227.2) && Near(p.Y,-27.2) && buttons.Length == 2 && buttons[0].Bounds.Width == 36 && buttons[1].Bounds.Y > buttons[0].Bounds.Bottom,
                    $"{theme} NumberBox compact={surface.Bounds.Size} position={position} buttons={buttons.Length}");
                header.Focus();
                await Task.Delay(65);
                Program.Check(!popup.IsOpen && Near(expander.Bounds.Height,48), $"{theme} Expander header={header.Bounds.Size} popup closed");
                number.SpinButtonPlacementMode = W.NumberBoxSpinButtonPlacementMode.Inline;
                expander.ExpandDirection = ExpandDirection.Down;
                expander.IsExpanded = true;
                await Task.Delay(410);
                window.UpdateLayout();
                var h = expander.TemplateSettings.ContentHeight;
                Program.Check(Near(h,52) && Near(expander.Bounds.Height,100) && expander.TemplateSettings.NegativeContentHeight == -h &&
                    Near(body.TranslatePoint(default, expander)!.Value.Y,48),
                    $"{theme} Expander down={expander.Bounds.Size} content={h} offset={body.TranslatePoint(default, expander)}");
                expander.ExpandDirection = ExpandDirection.Up;
                window.UpdateLayout();
                Program.Check(Near(header.Bounds.Y,h), $"{theme} Expander up header={header.Bounds}");
                expander.IsExpanded = false;
                await Task.Delay(60);
                expander.IsExpanded = true;
                await Task.Delay(400);
                Program.Check(body.IsEffectivelyVisible && ((TranslateTransform)body.RenderTransform!).Y == 0,
                    $"{theme} Expander reversal restored content");
                expander.IsExpanded = false;
                await Task.Delay(280);
                window.UpdateLayout();
                Program.Check(!body.IsEffectivelyVisible && Near(expander.Bounds.Height,48) &&
                    expander.TemplateSettings.ContentHeight == h, $"{theme} Expander collapsed with cached height={h}");
            }
        }
        finally { window.Close(); }
    }
}
