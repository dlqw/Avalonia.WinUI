using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

/// <summary>Composes a transient page offset above the existing transform and restores its binding on disposal.</summary>
internal sealed class PageSlide : IDisposable
{
    private readonly TranslateTransform _shift = new();
    private readonly IDisposable? _layer;
    private readonly bool _vertical;

    public PageSlide(Control element, double from, double to, bool vertical = false, int delay = 0)
    {
        Element = element;
        From = from;
        To = to;
        Delay = delay;
        _vertical = vertical;
        Move(0);
        ITransform transform = _shift;
        if (element.RenderTransform is { } original)
            transform = new TransformGroup { Children = { new MatrixTransform(original.Value), _shift } };
        _layer = element.SetValue(Visual.RenderTransformProperty, transform, BindingPriority.Animation);
    }

    public Control Element { get; }
    public double From { get; }
    public double To { get; }
    public int Delay { get; }
    public double Offset => _vertical ? _shift.Y : _shift.X;

    public void Move(double progress)
    {
        double offset = From + (To - From) * progress;
        if (_vertical) _shift.Y = offset;
        else _shift.X = offset;
    }

    public void Dispose() => _layer?.Dispose();
}
