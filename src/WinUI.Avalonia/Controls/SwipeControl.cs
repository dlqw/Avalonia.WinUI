using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Input;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Interactivity;
using Avalonia.Utilities;
using Avalonia.VisualTree;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

public enum SwipeMode
{
    Reveal,
    Execute
}

public enum SwipeBehaviorOnInvoked
{
    Auto,
    Close,
    RemainOpen
}

public class SwipeItem
{
    public string? Text { get; set; }

    public IconSource? IconSource { get; set; }

    public IBrush? Background { get; set; }

    public IBrush? Foreground { get; set; }

    public ICommand? Command { get; set; }

    public object? CommandParameter { get; set; }

    public SwipeBehaviorOnInvoked BehaviorOnInvoked { get; set; } = SwipeBehaviorOnInvoked.Auto;

    public event EventHandler<SwipeItemInvokedEventArgs>? Invoked;

    internal void Invoke(SwipeControl owner)
    {
        if (Command?.CanExecute(CommandParameter) == false) return;
        Command?.Execute(CommandParameter);
        Invoked?.Invoke(this, new(owner));
    }
}

public sealed class SwipeItemInvokedEventArgs(SwipeControl swipeControl) : EventArgs
{
    public SwipeControl SwipeControl { get; } = swipeControl;
}

public class SwipeItems : ObservableCollection<SwipeItem>
{
    private SwipeMode _mode;
    public SwipeMode Mode
    {
        get => _mode;
        set
        {
            if (value == SwipeMode.Execute && Count > 1)
                throw new ArgumentException("Execute mode requires a single action.", nameof(value));
            _mode = value;
        }
    }

    protected override void InsertItem(int index, SwipeItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (Mode == SwipeMode.Execute && Count != 0)
            throw new ArgumentException("Execute mode requires a single action.", nameof(item));
        base.InsertItem(index, item);
    }

    protected override void SetItem(int index, SwipeItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        base.SetItem(index, item);
    }
}

public class SwipeControl : ContentControl, IWeakEventSubscriber<NotifyCollectionChangedEventArgs>
{
    public static readonly DirectProperty<SwipeControl, bool> IsOpenProperty =
        AvaloniaProperty.RegisterDirect<SwipeControl, bool>(nameof(IsOpen), o => o._isOpen);

    public static readonly StyledProperty<SwipeItems?> LeftItemsProperty =
        AvaloniaProperty.Register<SwipeControl, SwipeItems?>(nameof(LeftItems),
            coerce: (obj, value) => ((SwipeControl)obj).CheckAxis(value, false));
    public static readonly StyledProperty<SwipeItems?> RightItemsProperty =
        AvaloniaProperty.Register<SwipeControl, SwipeItems?>(nameof(RightItems),
            coerce: (obj, value) => ((SwipeControl)obj).CheckAxis(value, false));
    public static readonly StyledProperty<SwipeItems?> TopItemsProperty =
        AvaloniaProperty.Register<SwipeControl, SwipeItems?>(nameof(TopItems),
            coerce: (obj, value) => ((SwipeControl)obj).CheckAxis(value, true));
    public static readonly StyledProperty<SwipeItems?> BottomItemsProperty =
        AvaloniaProperty.Register<SwipeControl, SwipeItems?>(nameof(BottomItems),
            coerce: (obj, value) => ((SwipeControl)obj).CheckAxis(value, true));
    public static readonly StyledProperty<double> SwipeThresholdProperty =
        AvaloniaProperty.Register<SwipeControl, double>(nameof(SwipeThreshold), .4,
            validate: double.IsFinite, coerce: (_, v) => Math.Clamp(v, .1, .9));

    private SwipeItems? CheckAxis(SwipeItems? items, bool vertical)
    {
        if (items != null && (vertical ? LeftItems != null || RightItems != null : Vertical))
            throw new ArgumentException("Use either horizontal or vertical swipe actions in a single control.");
        return items;
    }

    private const int ActionWidth = 88;
    private const int ActionHeight = 48;
    private readonly HashSet<SwipeItems> _observed = [];
    private readonly TranslateTransform _transform = new();
    private Panel? _startPanel;
    private Panel? _endPanel;
    private IPointer? _pointer;
    private Point _origin;
    private bool _dragging;
    private bool _isOpen;
    private double _offset;
    private double _initial;
    private TopLevel? _host;

    public SwipeItems? LeftItems
    {
        get => GetValue(LeftItemsProperty);
        set => SetValue(LeftItemsProperty, value);
    }

    public SwipeItems? RightItems
    {
        get => GetValue(RightItemsProperty);
        set => SetValue(RightItemsProperty, value);
    }

    public SwipeItems? TopItems
    {
        get => GetValue(TopItemsProperty);
        set => SetValue(TopItemsProperty, value);
    }

    public SwipeItems? BottomItems
    {
        get => GetValue(BottomItemsProperty);
        set => SetValue(BottomItemsProperty, value);
    }

    public double SwipeThreshold
    {
        get => GetValue(SwipeThresholdProperty);
        set => SetValue(SwipeThresholdProperty, value);
    }

    public bool IsOpen
    {
        get => _isOpen;
        private set => SetAndRaise(IsOpenProperty, ref _isOpen, value);
    }

    private bool Vertical => TopItems != null || BottomItems != null;
    private SwipeItems? StartItems => Vertical ? TopItems : LeftItems;
    private SwipeItems? EndItems => Vertical ? BottomItems : RightItems;
    private double Extent(SwipeItems? items) => (Vertical ? ActionHeight : ActionWidth) * (items?.Count ?? 0);

    public void OpenLeft() { if (!Vertical) Settle(Extent(LeftItems)); }
    public void OpenRight() { if (!Vertical) Settle(-Extent(RightItems)); }
    public void OpenTop() { if (Vertical) Settle(Extent(TopItems)); }
    public void OpenBottom() { if (Vertical) Settle(-Extent(BottomItems)); }
    public void Close() => Settle(0);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _startPanel = e.NameScope.Find<Panel>("PART_LeftPanel");
        _endPanel = e.NameScope.Find<Panel>("PART_RightPanel");
        if (e.NameScope.Find<Border>("PART_ContentHost") is { } content)
            content.RenderTransform = _transform;
        Rebuild();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != LeftItemsProperty && change.Property != RightItemsProperty &&
            change.Property != TopItemsProperty && change.Property != BottomItemsProperty) return;
        foreach (var old in _observed) WeakEvents.CollectionChanged.Unsubscribe(old, this);
        _observed.Clear();
        foreach (var items in new[] { StartItems, EndItems })
            if (items != null && _observed.Add(items)) WeakEvents.CollectionChanged.Subscribe(items, this);
        Rebuild();
    }

    void IWeakEventSubscriber<NotifyCollectionChangedEventArgs>.OnEvent(
        object? sender, WeakEvent ev, NotifyCollectionChangedEventArgs e) => Rebuild();

    private void Rebuild()
    {
        Close();
        Fill(_startPanel, StartItems, true);
        Fill(_endPanel, EndItems, false);
    }

    private void Fill(Panel? panel, SwipeItems? items, bool start)
    {
        if (panel == null) return;
        panel.Children.Clear();
        panel.IsVisible = false;
        if (panel is StackPanel stack)
            stack.Orientation = Vertical ? Orientation.Vertical : Orientation.Horizontal;
        panel.HorizontalAlignment = Vertical ? HorizontalAlignment.Stretch :
            start ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        panel.VerticalAlignment = !Vertical ? VerticalAlignment.Stretch :
            start ? VerticalAlignment.Top : VerticalAlignment.Bottom;
        if (items == null) return;
        foreach (var item in items) panel.Children.Add(CreateActionButton(item));
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (_pointer != null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed ||
            (e.Source as Visual)?.FindAncestorOfType<Button>(includeSelf: true) != null) return;
        _pointer = e.Pointer;
        _origin = e.GetPosition(this);
        _initial = _offset;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (e.Pointer != _pointer) return;
        var delta = e.GetPosition(this) - _origin;
        var distance = Vertical ? delta.Y : delta.X;
        var cross = Vertical ? delta.X : delta.Y;
        var offset = Math.Clamp(_initial + distance, -Extent(EndItems), Extent(StartItems));
        if (!_dragging)
        {
            if (Math.Max(Math.Abs(distance), Math.Abs(cross)) < 8) return;
            if (Math.Abs(cross) > Math.Abs(distance) || offset == _initial)
            {
                _pointer = null;
                return;
            }
            _dragging = true;
            e.Pointer.Capture(this);
            _transform.Transitions = null;
        }
        ShowOffset(offset);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Pointer != _pointer) return;
        if (!_dragging)
        {
            _pointer = null;
            if (IsOpen) Close();
            return;
        }
        e.Handled = true;
        var items = _offset > 0 ? StartItems : EndItems;
        var size = Extent(items);
        if (items is not { Count: > 0 } || Math.Abs(_offset) < size * SwipeThreshold)
        {
            Close();
            return;
        }
        var sign = Math.Sign(_offset);
        Settle(sign * size);
        if (items.Mode == SwipeMode.Execute && Math.Sign(_initial) != sign) Invoke(items[0]);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (_pointer == e.Pointer) Settle(_initial);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Close();
        base.OnDetachedFromVisualTree(e);
    }

    private void OnOutsidePressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is Visual v && v != this && !this.IsVisualAncestorOf(v)) Close();
    }

    private void OnKey(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || !IsOpen) return;
        Close();
        e.Handled = true;
    }

    private void Settle(double offset)
    {
        var pointer = _pointer;
        _pointer = null;
        _dragging = false;
        if (pointer?.Captured == this) pointer.Capture(null);
        if (_host != null)
        {
            _host.RemoveHandler(PointerPressedEvent, OnOutsidePressed);
            _host.RemoveHandler(KeyDownEvent, OnKey);
            _host = null;
        }
        if (offset != 0 && TopLevel.GetTopLevel(this) is { } host)
        {
            _host = host;
            host.AddHandler(PointerPressedEvent, OnOutsidePressed, RoutingStrategies.Tunnel, true);
            host.AddHandler(KeyDownEvent, OnKey, RoutingStrategies.Tunnel, true);
        }
        if (_offset != offset)
        {
            _transform.Transitions = new Transitions
            {
                new DoubleTransition
                {
                    Property = Vertical ? TranslateTransform.YProperty : TranslateTransform.XProperty,
                    Duration = TimeSpan.FromMilliseconds(135), Easing = new CubicEaseOut()
                }
            };
        }
        ShowOffset(offset);
        IsOpen = offset != 0;
    }

    private void ShowOffset(double offset)
    {
        _offset = offset;
        if (_startPanel != null) _startPanel.IsVisible = offset > 0;
        if (_endPanel != null) _endPanel.IsVisible = offset < 0;
        _transform.X = Vertical ? 0 : offset;
        _transform.Y = Vertical ? offset : 0;
    }

    private void Invoke(SwipeItem item)
    {
        item.Invoke(this);
        if (item.BehaviorOnInvoked != SwipeBehaviorOnInvoked.RemainOpen) Close();
    }

    private Button CreateActionButton(SwipeItem item)
    {
        var content = new StackPanel
        {
            Orientation = Vertical ? Orientation.Horizontal : Orientation.Vertical,
            Spacing = 4,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        if (item.IconSource is not null)
        {
            content.Children.Add(new IconSourceElement
            {
                Source = item.IconSource,
                Width = 16,
                Height = 16,
                VerticalAlignment = VerticalAlignment.Center,
            });
        }
        if (!string.IsNullOrEmpty(item.Text))
        {
            content.Children.Add(new AvTextBlock
            {
                Text = item.Text,
                VerticalAlignment = VerticalAlignment.Center,
            });
        }

        var button = new Button
        {
            Content = content,
            Width = Vertical ? double.NaN : ActionWidth,
            Height = Vertical ? ActionHeight : double.NaN,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Background = item.Background ?? Brushes.DimGray,
            Foreground = item.Foreground ?? Brushes.White,
            BorderThickness = default,
            CornerRadius = default,
            Padding = default,
            MinHeight = 0,
        };
        button.Click += (_, _) => Invoke(item);
        return button;
    }
}
