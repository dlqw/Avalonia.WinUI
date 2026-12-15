using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;
using P = WinUI.Avalonia.Controls.Primitives;

namespace WinUI.Avalonia.WindowsTests;

internal static class FlyoutChecks
{
    public static async Task RunAsync()
    {
        var target = new Button { Content = "Target", Width = 122, Height = 60, HorizontalAlignment = HorizontalAlignment.Center };
        var window = new Window { Width = 640, Height = 600, Content = target, Opacity = 0, ShowActivated = false, ShowInTaskbar = false };
        window.Show();
        Program.ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            bool Near(double actual, double expected) => Math.Abs(actual - expected) <= 1 / window.RenderScaling + .01;
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                await Task.Delay(80);
                var hello = new TextBlock { Text = "Hello" };
                var flyout = new W.Flyout { Content = hello };
                foreach (var (placement, x, y) in new[]
                {
                    (P.FlyoutPlacementMode.Top, 12.8, -56.8),
                    (P.FlyoutPlacementMode.BottomEdgeAlignedRight, 26.4, 64),
                    (P.FlyoutPlacementMode.Right, 126.4, 4)
                })
                {
                    flyout.ShowAt(target, new P.FlyoutShowOptions { Placement = placement });
                    await Task.Delay(85);
                    var presenter = hello.FindAncestorOfType<W.FlyoutPresenter>()!;
                    var origin = presenter.TranslatePoint(default, target)!.Value;
                    Program.Check(Near(origin.X, x) && Near(origin.Y, y) && Near(presenter.Bounds.Width, 96) && Near(presenter.Bounds.Height, 52.8),
                        $"{theme} Flyout {placement} offset={origin} bounds={presenter.Bounds.Size}");
                    flyout.Hide();
                }
                flyout.ShowAt(target, new P.FlyoutShowOptions
                {
                    Position = new Point(20, 22), Placement = P.FlyoutPlacementMode.Bottom, ExclusionRect = new Rect(0, 0, 120, 93)
                });
                await Task.Delay(100);
                var point = hello.FindAncestorOfType<W.FlyoutPresenter>()!.TranslatePoint(default, target)!.Value;
                Program.Check(Near(point.X, -28) && Near(point.Y, 92.8), $"{theme} Flyout exclusion offset={point}");
                flyout.Hide();

                var save = new W.MenuFlyoutItem { Text = "Save", Icon = new W.SymbolIcon { Symbol = W.Symbol.Save },
                    KeyboardAccelerators = { new() { Key = Key.S, Modifiers = KeyModifiers.Control } } };
                var copy = new W.MenuFlyoutItem { Text = "Save as", KeyboardAccelerators =
                    { new() { Key = Key.S, Modifiers = KeyModifiers.Control | KeyModifiers.Shift } } };
                var menu = new W.MenuFlyout
                {
                    Items = { save, copy, new W.MenuFlyoutSeparator(), new W.ToggleMenuFlyoutItem { Text = "Keep open", IsChecked = true },
                        new W.MenuFlyoutSubItem { Text = "Send to", Items = { new W.MenuFlyoutItem { Text = "Mail" } } } }
                };
                var background = window.Background;
                Size? initial = null;
                foreach (var overlay in new[] { false, true, false })
                {
                    menu.ShouldConstrainToRootBounds = overlay;
                    menu.SystemBackdrop = overlay ? null : new W.DesktopAcrylicBackdrop();
                    menu.ShowAt(target);
                    await Task.Delay(160);
                    var presenter = save.FindAncestorOfType<W.MenuFlyoutPresenter>()!;
                    double X(Control item) => item.GetVisualDescendants().OfType<ContentPresenter>().First(p => p.Name == "PART_Header")
                        .TranslatePoint(default, presenter)!.Value.X;
                    var native = TopLevel.GetTopLevel(save) is PopupRoot;
                    Program.Check(native != overlay && menu.IsConstrainedToRootBounds == overlay &&
                        Near(X(save), 72) && Near(X(copy), 72) && Near(save.Bounds.Height, 32) && Near(copy.Bounds.Height, 32),
                        $"{theme} MenuFlyout native={native} text={X(save)}/{X(copy)} size={presenter.Bounds.Size} heights={save.Bounds.Height}/{copy.Bounds.Height} keys={copy.TemplateSettings.KeyboardAcceleratorTextMinWidth}");
                    initial ??= presenter.Bounds.Size;
                    Program.Check(presenter.Bounds.Size == initial &&
                        (window.RenderScaling != 1.25 || Near(initial.Value.Width, 222.4) && Near(initial.Value.Height, 138.4)),
                        $"{theme} MenuFlyout stable size={presenter.Bounds.Size} initial={initial}");
                    menu.Hide();
                    Program.Check(!menu.IsOpen && !save.IsAttachedToVisualTree() && window.Background == background,
                        $"{theme} MenuFlyout closed native={native} owner restored");
                }
            }
        }
        finally { window.Close(); }
    }
}
