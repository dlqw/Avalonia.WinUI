using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Metadata;
using Avalonia.Platform;
using Avalonia.Rendering.Composition;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

/// <summary>
/// Presents a compositor surface behind an Avalonia grid. The producer owns its
/// GPU resources. Replacing a surface only unbinds it, allowing multiple views.
/// </summary>
public partial class SwapChainPanel : Control
{
    public static readonly DirectProperty<SwapChainPanel, float> CompositionScaleXProperty =
        AvaloniaProperty.RegisterDirect<SwapChainPanel, float>(nameof(CompositionScaleX), p => p.CompositionScaleX);
    public static readonly DirectProperty<SwapChainPanel, float> CompositionScaleYProperty =
        AvaloniaProperty.RegisterDirect<SwapChainPanel, float>(nameof(CompositionScaleY), p => p.CompositionScaleY);
    public static readonly DirectProperty<SwapChainPanel, PixelSize> PixelSizeProperty =
        AvaloniaProperty.RegisterDirect<SwapChainPanel, PixelSize>(nameof(PixelSize), p => p.PixelSize);

    private readonly SurfaceHost _host = new();
    private readonly Grid _overlay = new() { Background = Brushes.Transparent };
    private float _scaleX = 1, _scaleY = 1;
    private TopLevel? _root;
    private CompositionSurfaceVisual? _visual;
    private PixelSize _pixels;
    private PixelSize _frameSize;
    private WriteableBitmap? _back;
    private bool _drawing;

    public SwapChainPanel()
    {
        ClipToBounds = true;
        LogicalChildren.Add(_host);
        VisualChildren.Add(_host);
        LogicalChildren.Add(_overlay);
        VisualChildren.Add(_overlay);
    }

    [Content] public global::Avalonia.Controls.Controls Children => _overlay.Children;
    public RowDefinitions RowDefinitions { get => _overlay.RowDefinitions; set => _overlay.RowDefinitions = value; }
    public ColumnDefinitions ColumnDefinitions { get => _overlay.ColumnDefinitions; set => _overlay.ColumnDefinitions = value; }
    public double RowSpacing { get => _overlay.RowSpacing; set => _overlay.RowSpacing = value; }
    public double ColumnSpacing { get => _overlay.ColumnSpacing; set => _overlay.ColumnSpacing = value; }
    public float CompositionScaleX => _scaleX;
    public float CompositionScaleY => _scaleY;
    public PixelSize PixelSize => _pixels;
    public Compositor? Compositor => _visual?.Compositor;
    public event EventHandler? CompositionScaleChanged;
    public event EventHandler? PixelSizeChanged;

    protected override Size MeasureOverride(Size availableSize)
    {
        _host.Measure(availableSize);
        _overlay.Measure(availableSize);
        return _overlay.DesiredSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var bounds = new Rect(finalSize);
        _host.Arrange(bounds);
        _overlay.Arrange(bounds);
        UpdateMetrics(finalSize);
        return finalSize;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _root = TopLevel.GetTopLevel(this);
        if (_root is not null) _root.ScalingChanged += ScalingChanged;
        LayoutUpdated += LayoutComplete;
        EnsureVisual();
        UpdateMetrics(Bounds.Size);
    }

    private void EnsureVisual()
    {
        if (_visual is not null || ElementComposition.GetElementVisual(_host) is not { } host) return;
        _visual = host.Compositor.CreateSurfaceVisual();
        ElementComposition.SetElementChildVisual(_host, _visual);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        LayoutUpdated -= LayoutComplete;
        if (_root is not null) _root.ScalingChanged -= ScalingChanged;
        _root = null;
        DisconnectInputSources();
        Clear();
        if (_visual is not null)
        {
            ElementComposition.SetElementChildVisual(_host, null);
            _visual = null;
        }
        base.OnDetachedFromVisualTree(e);
    }

    private void ScalingChanged(object? sender, EventArgs e) => UpdateMetrics(Bounds.Size);
    private void LayoutComplete(object? sender, EventArgs e)
    {
        EnsureVisual();
        UpdateMetrics(Bounds.Size);
    }

    private void UpdateMetrics(Size size)
    {
        if (_root is null) return;
        var matrix = this.TransformToVisual(_root) ?? Matrix.Identity;
        var dpi = _root.RenderScaling;
        float Scale(double x, double y) => (float)Math.Max(0.0001, dpi * Math.Sqrt(x * x + y * y));
        bool changed = SetAndRaise(CompositionScaleXProperty, ref _scaleX, Scale(matrix.M11, matrix.M12));
        changed |= SetAndRaise(CompositionScaleYProperty, ref _scaleY, Scale(matrix.M21, matrix.M22));
        // Avoid an extra pixel from float rounding of the compositor scale.
        static int Pixels(double value) => (int)Math.Ceiling(value - 1e-4);
        var pixels = new PixelSize(Pixels(size.Width * _scaleX), Pixels(size.Height * _scaleY));
        var resized = SetAndRaise(PixelSizeProperty, ref _pixels, pixels);
        if (changed)
        {
            SizeFrame();
            CompositionScaleChanged?.Invoke(this, EventArgs.Empty);
        }
        if (resized) PixelSizeChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SizeFrame()
    {
        var size = new Size(_frameSize.Width / _scaleX, _frameSize.Height / _scaleY);
        if (_visual is not null) _visual.Size = new Vector2((float)size.Width, (float)size.Height);
        _host.FrameSize = size;
        _host.InvalidateVisual();
    }

    /// <summary>The surface must belong to this top level's compositor. Use null to release it.</summary>
    public void SetSwapChain(CompositionSurface? surface, PixelSize bufferSize = default)
    {
        Dispatcher.UIThread.VerifyAccess();
        if (surface is null) { Clear(); return; }
        EnsureVisual();
        if (_visual is null || _root is null) throw new InvalidOperationException("Attach the panel to a window first.");
        if (surface.Compositor != _visual.Compositor) throw new ArgumentException("The surface uses a different compositor.", nameof(surface));
        if (bufferSize.Width <= 0 || bufferSize.Height <= 0) throw new ArgumentOutOfRangeException(nameof(bufferSize));
        ReleaseBitmaps();
        _frameSize = bufferSize;
        _visual.Surface = surface;
        SizeFrame();
    }

    /// <summary>Renders a BGRA premultiplied frame into the back buffer. Failed draws leave the front buffer intact.</summary>
    public void Present(Action<ILockedFramebuffer> draw)
    {
        Dispatcher.UIThread.VerifyAccess();
        ArgumentNullException.ThrowIfNull(draw);
        if (_root is null || _pixels.Width <= 0 || _pixels.Height <= 0)
            throw new InvalidOperationException("The panel must be arranged before presenting a frame.");
        var size = _pixels;
        if (_drawing) throw new InvalidOperationException("A frame is already being drawn.");
        if (_back?.PixelSize != size)
        {
            _back?.Dispose();
            _back = null;
        }
        var frame = _back ?? new WriteableBitmap(size, new global::Avalonia.Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        _back = null;
        _drawing = true;
        try
        {
            using var framebuffer = frame.Lock();
            draw(framebuffer);
        }
        catch
        {
            frame.Dispose();
            throw;
        }
        finally { _drawing = false; }
        if (_root is null || _pixels != size)
        {
            frame.Dispose();
            return;
        }
        if (_visual is not null) _visual.Surface = null;
        _back = _host.Bitmap;
        _host.Bitmap = frame;
        _frameSize = size;
        SizeFrame();
    }

    public void Clear()
    {
        Dispatcher.UIThread.VerifyAccess();
        if (_visual is not null) _visual.Surface = null;
        ReleaseBitmaps();
        _frameSize = default;
        SizeFrame();
    }

    private void ReleaseBitmaps()
    {
        _back?.Dispose();
        _back = null;
        _host.Bitmap?.Dispose();
        _host.Bitmap = null;
    }

    private sealed class SurfaceHost : Control
    {
        public WriteableBitmap? Bitmap { get; set; }
        public Size FrameSize { get; set; }
        public override void Render(DrawingContext context)
        {
            if (Bitmap is not null) context.DrawImage(Bitmap, new Rect(FrameSize));
        }
    }
}

public class SwapChainBackgroundPanel : SwapChainPanel { }
