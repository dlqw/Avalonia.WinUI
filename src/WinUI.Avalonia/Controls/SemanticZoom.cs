using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public sealed class SemanticZoomLocation
{
    public object? Item { get; set; }
    public Rect Bounds { get; set; }
}

public interface ISemanticZoomInformation
{
    SemanticZoom? SemanticZoomOwner { get; set; }
    bool IsActiveView { get; set; }
    bool IsZoomedInView { get; set; }
    void InitializeViewChange();
    void CompleteViewChange();
    void MakeVisible(SemanticZoomLocation item);
    void StartViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination);
    void StartViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination);
    void CompleteViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination);
    void CompleteViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination);
}

public sealed class SemanticZoomViewChangedEventArgs(bool sourceZoomedIn, SemanticZoomLocation source, SemanticZoomLocation destination) : EventArgs
{
    public bool IsSourceZoomedInView { get; } = sourceZoomedIn;
    public SemanticZoomLocation SourceItem { get; } = source;
    public SemanticZoomLocation DestinationItem { get; } = destination;
}

public class SemanticZoom : TemplatedControl
{
    public static readonly StyledProperty<object?> ZoomedInViewProperty =
        AvaloniaProperty.Register<SemanticZoom, object?>(nameof(ZoomedInView));

    public static readonly StyledProperty<object?> ZoomedOutViewProperty =
        AvaloniaProperty.Register<SemanticZoom, object?>(nameof(ZoomedOutView));

    public static readonly StyledProperty<IDataTemplate?> ZoomedInViewTemplateProperty =
        AvaloniaProperty.Register<SemanticZoom, IDataTemplate?>(nameof(ZoomedInViewTemplate));

    public static readonly StyledProperty<IDataTemplate?> ZoomedOutViewTemplateProperty =
        AvaloniaProperty.Register<SemanticZoom, IDataTemplate?>(nameof(ZoomedOutViewTemplate));

    public static readonly StyledProperty<bool> IsZoomedInViewActiveProperty =
        AvaloniaProperty.Register<SemanticZoom, bool>(nameof(IsZoomedInViewActive), true);

    public static readonly StyledProperty<bool> CanChangeViewsProperty =
        AvaloniaProperty.Register<SemanticZoom, bool>(nameof(CanChangeViews), true);

    public static readonly StyledProperty<bool> IsZoomOutButtonEnabledProperty =
        AvaloniaProperty.Register<SemanticZoom, bool>(nameof(IsZoomOutButtonEnabled), true);

    private ContentPresenter? _zoomedIn;
    private ContentPresenter? _zoomedOut;
    private Button? _toggleButton;
    private SemanticZoomLocation? _destination;

    public object? ZoomedInView
    {
        get => GetValue(ZoomedInViewProperty);
        set => SetValue(ZoomedInViewProperty, value);
    }

    public object? ZoomedOutView
    {
        get => GetValue(ZoomedOutViewProperty);
        set => SetValue(ZoomedOutViewProperty, value);
    }

    public IDataTemplate? ZoomedInViewTemplate
    {
        get => GetValue(ZoomedInViewTemplateProperty);
        set => SetValue(ZoomedInViewTemplateProperty, value);
    }

    public IDataTemplate? ZoomedOutViewTemplate
    {
        get => GetValue(ZoomedOutViewTemplateProperty);
        set => SetValue(ZoomedOutViewTemplateProperty, value);
    }

    public bool IsZoomedInViewActive
    {
        get => GetValue(IsZoomedInViewActiveProperty);
        set => SetValue(IsZoomedInViewActiveProperty, value);
    }

    public bool CanChangeViews
    {
        get => GetValue(CanChangeViewsProperty);
        set => SetValue(CanChangeViewsProperty, value);
    }

    public bool IsZoomOutButtonEnabled
    {
        get => GetValue(IsZoomOutButtonEnabledProperty);
        set => SetValue(IsZoomOutButtonEnabledProperty, value);
    }

    public event EventHandler<SemanticZoomViewChangedEventArgs>? ViewChangeStarted;
    public event EventHandler<SemanticZoomViewChangedEventArgs>? ViewChangeCompleted;

    public SemanticZoom()
    {
        Focusable = true;
        GestureRecognizers.Add(new PinchGestureRecognizer());
        AddHandler(Gestures.PinchEvent, OnPinch);
        AddHandler(KeyDownEvent, OnKeyDown);
        AddHandler(PointerWheelChangedEvent, OnPointerWheelChanged);
    }

    public void StartBringIntoView() => ControlExtensions.BringIntoView(this);

    private void OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Control) || Math.Abs(e.Delta.Y) < 0.01)
            return;
        ChangeView(e.Delta.Y > 0);
        e.Handled = true;
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Control))
            return;
        if (e.Key is Key.Add or Key.OemPlus)
        {
            ChangeView(true);
            e.Handled = true;
        }
        else if (e.Key is Key.Subtract or Key.OemMinus)
        {
            ChangeView(false);
            e.Handled = true;
        }
    }

    private void OnPinch(object? sender, PinchEventArgs e)
    {
        if (!CanChangeViews)
            return;
        if (e.Scale <= 0.8 && IsZoomedInViewActive)
        {
            ChangeView(false);
            e.Handled = true;
        }
        else if (e.Scale >= 1.25 && !IsZoomedInViewActive)
        {
            ChangeView(true);
            e.Handled = true;
        }
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_toggleButton is not null)
            _toggleButton.Click -= OnToggleClick;
        base.OnApplyTemplate(e);
        _zoomedIn = e.NameScope.Find<ContentPresenter>("PART_ZoomedInView");
        _zoomedOut = e.NameScope.Find<ContentPresenter>("PART_ZoomedOutView");
        _toggleButton = e.NameScope.Find<Button>("PART_ToggleButton");
        if (_toggleButton is not null)
            _toggleButton.Click += OnToggleClick;
        UpdateViews();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ZoomedInViewProperty || change.Property == ZoomedOutViewProperty ||
            change.Property == ZoomedInViewTemplateProperty || change.Property == ZoomedOutViewTemplateProperty)
        {
            if (change.OldValue is ISemanticZoomInformation previous && previous.SemanticZoomOwner == this)
                previous.SemanticZoomOwner = null;
            if (change.NewValue is ISemanticZoomInformation view)
            {
                view.SemanticZoomOwner = this;
                view.IsZoomedInView = change.Property == ZoomedInViewProperty;
                view.IsActiveView = view.IsZoomedInView == IsZoomedInViewActive;
            }
            UpdateViews();
        }
        else if (change.Property == IsZoomedInViewActiveProperty)
        {
            var entering = IsZoomedInViewActive;
            var from = (entering ? ZoomedOutView : ZoomedInView) as ISemanticZoomInformation;
            var to = (entering ? ZoomedInView : ZoomedOutView) as ISemanticZoomInformation;
            var source = new SemanticZoomLocation();
            var destination = _destination ?? new SemanticZoomLocation();
            _destination = null;
            var args = new SemanticZoomViewChangedEventArgs(!entering, source, destination);
            from?.InitializeViewChange();
            to?.InitializeViewChange();
            try
            {
                from?.StartViewChangeFrom(source, destination);
                ViewChangeStarted?.Invoke(this, args);
                to?.StartViewChangeTo(source, destination);
                UpdateViews();
                from?.CompleteViewChangeFrom(source, destination);
                to?.CompleteViewChangeTo(source, destination);
            }
            finally
            {
                from?.CompleteViewChange();
                to?.CompleteViewChange();
            }
            ViewChangeCompleted?.Invoke(this, args);
        }
        else if (change.Property == CanChangeViewsProperty || change.Property == IsZoomOutButtonEnabledProperty)
        {
            UpdateToggleVisibility();
        }
    }

    private void OnToggleClick(object? sender, RoutedEventArgs e) => ToggleActiveView();

    public void ToggleActiveView() => ChangeView(!IsZoomedInViewActive);

    public void ChangeView(bool zoomedIn, SemanticZoomLocation? destination = null)
    {
        if (!CanChangeViews) return;
        if (IsZoomedInViewActive == zoomedIn)
        {
            if (destination is not null)
                ((zoomedIn ? ZoomedInView : ZoomedOutView) as ISemanticZoomInformation)?.MakeVisible(destination);
            return;
        }
        _destination = destination;
        SetCurrentValue(IsZoomedInViewActiveProperty, zoomedIn);
    }

    private void UpdateViews()
    {
        if (_zoomedIn is null || _zoomedOut is null)
            return;
        _zoomedIn.Content = ZoomedInView;
        _zoomedIn.ContentTemplate = ZoomedInViewTemplate;
        _zoomedOut.Content = ZoomedOutView;
        _zoomedOut.ContentTemplate = ZoomedOutViewTemplate;
        _zoomedIn.IsVisible = ZoomedInView is not null;
        _zoomedOut.IsVisible = ZoomedOutView is not null;
        _zoomedIn.Opacity = IsZoomedInViewActive ? 1 : 0;
        _zoomedIn.IsHitTestVisible = IsZoomedInViewActive;
        _zoomedIn.IsEnabled = IsZoomedInViewActive;
        _zoomedIn.RenderTransform = new ScaleTransform(
            IsZoomedInViewActive ? 1 : 1.04,
            IsZoomedInViewActive ? 1 : 1.04);
        _zoomedOut.Opacity = IsZoomedInViewActive ? 0 : 1;
        _zoomedOut.IsHitTestVisible = !IsZoomedInViewActive;
        _zoomedOut.IsEnabled = !IsZoomedInViewActive;
        _zoomedOut.RenderTransform = new ScaleTransform(
            IsZoomedInViewActive ? 0.96 : 1,
            IsZoomedInViewActive ? 0.96 : 1);
        UpdateToggleVisibility();
    }

    private void UpdateToggleVisibility()
    {
        if (_toggleButton is null)
            return;
        _toggleButton.IsVisible = CanChangeViews && IsZoomOutButtonEnabled &&
                                  ZoomedOutView is not null && IsZoomedInViewActive;
    }
}
