using System.Collections.Specialized;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Utilities;

namespace WinUI.Avalonia.Controls;

public class InkStroke
{
    public AvaloniaList<Point> Points { get; } = new();
    public List<float> Pressures { get; } = [];
    public IBrush? Brush { get; set; }
    public double Thickness { get; set; } = 3;
    public InkDrawingAttributes DrawingAttributes { get; init; } = new();
    private StreamGeometry? _path;
    public InkStroke() => Points.CollectionChanged += (_, _) => _path = null;

    internal void Draw(DrawingContext context)
    {
        if (Points.Count == 0 || Thickness <= 0 || !double.IsFinite(Thickness)) return;
        var highlighter = DrawingAttributes.DrawAsHighlighter;
        var pencil = DrawingAttributes.Kind == InkDrawingAttributesKind.Pencil;
        using var opacity = context.PushOpacity(highlighter ? 0.38 : pencil ? 0.68 : 1);
        if (Points.Count == 1)
        {
            context.DrawEllipse(Brush, null, Points[0], Thickness / 2, Thickness / 2);
            return;
        }
        if (!highlighter && !DrawingAttributes.IgnorePressure && Pressures.Count == Points.Count)
        {
            for (var i = 1; i < Points.Count; i++)
            {
                var pressure = (Pressures[i - 1] + Pressures[i]) / 2;
                var width = Thickness * (0.25 + 1.5 * Math.Clamp(pressure, 0, 1));
                context.DrawLine(new Pen(Brush, width, lineCap: PenLineCap.Round), Points[i - 1], Points[i]);
            }
            return;
        }
        if (_path is null)
        {
            _path = new StreamGeometry();
            using var writer = _path.Open();
            writer.BeginFigure(Points[0], false);
            for (var i = 1; i < Points.Count; i++) writer.LineTo(Points[i]);
            writer.EndFigure(false);
        }
        context.DrawGeometry(null, new Pen(Brush, Thickness,
            lineCap: highlighter ? PenLineCap.Square : PenLineCap.Round, lineJoin: PenLineJoin.Round), _path);
    }

    private static double Distance(Point p, Point start, Point end)
    {
        Vector direction = end - start;
        var length = Vector.Dot(direction, direction);
        if (length == 0) return ((Vector)(p - start)).Length;
        var t = Math.Clamp(Vector.Dot(p - start, direction) / length, 0, 1);
        return ((Vector)(p - (start + direction * t))).Length;
    }

    internal bool Intersects(Point a, Point b, double radius)
    {
        static double Side(Point p, Point q, Point r) => (q.X - p.X) * (r.Y - p.Y) - (r.X - p.X) * (q.Y - p.Y);
        var limit = radius + Thickness / 2;
        for (var i = 0; i < Points.Count; i++)
        {
            var end = Points[i];
            if (Distance(end, a, b) <= limit) return true;
            if (i == 0) continue;
            var start = Points[i - 1];
            if (Distance(a, start, end) <= limit || Distance(b, start, end) <= limit ||
                Side(start, end, a) * Side(start, end, b) < 0 && Side(a, b, start) * Side(a, b, end) < 0)
                return true;
        }
        return false;
    }
}

public class InkCanvas : Control, IWeakEventSubscriber<NotifyCollectionChangedEventArgs>
{
    public static readonly StyledProperty<IBrush?> BackgroundProperty =
        AvaloniaProperty.Register<InkCanvas, IBrush?>(nameof(Background));
    public static readonly StyledProperty<IBrush?> DefaultStrokeBrushProperty =
        AvaloniaProperty.Register<InkCanvas, IBrush?>(nameof(DefaultStrokeBrush), Brushes.DodgerBlue);
    public static readonly StyledProperty<double> DefaultStrokeThicknessProperty =
        AvaloniaProperty.Register<InkCanvas, double>(nameof(DefaultStrokeThickness), 3);

    private InkStroke? _activeStroke;
    private IPointer? _pointer;
    private Point _previous;
    private Vector? _moving;
    private bool _erasing;
    private readonly List<InkStroke> _removed = [];
    private readonly LinkedList<InkStroke[]> _undo = [];
    private readonly Stack<InkStroke[]> _redo = [];
    private readonly HashSet<InkStroke> _watching = [];
    private InkStroke[]? _before;
    private bool _restoring;
    internal InkPresenterStencil? Stencil { get; set; }
    public InkPresenter InkPresenter { get; }
    public AvaloniaList<InkStroke> Strokes { get; } = new();
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    public event EventHandler? HistoryChanged;

    static InkCanvas()
    {
        AffectsRender<InkCanvas>(BackgroundProperty);
        FocusableProperty.OverrideDefaultValue<InkCanvas>(true);
        IsTabStopProperty.OverrideDefaultValue<InkCanvas>(true);
    }

    public InkCanvas()
    {
        InkPresenter = new InkPresenter(this);
        ClipToBounds = true;
        Strokes.CollectionChanged += (_, _) =>
        {
            foreach (var stroke in _watching.Except(Strokes).ToArray())
            {
                WeakEvents.CollectionChanged.Unsubscribe(stroke.Points, this);
                _watching.Remove(stroke);
            }
            foreach (var stroke in Strokes)
                if (_watching.Add(stroke)) WeakEvents.CollectionChanged.Subscribe(stroke.Points, this);
            if (_before is null && !_restoring)
            {
                _undo.Clear();
                _redo.Clear();
                HistoryChanged?.Invoke(this, EventArgs.Empty);
            }
            InvalidateVisual();
        };
    }

    void IWeakEventSubscriber<NotifyCollectionChangedEventArgs>.OnEvent(object? sender, WeakEvent ev,
        NotifyCollectionChangedEventArgs e) => InvalidateVisual();

    public IBrush? Background { get => GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }
    public IBrush? DefaultStrokeBrush { get => GetValue(DefaultStrokeBrushProperty); set => SetValue(DefaultStrokeBrushProperty, value); }
    public double DefaultStrokeThickness { get => GetValue(DefaultStrokeThicknessProperty); set => SetValue(DefaultStrokeThicknessProperty, value); }

    private InkStroke NewStroke(IBrush? brush = null, double? thickness = null)
    {
        var attributes = InkPresenter.CopyDefaultDrawingAttributes();
        var width = thickness ?? DefaultStrokeThickness;
        attributes.Size = new Size(width, width);
        if (brush is ISolidColorBrush solid) attributes.Color = solid.Color;
        return new InkStroke { Brush = brush ?? DefaultStrokeBrush, Thickness = width, DrawingAttributes = attributes };
    }

    public InkStroke AddStroke(IEnumerable<Point> points, IBrush? brush = null, double? thickness = null)
    {
        var stroke = NewStroke(brush, thickness);
        stroke.Points.AddRange(points);
        InsertStroke(stroke);
        return stroke;
    }

    internal void InsertStroke(InkStroke stroke)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        _pointer?.Capture(null);
        _before = Strokes.ToArray();
        Strokes.Add(stroke);
        FinishChange();
        InkPresenter.Collected(stroke);
    }

    private void FinishChange()
    {
        if (_before is not { } previous) return;
        _before = null;
        if (previous.SequenceEqual(Strokes)) return;
        _undo.AddLast(previous);
        if (_undo.Count > 100) _undo.RemoveFirst();
        _redo.Clear();
        HistoryChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Restore(InkStroke[] snapshot)
    {
        _restoring = true;
        try
        {
            Strokes.Clear();
            Strokes.AddRange(snapshot);
        }
        finally { _restoring = false; }
        HistoryChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Undo()
    {
        _pointer?.Capture(null);
        if (_undo.Last is not { } last) return;
        _redo.Push(Strokes.ToArray());
        _undo.RemoveLast();
        Restore(last.Value);
    }

    public void Redo()
    {
        _pointer?.Capture(null);
        if (!_redo.TryPop(out var next)) return;
        _undo.AddLast(Strokes.ToArray());
        Restore(next);
    }

    public void Clear()
    {
        _pointer?.Capture(null);
        if (Strokes.Count == 0) return;
        var erased = _before = Strokes.ToArray();
        Strokes.Clear();
        FinishChange();
        InkPresenter.Erased(erased);
    }

    public override void Render(DrawingContext context)
    {
        context.FillRectangle(Background ?? Brushes.Transparent, new Rect(Bounds.Size));
        foreach (var stroke in Strokes) stroke.Draw(context);
        if (Stencil is not { } stencil) return;
        using var transform = context.PushTransform(stencil.Transform);
        stencil.Draw(context);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var point = e.GetCurrentPoint(this);
        if (_pointer is not null || !InkPresenter.Accepts(e.Pointer) ||
            !point.Properties.IsLeftButtonPressed && !point.Properties.IsEraser) return;
        Focus();
        _pointer = e.Pointer;
        _previous = point.Position;
        if (Stencil is { } guide && guide.IsHandle(guide.Transform.Invert().Transform(point.Position)))
            _moving = point.Position - guide.Center;
        else
        {
            _before = Strokes.ToArray();
            _erasing = point.Properties.IsEraser || point.Properties.IsInverted ||
                InkPresenter.InputProcessingConfiguration.Mode == InkInputProcessingMode.Erasing;
            if (!_erasing)
            {
                _activeStroke = NewStroke();
                Strokes.Add(_activeStroke);
            }
            Sample(point);
        }
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    private void Sample(PointerPoint point)
    {
        var at = point.Position;
        if (_moving is { } offset && Stencil is { } guide)
            guide.Center = new Point(Math.Clamp(at.X - offset.X, 0, Bounds.Width), Math.Clamp(at.Y - offset.Y, 0, Bounds.Height));
        else if (_erasing)
        {
            for (var i = Strokes.Count - 1; i >= 0; i--)
            {
                if (!Strokes[i].Intersects(_previous, at, 6)) continue;
                _removed.Add(Strokes[i]);
                Strokes.RemoveAt(i);
            }
        }
        else if (_activeStroke is { } stroke)
        {
            if (Stencil is { } stencil)
            {
                var local = stencil.Transform.Invert().Transform(at);
                at = stencil.Transform.Transform(stencil.Snap(local, stroke.Thickness / 2));
            }
            if (stroke.Points.Count == 0 || stroke.Points[^1] != at)
            {
                stroke.Points.Add(at);
                if (_pointer?.Type == PointerType.Pen) stroke.Pressures.Add(point.Properties.Pressure);
            }
        }
        _previous = at;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_pointer != e.Pointer) return;
        foreach (var sample in e.GetIntermediatePoints(this)) Sample(sample);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_pointer != e.Pointer) return;
        Sample(e.GetCurrentPoint(this));
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (_pointer != e.Pointer) return;
        var collected = _activeStroke;
        _activeStroke = null;
        _pointer = null;
        _moving = null;
        _erasing = false;
        FinishChange();
        if (collected is not null) InkPresenter.Collected(collected);
        if (_removed.Count == 0) return;
        var erased = _removed.ToArray();
        _removed.Clear();
        InkPresenter.Erased(erased);
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (Stencil is not { } guide || !guide.IsHandle(guide.Transform.Invert().Transform(e.GetPosition(this)))) return;
        guide.Angle += e.Delta.Y * (e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 1 : 5);
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Control)) return;
        if (e.Key == Key.Z && !e.KeyModifiers.HasFlag(KeyModifiers.Shift)) Undo();
        else if (e.Key is Key.Y or Key.Z) Redo();
        else return;
        e.Handled = true;
    }
}
