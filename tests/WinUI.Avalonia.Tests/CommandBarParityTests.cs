using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyoutShowMode = WinUI.Avalonia.Controls.Primitives.FlyoutShowMode;
using W = WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class CommandBarParityTests
{
    private static void Pump(Window window)
    {
        for (int i = 0; i < 5; i++)
        {
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }

    private static Window Show(Control child)
    {
        var window = new Window { Width = 640, Height = 560, Content = new StackPanel { Children = { child } } };
        window.Show();
        Pump(window);
        return window;
    }

    private static Button More(W.CommandBar bar) =>
        bar.GetVisualDescendants().OfType<Button>().Single(x => x.Name == "PART_OverflowButton");

    private static TextBlock Text(Control target, string name = "PART_Label") =>
        target.GetVisualDescendants().OfType<TextBlock>().Single(x => x.Name == name);

    private static W.AppBarButton Command(string? label) =>
        new() { Label = label, Icon = new W.SymbolIcon { Symbol = W.Symbol.Edit } };

    [AvaloniaFact]
    public void CompactHeightAndLabelOverrideSurviveExpansionAndModeChanges()
    {
        var a = Command("Edit");
        var b = Command("Create");
        var bar = new W.CommandBar { PrimaryCommands = { a, b } };
        var window = Show(bar);
        try
        {
            Assert.Equal(48, bar.Bounds.Height);
            Assert.True(a.IsCompact);
            Assert.False(Text(a).IsVisible);
            Assert.True(More(bar).IsVisible);
            Assert.Equal(W.Visibility.Visible, bar.CommandBarTemplateSettings.EffectiveOverflowButtonVisibility);
            b.LabelPosition = W.CommandBarLabelPosition.Collapsed;
            bar.IsOpen = true;
            Pump(window);
            Assert.False(a.IsCompact);
            Assert.True(Text(a).IsVisible);
            Assert.False(Text(b).IsVisible);
            Assert.Equal(48, bar.Bounds.Height);
            Assert.Equal(64, bar.TemplateSettings.ClipRect.Height);
            Assert.Equal(-16, bar.TemplateSettings.CompactVerticalDelta);
            Assert.Equal(40, bar.TemplateSettings.NegativeMinimalVerticalDelta);
            bar.IsOpen = false;
            bar.DefaultLabelPosition = W.CommandBarDefaultLabelPosition.Right;
            Pump(window);
            Assert.True(Text(a).IsVisible);
            Assert.False(Text(b).IsVisible);
            Assert.False(More(bar).IsVisible);
            Assert.Equal(W.CommandBarLabelPosition.Default, a.LabelPosition);
            Assert.Equal(W.CommandBarLabelPosition.Collapsed, b.LabelPosition);
            Assert.Equal(bar.Bounds.Width, b.TranslatePoint(new Point(b.Bounds.Width, 0), bar)!.Value.X, 2);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void OverflowSharesColumnsAndUpdatesGestureTextWithoutReplacingButtons()
    {
        var a = Command("Send");
        var b = new W.AppBarToggleButton { Label = "Pin", IsChecked = true };
        var key = new W.KeyboardAccelerator { Key = Key.S, Modifiers = KeyModifiers.Control };
        a.KeyboardAccelerators.Add(key);
        b.KeyboardAcceleratorTextOverride = "Ctrl+Shift+P";
        var bar = new W.CommandBar { SecondaryCommands = { a, b } };
        var window = Show(bar);
        try
        {
            bar.IsOpen = true;
            Pump(window);
            Assert.True(Text(b, "PART_Check").IsVisible);
            Assert.Equal(Text(a).TranslatePoint(default, a)!.Value.X, Text(b).TranslatePoint(default, b)!.Value.X, 1);
            Assert.Contains("S", Text(a, "PART_Accelerator").Text);
            Assert.Equal("Ctrl+Shift+P", Text(b, "PART_Accelerator").Text);
            var old = a.TemplateSettings.KeyboardAcceleratorTextMinWidth;
            Assert.True(old > 0);
            Assert.Equal(old, b.TemplateSettings.KeyboardAcceleratorTextMinWidth);
            b.KeyboardAcceleratorTextOverride = null;
            key.Key = Key.D;
            Pump(window);
            Assert.Contains("D", Text(a, "PART_Accelerator").Text);
            Assert.True(old > a.TemplateSettings.KeyboardAcceleratorTextMinWidth);
            bar.SecondaryCommands.Remove(a);
            Pump(window);
            Assert.False(a.IsInOverflow);
            Assert.DoesNotContain("menuIcon", b.Classes);
            Assert.Equal(0, a.TemplateSettings.KeyboardAcceleratorTextMinWidth);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ClosedMenuCommandsAreInvokedOnceAndRespectEnabledState()
    {
        var a = Command("Save");
        a.KeyboardAccelerators.Add(new W.KeyboardAccelerator { Key = Key.S, Modifiers = KeyModifiers.Control });
        int calls = 0;
        a.Click += (_, _) => calls++;
        var bar = new W.CommandBar { SecondaryCommands = { a } };
        var target = new Button { Content = "Editor" };
        var window = Show(new StackPanel { Children = { bar, target } });
        try
        {
            target.Focus();
            void Save() => window.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.Control);
            Save();
            Assert.Equal(1, calls);
            a.IsEnabled = false;
            Save();
            Assert.Equal(1, calls);
            a.IsEnabled = true;
            bar.IsOpen = true;
            Pump(window);
            Save();
            Assert.Equal(2, calls);
            Assert.False(bar.IsOpen);
            bar.SecondaryCommands.Clear();
            Save();
            Assert.Equal(2, calls);
        }
        finally { window.Close(); }
    }

    [AvaloniaTheory]
    [InlineData(false, FlyoutShowMode.Standard, true)]
    [InlineData(false, FlyoutShowMode.Transient, false)]
    [InlineData(true, FlyoutShowMode.Transient, true)]
    public void ReopenHonorsModeAndClosesOnlyOnSecondaryCommand(bool always, FlyoutShowMode mode, bool expanded)
    {
        var target = new Button { Content = "Show" };
        var primary = Command("Edit");
        var secondary = Command("Share");
        var flyout = new W.CommandBarFlyout { AlwaysExpanded = always, PrimaryCommands = { primary }, SecondaryCommands = { secondary } };
        var window = Show(target);
        try
        {
            int calls = 0;
            primary.Click += (_, _) => calls++;
            for (int i = 0; i < 3; i++)
            {
                flyout.ShowMode = mode;
                target.Focus();
                flyout.ShowAt(target);
                Pump(window);
                Assert.True(flyout.IsOpen);
                Assert.Equal(expanded, flyout.CommandBar.IsOpen);
                Assert.Equal(!always, More(flyout.CommandBar).IsVisible);
                Assert.True(primary.Focus());
                window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
                Pump(window);
                Assert.True(flyout.IsOpen);
                Assert.Equal(i + 1, calls);
                window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
                Pump(window);
                Assert.True(flyout.CommandBar.IsOpen);
                Assert.True(secondary.IsKeyboardFocusWithin);
                Assert.True(secondary.Bounds.Height >= 32);
                window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
                Pump(window);
                Assert.False(flyout.IsOpen);
                Assert.False(flyout.CommandBar.IsOpen);
            }
        }
        finally { flyout.Hide(); window.Close(); }
    }

    [AvaloniaFact]
    public void LabelsResizeAllPrimaryItemsAndLongMenuIsBounded()
    {
        var first = Command(null);
        var second = Command(null);
        var flyout = new W.CommandBarFlyout { PrimaryCommands = { first, second } };
        var target = new Button { Content = "Show" };
        var window = Show(target);
        try
        {
            flyout.ShowAt(target);
            Pump(window);
            var bar = flyout.CommandBar;
            Assert.Equal(new Size(88, 48), bar.Bounds.Size);
            first.Label = "Edit";
            Pump(window);
            Assert.Equal(new Size(60, 52), second.Bounds.Size);
            Assert.Equal(new Size(128, 60), bar.Bounds.Size);
            for (int i = 0; i < 24; i++)
                flyout.SecondaryCommands.Add(Command(i == 0 ? new string('W', 160) : $"Item {i}"));
            Pump(window);
            Assert.Equal(440, bar.Bounds.Width);
            var ts = bar.FlyoutTemplateSettings;
            Assert.Equal(bar.Bounds.Width, ts.CurrentWidth);
            Assert.Equal(440, ts.ExpandedWidth);
            Assert.Equal(-272, ts.WidthExpansionDelta);
            Assert.Equal(136, ts.WidthExpansionAnimationStartPosition);
            Assert.Equal(-220, ts.OpenAnimationStartPosition);
            Assert.InRange(ts.OverflowContentClipRect.Height, 40, 482);
            Assert.Equal(-ts.ExpandUpAnimationHoldPosition, ts.ExpandDownAnimationHoldPosition);
            Assert.Equal(60, ts.ExpandDownOverflowVerticalPosition);
            var replacement = Command("Change");
            flyout.SecondaryCommands[0] = replacement;
            Pump(window);
            Assert.Same(replacement, bar.OverflowCommands.First());
            Assert.True(bar.Bounds.Width < 440);
            Assert.True(replacement.Focus());
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Pump(window);
            Assert.False(flyout.IsOpen);
        }
        finally { flyout.Hide(); window.Close(); }
    }

    [AvaloniaFact]
    public void AddingAndRemovingNeighborsPreservesFocusAndOwnership()
    {
        var edit = Command("Edit");
        var toggle = new W.AppBarToggleButton { Label = "Pin" };
        var flyout = new W.CommandBarFlyout { PrimaryCommands = { edit }, SecondaryCommands = { toggle } };
        var anchor = new Button { Content = "Show" };
        var window = Show(anchor);
        try
        {
            anchor.Focus();
            flyout.ShowAt(anchor);
            Pump(window);
            Assert.True(toggle.Focus());
            var owner = toggle.Parent;
            var first = Command("New");
            flyout.SecondaryCommands.Insert(0, first);
            Pump(window);
            Assert.True(toggle.IsKeyboardFocusWithin);
            Assert.Same(owner, toggle.Parent);
            flyout.SecondaryCommands.RemoveAt(0);
            Pump(window);
            Assert.True(toggle.IsKeyboardFocusWithin);
            Assert.False(first.IsAttachedToVisualTree());
            Assert.False(first.IsInOverflow);
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Pump(window);
            Assert.False(flyout.IsOpen);
            Assert.True(anchor.IsKeyboardFocusWithin);
        }
        finally { flyout.Hide(); window.Close(); }
    }

    [AvaloniaFact]
    public void SecondaryOnlyFlyoutCanOpenAndEmptyFlyoutDoesNotCaptureInput()
    {
        var flyout = new W.CommandBarFlyout { ShowMode = FlyoutShowMode.Transient };
        var anchor = new Button { Content = "Show" };
        var window = Show(anchor);
        try
        {
            flyout.ShowAt(anchor);
            Pump(window);
            Assert.False(flyout.IsOpen);
            var secondary = Command("More options");
            flyout.SecondaryCommands.Add(secondary);
            flyout.ShowAt(anchor);
            Pump(window);
            Assert.True(flyout.CommandBar.IsOpen);
            Assert.True(secondary.IsEffectivelyVisible);
            Assert.True(secondary.Bounds.Width > 0);
            Assert.True(secondary.Focus());
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Pump(window);
            Assert.False(flyout.IsOpen);
        }
        finally { flyout.Hide(); window.Close(); }
    }
}
