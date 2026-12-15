using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Styling;

namespace WinUI.Avalonia.Controls;

/// <summary>Scope material changes to a popup host, never to the owner window.</summary>
internal sealed class PopupSurface : IDisposable
{
    private readonly PopupRoot _root;
    private readonly IDisposable? _layer;
    private readonly bool _dark;
    private readonly IDisposable? _material;

    private PopupSurface(PopupRoot root, Control child, SystemBackdropKind kind)
    {
        _root = root;
        _dark = child.ActualThemeVariant == ThemeVariant.Dark;
        _material = root.SetValue(TopLevel.TransparencyLevelHintProperty, SystemBackdrop.Hints(kind), BindingPriority.Animation);
        if (root.TryGetPlatformHandle() is { HandleDescriptor: "HWND" } handle &&
            SystemBackdrop.NativeBackdrop.SetBackdrop(handle.Handle, kind, _dark))
        {
            IsApplied = true;
            if (child is global::Avalonia.Controls.Primitives.TemplatedControl presenter)
                _layer = presenter.SetValue(TemplatedControl.BackgroundProperty,
                    Brush.Parse(_dark ? "#98202020" : "#98FFFFFF"), BindingPriority.Animation);
        }
    }

    public bool IsApplied { get; }

    internal static IDisposable? Dim(Control target, LightDismissOverlayMode mode) =>
        mode == LightDismissOverlayMode.On
            ? LightDismissOverlayLayer.GetLightDismissOverlayLayer(target)?.SetValue(
                Panel.BackgroundProperty, Brush.Parse("#50000000"), BindingPriority.Animation)
            : null;

    public static PopupSurface? Attach(Popup popup, SystemBackdrop? backdrop)
    {
        if (!OperatingSystem.IsWindows() || popup.Host is not PopupRoot root || popup.Child is not { } child ||
            child.ActualThemeVariant == WinUIThemeVariants.HighContrast) return null;
        var kind = backdrop switch
        {
            DesktopAcrylicBackdrop => SystemBackdropKind.Acrylic,
            MicaBackdrop { Kind: MicaKind.Alt } => SystemBackdropKind.MicaAlt,
            MicaBackdrop => SystemBackdropKind.Mica,
            _ => SystemBackdropKind.None
        };
        return kind == SystemBackdropKind.None ? null : new PopupSurface(root, child, kind);
    }

    public void Dispose()
    {
        _layer?.Dispose();
        if (IsApplied && _root.TryGetPlatformHandle() is { HandleDescriptor: "HWND" } handle)
            SystemBackdrop.NativeBackdrop.SetBackdrop(handle.Handle, SystemBackdropKind.None, _dark);
        _material?.Dispose();
    }
}
