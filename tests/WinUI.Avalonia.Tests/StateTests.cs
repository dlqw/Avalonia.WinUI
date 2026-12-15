using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using WinUI.Avalonia.Gallery;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class StateTests
{
    [AvaloniaFact]
    public void GalleryExamplesReflowAndRecoverAfterResize()
    {
        var sample = new Border { Width = 744, MaxWidth = 780, Height = 50 };
        var card = new GalleryControlExample { Sample = sample, Options = new Border { Width = 250, Height = 30 } };
        var owner = new Window { Width = 1120, Height = 360, Content = card };
        owner.Show();
        try
        {
            var panel = card.FindControl<Border>("OptionsPanel")!;
            Assert.Equal(2, Grid.GetColumn(panel));
            Assert.Equal(744, sample.Bounds.Width);
            owner.Width = 637;
            owner.UpdateLayout();
            Assert.Equal(0, Grid.GetColumn(panel));
            Assert.InRange(sample.Bounds.Width, 600, 613);
            owner.Width = 1120;
            owner.UpdateLayout();
            Assert.Equal(2, Grid.GetColumn(panel));
            Assert.Equal(744, sample.Bounds.Width);
            card.Sample = null;
            Assert.Equal(780, sample.MaxWidth);
        }
        finally { owner.Close(); }
    }

    [AvaloniaFact]
    public void ComboPlaceholderTracksSelection()
    {
        var combo = new global::Avalonia.Controls.ComboBox
        {
            ItemsSource = new[] { "One", "Two" }, PlaceholderText = "Choose"
        };
        var owner = new Window { Content = combo };
        owner.Show();
        try
        {
            var placeholder = combo.GetVisualDescendants().OfType<TextBlock>().Single(b => b.Name == "PART_Placeholder");
            Assert.True(placeholder.IsVisible);
            combo.SelectedIndex = 1;
            Assert.False(placeholder.IsVisible);
            combo.SelectedIndex = -1;
            Assert.True(placeholder.IsVisible);
            combo.IsEditable = true;
            Assert.False(placeholder.IsVisible);
        }
        finally { owner.Close(); }
    }

    [AvaloniaFact]
    public void KeyboardCanOperateSettingsCard()
    {
        var card = new SettingsCard { Header = "Open", IsClickEnabled = true };
        var clicks = 0;
        card.Click += (_, _) => clicks++;
        var window = new Window { Content = card };
        window.Show();
        try
        {
            Assert.True(card.Focus());
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Assert.Equal(1, clicks);
            card.IsClickEnabled = false;
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Assert.Equal(1, clicks);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void NavigationRespondsToThresholdAndEscape()
    {
        var nav = new NavigationView { Width = 760 };
        var window = new Window { Width = 1000, Content = nav };
        window.Show();
        try
        {
            Assert.Equal(NavigationViewPaneDisplayMode.LeftCompact, nav.CurrentDisplayMode);
            Assert.False(nav.IsPaneOpen);
            nav.ExpandedModeThresholdWidth = 750;
            Assert.True(nav.IsPaneOpen);
            Assert.Equal(NavigationViewPaneDisplayMode.Left, nav.CurrentDisplayMode);
            nav.ExpandedModeThresholdWidth = 900;
            nav.IsPaneOpen = true;
            nav.RaiseEvent(new KeyEventArgs { Key = Key.Escape, RoutedEvent = InputElement.KeyDownEvent });
            Assert.False(nav.IsPaneOpen);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void PasswordIsHiddenWhenPointerIsReleasedElsewhere()
    {
        var password = new PasswordBox { Width = 240 };
        var window = new Window { Content = password, Width = 480, Height = 120 };
        window.Show();
        try
        {
            password.Focus();
            window.KeyTextInput("example");
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var peek = Assert.IsType<Button>(password.InnerRightContent);
            var center = peek.TranslatePoint(new Point(12, 12), window)!.Value;
            window.MouseDown(center, MouseButton.Left);
            Assert.True(password.RevealPassword);
            window.MouseMove(new Point(4, 4));
            window.MouseUp(new Point(4, 4), MouseButton.Left);
            Assert.False(password.RevealPassword);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void NumberExpressionsRespectCultureAndDepth()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        var number = new NumberBox { AcceptsExpression = true, Value = 4 };
        var window = new Window { Content = number };
        window.Show();
        try
        {
            var editor = number.GetVisualDescendants().OfType<Controls.TextBox>().Single();
            editor.Focus();
            editor.Text = "2,5 * (1 + 2)";
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Assert.Equal(7.5, number.Value);
            editor.Text = new string('(', 5000) + "10" + new string(')', 5000);
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Assert.Equal(7.5, number.Value);
            Assert.Equal("7,5", editor.Text);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void InlineNumberBoxButtonsStepAndRespectBounds()
    {
        var number = new NumberBox
        {
            Value = 3, Minimum = 2, Maximum = 4,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline
        };
        var window = new Window { Content = number };
        window.Show();
        try
        {
            var buttons = number.GetVisualDescendants().OfType<RepeatButton>().ToList();
            var up = buttons.Single(b => b.Name == "PART_UpButton");
            var down = buttons.Single(b => b.Name == "PART_DownButton");
            void ClickEdge(RepeatButton button, double y)
            {
                var point = button.TranslatePoint(new Point(button.Bounds.Width / 2, y), window)!.Value;
                window.MouseMove(point);
                window.MouseDown(point, MouseButton.Left);
                window.MouseUp(point, MouseButton.Left);
            }
            Assert.True(up.Bounds.Height >= 24 && down.Bounds.Height >= 24);
            ClickEdge(up, 2);
            Assert.Equal(4, number.Value);
            Assert.False(up.IsEnabled);
            ClickEdge(down, down.Bounds.Height - 2);
            Assert.Equal(3, number.Value);
            Assert.True(up.IsEnabled);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void CompactNumberBoxOpensOnlyOnFocus()
    {
        var number = new NumberBox { SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact, Value = 3 };
        var other = new Button { Content = "Other" };
        var window = new Window { Content = new StackPanel { Children = { other, number } } };
        window.Show();
        try
        {
            var popup = number.GetVisualDescendants().OfType<Popup>().Single(p => p.Name == "PART_SpinPopup");
            other.Focus();
            Assert.False(popup.IsOpen);
            number.GetVisualDescendants().OfType<Controls.TextBox>().Single().Focus();
            Assert.True(popup.IsOpen);
            other.Focus();
            Assert.False(popup.IsOpen);
        }
        finally { window.Close(); }
    }

    [AvaloniaTheory]
    [InlineData(1180, false)]
    [InlineData(760, true)]
    [InlineData(900, false)]
    public void SidebarRespondsToWindowWidth(int width, bool compact)
    {
        var window = new GalleryWindow { RequestedThemeVariant = WinUIThemeVariants.HighContrast, Width = width };
        window.Show();
        try
        {
            var sidebar = window.FindControl<Border>("Sidebar")!;
            Assert.Equal(compact, sidebar.Classes.Contains("compact"));
            Assert.Equal(compact ? 50 : 320, sidebar.Bounds.Width);
            Assert.Equal(WinUIThemeVariants.HighContrast, window.ActualThemeVariant);
            var button = window.FindControl<Button>("PaneToggleButton")!;
            button.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            window.UpdateLayout();
            Assert.Equal(compact, sidebar.IsVisible);
            if (compact) Assert.Equal(320, sidebar.Bounds.Width);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void CaptureCanOpenAndStopLocalMedia()
    {
        var player = new CaptureElement();
        try
        {
            var sample = Path.Combine(AppContext.BaseDirectory, "Assets", "sample.mp4");
            Assert.True(File.Exists(sample));
            Assert.True(player.Preview.MediaPlayer.IsAvailable, player.Preview.MediaPlayer.InitializationError);
            player.StartPreview(sample);
            Assert.Equal(sample, player.Source);
            Assert.Equal(sample, player.Preview.MediaPlayer.Source);
            player.StopPreview();
            Assert.False(player.IsPreviewing);
        }
        finally { player.Preview.MediaPlayer.Dispose(); }
    }
}
