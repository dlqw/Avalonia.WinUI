using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Styling;
using System;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;

namespace WinUI.Avalonia.Controls;

public enum MicaKind
{
    Base,
    Alt
}

public enum DesktopAcrylicKind { Base, Thin }

public sealed class SystemBackdropConfiguration
{
    internal event EventHandler? Changed;
    private bool _active = true, _contrast, _energySaver;
    private ThemeVariant _theme = ThemeVariant.Default;

    public bool IsInputActive { get => _active; set => Set(ref _active, value); }
    public bool IsHighContrast { get => _contrast; set => Set(ref _contrast, value); }
    public bool IsEnergySaver { get => _energySaver; set => Set(ref _energySaver, value); }
    public ThemeVariant Theme { get => _theme; set => Set(ref _theme, value); }

    private void Set<T>(ref T field, T value)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}

public sealed record SystemBackdropStatus(
    bool IsSupported,
    bool IsApplied,
    string? FallbackReason,
    WindowTransparencyLevel ActualLevel);

public abstract class SystemBackdrop
{
    private static readonly ConditionalWeakTable<Window, BackdropState> States = new();

    public abstract void OnTargetConnected(Window window);

    public abstract void OnTargetDisconnected(Window window);

    public virtual void OnConfigurationChanged(SystemBackdropConfiguration configuration)
    {
    }

    public static void Apply(Window window, SystemBackdropKind kind) => Apply(window, kind, null);

    internal static void Apply(Window window, SystemBackdropKind kind, SystemBackdropConfiguration? configuration)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (kind == SystemBackdropKind.None)
        {
            Clear(window);
            return;
        }
        var state = States.GetValue(window, static target => new BackdropState(target));
        state.Update(kind, configuration);
    }

    internal static IReadOnlyList<WindowTransparencyLevel> Hints(SystemBackdropKind kind) =>
        kind switch
        {
            SystemBackdropKind.Mica or SystemBackdropKind.MicaAlt => new[]
            {
                WindowTransparencyLevel.Mica,
                WindowTransparencyLevel.AcrylicBlur,
                WindowTransparencyLevel.Blur,
            },
            SystemBackdropKind.Acrylic => new[]
            {
                WindowTransparencyLevel.AcrylicBlur,
                WindowTransparencyLevel.Blur,
            },
            SystemBackdropKind.AcrylicThin => new[]
            {
                WindowTransparencyLevel.Blur,
            },
            _ => new[] { WindowTransparencyLevel.None },
        };

    public static SystemBackdropStatus GetStatus(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        bool supported = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000);
        bool active = States.TryGetValue(window, out var state);
        bool applied = active && window.IsVisible && state!.Enabled &&
            (state.NativeApplied && window.ActualTransparencyLevel == WindowTransparencyLevel.Transparent || window.ActualTransparencyLevel == WindowTransparencyLevel.Mica ||
                window.ActualTransparencyLevel == WindowTransparencyLevel.AcrylicBlur ||
                window.ActualTransparencyLevel == WindowTransparencyLevel.Blur);
        string? reason = !active ? null :
            !state!.Enabled ? "The system backdrop is suspended by configuration." :
            !window.IsVisible ? "The window is not visible." :
            window.ActualTransparencyLevel == WindowTransparencyLevel.None ? "The renderer has no transparent surface for the system backdrop." :
            !state.NativeApplied ? "The requested Windows material is unavailable. Avalonia uses the available transparency level." :
            state.UsesAcrylicFallback ? "Windows composition uses the standard acrylic material for Thin." : null;
        return new SystemBackdropStatus(supported, applied, reason, window.ActualTransparencyLevel);
    }

    public static void Clear(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (States.TryGetValue(window, out var state))
        {
            States.Remove(window);
            state.Clear();
        }
    }

    private sealed class BackdropState
    {
        private readonly Window _window;
        private readonly IBrush? _background;
        private readonly IReadOnlyList<WindowTransparencyLevel> _hints;
        private SystemBackdropKind _kind;
        private SystemBackdropConfiguration? _configuration;
        public bool NativeApplied { get; private set; }
        public bool UsesAcrylicFallback => _kind == SystemBackdropKind.AcrylicThin &&
            OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000);
        public bool Enabled => _configuration is not { IsEnergySaver: true } and not { IsHighContrast: true }
            and not { IsInputActive: false };

        public BackdropState(Window window)
        {
            _window = window;
            _background = window.Background;
            _hints = window.TransparencyLevelHint;
            window.Opened += ApplyNative;
            window.ActualThemeVariantChanged += ApplyNative;
            window.Closed += OnClosed;
        }

        public void Update(SystemBackdropKind kind, SystemBackdropConfiguration? configuration)
        {
            _kind = kind;
            _configuration = configuration;
            _window.SetCurrentValue(TopLevel.TransparencyLevelHintProperty, Enabled ? Hints(kind) : _hints);
            _window.SetCurrentValue(TemplatedControl.BackgroundProperty, Enabled ? Brushes.Transparent : _background);
            if (_window.IsVisible) ApplyNative(this, EventArgs.Empty);
        }

        public void Clear()
        {
            _window.Opened -= ApplyNative;
            _window.ActualThemeVariantChanged -= ApplyNative;
            _window.Closed -= OnClosed;
            if (_window.IsVisible) SetNative(SystemBackdropKind.None);
            _window.SetCurrentValue(TopLevel.TransparencyLevelHintProperty, _hints);
            _window.SetCurrentValue(TemplatedControl.BackgroundProperty, _background);
        }

        private void OnClosed(object? sender, EventArgs e) => SystemBackdrop.Clear(_window);

        private void ApplyNative(object? sender, EventArgs e)
        {
            NativeApplied = SetNative(Enabled ? _kind : SystemBackdropKind.None) && Enabled;
            // DXGI swap-chain windows use DWM directly rather than a compositor material.
            if (NativeApplied && _window.ActualTransparencyLevel == WindowTransparencyLevel.None)
            {
                var hints = Hints(_kind).Append(WindowTransparencyLevel.Transparent).ToArray();
                _window.SetCurrentValue(TopLevel.TransparencyLevelHintProperty, hints);
            }
        }

        private bool SetNative(SystemBackdropKind kind)
        {
            if (_window.TryGetPlatformHandle() is not { HandleDescriptor: "HWND" } handle || handle.Handle == IntPtr.Zero)
                return false;
            var theme = _configuration?.Theme;
            if (theme == null || theme == ThemeVariant.Default) theme = _window.ActualThemeVariant;
            return NativeBackdrop.SetBackdrop(handle.Handle, kind, theme == ThemeVariant.Dark);
        }
    }

    internal static class NativeBackdrop
    {
        private const int DwmwaUseImmersiveDarkMode = 20;
        private const int DwmwaWindowCornerPreference = 33;
        private const int DwmwaSystemBackdropType = 38;
        private const int DwmsbtNone = 1;
        private const int DwmsbtMainWindow = 2;
        private const int DwmsbtTransientWindow = 3;
        private const int DwmsbtTabbedWindow = 4;
        private const int AccentEnableBlurBehind = 3;
        private const int AccentEnableAcrylicBlurBehind = 4;
        private const int WcaAccentPolicy = 19;

        [StructLayout(LayoutKind.Sequential)]
        private struct Margins
        {
            public int Left;
            public int Right;
            public int Top;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct AccentPolicy
        {
            public int AccentState;
            public int AccentFlags;
            public int GradientColor;
            public int AnimationId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WindowCompositionAttributeData
        {
            public int Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);

        [DllImport("user32.dll")]
        private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

        public static bool SetBackdrop(IntPtr hwnd, SystemBackdropKind kind, bool isDark)
        {
            if (!OperatingSystem.IsWindows())
                return false;

            try
            {
                var dark = isDark ? 1 : 0;
                _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref dark, sizeof(int));

                var corner = 2;
                _ = DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref corner, sizeof(int));

                if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
                {
                    var backdrop = kind switch
                    {
                        SystemBackdropKind.Mica => DwmsbtMainWindow,
                        SystemBackdropKind.MicaAlt => DwmsbtTabbedWindow,
                        SystemBackdropKind.Acrylic or SystemBackdropKind.AcrylicThin => DwmsbtTransientWindow,
                        _ => DwmsbtNone,
                    };
                    int result = DwmSetWindowAttribute(hwnd, DwmwaSystemBackdropType, ref backdrop, sizeof(int));
                    if (result != 0) return false;
                    var margins = kind == SystemBackdropKind.None ? default :
                        new Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
                    return DwmExtendFrameIntoClientArea(hwnd, ref margins) == 0;
                }

                var tint = isDark ? unchecked((int)0x99101010) : unchecked((int)0x99F3F3F3);
                var accent = new AccentPolicy
                {
                    AccentState = kind == SystemBackdropKind.None ? 0 : kind == SystemBackdropKind.AcrylicThin
                        ? AccentEnableBlurBehind
                        : AccentEnableAcrylicBlurBehind,
                    AccentFlags = 2,
                    GradientColor = tint,
                };
                var size = Marshal.SizeOf<AccentPolicy>();
                var pointer = Marshal.AllocHGlobal(size);
                try
                {
                    Marshal.StructureToPtr(accent, pointer, false);
                    var data = new WindowCompositionAttributeData
                    {
                        Attribute = WcaAccentPolicy,
                        Data = pointer,
                        SizeOfData = size,
                    };
                    return SetWindowCompositionAttribute(hwnd, ref data) != 0;
                }
                finally
                {
                    Marshal.FreeHGlobal(pointer);
                }
            }
            catch (DllNotFoundException)
            {
                // Non-Windows compositors use Avalonia's transparency hint fallback.
            }
            catch (EntryPointNotFoundException)
            {
            }
            return false;
        }
    }
}


public class MicaBackdrop : SystemBackdrop
{
    public MicaKind Kind { get; set; } = MicaKind.Base;

    public override void OnTargetConnected(Window window) =>
        SystemBackdrop.Apply(window, Kind == MicaKind.Alt ? SystemBackdropKind.MicaAlt : SystemBackdropKind.Mica);

    public override void OnTargetDisconnected(Window window) => SystemBackdrop.Clear(window);
}

public class DesktopAcrylicBackdrop : SystemBackdrop
{
    public override void OnTargetConnected(Window window) => SystemBackdrop.Apply(window, SystemBackdropKind.Acrylic);

    public override void OnTargetDisconnected(Window window) => SystemBackdrop.Clear(window);
}

