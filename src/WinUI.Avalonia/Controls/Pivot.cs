using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public partial class Pivot : ListBox
{
    private ContentPresenter? _presenter;
    private global::Avalonia.Controls.ScrollViewer? _headers;
    private Button? _previous;
    private Button? _next;
    private Border? _focus;
    private bool _keyboardFocus;
    private PivotItem? _current;
    private int _displayedIndex = -1;
    private int _request;
    private Point _dragStart;
    private IPointer? _tracking;

    public Pivot()
    {
        SelectionMode = SelectionMode.AlwaysSelected;
        ItemsPanel = new FuncTemplate<Panel?>(() => new PivotHeaderPanel());
        SelectionChanged += (_, args) =>
        {
            if (args.Source == this) QueuePage();
        };
        AddHandler(PointerPressedEvent, ObserveTouchStart, RoutingStrategies.Tunnel, true);
        AddHandler(PointerMovedEvent, ObserveTouchMove, RoutingStrategies.Tunnel, true);
        AddHandler(PointerReleasedEvent, ObserveTouchEnd, RoutingStrategies.Tunnel, true);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_previous != null) _previous.Click -= Previous;
        if (_next != null) _next.Click -= Next;
        if (_headers != null) _headers.ScrollChanged -= UpdateOverflow;
        if (_presenter != null)
        {
            CancelMotion();
            _presenter.Content = null;
        }
        base.OnApplyTemplate(e);
        _presenter = e.NameScope.Find<ContentPresenter>("PART_SelectedContent");
        _headers = e.NameScope.Find<global::Avalonia.Controls.ScrollViewer>("PART_ScrollViewer");
        _focus = e.NameScope.Find<Border>("PART_HeaderFocus");
        _previous = e.NameScope.Find<Button>("PART_Previous");
        _next = e.NameScope.Find<Button>("PART_Next");
        if (_previous != null) _previous.Click += Previous;
        if (_next != null) _next.Click += Next;
        if (_headers != null) _headers.ScrollChanged += UpdateOverflow;
        UpdateHeaders();
        QueuePage();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        QueuePage();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ++_request;
        _tracking = null;
        CancelMotion();
        UnloadCurrent();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsLockedProperty || change.Property == IsHeaderItemsCarouselEnabledProperty ||
            change.Property == HeaderTemplateProperty || change.Property == HeaderFocusVisualPlacementProperty)
        {
            if (IsLocked) _tracking = null;
            UpdateHeaders();
        }
    }

    private void UpdateHeaders()
    {
        if (_headers == null) return;
        UpdateFocus();
        foreach (var item in GetRealizedContainers().OfType<PivotItem>())
            item.UpdateHeader(this);
        UpdateArrows();
    }

    protected override void OnGotFocus(GotFocusEventArgs e)
    {
        base.OnGotFocus(e);
        _keyboardFocus = e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional;
        UpdateFocus();
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        _keyboardFocus = false;
        UpdateFocus();
    }

    private void UpdateFocus()
    {
        if (_focus != null)
            _focus.IsVisible = _keyboardFocus && _headers?.IsKeyboardFocusWithin == true &&
                HeaderFocusVisualPlacement == PivotHeaderFocusVisualPlacement.ItemHeaders;
    }

    private void UpdateOverflow(object? sender, ScrollChangedEventArgs e) => UpdateArrows();

    private void UpdateArrows()
    {
        if (_headers == null) return;
        // Subtract the two arrow slots when checking whether they are needed. This avoids
        // alternating between overflow and non-overflow on adjacent layout passes.
        double available = _headers.Viewport.Width + (_previous?.IsVisible == true ? 40 : 0);
        bool overflow = !IsLocked && available > 0 && _headers.Extent.Width > available + 0.5;
        if (_previous != null)
        {
            _previous.IsVisible = overflow;
            _previous.IsEnabled = IsHeaderItemsCarouselEnabled || SelectedIndex > 0;
        }
        if (_next != null)
        {
            _next.IsVisible = overflow;
            _next.IsEnabled = IsHeaderItemsCarouselEnabled || SelectedIndex < ItemCount - 1;
        }
    }

    private void QueuePage()
    {
        int request = ++_request;
        // Wait for the selection event to finish and its container to be prepared.
        Dispatcher.UIThread.Post(() =>
        {
            if (request == _request && this.IsAttachedToVisualTree() && _presenter != null)
                DisplayPage(request);
        }, DispatcherPriority.Loaded);
    }

    private void DisplayPage(int request)
    {
        var selected = SelectedItem as PivotItem ?? (SelectedIndex >= 0 ? ContainerFromIndex(SelectedIndex) as PivotItem : null);
        UpdateHeaders();
        if (selected == _current)
        {
            UpdateBody();
            return;
        }
        bool animate = _current != null;
        bool forward = SelectedIndex >= _displayedIndex;
        CancelMotion();
        UnloadCurrent();
        if (request != _request || selected == null) return;

        var args = new PivotItemEventArgs(selected);
        PivotItemLoading?.Invoke(this, args);
        if (request != _request) return;
        _current = selected;
        _displayedIndex = SelectedIndex;
        UpdateBody();
        selected.BringIntoView();
        PivotItemLoaded?.Invoke(this, args);
        if (animate && request == _request && _presenter != null)
            AnimatePage(_presenter, forward);
    }

    private void UnloadCurrent()
    {
        if (_current == null) return;
        var args = new PivotItemEventArgs(_current);
        PivotItemUnloading?.Invoke(this, args);
        _current = null;
        if (_presenter != null) _presenter.Content = null;
        PivotItemUnloaded?.Invoke(this, args);
    }

    private void UpdateBody()
    {
        if (_presenter == null || _current == null) return;
        _presenter.ContentTemplate = _current.ContentTemplate;
        _presenter.Content = _current.Content;
        _presenter.UpdateChild();
    }

    private void ItemChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (sender is not PivotItem item) return;
        if (change.Property == PivotItem.HeaderTemplateProperty || change.Property == ListBoxItem.IsSelectedProperty)
            item.UpdateHeader(this);
        if (_current == item && (change.Property == ContentControl.ContentProperty ||
            change.Property == ContentControl.ContentTemplateProperty)) UpdateBody();
    }

    protected override void ContainerForItemPreparedOverride(Control container, object? item, int index)
    {
        base.ContainerForItemPreparedOverride(container, item, index);
        if (container is not PivotItem pivot) return;
        if (item is not PivotItem) pivot.Header = item;
        pivot.UpdateHeader(this);
        pivot.PropertyChanged += ItemChanged;
        if (SelectedIndex == index) QueuePage();
    }

    protected override void ClearContainerForItemOverride(Control container)
    {
        if (container is PivotItem pivot)
        {
            pivot.PropertyChanged -= ItemChanged;
            if (_current == pivot) QueuePage();
        }
        base.ClearContainerForItemOverride(container);
    }

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
    {
        recycleKey = typeof(PivotItem);
        return item is not PivotItem;
    }

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new PivotItem();

    private void Previous(object? sender, RoutedEventArgs e) => MoveBy(-1, false);
    private void Next(object? sender, RoutedEventArgs e) => MoveBy(1, false);

    private void MoveBy(int delta, bool focus)
    {
        if (IsLocked || ItemCount < 2) return;
        int index = SelectedIndex;
        for (int n = 0; n < ItemCount; n++)
        {
            index += delta;
            if (index < 0 || index >= ItemCount)
            {
                if (!IsHeaderItemsCarouselEnabled) return;
                index = index < 0 ? ItemCount - 1 : 0;
            }
            if (ContainerFromIndex(index) is { IsEffectivelyEnabled: false } or { IsVisible: false }) continue;
            SetCurrentValue(SelectedIndexProperty, index);
            if (focus) ContainerFromIndex(index)?.Focus(NavigationMethod.Directional);
            return;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Handled) return;
        bool ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        bool header = _headers?.IsKeyboardFocusWithin == true || e.Source == this;
        if (ctrl && e.Key is Key.Tab or Key.PageDown or Key.PageUp)
        {
            MoveBy(e.Key == Key.PageUp || e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? -1 : 1, true);
            e.Handled = true;
        }
        else if (header && e.Key is Key.Left or Key.Right or Key.Home or Key.End)
        {
            if (!IsLocked && ItemCount != 0)
            {
                if (e.Key is Key.Home or Key.End)
                {
                    SetCurrentValue(SelectedIndexProperty, e.Key == Key.Home ? 0 : ItemCount - 1);
                    ContainerFromIndex(SelectedIndex)?.Focus(NavigationMethod.Directional);
                }
                else MoveBy(e.Key == Key.Right ? 1 : -1, true);
            }
            e.Handled = true;
        }
        else if (header && !IsLocked && e.Key is Key.Enter or Key.Space)
            base.OnKeyDown(e);
    }

    private void ObserveTouchStart(object? sender, PointerPressedEventArgs e)
    {
        if (IsLocked || e.Pointer.Type != PointerType.Touch || _tracking != null) return;
        _dragStart = e.GetPosition(this);
        _tracking = e.Pointer;
    }

    private void ObserveTouchMove(object? sender, PointerEventArgs e)
    {
        if (_tracking != e.Pointer) return;
        var delta = e.GetPosition(this) - _dragStart;
        if (Math.Abs(delta.Y) > 16 && Math.Abs(delta.Y) > Math.Abs(delta.X))
        {
            _tracking = null;
            return;
        }
        if (Math.Abs(delta.X) < 48) return;
        _tracking = null;
        e.Pointer.Capture(this);
        MoveBy(delta.X < 0 ? 1 : -1, false);
        e.Handled = true;
    }

    private void ObserveTouchEnd(object? sender, PointerReleasedEventArgs e)
    {
        if (_tracking == e.Pointer) _tracking = null;
        if (e.Pointer.Type == PointerType.Touch && e.Pointer.Captured == this)
            e.Pointer.Capture(null);
    }
}
