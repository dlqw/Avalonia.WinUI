using Avalonia.Controls;

namespace WinUI.Avalonia.Controls;

public abstract class SystemBackdropController : IDisposable
{
    private readonly HashSet<Window> _targets = new();
    private SystemBackdropConfiguration _configuration = new();
    private bool _disposed;

    protected abstract SystemBackdropKind Material { get; }

    public SystemBackdropConfiguration Configuration
    {
        get => _configuration;
        set => SetSystemBackdropConfiguration(value);
    }

    public void SetSystemBackdropConfiguration(SystemBackdropConfiguration configuration)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(configuration);
        if (configuration == _configuration) return;
        _configuration.Changed -= OnConfigurationChanged;
        _configuration = configuration;
        if (_targets.Count > 0) configuration.Changed += OnConfigurationChanged;
        Refresh();
    }

    public void AddSystemBackdropTarget(Window window)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(window);
        if (!_targets.Add(window)) return;
        if (_targets.Count == 1) _configuration.Changed += OnConfigurationChanged;
        window.Closed += OnTargetClosed;
        SystemBackdrop.Apply(window, Material, _configuration);
    }

    public void RemoveSystemBackdropTarget(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (!_targets.Remove(window)) return;
        if (_targets.Count == 0) _configuration.Changed -= OnConfigurationChanged;
        window.Closed -= OnTargetClosed;
        SystemBackdrop.Clear(window);
    }

    public void RemoveAllSystemBackdropTargets()
    {
        foreach (var window in _targets.ToArray()) RemoveSystemBackdropTarget(window);
    }

    private void OnTargetClosed(object? sender, EventArgs e) => RemoveSystemBackdropTarget((Window)sender!);
    private void OnConfigurationChanged(object? sender, EventArgs e) => Refresh();

    protected void Refresh()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        foreach (var window in _targets) SystemBackdrop.Apply(window, Material, _configuration);
    }

    public void Dispose()
    {
        if (_disposed) return;
        RemoveAllSystemBackdropTargets();
        _disposed = true;
        GC.SuppressFinalize(this);
    }
}

public class MicaController : SystemBackdropController
{
    private MicaKind _kind;
    public MicaKind Kind
    {
        get => _kind;
        set { if (value != _kind) { _kind = value; Refresh(); } }
    }

    protected override SystemBackdropKind Material =>
        Kind == MicaKind.Alt ? SystemBackdropKind.MicaAlt : SystemBackdropKind.Mica;
    public static bool IsSupported() => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000);
}

public class DesktopAcrylicController : SystemBackdropController
{
    private DesktopAcrylicKind _kind;
    public DesktopAcrylicKind Kind
    {
        get => _kind;
        set { if (value != _kind) { _kind = value; Refresh(); } }
    }

    protected override SystemBackdropKind Material =>
        Kind == DesktopAcrylicKind.Thin ? SystemBackdropKind.AcrylicThin : SystemBackdropKind.Acrylic;
    public static bool IsSupported() => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000);
}
