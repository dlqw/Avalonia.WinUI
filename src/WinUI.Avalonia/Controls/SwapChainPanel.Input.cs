using System.Threading.Channels;
using Avalonia;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace WinUI.Avalonia.Controls;

[Flags]
public enum InputPointerSourceDeviceKinds { None = 0, Mouse = 1, Touch = 2, Pen = 4 }

public enum InputPointerEventKind { Pressed, Released, Moved, WheelChanged, Entered, Exited, CaptureLost }

public readonly record struct InputPointerSample(
    InputPointerEventKind Kind, InputPointerSourceDeviceKinds DeviceKind, int PointerId, ulong Timestamp,
    Point Position, Point PixelPosition, float Pressure, bool LeftButton, bool RightButton,
    KeyModifiers Modifiers, Vector WheelDelta);

/// <summary>
/// Immutable pointer samples can be consumed on a worker thread. Avalonia still
/// dispatches native events on the platform's UI thread.
/// </summary>
public sealed class InputPointerSource : IDisposable
{
    private readonly Channel<InputPointerSample> _samples = Channel.CreateBounded<InputPointerSample>(
        new BoundedChannelOptions(1024) { FullMode = BoundedChannelFullMode.DropOldest });
    private Action? _disconnect;
    internal InputPointerSource(InputPointerSourceDeviceKinds kinds, Action disconnect)
    {
        DeviceKinds = kinds;
        _disconnect = disconnect;
    }

    public InputPointerSourceDeviceKinds DeviceKinds { get; }
    public ChannelReader<InputPointerSample> Samples => _samples.Reader;

    internal void Publish(InputPointerSample sample)
    {
        if ((DeviceKinds & sample.DeviceKind) != 0) _samples.Writer.TryWrite(sample);
    }

    public void Dispose()
    {
        var disconnect = Interlocked.Exchange(ref _disconnect, null);
        if (disconnect is null) return;
        _samples.Writer.TryComplete();
        if (Dispatcher.UIThread.CheckAccess()) disconnect();
        else Dispatcher.UIThread.Post(disconnect);
    }
}

public partial class SwapChainPanel
{
    private readonly List<InputPointerSource> _inputs = new();

    public InputPointerSource CreateCoreIndependentInputSource(InputPointerSourceDeviceKinds deviceKinds)
    {
        Dispatcher.UIThread.VerifyAccess();
        const InputPointerSourceDeviceKinds valid = InputPointerSourceDeviceKinds.Mouse |
            InputPointerSourceDeviceKinds.Touch | InputPointerSourceDeviceKinds.Pen;
        if (deviceKinds == 0 || (deviceKinds & ~valid) != 0) throw new ArgumentOutOfRangeException(nameof(deviceKinds));

        if (_inputs.Count == 0)
        {
            AddHandler(PointerPressedEvent, CaptureInput, RoutingStrategies.Tunnel, true);
            AddHandler(PointerReleasedEvent, CaptureInput, RoutingStrategies.Tunnel, true);
            AddHandler(PointerMovedEvent, CaptureInput, RoutingStrategies.Tunnel, true);
            AddHandler(PointerWheelChangedEvent, CaptureInput, RoutingStrategies.Tunnel, true);
            AddHandler(PointerEnteredEvent, CaptureInput, RoutingStrategies.Direct, true);
            AddHandler(PointerExitedEvent, CaptureInput, RoutingStrategies.Direct, true);
            PointerCaptureLost += LostPointer;
        }
        InputPointerSource? source = null;
        source = new InputPointerSource(deviceKinds, () => RemoveInput(source!));
        _inputs.Add(source);
        return source;
    }

    private void RemoveInput(InputPointerSource source)
    {
        _inputs.Remove(source);
        if (_inputs.Count != 0) return;
        RemoveHandler(PointerPressedEvent, CaptureInput);
        RemoveHandler(PointerReleasedEvent, CaptureInput);
        RemoveHandler(PointerMovedEvent, CaptureInput);
        RemoveHandler(PointerWheelChangedEvent, CaptureInput);
        RemoveHandler(PointerEnteredEvent, CaptureInput);
        RemoveHandler(PointerExitedEvent, CaptureInput);
        PointerCaptureLost -= LostPointer;
    }

    private void DisconnectInputSources()
    {
        foreach (var input in _inputs.ToArray()) input.Dispose();
    }

    private static InputPointerSourceDeviceKinds Device(IPointer pointer) => pointer.Type switch
    {
        PointerType.Mouse => InputPointerSourceDeviceKinds.Mouse,
        PointerType.Pen => InputPointerSourceDeviceKinds.Pen,
        PointerType.Touch => InputPointerSourceDeviceKinds.Touch,
        _ => InputPointerSourceDeviceKinds.None
    };

    private void LostPointer(object? sender, PointerCaptureLostEventArgs e)
    {
        var sample = new InputPointerSample(InputPointerEventKind.CaptureLost, Device(e.Pointer), e.Pointer.Id,
            0, default, default, 0, false, false, default, default);
        foreach (var source in _inputs) source.Publish(sample);
    }

    private void CaptureInput(object? sender, PointerEventArgs e)
    {
        var point = e.GetCurrentPoint(this);
        var kind = e switch
        {
            PointerPressedEventArgs => InputPointerEventKind.Pressed,
            PointerReleasedEventArgs => InputPointerEventKind.Released,
            PointerWheelEventArgs => InputPointerEventKind.WheelChanged,
            _ when e.RoutedEvent == PointerEnteredEvent => InputPointerEventKind.Entered,
            _ when e.RoutedEvent == PointerExitedEvent => InputPointerEventKind.Exited,
            _ => InputPointerEventKind.Moved
        };
        var sample = new InputPointerSample(kind, Device(e.Pointer), e.Pointer.Id, e.Timestamp, point.Position,
            new Point(point.Position.X * _scaleX, point.Position.Y * _scaleY),
            point.Properties.Pressure, point.Properties.IsLeftButtonPressed, point.Properties.IsRightButtonPressed,
            e.KeyModifiers, e is PointerWheelEventArgs wheel ? wheel.Delta : default);
        foreach (var source in _inputs) source.Publish(sample);
    }
}
