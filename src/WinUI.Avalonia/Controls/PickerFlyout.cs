using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace WinUI.Avalonia.Controls;

public sealed class PickerSelectionChangedEventArgs : EventArgs
{
    public PickerSelectionChangedEventArgs(int selectedIndex) => SelectedIndex = selectedIndex;

    public int SelectedIndex { get; }
}

/// <summary>
/// A single WinUI looping selector column. It renders its own item strip so scrolling
/// never depends on a nested ScrollViewer and therefore never flashes on repaint.
/// </summary>
public class PickerColumn : Control
{
    public static readonly StyledProperty<IReadOnlyList<string>?> ItemsProperty =
        AvaloniaProperty.Register<PickerColumn, IReadOnlyList<string>?>(nameof(Items));

    public static readonly StyledProperty<int> SelectedIndexProperty =
        AvaloniaProperty.Register<PickerColumn, int>(
            nameof(SelectedIndex), defaultBindingMode: BindingMode.TwoWay, coerce: CoerceSelectedIndex);

    public static readonly StyledProperty<bool> ShouldLoopProperty =
        AvaloniaProperty.Register<PickerColumn, bool>(nameof(ShouldLoop), true);

    public static readonly StyledProperty<double> ItemHeightProperty =
        AvaloniaProperty.Register<PickerColumn, double>(nameof(ItemHeight), 40d);

    public static readonly StyledProperty<double> FontSizeProperty =
        AvaloniaProperty.Register<PickerColumn, double>(nameof(FontSize), 14d);

    private static readonly TimeSpan SnapDuration = TimeSpan.FromMilliseconds(167);
    private static readonly SplineEasing SnapEasing = new() { X1 = 0, Y1 = 0, X2 = 0, Y2 = 1 };

    private DispatcherTimer? _timer;
    private DateTime _animationStart;
    private double _animationFrom;
    private double _animationTo;
    private double _offset;
    private double _dragStartY;
    private double _dragStartOffset;
    private bool _dragging;
    private bool _moved;
    private bool _suppressAnimation;
    private bool _updatingFromPointer;
    private bool _isAttached;

    static PickerColumn()
    {
        AffectsRender<PickerColumn>(ItemsProperty, SelectedIndexProperty, ShouldLoopProperty, ItemHeightProperty, FontSizeProperty);
        ClipToBoundsProperty.OverrideDefaultValue<PickerColumn>(true);
        FocusableProperty.OverrideDefaultValue<PickerColumn>(true);
        IsTabStopProperty.OverrideDefaultValue<PickerColumn>(true);
        CursorProperty.OverrideDefaultValue<PickerColumn>(new Cursor(StandardCursorType.Hand));
    }

    public IReadOnlyList<string>? Items
    {
        get => GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    public int SelectedIndex
    {
        get => GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    public bool ShouldLoop
    {
        get => GetValue(ShouldLoopProperty);
        set => SetValue(ShouldLoopProperty, value);
    }

    public double ItemHeight
    {
        get => GetValue(ItemHeightProperty);
        set => SetValue(ItemHeightProperty, value);
    }

    public double FontSize
    {
        get => GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public event EventHandler<PickerSelectionChangedEventArgs>? SelectionChanged;

    private static int CoerceSelectedIndex(AvaloniaObject sender, int value)
    {
        var column = (PickerColumn)sender;
        var count = column.Items?.Count ?? 0;
        return count == 0 ? 0 : Math.Clamp(value, 0, count - 1);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _isAttached = true;
        _offset = SelectedIndex;
        InvalidateVisual();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _isAttached = false;
        StopTimer();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ItemsProperty)
        {
            var count = Items?.Count ?? 0;
            if (count > 0)
                SetCurrentValue(SelectedIndexProperty, Math.Clamp(SelectedIndex, 0, count - 1));
            _offset = SelectedIndex;
            InvalidateVisual();
        }
        else if (change.Property == SelectedIndexProperty)
        {
            SelectionChanged?.Invoke(this, new PickerSelectionChangedEventArgs(SelectedIndex));
            if (_updatingFromPointer) return;
            var target = ResolveAnimationTarget(SelectedIndex);
            if (_suppressAnimation || !_isAttached)
            {
                StopTimer();
                _offset = target;
                InvalidateVisual();
            }
            else
            {
                AnimateTo(target, SnapDuration);
            }
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? 120 : availableSize.Width;
        return new Size(width, ItemHeight * 5);
    }

    public void SetSelection(int index, bool animate)
    {
        if (Items is null || Items.Count == 0)
            return;

        index = RotateIndex(index);
        _suppressAnimation = !animate;
        try
        {
            SetCurrentValue(SelectedIndexProperty, index);
        }
        finally
        {
            _suppressAnimation = false;
        }

        if (!animate)
        {
            StopTimer();
            _offset = index;
            InvalidateVisual();
        }
    }

    public void Scroll(int delta)
    {
        if (Items is null || Items.Count == 0)
            return;

        var current = _timer is null ? SelectedIndex : RotateIndex((int)Math.Round(_offset));
        SetSelection(current + delta, true);
    }

    public override void Render(DrawingContext context)
    {
        var items = Items;
        if (items is null || items.Count == 0)
            return;

        var count = items.Count;
        var itemHeight = Math.Max(1, ItemHeight);
        var center = Bounds.Height / 2;
        var first = (int)Math.Floor(_offset) - 5;
        var last = (int)Math.Ceiling(_offset) + 5;
        var typeface = new Typeface(FindFontFamily(), FontStyle.Normal, FontWeight.Normal);
        var selectedTypeface = new Typeface(FindFontFamily(), FontStyle.Normal, FontWeight.SemiBold);
        var primary = FindBrush("TextFillColorPrimaryBrush", Brushes.Black);

        for (var slot = first; slot <= last; slot++)
        {
            var itemIndex = slot;
            if (ShouldLoop)
            {
                itemIndex = ((slot % count) + count) % count;
            }
            else if (itemIndex < 0 || itemIndex >= count)
            {
                continue;
            }

            var distance = Math.Abs(slot - _offset);
            if (distance > 4.6)
                continue;

            var text = new FormattedText(
                items[itemIndex],
                CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight,
                itemIndex == SelectedIndex ? selectedTypeface : typeface,
                FontSize,
                primary);

            var y = center + (slot - _offset) * itemHeight - text.Height / 2;
            var x = (Bounds.Width - text.Width) / 2;
            var opacity = Math.Clamp(1.05 - distance * 0.22, 0.3, 1);
            using (context.PushOpacity(opacity))
            {
                context.DrawText(text, new Point(x, y));
            }
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        Focus();
        _dragging = true;
        _moved = false;
        _dragStartY = e.GetPosition(this).Y;
        _dragStartOffset = _offset;
        StopTimer();
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_dragging)
            return;

        var delta = _dragStartY - e.GetPosition(this).Y;
        if (Math.Abs(delta) > 2)
            _moved = true;

        _offset = _dragStartOffset + delta / Math.Max(1, ItemHeight);
        if (!ShouldLoop && Items is { Count: > 0 } items)
            _offset = Math.Clamp(_offset, 0, items.Count - 1);

        InvalidateVisual();
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_dragging)
            return;

        _dragging = false;
        e.Pointer.Capture(null);

        var count = Items?.Count ?? 0;
        if (count == 0)
            return;

        var target = _moved
            ? RotateIndex((int)Math.Round(_offset))
            : HitTestIndex(e.GetPosition(this).Y);

        _updatingFromPointer = true;
        try
        {
            SetCurrentValue(SelectedIndexProperty, target);
        }
        finally
        {
            _updatingFromPointer = false;
        }

        var animationTarget = ResolveAnimationTarget(target);
        AnimateTo(animationTarget, SnapDuration);

        e.Handled = true;
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (Math.Abs(e.Delta.Y) < 0.01)
            return;

        Scroll(e.Delta.Y > 0 ? -1 : 1);
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.Key)
        {
            case Key.Up:
                Scroll(-1);
                e.Handled = true;
                break;
            case Key.Down:
                Scroll(1);
                e.Handled = true;
                break;
            case Key.PageUp:
                Scroll(-5);
                e.Handled = true;
                break;
            case Key.PageDown:
                Scroll(5);
                e.Handled = true;
                break;
            case Key.Home:
                SetSelection(0, true);
                e.Handled = true;
                break;
            case Key.End when Items is { Count: > 0 } items:
                SetSelection(items.Count - 1, true);
                e.Handled = true;
                break;
        }
    }

    private int HitTestIndex(double y)
    {
        var count = Items?.Count ?? 0;
        if (count == 0)
            return 0;

        var slot = (int)Math.Round((y - Bounds.Height / 2) / Math.Max(1, ItemHeight) + _offset);
        return RotateIndex(slot);
    }

    private int RotateIndex(int index)
    {
        var count = Items?.Count ?? 0;
        if (count == 0)
            return 0;
        return ShouldLoop ? ((index % count) + count) % count : Math.Clamp(index, 0, count - 1);
    }

    private double ResolveAnimationTarget(int index)
    {
        var count = Items?.Count ?? 0;
        if (count == 0)
            return 0;

        if (!ShouldLoop)
            return Math.Clamp(index, 0, count - 1);

        var current = ((_offset % count) + count) % count;
        var target = ((index % count) + count) % count;
        var delta = target - current;
        if (delta > count / 2d)
            delta -= count;
        else if (delta < -count / 2d)
            delta += count;
        return _offset + delta;
    }

    private void AnimateTo(double target, TimeSpan duration)
    {
        if (Math.Abs(target - _offset) < 0.0001)
        {
            _offset = target;
            InvalidateVisual();
            return;
        }

        StopTimer();
        _animationStart = DateTime.UtcNow;
        _animationFrom = _offset;
        _animationTo = target;
        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, OnTimerTick);
        _timer.Start();
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        var elapsed = DateTime.UtcNow - _animationStart;
        var progress = Math.Clamp(elapsed.TotalMilliseconds / SnapDuration.TotalMilliseconds, 0, 1);
        var eased = SnapEasing.Ease(progress);
        _offset = _animationFrom + (_animationTo - _animationFrom) * eased;
        InvalidateVisual();

        if (progress >= 1)
        {
            StopTimer();
            _offset = _animationTo;
            InvalidateVisual();
        }
    }

    private void StopTimer()
    {
        if (_timer is null)
            return;

        _timer.Stop();
        _timer.Tick -= OnTimerTick;
        _timer = null;
    }

    private FontFamily FindFontFamily()
    {
        return this.TryFindResource("ContentControlThemeFontFamily", ActualThemeVariant, out var value) && value is FontFamily family
            ? family
            : new FontFamily("Segoe UI Variable Text");
    }

    private IBrush FindBrush(string key, IBrush fallback)
    {
        return this.TryFindResource(key, ActualThemeVariant, out var value) && value is IBrush brush ? brush : fallback;
    }
}

/// <summary>
/// The surface hosted inside the time picker flyout. The columns and accept buttons
/// are template parts so the flyout keeps the same visual contract as the stock picker.
/// </summary>
public class TimePickerFlyoutContent : ContentControl
{
    private PickerColumn? _hourColumn;
    private PickerColumn? _minuteColumn;
    private PickerColumn? _secondColumn;
    private PickerColumn? _periodColumn;
    private Panel? _hourHost;
    private Panel? _minuteHost;
    private Panel? _secondHost;
    private Panel? _periodHost;
    private Border? _secondSeparator;
    private Border? _periodSeparator;
    private RepeatButton? _hourUp;
    private RepeatButton? _hourDown;
    private RepeatButton? _minuteUp;
    private RepeatButton? _minuteDown;
    private RepeatButton? _secondUp;
    private RepeatButton? _secondDown;
    private RepeatButton? _periodUp;
    private RepeatButton? _periodDown;
    private Button? _acceptButton;
    private Button? _dismissButton;

    public event EventHandler? Accepted;
    public event EventHandler? Dismissed;

    public PickerColumn? HourColumn => _hourColumn;
    public PickerColumn? MinuteColumn => _minuteColumn;
    public PickerColumn? SecondColumn => _secondColumn;
    public PickerColumn? PeriodColumn => _periodColumn;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _hourColumn = e.NameScope.Find<PickerColumn>("PART_HourColumn");
        _minuteColumn = e.NameScope.Find<PickerColumn>("PART_MinuteColumn");
        _secondColumn = e.NameScope.Find<PickerColumn>("PART_SecondColumn");
        _periodColumn = e.NameScope.Find<PickerColumn>("PART_PeriodColumn");
        _hourHost = e.NameScope.Find<Panel>("PART_HourHost");
        _minuteHost = e.NameScope.Find<Panel>("PART_MinuteHost");
        _secondHost = e.NameScope.Find<Panel>("PART_SecondHost");
        _periodHost = e.NameScope.Find<Panel>("PART_PeriodHost");
        _secondSeparator = e.NameScope.Find<Border>("PART_SecondSeparator");
        _periodSeparator = e.NameScope.Find<Border>("PART_PeriodSeparator");
        _hourUp = e.NameScope.Find<RepeatButton>("PART_HourUp");
        _hourDown = e.NameScope.Find<RepeatButton>("PART_HourDown");
        _minuteUp = e.NameScope.Find<RepeatButton>("PART_MinuteUp");
        _minuteDown = e.NameScope.Find<RepeatButton>("PART_MinuteDown");
        _secondUp = e.NameScope.Find<RepeatButton>("PART_SecondUp");
        _secondDown = e.NameScope.Find<RepeatButton>("PART_SecondDown");
        _periodUp = e.NameScope.Find<RepeatButton>("PART_PeriodUp");
        _periodDown = e.NameScope.Find<RepeatButton>("PART_PeriodDown");
        _acceptButton = e.NameScope.Find<Button>("PART_AcceptButton");
        _dismissButton = e.NameScope.Find<Button>("PART_DismissButton");

        WireScrollButton(_hourUp, _hourColumn, -1);
        WireScrollButton(_hourDown, _hourColumn, 1);
        WireScrollButton(_minuteUp, _minuteColumn, -1);
        WireScrollButton(_minuteDown, _minuteColumn, 1);
        WireScrollButton(_secondUp, _secondColumn, -1);
        WireScrollButton(_secondDown, _secondColumn, 1);
        WireScrollButton(_periodUp, _periodColumn, -1);
        WireScrollButton(_periodDown, _periodColumn, 1);

        if (_acceptButton is not null)
            _acceptButton.Click += (_, _) => Accepted?.Invoke(this, EventArgs.Empty);
        if (_dismissButton is not null)
            _dismissButton.Click += (_, _) => Dismissed?.Invoke(this, EventArgs.Empty);
    }

    public void Configure(bool useSeconds, bool use24HourClock) => Configure(useSeconds, use24HourClock, false);

    internal void Configure(bool useSeconds, bool use24HourClock, bool periodFirst)
    {
        if (_hourHost is null || _minuteHost is null || _secondHost is null || _periodHost is null ||
            _secondSeparator is null || _periodSeparator is null)
            return;

        if (_periodHost.Parent is StackPanel stack && (stack.Children[0] == _periodHost) != periodFirst)
        {
            stack.Children.Remove(_periodHost);
            stack.Children.Remove(_periodSeparator);
            if (periodFirst)
            {
                stack.Children.Insert(0, _periodHost);
                stack.Children.Insert(1, _periodSeparator);
            }
            else
            {
                stack.Children.Add(_periodSeparator);
                stack.Children.Add(_periodHost);
            }
        }
        _secondHost.IsVisible = useSeconds;
        _secondSeparator.IsVisible = useSeconds;
        _periodHost.IsVisible = !use24HourClock;
        _periodSeparator.IsVisible = !use24HourClock;

        var columnWidth = use24HourClock
            ? (useSeconds ? 79 : 120)
            : (useSeconds ? 59 : 80);

        _hourHost.Width = columnWidth;
        _minuteHost.Width = columnWidth;
        _secondHost.Width = useSeconds ? columnWidth : 0;
        _periodHost.Width = use24HourClock ? 0 : (useSeconds ? columnWidth : 80);
    }

    public void SetSelection(int hour, int minute, int second, int period)
    {
        _hourColumn?.SetSelection(hour, false);
        _minuteColumn?.SetSelection(minute, false);
        _secondColumn?.SetSelection(second, false);
        _periodColumn?.SetSelection(period, false);
    }

    private static void WireScrollButton(RepeatButton? button, PickerColumn? column, int delta)
    {
        if (button is null || column is null)
            return;
        button.Click += (_, _) => column.Scroll(delta);
    }
}
