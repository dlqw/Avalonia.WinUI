using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using System;
using System.Collections.Generic;
using System.Linq;

namespace WinUI.Avalonia.Controls;

using AvaloniaScrollViewer = global::Avalonia.Controls.ScrollViewer;

public sealed class AnimatedIconFrame
{
    public IconSource? Source { get; set; }

    public TimeSpan Duration { get; set; } = TimeSpan.FromMilliseconds(167);
}

public sealed class AnimatedIconState
{
    public string? State { get; set; }

    public IList<AnimatedIconFrame>? Frames { get; set; }
}

/// <summary>
/// A WinUI style animated icon host. Frames are supplied as icon sources so the
/// control is independent from any specific icon font or image renderer.
/// </summary>
public class AnimatedIcon : IconElement
{
    public static readonly StyledProperty<bool> MirroredWhenRightToLeftProperty =
        AvaloniaProperty.Register<AnimatedIcon, bool>(nameof(MirroredWhenRightToLeft));

    public bool MirroredWhenRightToLeft
    {
        get => GetValue(MirroredWhenRightToLeftProperty);
        set => SetValue(MirroredWhenRightToLeftProperty, value);
    }

    public static readonly StyledProperty<IList<AnimatedIconFrame>?> FramesProperty =
        AvaloniaProperty.Register<AnimatedIcon, IList<AnimatedIconFrame>?>(nameof(Frames));

    public static readonly StyledProperty<IconSource?> FallbackIconSourceProperty =
        AvaloniaProperty.Register<AnimatedIcon, IconSource?>(nameof(FallbackIconSource));

    public static readonly StyledProperty<IList<AnimatedIconState>?> StatesProperty =
        AvaloniaProperty.Register<AnimatedIcon, IList<AnimatedIconState>?>(nameof(States));

    public static readonly AttachedProperty<string?> StateProperty =
        AvaloniaProperty.RegisterAttached<AnimatedIcon, Control, string?>("State");

    public static readonly StyledProperty<AnimatedVisualSource?> SourceProperty =
        AvaloniaProperty.Register<AnimatedIcon, AnimatedVisualSource?>(nameof(Source));

    public static readonly StyledProperty<bool> IsPlayingProperty =
        AvaloniaProperty.Register<AnimatedIcon, bool>(nameof(IsPlaying), true);

    public static readonly StyledProperty<bool> IsLoopingProperty =
        AvaloniaProperty.Register<AnimatedIcon, bool>(nameof(IsLooping));

    public static readonly StyledProperty<bool> SpinProperty =
        AvaloniaProperty.Register<AnimatedIcon, bool>(nameof(Spin));

    public static readonly StyledProperty<TimeSpan> SpinDurationProperty =
        AvaloniaProperty.Register<AnimatedIcon, TimeSpan>(nameof(SpinDuration), TimeSpan.FromSeconds(1));

    private readonly IconSourceElement _element = new();
    private readonly RotateTransform _rotation = new();
    private readonly ScaleTransform _mirror = new(1, 1);
    private DispatcherTimer? _timer;
    private DispatcherTimer? _spinTimer;
    private DateTime _lastSpin;
    private int _frameIndex;
    private bool _isAttached;
    private readonly List<Control> _stateAncestors = new();

    public AnimatedIcon()
    {
        Frames = new List<AnimatedIconFrame>();
        States = new List<AnimatedIconState>();
        _element.RenderTransformOrigin = RelativePoint.Center;
        _element.RenderTransform = new TransformGroup { Children = { _rotation, _mirror } };
        LogicalChildren.Add(_element);
        VisualChildren.Add(_element);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        _element.Measure(availableSize);
        return _element.DesiredSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        _element.Arrange(new Rect(finalSize));
        return finalSize;
    }

    public IList<AnimatedIconFrame>? Frames
    {
        get => GetValue(FramesProperty);
        set => SetValue(FramesProperty, value);
    }

    public IconSource? FallbackIconSource
    {
        get => GetValue(FallbackIconSourceProperty);
        set => SetValue(FallbackIconSourceProperty, value);
    }

    public IList<AnimatedIconState>? States
    {
        get => GetValue(StatesProperty);
        set => SetValue(StatesProperty, value);
    }

    public string? State
    {
        get => GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    public static string? GetState(Control element) => element.GetValue(StateProperty);

    public static void SetState(Control element, string? value) => element.SetValue(StateProperty, value);

    public AnimatedVisualSource? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public bool IsPlaying
    {
        get => GetValue(IsPlayingProperty);
        set => SetValue(IsPlayingProperty, value);
    }

    public bool IsLooping
    {
        get => GetValue(IsLoopingProperty);
        set => SetValue(IsLoopingProperty, value);
    }

    public bool Spin
    {
        get => GetValue(SpinProperty);
        set => SetValue(SpinProperty, value);
    }

    public TimeSpan SpinDuration
    {
        get => GetValue(SpinDurationProperty);
        set => SetValue(SpinDurationProperty, value);
    }

    public int FrameIndex => _frameIndex;

    public event EventHandler? Completed;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _isAttached = true;
        AttachStateAncestors();
        ApplyFrame();
        Restart();
        RestartSpin();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _isAttached = false;
        DetachStateAncestors();
        StopTimer();
        StopSpin();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == MirroredWhenRightToLeftProperty || change.Property == FlowDirectionProperty)
        {
            _mirror.ScaleX = MirroredWhenRightToLeft && FlowDirection == FlowDirection.RightToLeft ? -1 : 1;
        }
        else if (change.Property == SourceProperty || change.Property == FramesProperty || change.Property == FallbackIconSourceProperty ||
            change.Property == StatesProperty || change.Property == StateProperty)
        {
            _frameIndex = 0;
            if (change.Property == StateProperty && !IsPlaying)
                IsPlaying = true;
            ApplyFrame();
            Restart();
        }
        else if (change.Property == IsPlayingProperty)
        {
            if (IsPlaying)
            {
                Restart();
                RestartSpin();
            }
            else
            {
                StopTimer();
                StopSpin();
            }
        }
        else if (change.Property == IsLoopingProperty)
        {
            Restart();
        }
        else if (change.Property == SpinProperty || change.Property == SpinDurationProperty)
        {
            RestartSpin();
        }
    }

    public void Play()
    {
        IsPlaying = true;
        Restart();
    }

    public void Pause()
    {
        IsPlaying = false;
        StopTimer();
        StopSpin();
    }

    private IList<AnimatedIconFrame>? ActiveFrames
    {
        get
        {
            var stateName = State;
            if (string.IsNullOrEmpty(stateName))
            {
                foreach (var ancestor in _stateAncestors)
                {
                    if (GetState(ancestor) is { Length: > 0 } inherited)
                    {
                        stateName = inherited;
                        break;
                    }
                }
            }

            var states = Source?.States is { Count: > 0 } supplied ? supplied : States;
            if (stateName is { Length: > 0 } && states is { Count: > 0 })
            {
                foreach (var state in states)
                {
                    if (string.Equals(state.State, stateName, StringComparison.OrdinalIgnoreCase) &&
                        state.Frames is { Count: > 0 })
                        return state.Frames;
                }
            }
            return Source?.Frames is { Count: > 0 } frames ? frames : Frames;
        }
    }

    private void AttachStateAncestors()
    {
        foreach (var ancestor in this.GetVisualAncestors().OfType<Control>())
        {
            _stateAncestors.Add(ancestor);
            ancestor.PropertyChanged += OnAncestorStateChanged;
        }
    }

    private void DetachStateAncestors()
    {
        foreach (var ancestor in _stateAncestors)
            ancestor.PropertyChanged -= OnAncestorStateChanged;
        _stateAncestors.Clear();
    }

    private void OnAncestorStateChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != StateProperty)
            return;
        _frameIndex = 0;
        if (!IsPlaying)
            IsPlaying = true;
        ApplyFrame();
        Restart();
    }

    private void ApplyFrame()
    {
        var frames = ActiveFrames;
        _element.Source = frames is { Count: > 0 } && _frameIndex < frames.Count
            ? frames[_frameIndex].Source
            : FallbackIconSource ?? Source?.FallbackIconSource;
    }

    private void Restart()
    {
        StopTimer();
        if (!_isAttached || !IsPlaying || ActiveFrames is not { Count: > 0 } frames)
            return;

        if (_frameIndex >= frames.Count) _frameIndex = 0;
        ApplyFrame();
        var duration = frames[_frameIndex].Duration;
        if (duration <= TimeSpan.Zero)
            duration = TimeSpan.FromMilliseconds(167);

        _timer = new DispatcherTimer(duration, DispatcherPriority.Render, OnFrameElapsed);
        _timer.Start();
    }

    private void OnFrameElapsed(object? sender, EventArgs e)
    {
        StopTimer();
        if (!_isAttached || !IsPlaying || ActiveFrames is not { Count: > 0 } frames)
            return;

        if (_frameIndex + 1 >= frames.Count)
        {
            Completed?.Invoke(this, EventArgs.Empty);
            if (!IsLooping)
            {
                IsPlaying = false;
                return;
            }
            _frameIndex = 0;
        }
        else
        {
            _frameIndex++;
        }

        ApplyFrame();
        Restart();
    }

    private void StopTimer()
    {
        if (_timer is null)
            return;

        _timer.Stop();
        _timer.Tick -= OnFrameElapsed;
        _timer = null;
    }

    private void RestartSpin()
    {
        StopSpin();
        if (!_isAttached || !IsPlaying || !Spin || SpinDuration <= TimeSpan.Zero)
            return;

        _lastSpin = DateTime.UtcNow;
        _spinTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, OnSpinTick);
        _spinTimer.Start();
    }

    private void OnSpinTick(object? sender, EventArgs e)
    {
        var now = DateTime.UtcNow;
        var elapsed = Math.Max(0, (now - _lastSpin).TotalMilliseconds);
        _lastSpin = now;
        _rotation.Angle = (_rotation.Angle + 360 * elapsed / SpinDuration.TotalMilliseconds) % 360;
    }

    private void StopSpin()
    {
        if (_spinTimer is null)
            return;

        _spinTimer.Stop();
        _spinTimer.Tick -= OnSpinTick;
        _spinTimer = null;
    }
}

/// <summary>
/// Hosts an Acrylic material behind arbitrary content. Mica presets use a more
/// opaque tint because desktop wallpaper sampling is platform specific.
/// </summary>
public enum SystemBackdropKind
{
    Mica,
    MicaAlt,
    Acrylic,
    AcrylicThin,
    None
}

public class SystemBackdropElement : ContentControl
{
    public static readonly StyledProperty<SystemBackdropKind> KindProperty =
        AvaloniaProperty.Register<SystemBackdropElement, SystemBackdropKind>(nameof(Kind));

    public static readonly StyledProperty<Color> TintColorProperty =
        AvaloniaProperty.Register<SystemBackdropElement, Color>(nameof(TintColor), Colors.White);

    public static readonly StyledProperty<double> TintOpacityProperty =
        AvaloniaProperty.Register<SystemBackdropElement, double>(nameof(TintOpacity), 0.8);

    private ExperimentalAcrylicBorder? _acrylic;
    private Border? _tint;

    public SystemBackdropElement()
    {
        ActualThemeVariantChanged += (_, _) => UpdateMaterial();
    }

    public SystemBackdropKind Kind
    {
        get => GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public Color TintColor
    {
        get => GetValue(TintColorProperty);
        set => SetValue(TintColorProperty, value);
    }

    public double TintOpacity
    {
        get => GetValue(TintOpacityProperty);
        set => SetValue(TintOpacityProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _acrylic = e.NameScope.Find<ExperimentalAcrylicBorder>("PART_Acrylic");
        _tint = e.NameScope.Find<Border>("PART_Tint");
        UpdateMaterial();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == KindProperty || change.Property == TintColorProperty ||
            change.Property == TintOpacityProperty)
        {
            UpdateMaterial();
        }
    }

    private void UpdateMaterial()
    {
        if (_acrylic is null)
            return;

        if (Kind == SystemBackdropKind.None)
        {
            _acrylic.Material = new ExperimentalAcrylicMaterial
            {
                TintColor = Colors.Transparent,
                TintOpacity = 0,
                MaterialOpacity = 0,
                FallbackColor = Colors.Transparent,
            };
            if (_tint is not null)
                _tint.Background = new SolidColorBrush(Colors.Transparent);
            return;
        }

        var isDark = ActualThemeVariant == global::Avalonia.Styling.ThemeVariant.Dark;
        var fallback = isDark ? Color.FromRgb(32, 32, 32) : Color.FromRgb(249, 249, 249);
        var tint = TintColor.A == 0 || TintColor == Colors.White ? fallback : TintColor;
        if (isDark)
        {
            tint = Color.FromRgb(
                (byte)Math.Clamp(tint.R * 0.22 + 18, 0, 255),
                (byte)Math.Clamp(tint.G * 0.22 + 18, 0, 255),
                (byte)Math.Clamp(tint.B * 0.22 + 18, 0, 255));
        }
        var opacity = Kind is SystemBackdropKind.Mica or SystemBackdropKind.MicaAlt
            ? Math.Clamp(TintOpacity, 0.65, 0.98)
            : Math.Clamp(TintOpacity, 0.2, 0.95);

        _acrylic.Material = new ExperimentalAcrylicMaterial
        {
            BackgroundSource = AcrylicBackgroundSource.Digger,
            TintColor = tint,
            TintOpacity = opacity,
            MaterialOpacity = Kind is SystemBackdropKind.AcrylicThin ? 0.45 : 0.75,
            FallbackColor = fallback
        };

        if (_tint is not null)
        {
            var alpha = Kind is SystemBackdropKind.Mica or SystemBackdropKind.MicaAlt
                ? (isDark ? (byte)34 : (byte)88)
                : (isDark ? (byte)42 : (byte)64);
            _tint.Background = new SolidColorBrush(Color.FromArgb(alpha, tint.R, tint.G, tint.B));
        }
    }
}

/// <summary>
/// Translates its content against a AvaloniaScrollViewer offset to create the depth
/// relationship used by the WinUI ParallaxView.
/// </summary>
public enum ParallaxViewSourceOffsetKind
{
    Relative,
    Absolute
}

public class ParallaxView : ContentControl
{
    public static readonly StyledProperty<object?> ChildProperty =
        AvaloniaProperty.Register<ParallaxView, object?>(nameof(Child));

    public static readonly StyledProperty<object?> SourceProperty =
        AvaloniaProperty.Register<ParallaxView, object?>(nameof(Source));

    public static readonly StyledProperty<double> VerticalShiftProperty =
        AvaloniaProperty.Register<ParallaxView, double>(nameof(VerticalShift));

    public static readonly StyledProperty<double> HorizontalShiftProperty =
        AvaloniaProperty.Register<ParallaxView, double>(nameof(HorizontalShift));

    public static readonly StyledProperty<double> VerticalSourceStartOffsetProperty =
        AvaloniaProperty.Register<ParallaxView, double>(nameof(VerticalSourceStartOffset));

    public static readonly StyledProperty<double> VerticalSourceEndOffsetProperty =
        AvaloniaProperty.Register<ParallaxView, double>(nameof(VerticalSourceEndOffset));

    public static readonly StyledProperty<double> HorizontalSourceStartOffsetProperty =
        AvaloniaProperty.Register<ParallaxView, double>(nameof(HorizontalSourceStartOffset));

    public static readonly StyledProperty<double> HorizontalSourceEndOffsetProperty =
        AvaloniaProperty.Register<ParallaxView, double>(nameof(HorizontalSourceEndOffset));

    public static readonly StyledProperty<ParallaxViewSourceOffsetKind> VerticalSourceOffsetKindProperty =
        AvaloniaProperty.Register<ParallaxView, ParallaxViewSourceOffsetKind>(nameof(VerticalSourceOffsetKind), ParallaxViewSourceOffsetKind.Relative);

    public static readonly StyledProperty<ParallaxViewSourceOffsetKind> HorizontalSourceOffsetKindProperty =
        AvaloniaProperty.Register<ParallaxView, ParallaxViewSourceOffsetKind>(nameof(HorizontalSourceOffsetKind), ParallaxViewSourceOffsetKind.Relative);

    public static readonly StyledProperty<bool> IsVerticalShiftClampedProperty =
        AvaloniaProperty.Register<ParallaxView, bool>(nameof(IsVerticalShiftClamped), true);

    public static readonly StyledProperty<bool> IsHorizontalShiftClampedProperty =
        AvaloniaProperty.Register<ParallaxView, bool>(nameof(IsHorizontalShiftClamped), true);

    public static readonly StyledProperty<double> MaxVerticalShiftRatioProperty =
        AvaloniaProperty.Register<ParallaxView, double>(nameof(MaxVerticalShiftRatio), 1d);

    public static readonly StyledProperty<double> MaxHorizontalShiftRatioProperty =
        AvaloniaProperty.Register<ParallaxView, double>(nameof(MaxHorizontalShiftRatio), 1d);

    public static readonly StyledProperty<bool> IsHorizontallyScrollableProperty =
        AvaloniaProperty.Register<ParallaxView, bool>(nameof(IsHorizontallyScrollable));

    private AvaloniaScrollViewer? _source;
    private ContentPresenter? _presenter;
    private TranslateTransform? _transform;

    public object? Child
    {
        get => GetValue(ChildProperty);
        set => SetValue(ChildProperty, value);
    }

    public object? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public double VerticalShift
    {
        get => GetValue(VerticalShiftProperty);
        set => SetValue(VerticalShiftProperty, value);
    }

    public double HorizontalShift
    {
        get => GetValue(HorizontalShiftProperty);
        set => SetValue(HorizontalShiftProperty, value);
    }

    public double VerticalSourceStartOffset
    {
        get => GetValue(VerticalSourceStartOffsetProperty);
        set => SetValue(VerticalSourceStartOffsetProperty, value);
    }

    public double VerticalSourceEndOffset
    {
        get => GetValue(VerticalSourceEndOffsetProperty);
        set => SetValue(VerticalSourceEndOffsetProperty, value);
    }

    public double HorizontalSourceStartOffset
    {
        get => GetValue(HorizontalSourceStartOffsetProperty);
        set => SetValue(HorizontalSourceStartOffsetProperty, value);
    }

    public double HorizontalSourceEndOffset
    {
        get => GetValue(HorizontalSourceEndOffsetProperty);
        set => SetValue(HorizontalSourceEndOffsetProperty, value);
    }

    public ParallaxViewSourceOffsetKind VerticalSourceOffsetKind
    {
        get => GetValue(VerticalSourceOffsetKindProperty);
        set => SetValue(VerticalSourceOffsetKindProperty, value);
    }

    public ParallaxViewSourceOffsetKind HorizontalSourceOffsetKind
    {
        get => GetValue(HorizontalSourceOffsetKindProperty);
        set => SetValue(HorizontalSourceOffsetKindProperty, value);
    }

    public bool IsVerticalShiftClamped
    {
        get => GetValue(IsVerticalShiftClampedProperty);
        set => SetValue(IsVerticalShiftClampedProperty, value);
    }

    public bool IsHorizontalShiftClamped
    {
        get => GetValue(IsHorizontalShiftClampedProperty);
        set => SetValue(IsHorizontalShiftClampedProperty, value);
    }

    public double MaxVerticalShiftRatio
    {
        get => GetValue(MaxVerticalShiftRatioProperty);
        set => SetValue(MaxVerticalShiftRatioProperty, value);
    }

    public double MaxHorizontalShiftRatio
    {
        get => GetValue(MaxHorizontalShiftRatioProperty);
        set => SetValue(MaxHorizontalShiftRatioProperty, value);
    }

    public bool IsHorizontallyScrollable
    {
        get => GetValue(IsHorizontallyScrollableProperty);
        set => SetValue(IsHorizontallyScrollableProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _presenter = e.NameScope.Find<ContentPresenter>("PART_ContentPresenter");
        if (_presenter is not null)
        {
            _transform = new TranslateTransform();
            _presenter.RenderTransform = _transform;
            _presenter.HorizontalAlignment = HorizontalAlignment.Left;
            _presenter.VerticalAlignment = VerticalAlignment.Top;
            _presenter.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            _presenter.VerticalContentAlignment = VerticalAlignment.Stretch;
        }

        AttachSource();
        UpdateTransform();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (_presenter is not null)
        {
            var extraWidth = Math.Abs(HorizontalShift);
            var extraHeight = Math.Abs(VerticalShift);
            _presenter.Width = double.IsFinite(availableSize.Width) && extraWidth > 0
                ? availableSize.Width + extraWidth
                : double.NaN;
            _presenter.Height = double.IsFinite(availableSize.Height) && extraHeight > 0
                ? availableSize.Height + extraHeight
                : double.NaN;
        }

        var desired = base.MeasureOverride(availableSize);
        return new Size(
            double.IsFinite(availableSize.Width) ? availableSize.Width : desired.Width,
            double.IsFinite(availableSize.Height) ? availableSize.Height : desired.Height);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (Source is null)
            Source = this.FindAncestorOfType<AvaloniaScrollViewer>();
        AttachSource();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        DetachSource();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == VerticalShiftProperty || change.Property == HorizontalShiftProperty)
            InvalidateMeasure();
        if (change.Property == ChildProperty && change.NewValue is not null)
            SetCurrentValue(ContentProperty, change.NewValue);
        else if (change.Property == SourceProperty)
        {
            AttachSource();
            UpdateTransform();
        }
        else if (change.Property == VerticalShiftProperty ||
                 change.Property == HorizontalShiftProperty ||
                 change.Property == VerticalSourceStartOffsetProperty ||
                 change.Property == VerticalSourceEndOffsetProperty ||
                 change.Property == HorizontalSourceStartOffsetProperty ||
                 change.Property == HorizontalSourceEndOffsetProperty ||
                 change.Property == VerticalSourceOffsetKindProperty ||
                 change.Property == HorizontalSourceOffsetKindProperty ||
                 change.Property == IsVerticalShiftClampedProperty ||
                 change.Property == IsHorizontalShiftClampedProperty ||
                 change.Property == MaxVerticalShiftRatioProperty ||
                 change.Property == MaxHorizontalShiftRatioProperty ||
                 change.Property == IsHorizontallyScrollableProperty)
        {
            UpdateTransform();
        }
    }

    private void AttachSource()
    {
        DetachSource();
        _source = Source as AvaloniaScrollViewer ??
                  (Source as Control)?.GetVisualDescendants().OfType<AvaloniaScrollViewer>().FirstOrDefault();
        if (_source is not null)
        {
            _source.ScrollChanged += OnSourceScrollChanged;
            return;
        }
        if (Source is Control sourceControl)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (Source != sourceControl)
                    return;
                _source = sourceControl.GetVisualDescendants().OfType<AvaloniaScrollViewer>().FirstOrDefault();
                if (_source is not null)
                {
                    _source.ScrollChanged += OnSourceScrollChanged;
                    UpdateTransform();
                }
            }, DispatcherPriority.Loaded);
        }
    }

    private void DetachSource()
    {
        if (_source is not null)
            _source.ScrollChanged -= OnSourceScrollChanged;
        _source = null;
    }

    private void OnSourceScrollChanged(object? sender, ScrollChangedEventArgs e) => UpdateTransform();

    private void UpdateTransform()
    {
        if (_transform is null)
            return;

        if (_source is null)
        {
            _transform.X = 0;
            _transform.Y = 0;
            return;
        }

        var verticalRange = Math.Max(0, _source.Extent.Height - _source.Viewport.Height);
        var horizontalRange = Math.Max(0, _source.Extent.Width - _source.Viewport.Width);
        var verticalStart = VerticalSourceOffsetKind == ParallaxViewSourceOffsetKind.Relative
            ? VerticalSourceStartOffset
            : ResolveOffset(VerticalSourceOffsetKind, VerticalSourceStartOffset, verticalRange);
        var verticalEnd = VerticalSourceOffsetKind == ParallaxViewSourceOffsetKind.Relative
            ? Math.Max(0, verticalRange + VerticalSourceEndOffset)
            : ResolveOffset(VerticalSourceOffsetKind, VerticalSourceEndOffset, verticalRange, end: true);
        var horizontalStart = HorizontalSourceOffsetKind == ParallaxViewSourceOffsetKind.Relative
            ? HorizontalSourceStartOffset
            : ResolveOffset(HorizontalSourceOffsetKind, HorizontalSourceStartOffset, horizontalRange);
        var horizontalEnd = HorizontalSourceOffsetKind == ParallaxViewSourceOffsetKind.Relative
            ? Math.Max(0, horizontalRange + HorizontalSourceEndOffset)
            : ResolveOffset(HorizontalSourceOffsetKind, HorizontalSourceEndOffset, horizontalRange, end: true);

        _transform.Y = ComputeTranslation(_source.Offset.Y, verticalStart, verticalEnd, VerticalShift, MaxVerticalShiftRatio, IsVerticalShiftClamped);
        _transform.X = ComputeTranslation(_source.Offset.X, horizontalStart, horizontalEnd, HorizontalShift, MaxHorizontalShiftRatio, IsHorizontalShiftClamped);
    }

    private static double ResolveOffset(ParallaxViewSourceOffsetKind kind, double offset, double range, bool end = false)
    {
        if (kind == ParallaxViewSourceOffsetKind.Relative)
            return end ? Math.Max(0, range + offset) : offset;
        return end ? Math.Max(0, range - Math.Abs(offset)) : offset;
    }

    private static double ComputeTranslation(double position, double start, double end, double shift, double maxRatio, bool clamped)
    {
        if (shift == 0)
            return 0;
        var range = end - start;
        var ratio = Math.Max(0, maxRatio);
        if (clamped)
        {
            var endpoint = -Math.Min(ratio * Math.Max(0, range), Math.Abs(shift));
            if (shift > 0)
            {
                if (position <= start)
                    return 0;
                if (position < end)
                    return -Math.Min(ratio, shift / range) * (position - start);
                return endpoint;
            }
            if (position <= start)
                return endpoint;
            if (position < end)
                return Math.Min(ratio, -shift / range) * (position - end);
            return 0;
        }
        if (range == 0)
            return 0;
        return shift > 0
            ? -Math.Min(ratio, shift / range) * (position - start)
            : Math.Min(ratio, -shift / range) * (position - end);
    }
}
