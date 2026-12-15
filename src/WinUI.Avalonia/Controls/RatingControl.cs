using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Animation.Easings;
using Avalonia.Threading;

namespace WinUI.Avalonia.Controls;

public class RatingControl : Control
{
    public static readonly StyledProperty<int> InitialSetValueProperty =
        AvaloniaProperty.Register<RatingControl, int>(nameof(InitialSetValue), 1);
    public static readonly StyledProperty<RatingItemInfo?> ItemInfoProperty =
        AvaloniaProperty.Register<RatingControl, RatingItemInfo?>(nameof(ItemInfo));

    public RatingControl()
    {
        SetCurrentValue(ItemInfoProperty, new RatingItemFontInfo { Glyph = "\uE735", UnsetGlyph = "\uE734" });
    }

    public int InitialSetValue
    {
        get => GetValue(InitialSetValueProperty);
        set => SetValue(InitialSetValueProperty, value);
    }

    public RatingItemInfo? ItemInfo
    {
        get => GetValue(ItemInfoProperty);
        set => SetValue(ItemInfoProperty, value);
    }

    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<RatingControl, double>(nameof(Value), -1, defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay, coerce: CoerceValue);
    public static readonly StyledProperty<int> MaxRatingProperty =
        AvaloniaProperty.Register<RatingControl, int>(nameof(MaxRating), 5, coerce: CoerceMaxRating);
    public static readonly StyledProperty<bool> IsReadOnlyProperty =
        AvaloniaProperty.Register<RatingControl, bool>(nameof(IsReadOnly));
    public static readonly StyledProperty<bool> IsClearEnabledProperty =
        AvaloniaProperty.Register<RatingControl, bool>(nameof(IsClearEnabled), true);
    public static readonly StyledProperty<string?> CaptionProperty =
        AvaloniaProperty.Register<RatingControl, string?>(nameof(Caption));
    public static readonly StyledProperty<string?> PlaceholderTextProperty =
        AvaloniaProperty.Register<RatingControl, string?>(nameof(PlaceholderText));
    public static readonly StyledProperty<double> PlaceholderValueProperty =
        AvaloniaProperty.Register<RatingControl, double>(nameof(PlaceholderValue), -1d, coerce: CoerceValue);
    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        AvaloniaProperty.Register<RatingControl, IBrush?>(nameof(Foreground));

    public static readonly StyledProperty<double> FontSizeProperty =
        AvaloniaProperty.Register<RatingControl, double>(nameof(FontSize), 16, validate: size => double.IsFinite(size) && size > 0);
    public static readonly StyledProperty<double> ItemSpacingProperty =
        AvaloniaProperty.Register<RatingControl, double>(nameof(ItemSpacing), 8, validate: size => double.IsFinite(size) && size >= 0);

    private int _hoveredIndex = -1;
    private double _displayValue;
    private double _animationFrom;
    private double _animationTo;
    private DateTime _animationStart;
    private double _animationDurationMs = 167;
    private DispatcherTimer? _animationTimer;
    private bool _isAttached;

    static RatingControl()
    {
        AffectsRender<RatingControl>(ItemInfoProperty, FlowDirectionProperty, IsEffectivelyEnabledProperty, ValueProperty, MaxRatingProperty, IsReadOnlyProperty, CaptionProperty,
            PlaceholderTextProperty, PlaceholderValueProperty, FontSizeProperty, ItemSpacingProperty, ForegroundProperty);
        AffectsMeasure<RatingControl>(CaptionProperty, MaxRatingProperty, FontSizeProperty, ItemSpacingProperty);
        FocusableProperty.OverrideDefaultValue<RatingControl>(true);
        IsTabStopProperty.OverrideDefaultValue<RatingControl>(true);
    }

    public double Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public int MaxRating
    {
        get => GetValue(MaxRatingProperty);
        set => SetValue(MaxRatingProperty, value);
    }

    public bool IsReadOnly
    {
        get => GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    public bool IsClearEnabled
    {
        get => GetValue(IsClearEnabledProperty);
        set => SetValue(IsClearEnabledProperty, value);
    }

    public string? Caption
    {
        get => GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    public string? PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public double PlaceholderValue
    {
        get => GetValue(PlaceholderValueProperty);
        set => SetValue(PlaceholderValueProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public double FontSize
    {
        get => GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public double ItemSpacing
    {
        get => GetValue(ItemSpacingProperty);
        set => SetValue(ItemSpacingProperty, value);
    }

    public event EventHandler<RoutedEventArgs>? ValueChanged;

    private static double CoerceValue(AvaloniaObject sender, double value)
    {
        var max = sender.GetValue(MaxRatingProperty);
        return double.IsFinite(value) && value >= 0 ? Math.Clamp(value, 1, max) : -1;
    }

    private static int CoerceMaxRating(AvaloniaObject sender, int value)
    {
        var result = Math.Max(1, value);
        var current = sender.GetValue(ValueProperty);
        if (current > result)
            sender.SetCurrentValue(ValueProperty, (double)result);
        var placeholder = sender.GetValue(PlaceholderValueProperty);
        if (placeholder > result)
            sender.SetCurrentValue(PlaceholderValueProperty, (double)result);
        return result;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _isAttached = true;
        if (ItemInfo != null) ItemInfo.PropertyChanged += ItemInfoChanged;
        _displayValue = RestingValue;
        InvalidateVisual();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _isAttached = false;
        if (ItemInfo != null) ItemInfo.PropertyChanged -= ItemInfoChanged;
        _pressed?.Capture(null);
        _hoveredIndex = -1;
        SetCurrentValue(CursorProperty, null);
        StopAnimation();
        base.OnDetachedFromVisualTree(e);
    }

    private void ItemInfoChanged(object? sender, AvaloniaPropertyChangedEventArgs e) => InvalidateVisual();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemInfoProperty && _isAttached)
        {
            if (change.OldValue is RatingItemInfo previous) previous.PropertyChanged -= ItemInfoChanged;
            if (ItemInfo != null) ItemInfo.PropertyChanged += ItemInfoChanged;
        }
        if (change.Property == IsReadOnlyProperty || change.Property == IsEffectivelyEnabledProperty ||
            change.Property == MaxRatingProperty)
        {
            _pressed?.Capture(null);
            Preview(-1);
        }
        if (change.Property == ValueProperty || change.Property == PlaceholderValueProperty)
        {
            var target = _hoveredIndex >= 0 ? _hoveredIndex + 1 : RestingValue;
            StartAnimation(target, TimeSpan.FromMilliseconds(167));
        }
    }

    private void StartAnimation(double target, TimeSpan duration)
    {
        if (!_isAttached)
        {
            _displayValue = target;
            InvalidateVisual();
            return;
        }

        var current = GetDisplayValue();
        if (Math.Abs(current - target) < 0.001)
        {
            StopAnimation();
            _displayValue = target;
            InvalidateVisual();
            return;
        }

        StopAnimation();
        _animationFrom = current;
        _animationTo = target;
        _animationStart = DateTime.UtcNow;
        _animationDurationMs = Math.Max(1, duration.TotalMilliseconds);
        _animationTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, OnAnimationTick);
        _animationTimer.Start();
        InvalidateVisual();
    }

    private double GetDisplayValue()
    {
        if (_animationTimer is null)
            return _displayValue;

        var progress = Math.Clamp((DateTime.UtcNow - _animationStart).TotalMilliseconds / _animationDurationMs, 0, 1);
        var eased = new SplineEasing { X1 = 0, Y1 = 0, X2 = 0, Y2 = 1 }.Ease(progress);
        var value = _animationFrom + (_animationTo - _animationFrom) * eased;
        if (progress >= 1)
        {
            _displayValue = _animationTo;
            StopAnimation();
            return _displayValue;
        }

        return value;
    }

    private void OnAnimationTick(object? sender, EventArgs e)
    {
        GetDisplayValue();
        InvalidateVisual();
    }

    private void StopAnimation()
    {
        if (_animationTimer is null)
            return;
        _animationTimer.Stop();
        _animationTimer.Tick -= OnAnimationTick;
        _animationTimer = null;
    }

    private double StripWidth => MaxRating * FontSize + (MaxRating - 1) * ItemSpacing;
    private bool IsPlaceholder => Value < 0 && PlaceholderValue > 0;
    private double RestingValue => Math.Max(0, Value >= 0 ? Value : PlaceholderValue);
    private static readonly Cursor HandCursor = new(StandardCursorType.Hand);
    private IPointer? _pressed;
    private double _startX;

    protected override bool BypassFlowDirectionPolicies => true;

    private FormattedText CaptionText(IBrush brush) => new(Caption ?? string.Empty, CultureInfo.CurrentUICulture,
        FlowDirection, new Typeface(CaptionFamily), 12, brush);

    protected override Size MeasureOverride(Size availableSize)
    {
        double caption = string.IsNullOrEmpty(Caption) ? 0 : CaptionText(Brushes.Black).Width + 12;
        return new Size(StripWidth + caption, Math.Max(FontSize + 16, 32));
    }

    private double InlineX(double x) => FlowDirection == FlowDirection.RightToLeft ? Bounds.Width - x : x;

    private int HitTest(double x)
    {
        if (x < 0 || x > StripWidth) return -1;
        return Math.Clamp((int)((x + ItemSpacing * .5) / (FontSize + ItemSpacing)), 0, MaxRating - 1);
    }

    private void Preview(int index)
    {
        if (_hoveredIndex == index) return;
        _hoveredIndex = index;
        SetCurrentValue(CursorProperty, index >= 0 ? HandCursor : null);
        StartAnimation(index >= 0 ? index + 1 : RestingValue, TimeSpan.FromMilliseconds(index >= 0 ? 83 : 167));
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!IsReadOnly) Preview(HitTest(InlineX(e.GetPosition(this).X)));
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        Preview(-1);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (IsReadOnly || _pressed != null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _startX = InlineX(e.GetPosition(this).X);
        int index = HitTest(_startX);
        if (index < 0) return;
        Focus();
        _pressed = e.Pointer;
        e.Pointer.Capture(this);
        Preview(index);
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _pressed = null;
        Preview(-1);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_pressed != e.Pointer) return;
        var point = e.GetPosition(this);
        double x = InlineX(point.X);
        int index = HitTest(x);
        _pressed = null;
        e.Pointer.Capture(null);
        if (IsReadOnly) return;
        if (point.Y >= 0 && point.Y <= Bounds.Height)
        {
            if (x < 0 && _startX - x > ItemSpacing && IsClearEnabled) Submit(-1);
            else if (index >= 0) Submit(IsClearEnabled && Value == index + 1 ? -1 : index + 1);
        }
        if (e.Pointer.Type == PointerType.Mouse && IsPointerOver) Preview(index);
        e.Handled = true;
    }

    private void Submit(double value)
    {
        double before = Value;
        SetCurrentValue(ValueProperty, value);
        if (Value != before) ValueChanged?.Invoke(this, new RoutedEventArgs { Source = this });
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (IsReadOnly || e.Handled) return;
        var first = IsClearEnabled ? -1 : 1;
        bool rtl = FlowDirection == FlowDirection.RightToLeft;
        double next = e.Key switch
        {
            Key.Right when rtl => Value <= 1 ? first : Math.Ceiling(Value) - 1,
            Key.Left when rtl => Math.Max(1, Math.Floor(Value) + 1),
            Key.Down or Key.Left => Value <= 1 ? first : Math.Ceiling(Value) - 1,
            Key.Up or Key.Right => Math.Max(1, Math.Floor(Value) + 1),
            Key.Home => first,
            Key.End => MaxRating,
            Key.Space or Key.Enter when Value < 0 => Math.Clamp(InitialSetValue, 1, MaxRating),
            Key.Delete when IsClearEnabled => -1,
            _ => double.NaN
        };
        if (!double.IsNaN(next))
        {
            Preview(-1);
            Submit(next);
            e.Handled = true;
        }
    }

    private static T? ContentFor<T>(T? selected, T? disabled, T? placeholder, T? hover, T? hoverPlaceholder,
        bool enabled, bool over, bool suggested) where T : class
    {
        if (!enabled) return disabled ?? selected;
        if (over && suggested) return hoverPlaceholder ?? hover ?? placeholder ?? selected;
        if (over) return hover ?? selected;
        return suggested ? placeholder ?? selected : selected;
    }

    public override void Render(DrawingContext context)
    {
        var inactive = FindBrush("TextFillColorSecondaryBrush", Brushes.Gray);
        bool enabled = IsEffectivelyEnabled;
        bool over = _hoveredIndex >= 0 && enabled && !IsReadOnly;
        var selectedBrush = !enabled ? FindBrush("TextFillColorDisabledBrush", Brushes.DarkGray)
            : over ? FindBrush("AccentFillColorDefaultBrush", Brushes.DodgerBlue)
            : Foreground ?? FindBrush("TextFillColorPrimaryBrush", Brushes.Black);
        var filled = GetDisplayValue();
        var font = ItemInfo as RatingItemFontInfo;
        var images = ItemInfo as RatingItemImageInfo;
        var typeface = new Typeface(FontIcon.DefaultIconFont);
        FormattedText Glyph(string value, IBrush brush) =>
            new(value, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, FontSize, brush);
        var empty = images == null ? Glyph(font?.UnsetGlyph ?? "\uE734", inactive) : null;
        var selected = images == null ? Glyph(ContentFor(font?.Glyph, font?.DisabledGlyph, font?.PlaceholderGlyph,
            font?.PointerOverGlyph, font?.PointerOverPlaceholderGlyph, enabled, over, IsPlaceholder) ?? "\uE735", selectedBrush) : null;
        var image = ContentFor(images?.Image, images?.DisabledImage, images?.PlaceholderImage,
            images?.PointerOverImage, images?.PointerOverPlaceholderImage, enabled, over, IsPlaceholder);
        bool rtl = FlowDirection == FlowDirection.RightToLeft;
        double top = (Bounds.Height - FontSize) * .5;
        double slot = FontSize + ItemSpacing;

        for (int i = 0; i < MaxRating; ++i)
        {
            double left = rtl ? Bounds.Width - FontSize - i * slot : i * slot;
            var bounds = new Rect(left, top, FontSize, FontSize);
            void Draw(FormattedText? glyph, IImage? bitmap)
            {
                if (bitmap is { Size.Width: > 0, Size.Height: > 0 })
                {
                    double scale = FontSize / Math.Max(bitmap.Size.Width, bitmap.Size.Height);
                    context.DrawImage(bitmap, bounds.CenterRect(new Rect(bitmap.Size * scale)));
                }
                else if (glyph != null)
                    context.DrawText(glyph, bounds.CenterRect(new Rect(0, 0, glyph.Width, glyph.Height)).Position);
            }

            double part = Math.Clamp(filled - i, 0, 1);
            if (part < 1) Draw(empty, images?.UnsetImage ?? images?.Image);
            if (part <= 0) continue;
            using (context.PushClip(new Rect(rtl ? bounds.Right - part * FontSize : left,
                top, part * FontSize, FontSize)))
                Draw(selected, image);
        }

        if (!string.IsNullOrEmpty(Caption))
        {
            var caption = CaptionText(inactive);
            var available = Bounds.Width - StripWidth - 12;
            if (available <= 0) return;
            caption.MaxTextWidth = available;
            caption.MaxLineCount = 1;
            caption.Trimming = TextTrimming.CharacterEllipsis;
            var x = rtl ? available - caption.Width : StripWidth + 12;
            context.DrawText(caption, new Point(x, (Bounds.Height - caption.Height) / 2));
        }
    }

    private static readonly FontFamily CaptionFamily = new("Segoe UI");

    private IBrush FindBrush(string key, IBrush fallback)
    {
        return this.TryFindResource(key, ActualThemeVariant, out var value) && value is IBrush brush ? brush : fallback;
    }
}
