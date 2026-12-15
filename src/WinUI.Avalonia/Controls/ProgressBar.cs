using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace WinUI.Avalonia.Controls;

public class ProgressBar : global::Avalonia.Controls.ProgressBar
{
    public static readonly StyledProperty<bool> ShowPausedProperty =
        AvaloniaProperty.Register<ProgressBar, bool>(nameof(ShowPaused));

    public static readonly StyledProperty<bool> ShowErrorProperty =
        AvaloniaProperty.Register<ProgressBar, bool>(nameof(ShowError));

    static ProgressBar()
    {
        ShowPausedProperty.Changed.AddClassHandler<ProgressBar>((control, args) =>
            control.PseudoClasses.Set(":paused", args.GetNewValue<bool>()));
        ShowErrorProperty.Changed.AddClassHandler<ProgressBar>((control, args) =>
            control.PseudoClasses.Set(":error", args.GetNewValue<bool>()));
    }

    public bool ShowPaused
    {
        get => GetValue(ShowPausedProperty);
        set => SetValue(ShowPausedProperty, value);
    }

    public bool ShowError
    {
        get => GetValue(ShowErrorProperty);
        set => SetValue(ShowErrorProperty, value);
    }
}
