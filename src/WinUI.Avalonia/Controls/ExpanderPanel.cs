using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using BaseExpander = Avalonia.Controls.Expander;

namespace WinUI.Avalonia.Controls;

/// <summary>Positions the header outside the clipping region of the sliding content.</summary>
public sealed class ExpanderPanel : Panel
{
    private BaseExpander? _owner;
    private Button? _header;
    private Border? _clip;
    private Border? _body;
    private readonly TranslateTransform _slide = new();
    private readonly RotateTransform _turn = new();
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private long _start;
    private double _progress, _from, _to;
    private ExpandDirection _direction;
    private bool Horizontal => _direction is ExpandDirection.Left or ExpandDirection.Right;
    private bool Reverse => _direction is ExpandDirection.Left or ExpandDirection.Up;

    public ExpanderPanel() => _clock.Tick += Animate;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (TemplatedParent is not BaseExpander owner ||
            Children is not [Button header, Border { Child: Border body } clip]) return;
        _owner = owner;
        _header = header;
        _clip = clip;
        _body = body;
        var arrow = (header.Content as Grid)?.Children.OfType<Border>().FirstOrDefault(c => c.Name == "ChevronPlate")?.Child as FontIcon;
        if (arrow != null) arrow.RenderTransform = _turn;
        body.RenderTransform = _slide;
        header.Click += Toggle;
        owner.PropertyChanged += OwnerChanged;
        _direction = owner.ExpandDirection;
        SetState(false);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _clock.Stop();
        if (_owner != null) _owner.PropertyChanged -= OwnerChanged;
        if (_header != null) _header.Click -= Toggle;
        _owner = null;
        _header = null;
        _clip = _body = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void Toggle(object? sender, RoutedEventArgs e)
    {
        if (_owner == null || e.Source != _header) return;
        _owner.SetCurrentValue(BaseExpander.IsExpandedProperty, !_owner.IsExpanded);
        e.Handled = true;
    }

    private void OwnerChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (_owner == null) return;
        if (e.Property == BaseExpander.IsExpandedProperty)
            SetState(_owner.ContentTransition == null && ItemCollectionTransitionProvider.AnimationsEnabled());
        else if (e.Property == BaseExpander.ExpandDirectionProperty ||
                 e.Property == BaseExpander.CornerRadiusProperty || e.Property == BaseExpander.BorderThicknessProperty)
        {
            _direction = _owner.ExpandDirection;
            SetState(false);
        }
    }

    private void SetState(bool animate)
    {
        if (_owner == null || _clip == null || _body == null || _header == null) return;
        _clock.Stop();
        bool open = _owner.IsExpanded;
        if (!open && _clip.IsKeyboardFocusWithin) _header.Focus(NavigationMethod.Tab);
        _from = _progress;
        _to = open ? 1 : 0;
        _clip.IsEnabled = open;
        _clip.IsHitTestVisible = open;
        _clip.IsVisible = open || animate && _progress > 0;
        UpdateCorners();
        if (animate && _from != _to)
        {
            _start = Stopwatch.GetTimestamp();
            _clock.Start();
        }
        else _progress = _to;
        ApplyMotion();
        InvalidateMeasure();
    }

    private void UpdateCorners()
    {
        if (_owner == null || _header == null || _body == null || _clip == null) return;
        var r = _owner.CornerRadius;
        var first = Horizontal ? new CornerRadius(r.TopLeft, 0, 0, r.BottomLeft)
            : new CornerRadius(r.TopLeft, r.TopRight, 0, 0);
        var last = Horizontal ? new CornerRadius(0, r.TopRight, r.BottomRight, 0)
            : new CornerRadius(0, 0, r.BottomRight, r.BottomLeft);
        _header.CornerRadius = !_clip.IsVisible ? r : Reverse ? last : first;
        _body.CornerRadius = Reverse ? first : last;
        var b = _owner.BorderThickness;
        _body.BorderThickness = _direction switch
        {
            ExpandDirection.Up => new Thickness(b.Left, b.Bottom, b.Right, b.Top),
            ExpandDirection.Left => new Thickness(b.Bottom, b.Left, b.Top, b.Right),
            ExpandDirection.Right => new Thickness(b.Top, b.Left, b.Bottom, b.Right),
            _ => b
        };
    }

    private void Animate(object? sender, EventArgs args)
    {
        var ms = Stopwatch.GetElapsedTime(_start).TotalMilliseconds;
        var opening = _to > _from;
        var t = Math.Min(1, ms / (opening ? 333 : 167));
        var eased = opening ? 1 - Math.Pow(1 - t, 3) : t * t * t;
        _progress = _from + (_to - _from) * eased;
        ApplyMotion();
        if (ms < (opening ? 333 : 200)) return;
        _clock.Stop();
        if (!opening && _clip != null)
        {
            _clip.IsVisible = false;
            UpdateCorners();
        }
    }

    private void ApplyMotion()
    {
        if (_clip == null) return;
        var shift = (Reverse ? 1 : -1) * (1 - _progress);
        _slide.X = Horizontal ? shift * _clip.Bounds.Width : 0;
        _slide.Y = Horizontal ? 0 : shift * _clip.Bounds.Height;
        _turn.Angle = (_direction switch
        {
            ExpandDirection.Up => 180,
            ExpandDirection.Right => -90,
            ExpandDirection.Left => 90,
            _ => 0
        }) + _progress * 180;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (_header == null || _clip == null) return base.MeasureOverride(availableSize);
        var half = Horizontal && _clip.IsVisible ? availableSize.Width / 2 : availableSize.Width;
        _header.Measure(new Size(half, availableSize.Height));
        var h = _header.DesiredSize;
        _clip.Measure(Horizontal ? new Size(Math.Max(0, availableSize.Width - h.Width), availableSize.Height)
            : new Size(availableSize.Width, Math.Max(0, availableSize.Height - h.Height)));
        var c = _clip.DesiredSize;
        return Horizontal ? new Size(h.Width + c.Width, Math.Max(h.Height, c.Height))
            : new Size(Math.Max(h.Width, c.Width), h.Height + c.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_header == null || _clip == null) return base.ArrangeOverride(finalSize);
        double extent = Horizontal ? finalSize.Width : finalSize.Height;
        double header = _clip.IsVisible ? Math.Min(extent, Horizontal ? _header.DesiredSize.Width : _header.DesiredSize.Height) : extent;
        double content = extent - header;
        Rect Slot(double start, double length) => Horizontal
            ? new Rect(start, 0, length, finalSize.Height)
            : new Rect(0, start, finalSize.Width, length);

        _header.Arrange(Slot(Reverse ? content : 0, header));
        _clip.Arrange(Slot(Reverse ? 0 : header, content));
        if (_clip.IsVisible && _owner is Expander owner)
            owner.TemplateSettings.Update(_clip.Bounds.Height);
        ApplyMotion();
        return finalSize;
    }
}
