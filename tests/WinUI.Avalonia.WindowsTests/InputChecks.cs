using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.WindowsTests;

internal static class InputChecks
{
    public static async Task RunAsync()
    {
        var toggle = new W.ToggleSwitch { Header = "Wi-Fi", IsOn = true, OffContent = "Disconnected", OnContent = "Connected" };
        var password = new W.PasswordBox { Width = 260, Header = "Secret", PlaceholderText = "Enter a password", Description = "Password help" };
        var row = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left, Children = { toggle, password } };
        toggle.HorizontalAlignment = HorizontalAlignment.Left;
        var window = new Window { Width = 540, Height = 320, Content = row, Opacity = 0, ShowActivated = false, ShowInTaskbar = false };
        window.Show();
        Program.ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            bool Near(double a, double b) => Math.Abs(a - b) <= 1 / window.RenderScaling + .01;
            static Rect Part(Control owner, string name)
            {
                var control = owner.GetVisualDescendants().OfType<Control>().Single(c => c.Name == name);
                return new Rect(control.TranslatePoint(default, owner)!.Value, control.Bounds.Size);
            }

            // A hidden native window may not get frame callbacks while another test is capturing.
            // Drive invalidation until the animated value reaches the target, with a hard deadline.
            async Task<Rect> WaitForKnobAsync(bool isOn)
            {
                toggle.IsOn = isOn;
                var part = isOn ? "SwitchKnobOn" : "SwitchKnobOff";
                var timeout = System.Diagnostics.Stopwatch.StartNew();
                Rect bounds;
                do
                {
                    toggle.InvalidateVisual();
                    await Task.Delay(32);
                    window.UpdateLayout();
                    bounds = Part(toggle, part);
                }
                while (!Near(bounds.Center.X, isOn ? 30 : 10) && timeout.ElapsedMilliseconds < 1500);
                return bounds;
            }

            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                var thumb = await WaitForKnobAsync(true);
                var track = Part(toggle, "SwitchKnobBounds");
                var label = Part(toggle, "PART_OnContentPresenter");
                Program.Check(Near(toggle.Bounds.Width, 154.4) && Near(toggle.Bounds.Height, 64) &&
                              Near(track.X, 0) && Near(track.Y, 33.6) && Near(track.Width, 40) && Near(track.Height, 20),
                    $"{theme} ToggleSwitch size={toggle.Bounds.Size} track={track}");
                Program.Check(Near(label.X, 52) && Near(label.Center.Y, track.Center.Y) &&
                              Near(thumb.Center.X, 30) && Near(thumb.Center.Y, track.Center.Y) && Near(thumb.Width, 12),
                    $"{theme} ToggleSwitch label={label} thumb={thumb}");
                var off = await WaitForKnobAsync(false);
                Program.Check(Near(off.Center.X, 10) && Near(off.Center.Y, track.Center.Y) && Near(off.Width, 12),
                    $"{theme} ToggleSwitch off={off}");

                var border = Part(password, "PART_BorderElement");
                var text = Part(password, "PART_TextPresenter");
                var description = Part(password, "PART_DescriptionPresenter");
                Program.Check(Near(password.Bounds.Height, 79.2) && Near(border.Y, 27.2) && Near(border.Height, 32.8),
                    $"{theme} PasswordBox size={password.Bounds.Size} border={border}");
                Program.Check(Near(text.X, 11.2) && Near(text.Y, 32.8) && Near(description.Y, 60),
                    $"{theme} PasswordBox text={text} description={description}");
                password.Password = "sample";
                password.PasswordRevealMode = W.PasswordRevealMode.Visible;
                await Task.Delay(50);
                Program.Check(password.RevealPassword && Part(password, "PART_BorderElement") == border,
                    $"{theme} PasswordBox reveal keeps bounds");
                password.PasswordRevealMode = W.PasswordRevealMode.Peek;
                password.Password = "";
            }
        }
        finally { window.Close(); }
    }
}
