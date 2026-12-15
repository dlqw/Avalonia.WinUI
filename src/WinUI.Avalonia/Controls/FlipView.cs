using Avalonia.Layout;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace WinUI.Avalonia.Controls;

public class FlipViewItem : ContentControl
{
    protected override Type StyleKeyOverride => typeof(ContentControl);
    public FlipViewItem()
    {
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Stretch;
    }
}

public partial class FlipView : ItemsControl
{
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<FlipView, Orientation>(nameof(Orientation), Orientation.Horizontal);
    public Orientation Orientation { get => GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }

    static FlipView() => FocusableProperty.OverrideDefaultValue<FlipView>(true);

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey)
        => new FlipViewItem();

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
        => NeedsContainer<FlipViewItem>(item, out recycleKey);

    public static readonly StyledProperty<int> SelectedIndexProperty =
        AvaloniaProperty.Register<FlipView, int>(nameof(SelectedIndex), -1, coerce: CoerceSelectedIndex);

    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<FlipView, object?>(nameof(SelectedItem),
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> UseTouchAnimationsForAllNavigationProperty =
        AvaloniaProperty.Register<FlipView, bool>(nameof(UseTouchAnimationsForAllNavigation), true);

    public bool UseTouchAnimationsForAllNavigation
    {
        get => GetValue(UseTouchAnimationsForAllNavigationProperty);
        set => SetValue(UseTouchAnimationsForAllNavigationProperty, value);
    }

    public static readonly StyledProperty<bool> IsLoopingProperty =
        AvaloniaProperty.Register<FlipView, bool>(nameof(IsLooping));

    public static readonly StyledProperty<bool> IsSwipeEnabledProperty =
        AvaloniaProperty.Register<FlipView, bool>(nameof(IsSwipeEnabled), true);

    public static readonly StyledProperty<bool> ShowNavigationButtonsProperty =
        AvaloniaProperty.Register<FlipView, bool>(nameof(ShowNavigationButtons), true);

    private Button? _previousButton;
    private Button? _nextButton;
    private Point _dragStart;
    private IPointer? _dragPointer;
    private bool _syncingSelection;

    public FlipView()
    {
        ItemsPanel = new FuncTemplate<Panel?>(() => new Grid());
        Items.CollectionChanged += OnItemsChanged;
        ContainerPrepared += (_, args) => args.Container.IsVisible = args.Index == SelectedIndex;
        ContainerIndexChanged += (_, args) => args.Container.IsVisible = args.NewIndex == SelectedIndex;
    }

    public int SelectedIndex
    {
        get => GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public bool IsLooping
    {
        get => GetValue(IsLoopingProperty);
        set => SetValue(IsLoopingProperty, value);
    }

    public bool IsSwipeEnabled
    {
        get => GetValue(IsSwipeEnabledProperty);
        set => SetValue(IsSwipeEnabledProperty, value);
    }

    public bool ShowNavigationButtons
    {
        get => GetValue(ShowNavigationButtonsProperty);
        set => SetValue(ShowNavigationButtonsProperty, value);
    }

    public event EventHandler<RoutedEventArgs>? SelectionChanged;

    private static int CoerceSelectedIndex(AvaloniaObject sender, int value)
    {
        var flip = (FlipView)sender;
        if (flip.Items.Count == 0)
            return -1;
        return Math.Clamp(value, -1, flip.Items.Count - 1);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_previousButton is not null)
            _previousButton.Click -= OnPreviousClick;
        if (_nextButton is not null)
            _nextButton.Click -= OnNextClick;
        base.OnApplyTemplate(e);
        _previousButton = e.NameScope.Find<Button>("PART_PreviousButton");
        _nextButton = e.NameScope.Find<Button>("PART_NextButton");
        if (_previousButton is not null)
            _previousButton.Click += OnPreviousClick;
        if (_nextButton is not null)
            _nextButton.Click += OnNextClick;
        UpdateButtonVisibility();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedIndexProperty)
        {
            if (_syncingSelection)
                return;
            _syncingSelection = true;
            SetCurrentValue(SelectedItemProperty, SelectedIndex >= 0 && SelectedIndex < Items.Count ? Items[SelectedIndex] : null);
            _syncingSelection = false;
            ShowSelection();
            UpdateButtonVisibility();
            SelectionChanged?.Invoke(this, new RoutedEventArgs());
        }
        else if (change.Property == SelectedItemProperty)
        {
            if (_syncingSelection)
                return;
            var index = SelectedItem is null ? -1 : Items.IndexOf(SelectedItem);
            _syncingSelection = true;
            if (index < 0) SetCurrentValue(SelectedItemProperty, null);
            SetCurrentValue(SelectedIndexProperty, index);
            _syncingSelection = false;
            ShowSelection();
            UpdateButtonVisibility();
            SelectionChanged?.Invoke(this, new RoutedEventArgs());
        }
        else if (change.Property == ShowNavigationButtonsProperty || change.Property == IsLoopingProperty ||
                 change.Property == OrientationProperty || change.Property == IsPointerOverProperty ||
                 change.Property == IsKeyboardFocusWithinProperty || change.Property == UseTouchAnimationsForAllNavigationProperty)
        {
            if (change.Property == OrientationProperty || change.Property == UseTouchAnimationsForAllNavigationProperty)
                StopMotion();
            UpdateButtonVisibility();
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (_dragPointer is not null || !IsSwipeEnabled || e.Pointer.Type != PointerType.Touch)
            return;
        _dragStart = e.GetPosition(this);
        _dragPointer = e.Pointer;
        e.Pointer.Capture(this);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (e.Pointer != _dragPointer) return;
        var delta = e.GetPosition(this) - _dragStart;
        var vertical = Orientation == Orientation.Vertical;
        var main = vertical ? delta.Y : delta.X;
        var cross = vertical ? delta.X : delta.Y;
        if (Math.Abs(main) <= 48 || Math.Abs(main) < Math.Abs(cross)) return;
        _touchNavigation = true;
        try
        {
            if (main < 0) GoNext();
            else GoPrevious();
        }
        finally { _touchNavigation = false; }
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Pointer == _dragPointer) e.Pointer.Capture(null);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        if (e.Pointer == _dragPointer) _dragPointer = null;
        base.OnPointerCaptureLost(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == (Orientation == Orientation.Vertical ? Key.Down : Key.Right))
        {
            GoNext();
            e.Handled = true;
        }
        else if (e.Key == (Orientation == Orientation.Vertical ? Key.Up : Key.Left))
        {
            GoPrevious();
            e.Handled = true;
        }
        else if (e.Key == Key.Home)
        {
            SelectIndex(0);
            e.Handled = true;
        }
        else if (e.Key == Key.End)
        {
            SelectIndex(Items.Count - 1);
            e.Handled = true;
        }
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        StopMotion();
        _shownIndex = -1;
        if (Items.Count == 0)
        {
            SetCurrentValue(SelectedIndexProperty, -1);
            SetCurrentValue(SelectedItemProperty, null);
        }
        else
        {
            var previous = SelectedItem is null ? -1 : Items.IndexOf(SelectedItem);
            var index = previous >= 0 ? previous : Math.Clamp(SelectedIndex, 0, Items.Count - 1);
            if (SelectedIndex != index) SelectIndex(index);
            else SetCurrentValue(SelectedItemProperty, Items[index]);
        }
        _shownIndex = SelectedIndex;
        UpdateContainerVisibility();
        UpdateButtonVisibility();
    }

    private void UpdateContainerVisibility()
    {
        for (var i = 0; i < ItemCount; i++)
        {
            if (ContainerFromIndex(i) is Control container)
                container.IsVisible = i == SelectedIndex;
        }
    }

    private void OnPreviousClick(object? sender, RoutedEventArgs e) => GoPrevious();
    private void OnNextClick(object? sender, RoutedEventArgs e) => GoNext();

    private void GoPrevious() => SelectIndex(SelectedIndex <= 0 ? (IsLooping ? Items.Count - 1 : 0) : SelectedIndex - 1);
    private void GoNext() => SelectIndex(SelectedIndex >= Items.Count - 1 ? (IsLooping ? 0 : Items.Count - 1) : SelectedIndex + 1);

    private void SelectIndex(int index)
    {
        if (Items.Count == 0)
            return;
        SetCurrentValue(SelectedIndexProperty, Math.Clamp(index, 0, Items.Count - 1));
    }

    private void UpdateButtonVisibility()
    {
        void Place(Button? button, bool previous)
        {
            if (button is null) return;
            var vertical = Orientation == Orientation.Vertical;
            button.IsVisible = ShowNavigationButtons && Items.Count > 1 &&
                (IsLooping || (previous ? SelectedIndex > 0 : SelectedIndex < Items.Count - 1));
            button.HorizontalAlignment = vertical ? HorizontalAlignment.Center :
                previous ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            button.VerticalAlignment = !vertical ? VerticalAlignment.Center :
                previous ? VerticalAlignment.Top : VerticalAlignment.Bottom;
            bool show = IsPointerOver || IsKeyboardFocusWithin;
            button.Opacity = show ? 1 : 0;
            button.IsHitTestVisible = show;
            button.Margin = new Thickness(12);
            if (button.Content is SymbolIcon icon)
                icon.Symbol = vertical ? previous ? Symbol.ChevronUp : Symbol.ChevronDown :
                    previous ? Symbol.ChevronLeft : Symbol.ChevronRight;
        }
        Place(_previousButton, true);
        Place(_nextButton, false);
    }
}
