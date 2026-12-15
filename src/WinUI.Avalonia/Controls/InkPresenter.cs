using Avalonia;
using Avalonia.Input;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

[Flags]
public enum CoreInputDeviceTypes { None = 0, Touch = 1, Pen = 2, Mouse = 4 }
public enum InkInputProcessingMode { None, Inking, Erasing }
public enum InkDrawingAttributesKind { Default, Pencil }

public sealed class InkDrawingAttributes
{
    public InkDrawingAttributesKind Kind { get; init; }
    public Color Color { get; set; } = Colors.DodgerBlue;
    public Size Size { get; set; } = new(3, 3);
    public bool IgnorePressure { get; set; }
    public bool DrawAsHighlighter { get; set; }
    public InkDrawingAttributes Clone() => (InkDrawingAttributes)MemberwiseClone();
    public static InkDrawingAttributes CreateForPencil() => new() { Kind = InkDrawingAttributesKind.Pencil };
}

public sealed class InkInputProcessingConfiguration
{
    public InkInputProcessingMode Mode { get; set; } = InkInputProcessingMode.Inking;
}

public sealed class InkStrokesCollectedEventArgs(IReadOnlyList<InkStroke> strokes) : EventArgs
{
    public IReadOnlyList<InkStroke> Strokes { get; } = strokes;
}

public sealed class InkStrokesErasedEventArgs(IReadOnlyList<InkStroke> strokes) : EventArgs
{
    public IReadOnlyList<InkStroke> Strokes { get; } = strokes;
}

public sealed class InkStrokeContainer
{
    private readonly InkCanvas _canvas;
    internal InkStrokeContainer(InkCanvas canvas) => _canvas = canvas;
    public IReadOnlyList<InkStroke> GetStrokes() => _canvas.Strokes;
    public void AddStroke(InkStroke stroke) => _canvas.InsertStroke(stroke);
    public void Clear() => _canvas.Clear();
}

public sealed class InkPresenter
{
    private InkDrawingAttributes _attributes = new();
    internal InkCanvas Canvas { get; }
    internal InkPresenter(InkCanvas canvas)
    {
        Canvas = canvas;
        StrokeContainer = new InkStrokeContainer(canvas);
    }

    public InkStrokeContainer StrokeContainer { get; }
    public InkInputProcessingConfiguration InputProcessingConfiguration { get; } = new();
    public CoreInputDeviceTypes InputDeviceTypes { get; set; } =
        CoreInputDeviceTypes.Mouse | CoreInputDeviceTypes.Pen | CoreInputDeviceTypes.Touch;
    public bool IsInputEnabled { get; set; } = true;
    public event EventHandler<InkStrokesCollectedEventArgs>? StrokesCollected;
    public event EventHandler<InkStrokesErasedEventArgs>? StrokesErased;
    public event EventHandler? InkDrawingAttributesChanged;

    public InkDrawingAttributes CopyDefaultDrawingAttributes()
    {
        var copy = _attributes.Clone();
        if (Canvas.DefaultStrokeBrush is ISolidColorBrush brush) copy.Color = brush.Color;
        copy.Size = new Size(Canvas.DefaultStrokeThickness, Canvas.DefaultStrokeThickness);
        return copy;
    }

    public void UpdateDefaultDrawingAttributes(InkDrawingAttributes attributes)
    {
        ArgumentNullException.ThrowIfNull(attributes);
        if (attributes.Size.Width <= 0 || !double.IsFinite(attributes.Size.Width))
            throw new ArgumentOutOfRangeException(nameof(attributes));
        _attributes = attributes.Clone();
        Canvas.SetCurrentValue(InkCanvas.DefaultStrokeBrushProperty, new SolidColorBrush(attributes.Color));
        Canvas.SetCurrentValue(InkCanvas.DefaultStrokeThicknessProperty, attributes.Size.Width);
        InkDrawingAttributesChanged?.Invoke(this, EventArgs.Empty);
    }

    internal bool Accepts(IPointer pointer) => IsInputEnabled && InputProcessingConfiguration.Mode != InkInputProcessingMode.None &&
        InputDeviceTypes.HasFlag(pointer.Type switch
        {
            PointerType.Pen => CoreInputDeviceTypes.Pen,
            PointerType.Touch => CoreInputDeviceTypes.Touch,
            _ => CoreInputDeviceTypes.Mouse
        });

    internal void Collected(InkStroke stroke) => StrokesCollected?.Invoke(this, new([stroke]));
    internal void Erased(IReadOnlyList<InkStroke> strokes) => StrokesErased?.Invoke(this, new(strokes));
}

public abstract class InkPresenterStencil
{
    private bool _visible;
    private Point? _center;
    private double _angle;
    internal InkCanvas Canvas { get; }
    protected InkPresenterStencil(InkPresenter presenter) => Canvas = presenter.Canvas;
    public bool IsVisible
    {
        get => _visible;
        set
        {
            if (_visible == value) return;
            _visible = value;
            if (value)
            {
                if (Canvas.Stencil is { } previous && previous != this) previous.IsVisible = false;
                Canvas.Stencil = this;
            }
            else if (Canvas.Stencil == this) Canvas.Stencil = null;
            Canvas.InvalidateVisual();
        }
    }
    public Point Center
    {
        get => _center ?? new Point(Canvas.Bounds.Width / 2, Canvas.Bounds.Height / 2);
        set { _center = value; Canvas.InvalidateVisual(); }
    }
    public double Angle
    {
        get => _angle;
        set { _angle = value % 360; Canvas.InvalidateVisual(); }
    }

    internal Matrix Transform => Matrix.CreateRotation(Angle * Math.PI / 180) * Matrix.CreateTranslation(Center.X, Center.Y);
    internal abstract bool IsHandle(Point point);
    internal abstract Point Snap(Point point, double radius);
    internal abstract void Draw(DrawingContext context);
    protected static readonly IBrush Surface = new SolidColorBrush(Color.FromArgb(182, 228, 238, 247));
    protected static readonly Pen Edge = new(Brushes.SlateGray);
    protected static void DrawAngle(DrawingContext context, double angle)
    {
        var text = new FormattedText($"{angle:0}°", System.Globalization.CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight, Typeface.Default, 13, Brushes.MidnightBlue);
        context.DrawText(text, new Point(-text.Width / 2, -text.Height / 2));
    }
}

public sealed class InkPresenterRuler(InkPresenter presenter) : InkPresenterStencil(presenter)
{
    private const double HalfHeight = 28;
    internal override bool IsHandle(Point point) => Math.Abs(point.Y) < HalfHeight - 4;
    internal override Point Snap(Point point, double radius)
    {
        var distance = Math.Abs(point.Y) - HalfHeight;
        return distance < 9 ? point.WithY(Math.CopySign(HalfHeight + radius, point.Y)) : point;
    }

    internal override void Draw(DrawingContext context)
    {
        var length = Math.Ceiling((Canvas.Bounds.Width + Canvas.Bounds.Height) / 5) * 5;
        context.DrawRectangle(Surface, Edge, new Rect(-length, -HalfHeight, length * 2, HalfHeight * 2));
        for (var x = -length; x <= length; x += 5)
        {
            var h = x % 50 == 0 ? 13 : x % 25 == 0 ? 9 : 5;
            context.DrawLine(Edge, new Point(x, -HalfHeight), new Point(x, h - HalfHeight));
            context.DrawLine(Edge, new Point(x, HalfHeight), new Point(x, HalfHeight - h));
        }
        DrawAngle(context, Angle);
    }
}

public sealed class InkPresenterProtractor(InkPresenter presenter) : InkPresenterStencil(presenter)
{
    public double Radius { get; set; } = 88;
    internal override bool IsHandle(Point point) => ((Vector)point).Length < Radius - 4;
    internal override Point Snap(Point point, double radius)
    {
        var length = ((Vector)point).Length;
        return length < Radius + 10 && length > 0 ? point * ((Radius + radius) / length) : point;
    }
    internal override void Draw(DrawingContext context)
    {
        context.DrawEllipse(Surface, Edge, default, Radius, Radius);
        for (var angle = 0; angle < 360; angle += 5)
        {
            var radians = angle * Math.PI / 180;
            var dir = new Point(Math.Cos(radians), Math.Sin(radians));
            context.DrawLine(Edge, dir * Radius, dir * (Radius - (angle % 30 == 0 ? 14 : 6)));
        }
        context.DrawLine(Edge, new Point(18, 0), new Point(Radius, 0));
        context.DrawLine(Edge, new Point(-18, 0), new Point(-Radius, 0));
        DrawAngle(context, Angle);
    }
}
