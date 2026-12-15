using Avalonia;
using Avalonia.Controls;

namespace WinUI.Avalonia.Controls;

/// <summary>
/// Opt-in compact density for WinUI controls. Applying the attached property to
/// a root adds the compact class; the bundled styles then reduce control
/// heights, padding and item spacing for the whole subtree.
/// </summary>
public sealed class CompactSizing
{
    public static readonly AttachedProperty<bool> IsCompactProperty =
        AvaloniaProperty.RegisterAttached<CompactSizing, Control, bool>("IsCompact");

    public static bool GetIsCompact(Control control) => control.GetValue(IsCompactProperty);

    public static void SetIsCompact(Control control, bool value) => control.SetValue(IsCompactProperty, value);

    static CompactSizing()
    {
        IsCompactProperty.Changed.AddClassHandler<Control>((control, args) =>
        {
            control.Classes.Set("compact", args.NewValue is true);
        });
    }
}
