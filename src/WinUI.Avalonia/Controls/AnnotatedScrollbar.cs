using Avalonia;
using Avalonia.Automation;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Tip = Avalonia.Controls.ToolTip;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

using AvaloniaScrollViewer = global::Avalonia.Controls.ScrollViewer;

public sealed class AnnotatedScrollBarLabel(object? content, double scrollOffset)
{
    public object? Content { get; } = content;
    public double ScrollOffset { get; } = double.IsFinite(scrollOffset)
        ? scrollOffset : throw new ArgumentOutOfRangeException(nameof(scrollOffset));
}

public sealed class AnnotatedScrollBarDetailLabelRequestedEventArgs(double scrollOffset) : EventArgs
{
    public double ScrollOffset { get; } = scrollOffset;
    public object? Content { get; set; }
}

public enum AnnotatedScrollBarScrollingEventKind { Click, Drag, IncrementButton, DecrementButton }

public sealed class AnnotatedScrollBarScrollingEventArgs(double offset, AnnotatedScrollBarScrollingEventKind kind) : EventArgs
{
    public double ScrollOffset { get; } = offset;
    public AnnotatedScrollBarScrollingEventKind ScrollingEventKind { get; } = kind;
    public bool Cancel { get; set; }
}

public class AnnotatedScrollbarAnnotation
{
    public double Offset { get; set; }
    public string? Label { get; set; }
}

// Existing AXAML can continue to use the original spelling and normalized annotations.
public class AnnotatedScrollbar : AnnotatedScrollBar { }

public class AnnotatedScrollBar : Panel
{
    public static readonly StyledProperty<AvaloniaScrollViewer?> TargetProperty =
        AvaloniaProperty.Register<AnnotatedScrollBar, AvaloniaScrollViewer?>(nameof(Target));
    public static readonly StyledProperty<double> SmallChangeProperty =
        AvaloniaProperty.Register<AnnotatedScrollBar, double>(nameof(SmallChange), 40,
            validate: value => double.IsFinite(value) && value > 0);
    public static readonly StyledProperty<IDataTemplate?> LabelTemplateProperty =
        AvaloniaProperty.Register<AnnotatedScrollBar, IDataTemplate?>(nameof(LabelTemplate));
    public static readonly StyledProperty<IDataTemplate?> DetailLabelTemplateProperty =
        AvaloniaProperty.Register<AnnotatedScrollBar, IDataTemplate?>(nameof(DetailLabelTemplate));
    public static readonly DirectProperty<AnnotatedScrollBar, AvaloniaList<AnnotatedScrollbarAnnotation>> AnnotationsProperty =
        AvaloniaProperty.RegisterDirect<AnnotatedScrollBar, AvaloniaList<AnnotatedScrollbarAnnotation>>(
            nameof(Annotations), owner => owner.Annotations);
    public static readonly DirectProperty<AnnotatedScrollBar, AvaloniaList<AnnotatedScrollBarLabel>> LabelsProperty =
        AvaloniaProperty.RegisterDirect<AnnotatedScrollBar, AvaloniaList<AnnotatedScrollBarLabel>>(nameof(Labels), owner => owner.Labels);

    public AvaloniaList<AnnotatedScrollbarAnnotation> Annotations { get; } = new();
    public AvaloniaList<AnnotatedScrollBarLabel> Labels { get; } = new();
    public AvaloniaScrollViewer? Target { get => GetValue(TargetProperty); set => SetValue(TargetProperty, value); }
    public double SmallChange { get => GetValue(SmallChangeProperty); set => SetValue(SmallChangeProperty, value); }
    public IDataTemplate? LabelTemplate { get => GetValue(LabelTemplateProperty); set => SetValue(LabelTemplateProperty, value); }
    public IDataTemplate? DetailLabelTemplate { get => GetValue(DetailLabelTemplateProperty); set => SetValue(DetailLabelTemplateProperty, value); }
    public IScrollController ScrollController => _controller;

    public event EventHandler<AnnotatedScrollBarScrollingEventArgs>? Scrolling;
    public event EventHandler<AnnotatedScrollBarDetailLabelRequestedEventArgs>? DetailLabelRequested;

    private const double EndSize = 24;
    private const double Inset = EndSize + 10;
    private readonly AnnotatedScrollController _controller;
    private readonly Border _track = new() { CornerRadius = new(2), IsHitTestVisible = false };
    private readonly Border _indicator = new() { CornerRadius = new(2), IsHitTestVisible = false };
    private readonly RepeatButton _up;
    private readonly RepeatButton _down;
    private readonly ContentControl _detail = new() { MaxWidth = 360, IsHitTestVisible = false };
    private readonly List<ContentControl> _labels = new();
    private ScrollControllerBinding? _binding;
    private bool _dragging;
    private double Range => _controller.Maximum - _controller.Minimum;

    public AnnotatedScrollBar()
    {
        Focusable = true;
        Width = 128;
        ClipToBounds = true;
        Background = Brushes.Transparent;
        _up = Arrow("Scroll up", "\uE70E", -1);
        _down = Arrow("Scroll down", "\uE70D", 1);
        _track.Bind(Border.BackgroundProperty, this.GetResourceObservable("ControlAltFillColorTertiaryBrush"));
        _indicator.Bind(Border.BackgroundProperty, this.GetResourceObservable("AccentFillColorDefaultBrush"));
        Children.AddRange([_track, _indicator, _up, _down]);
        _controller = new AnnotatedScrollController(() =>
        {
            _up.IsEnabled = _controller!.CanScroll && _controller.Offset > _controller.Minimum;
            _down.IsEnabled = _controller.CanScroll && _controller.Offset < _controller.Maximum;
            InvalidateArrange();
            InvalidateVisual();
        });
        Labels.CollectionChanged += (_, _) => BuildLabels();
        Annotations.CollectionChanged += (_, _) => BuildLabels();
        Tip.SetPlacement(this, PlacementMode.Left);
        Tip.SetShowDelay(this, 0);
    }

    private RepeatButton Arrow(string description, string glyph, int sign)
    {
        var button = new RepeatButton
        {
            Width = EndSize, Height = EndSize, MinHeight = 0, MinWidth = 0, Padding = default,
            IsEnabled = false, Content = new FontIcon { Glyph = glyph, FontSize = 10 },
            Classes = { "subtle" }
        };
        AutomationProperties.SetName(button, description);
        button.Click += (_, _) => Step(sign * SmallChange);
        return button;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        BindTarget();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _binding?.Dispose();
        _binding = null;
        EndDrag();
        HideDetail();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TargetProperty) BindTarget();
        if (change.Property == LabelTemplateProperty) BuildLabels();
    }

    private void BindTarget()
    {
        _binding?.Dispose();
        _binding = null;
        if (Target is not null && this.IsAttachedToVisualTree())
            _binding = new ScrollControllerBinding(Target, _controller);
        else if (Target is null)
            _controller.SetValues(0, 0, 0, 0);
    }

    private void BuildLabels()
    {
        foreach (var label in _labels) Children.Remove(label);
        _labels.Clear();
        foreach (var value in Labels.Select(l => l.Content).Concat(Annotations.Select(a => a.Label)))
        {
            var label = new ContentControl
            {
                Content = value, ContentTemplate = LabelTemplate, IsHitTestVisible = false,
                FontSize = 12, ClipToBounds = true, HorizontalContentAlignment = HorizontalAlignment.Right,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _labels.Add(label);
            Children.Add(label);
        }
        InvalidateMeasure();
    }

    private double Fraction(int index)
    {
        var value = index < Labels.Count
            ? (Labels[index].ScrollOffset - _controller.Minimum) / Math.Max(1, Range)
            : Annotations[index - Labels.Count].Offset;
        return double.IsFinite(value) ? Math.Clamp(value, 0, 1) : 0;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        _track.Measure(availableSize);
        _indicator.Measure(availableSize);
        _up.Measure(availableSize);
        _down.Measure(availableSize);
        var room = new Size(Math.Max(0, availableSize.Width - 28), availableSize.Height);
        foreach (var label in _labels) label.Measure(room);
        return new Size(Math.Min(128, availableSize.Width), Math.Min(192, availableSize.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = Math.Min(EndSize, finalSize.Height / 2);
        var x = Math.Max(0, finalSize.Width - EndSize);
        _up.Arrange(new Rect(x, 0, EndSize, size));
        _down.Arrange(new Rect(x, finalSize.Height - size, EndSize, size));
        var room = Math.Max(0, finalSize.Width - 28);
        var length = Math.Max(0, finalSize.Height - 2 * Inset);
        var order = Enumerable.Range(0, _labels.Count).OrderBy(Fraction).ToArray();
        double minY = size, maxY = finalSize.Height - size;
        // Reserve the first label. For every other collision keep the lower label.
        foreach (var index in order.Take(1).Concat(order.Skip(1).Reverse()))
        {
            var label = _labels[index];
            var height = label.DesiredSize.Height;
            var y = Math.Clamp(Inset + Fraction(index) * length - height / 2,
                size, Math.Max(size, finalSize.Height - size - height));
            bool fits = y >= minY && y + height <= maxY;
            label.Opacity = fits ? 1 : 0;
            label.Arrange(new Rect(0, y, room, height));
            if (!fits) continue;
            if (index == order[0]) minY = y + height + 4;
            else maxY = y - 4;
        }
        _track.Arrange(new Rect(x + 10, size, 4, Math.Max(0, finalSize.Height - 2 * size)));
        var progress = (_controller.Offset - _controller.Minimum) / Math.Max(Range, 1);
        var indicatorHeight = Math.Clamp(finalSize.Height - 2 * size, 0, 20);
        _indicator.Opacity = _controller.CanScroll ? 1 : 0;
        _indicator.Arrange(new Rect(x + 10, size + progress * length, 4, indicatorHeight));
        return finalSize;
    }

    private double At(double y)
    {
        for (var i = 0; i < _labels.Count; i++)
        {
            var label = _labels[i];
            if (label.Opacity > 0 && Math.Abs(y - label.Bounds.Center.Y) <= 3)
                return _controller.Minimum + Fraction(i) * Range;
        }
        return _controller.Minimum + Range * Math.Clamp((y - Inset) / Math.Max(1, Bounds.Height - Inset * 2), 0, 1);
    }

    private void Request(double offset, AnnotatedScrollBarScrollingEventKind kind)
    {
        if (!_controller.CanScroll) return;
        var args = new AnnotatedScrollBarScrollingEventArgs(Math.Clamp(offset, _controller.Minimum, _controller.Maximum), kind);
        Scrolling?.Invoke(this, args);
        if (!args.Cancel) _controller.Request(args.ScrollOffset);
    }

    private void Step(double delta) => Request(_controller.Offset + delta,
        delta > 0 ? AnnotatedScrollBarScrollingEventKind.IncrementButton : AnnotatedScrollBarScrollingEventKind.DecrementButton);

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Handled || !_controller.CanScroll || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        Focus();
        _dragging = true;
        _controller.Drag(e.Pointer.Type == PointerType.Mouse);
        e.Pointer.Capture(this);
        var y = e.GetPosition(this).Y;
        Request(At(y), AnnotatedScrollBarScrollingEventKind.Click);
        ShowDetail(y);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var y = e.GetPosition(this).Y;
        if (_dragging) Request(At(y), AnnotatedScrollBarScrollingEventKind.Drag);
        if (_dragging || y >= EndSize && y < Bounds.Height - EndSize) ShowDetail(y);
        else HideDetail();
    }

    private void ShowDetail(double y)
    {
        if (DetailLabelRequested is null) return;
        var args = new AnnotatedScrollBarDetailLabelRequestedEventArgs(At(y));
        DetailLabelRequested.Invoke(this, args);
        if (args.Content is null) { HideDetail(); return; }
        _detail.ContentTemplate = DetailLabelTemplate;
        _detail.Content = args.Content is string text && DetailLabelTemplate is null
            ? new AvTextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 360 }
            : args.Content;
        Tip.SetVerticalOffset(this, Math.Clamp(y, 0, Bounds.Height) - Bounds.Height / 2);
        if (Tip.GetTip(this) != _detail) Tip.SetTip(this, _detail);
        Tip.SetIsOpen(this, true);
    }

    private void HideDetail()
    {
        Tip.SetIsOpen(this, false);
        Tip.SetTip(this, null);
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (!_dragging) HideDetail();
    }

    private void EndDrag()
    {
        _dragging = false;
        _controller.Drag(false);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        EndDrag();
        base.OnPointerCaptureLost(e);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_dragging) return;
        EndDrag();
        e.Pointer.Capture(null);
        if (e.Pointer.Type == PointerType.Touch || !IsPointerOver) HideDetail();
        e.Handled = true;
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (e.Handled || !_controller.CanScroll || e.Delta.Y == 0) return;
        Step(-e.Delta.Y * SmallChange);
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!_controller.CanScroll || e.Handled) return;
        switch (e.Key)
        {
            case Key.Home: Step(_controller.Minimum - _controller.Offset); break;
            case Key.End: Step(_controller.Maximum - _controller.Offset); break;
            case Key.PageUp: Step(-_controller.Viewport); break;
            case Key.PageDown: Step(_controller.Viewport); break;
            case Key.Up: Step(-SmallChange); break;
            case Key.Down: Step(SmallChange); break;
            default: return;
        }
        e.Handled = true;
    }
}
