using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using Avalonia.Input;
using Avalonia.Interactivity;
using System.Collections.Specialized;
using Avalonia.Styling;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public enum CommandBarDynamicOverflowAction { AddingToOverflow, RemovingFromOverflow }

public sealed class DynamicOverflowItemsChangingEventArgs(CommandBarDynamicOverflowAction action) : EventArgs
{
    public CommandBarDynamicOverflowAction Action { get; } = action;
}

public interface ICommandBarElement
{
    bool IsCompact { get; set; }
    bool IsInOverflow { get; }
    int DynamicOverflowOrder { get; set; }
}

public partial class CommandBar : AppBar
{
    public static readonly StyledProperty<ControlTheme?> CommandBarOverflowPresenterStyleProperty =
        AvaloniaProperty.Register<CommandBar, ControlTheme?>(nameof(CommandBarOverflowPresenterStyle));

    public ControlTheme? CommandBarOverflowPresenterStyle
    {
        get => GetValue(CommandBarOverflowPresenterStyleProperty);
        set => SetValue(CommandBarOverflowPresenterStyleProperty, value);
    }

    public CommandBarTemplateSettings CommandBarTemplateSettings { get; } = new();
    internal CommandBarOverflowPresenter? InlineMenu { get; init; }
    private bool Floating => this is CommandBarFlyoutCommandBar;
    private global::Avalonia.Controls.ScrollViewer? _menuScroll;
    private Border? _bar;

    public static readonly StyledProperty<CommandBarDefaultLabelPosition> DefaultLabelPositionProperty =
        AvaloniaProperty.Register<CommandBar, CommandBarDefaultLabelPosition>(nameof(DefaultLabelPosition));
    public static readonly StyledProperty<CommandBarOverflowButtonVisibility> OverflowButtonVisibilityProperty =
        AvaloniaProperty.Register<CommandBar, CommandBarOverflowButtonVisibility>(nameof(OverflowButtonVisibility));
    public static readonly StyledProperty<bool> IsDynamicOverflowEnabledProperty =
        AvaloniaProperty.Register<CommandBar, bool>(nameof(IsDynamicOverflowEnabled), true);
    public static readonly AttachedProperty<bool> IsInOverflowProperty =
        AvaloniaProperty.RegisterAttached<CommandBar, Control, bool>("IsInOverflow");
    public static readonly DirectProperty<CommandBar, AvaloniaList<Control>> PrimaryCommandsProperty =
        AvaloniaProperty.RegisterDirect<CommandBar, AvaloniaList<Control>>(nameof(PrimaryCommands), o => o.PrimaryCommands);
    public static readonly DirectProperty<CommandBar, AvaloniaList<Control>> SecondaryCommandsProperty =
        AvaloniaProperty.RegisterDirect<CommandBar, AvaloniaList<Control>>(nameof(SecondaryCommands), o => o.SecondaryCommands);
    public static readonly DirectProperty<CommandBar, bool> HasOverflowCommandsProperty =
        AvaloniaProperty.RegisterDirect<CommandBar, bool>(nameof(HasOverflowCommands), o => o.HasOverflowCommands);
    public static readonly DirectProperty<CommandBar, AvaloniaList<Control>> OverflowCommandsProperty =
        AvaloniaProperty.RegisterDirect<CommandBar, AvaloniaList<Control>>(nameof(OverflowCommands), o => o.OverflowCommands);
    public static readonly DirectProperty<CommandBar, AvaloniaList<Control>> ExpandedCommandsProperty =
        AvaloniaProperty.RegisterDirect<CommandBar, AvaloniaList<Control>>(nameof(ExpandedCommands), o => o.ExpandedCommands);

    private readonly Dictionary<Control, Border> _slots = new();
    private readonly List<Control> _moved = new();
    private bool _hasOverflowCommands;
    private CommandBarPrimaryPanel? _primary;
    private CommandBarOverflowPresenter? _presenter;
    private Button? _more;
    private Popup? _popup;
    private bool _updating, _refreshRequested;

    public CommandBar()
    {
        PrimaryCommands.CollectionChanged += CommandsChanged;
        SecondaryCommands.CollectionChanged += CommandsChanged;
        AddHandler(KeyDownEvent, OnBarKeyDown, RoutingStrategies.Tunnel);
    }

    public CommandBarDefaultLabelPosition DefaultLabelPosition
    {
        get => GetValue(DefaultLabelPositionProperty);
        set => SetValue(DefaultLabelPositionProperty, value);
    }

    public CommandBarOverflowButtonVisibility OverflowButtonVisibility
    {
        get => GetValue(OverflowButtonVisibilityProperty);
        set => SetValue(OverflowButtonVisibilityProperty, value);
    }

    public bool IsDynamicOverflowEnabled
    {
        get => GetValue(IsDynamicOverflowEnabledProperty);
        set => SetValue(IsDynamicOverflowEnabledProperty, value);
    }

    public AvaloniaList<Control> PrimaryCommands { get; } = new();
    public AvaloniaList<Control> SecondaryCommands { get; } = new();
    public AvaloniaList<Control> OverflowCommands { get; } = new();
    public AvaloniaList<Control> ExpandedCommands => OverflowCommands;
    public bool HasOverflowCommands => _hasOverflowCommands;
    public event EventHandler<DynamicOverflowItemsChangingEventArgs>? DynamicOverflowItemsChanging;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_popup is not null)
        {
            _popup.Closed -= OnPopupClosed;
            if (_popup.Child is Control child) child.SizeChanged -= OnMenuSizeChanged;
            _popup.IsOpen = false;
        }
        if (_presenter is not null)
        {
            _presenter.RemoveHandler(Button.ClickEvent, OnItemClick);
            _presenter.RemoveHandler(KeyDownEvent, OnMenuKey);
            _presenter.Children.Clear();
        }
        if (_primary is not null)
        {
            _primary.Owner = null;
            _primary.Children.Clear();
        }
        base.OnApplyTemplate(e);
        _primary = e.NameScope.Find<CommandBarPrimaryPanel>("PART_PrimaryItemsControl");
        _more = e.NameScope.Find<Button>("PART_OverflowButton");
        _bar = e.NameScope.Find<Border>("PART_Bar");
        _menuScroll = e.NameScope.Find<global::Avalonia.Controls.ScrollViewer>("PART_OverflowScroll");
        _popup = InlineMenu is null ? e.NameScope.Find<Popup>("PART_OverflowPopup") : null;
        _presenter = InlineMenu ?? e.NameScope.Find<CommandBarOverflowPresenter>("PART_OverflowItems");
        if (_primary is not null) _primary.Owner = this;
        if (_popup is not null)
        {
            _popup.PlacementTarget = (Control?)_bar ?? this;
            if (_popup.Child is Control child) child.SizeChanged += OnMenuSizeChanged;
            _popup.Closed += OnPopupClosed;
        }
        if (_presenter is not null)
        {
            _presenter.Theme = CommandBarOverflowPresenterStyle;
            _presenter.AddHandler(Button.ClickEvent, OnItemClick, RoutingStrategies.Bubble, true);
            _presenter.AddHandler(KeyDownEvent, OnMenuKey, RoutingStrategies.Tunnel);
        }
        RebuildSlots();
    }

    internal event EventHandler? OverflowCommandInvoked;
    internal double RecoverableWidth =>
        OverflowButtonVisibility == CommandBarOverflowButtonVisibility.Auto &&
        !NeedsExpandButton && SecondaryCommands.Count == 0 && _more is { IsVisible: true } && ClosedDisplayMode != AppBarClosedDisplayMode.Minimal
            ? _more.DesiredSize.Width : 0;

    private void OnItemClick(object? sender, RoutedEventArgs e)
    {
        if (e.Source is Button { Flyout: not null }) return;
        if (!Floating) SetCurrentValue(IsOpenProperty, false);
        if (!Floating) _more?.Focus(NavigationMethod.Tab);
        OverflowCommandInvoked?.Invoke(this, EventArgs.Empty);
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        if (!_updating && IsOpen) SetCurrentValue(IsOpenProperty, false);
    }

    protected override bool IsPopupSource(Visual source) =>
        _popup?.Child is { } child && (source == child || child.IsVisualAncestorOf(source));

    private void OnBarKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Source is Visual source && IsPopupSource(source)) return;
        if (e.Key is Key.Down or Key.Up && OverflowCommands.Count > 0 && (HasOverflowCommands || IsOpen))
        {
            SetCurrentValue(IsOpenProperty, true);
            Dispatcher.UIThread.Post(() =>
            {
                if (IsOpen) FocusRelative(OverflowCommands, e.Key == Key.Up ? Key.End : Key.Home);
            });
            e.Handled = true;
        }
        else if (e.Key is Key.Left or Key.Right or Key.Home or Key.End)
        {
            if (e.Source is Visual origin && _primary?.IsVisualAncestorOf(origin) != true && origin != _more) return;
            var commands = PrimaryCommands.Where(item => !_moved.Contains(item));
            if (_more is not null && HasOverflowCommands) commands = commands.Append(_more);
            var key = FlowDirection == FlowDirection.RightToLeft
                ? e.Key switch { Key.Left => Key.Right, Key.Right => Key.Left, _ => e.Key }
                : e.Key;
            e.Handled = FocusRelative(commands, key);
        }
    }

    private void OnMenuKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && !Floating)
        {
            SetCurrentValue(IsOpenProperty, false);
            _more?.Focus(NavigationMethod.Tab);
            e.Handled = true;
        }
        else if (e.Key is Key.Up or Key.Down or Key.Home or Key.End)
            e.Handled = FocusRelative(OverflowCommands, e.Key);
    }

    internal static bool FocusRelative(IEnumerable<Control> source, Key key)
    {
        var commands = source.Where(c => c.IsEffectivelyEnabled && c.IsVisible && c.Focusable).ToList();
        if (commands.Count == 0) return false;
        var index = commands.FindIndex(c => c.IsKeyboardFocusWithin);
        int next = key switch
        {
            Key.Home => 0,
            Key.End => commands.Count - 1,
            Key.Up or Key.Left => index <= 0 ? commands.Count - 1 : index - 1,
            _ => (index + 1) % commands.Count
        };
        return commands[next].Focus(NavigationMethod.Tab);
    }

    protected override void OnOpenChanged()
    {
        PresentCommands();
        InvalidateMeasure();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == CommandBarOverflowPresenterStyleProperty && _presenter is not null)
            _presenter.Theme = CommandBarOverflowPresenterStyle;
        if (change.Property == DefaultLabelPositionProperty || change.Property == OverflowButtonVisibilityProperty ||
            change.Property == ClosedDisplayModeProperty || change.Property == IsDynamicOverflowEnabledProperty)
        {
            PresentCommands();
            _primary?.InvalidateMeasure();
        }
    }

    private void CommandsChanged(object? sender, NotifyCollectionChangedEventArgs e) => RebuildSlots();

    private readonly HashSet<Control> _observed = new();
    private bool NeedsExpandButton => !Floating && DefaultLabelPosition == CommandBarDefaultLabelPosition.Bottom &&
        PrimaryCommands.Any(x => x is AppBarButton or AppBarToggleButton && x.IsVisible &&
            AppBarButton.GetLabelPosition(x) == CommandBarLabelPosition.Default);

    private static bool Labeled(Control control) => control switch
    {
        AppBarButton button => !string.IsNullOrEmpty(button.Label),
        AppBarToggleButton toggle => !string.IsNullOrEmpty(toggle.Label),
        _ => false
    };

    private void RebuildSlots()
    {
        var current = PrimaryCommands.Concat(SecondaryCommands).ToHashSet();
        foreach (var item in _observed.Except(current).ToArray())
        {
            _observed.Remove(item);
            item.PropertyChanged -= OnCommandChanged;
            AppBarButton.SetPresentation(item, CommandBarDefaultLabelPosition.Bottom, false, false, false, false);
            item.ClearValue(IsInOverflowProperty);
            CommandBarOverflowPresenter.ClearColumns(item);
        }
        foreach (var item in current)
            if (_observed.Add(item)) item.PropertyChanged += OnCommandChanged;

        foreach (var item in _slots.Keys.Except(PrimaryCommands).ToArray())
        {
            var slot = _slots[item];
            slot.Child = null;
            _primary?.Children.Remove(slot);
            _slots.Remove(item);
        }
        _moved.RemoveAll(item => !PrimaryCommands.Contains(item));
        for (int i = 0; i < PrimaryCommands.Count; i++)
        {
            var item = PrimaryCommands[i];
            if (!_slots.TryGetValue(item, out var slot))
                _slots.Add(item, slot = new Border());
            if (_primary is null) continue;
            var index = _primary.Children.IndexOf(slot);
            if (index < 0) _primary.Children.Insert(i, slot);
            else if (index != i) _primary.Children.Move(index, i);
        }
        _primary?.InvalidateMeasure();
        PresentCommands();
    }

    private void OnCommandChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (_updating) return;
        if (e.Property.Name is nameof(ICommandBarElement.DynamicOverflowOrder) or nameof(AppBarButton.Label) or
            nameof(AppBarButton.LabelPosition) or nameof(AppBarButton.Icon) or nameof(IsVisible))
        {
            PresentCommands();
            _primary?.InvalidateMeasure();
        }
    }

    internal void SetOverflowPrimaryCommands(IReadOnlyList<Control> moved)
    {
        if (moved.SequenceEqual(_moved)) return;
        if (_moved.Except(moved).Any())
            DynamicOverflowItemsChanging?.Invoke(this, new(CommandBarDynamicOverflowAction.RemovingFromOverflow));
        if (moved.Except(_moved).Any())
            DynamicOverflowItemsChanging?.Invoke(this, new(CommandBarDynamicOverflowAction.AddingToOverflow));
        _moved.Clear();
        _moved.AddRange(moved);
        PresentCommands();
    }

    private void PresentCommands()
    {
        if (_updating)
        {
            _refreshRequested = true;
            return;
        }
        _updating = true;
        try
        {
            var next = _moved.Concat(SecondaryCommands).ToArray();
            if (!OverflowCommands.SequenceEqual(next))
            {
                foreach (var old in OverflowCommands.Except(next))
                    _presenter?.Children.Remove(old);
                foreach (var old in OverflowCommands.Except(next))
                {
                    old.ClearValue(IsInOverflowProperty);
                    CommandBarOverflowPresenter.ClearColumns(old);
                }
                OverflowCommands.Clear();
                OverflowCommands.AddRange(next);
            }

            bool hasMore = OverflowButtonVisibility switch
            {
                CommandBarOverflowButtonVisibility.Visible => true,
                CommandBarOverflowButtonVisibility.Collapsed => false,
                _ => NeedsExpandButton || next.Any(x => x.IsVisible) || ClosedDisplayMode == AppBarClosedDisplayMode.Minimal
            };
            SetAndRaise(HasOverflowCommandsProperty, ref _hasOverflowCommands, hasMore);
            CommandBarTemplateSettings.SetMore(hasMore);
            bool showMenu = IsOpen && next.Any(x => x.IsVisible) && _presenter is not null;
            bool labels = Floating && PrimaryCommands.Any(x => x.IsVisible && Labeled(x));
            if (InlineMenu is not null) InlineMenu.IsVisible = showMenu;
            if (!showMenu) _presenter?.Children.Clear();
            if (next.Length == 0 && _popup?.IsOpen == true && !hasMore)
            {
                _popup.IsOpen = false;
                SetCurrentValue(IsOpenProperty, false);
            }

            // Move each command itself. A copy would lose its bindings, focus, custom content and automation peer.
            foreach (var (item, slot) in _slots)
            {
                var transferred = showMenu && _moved.Contains(item);
                slot.Child = transferred ? null : item;
                if (!transferred) AppBarButton.SetPresentation(item, DefaultLabelPosition, !IsOpen && !Floating,
                    false, Floating, labels);
            }
            foreach (var item in next)
            {
                item.SetCurrentValue(IsInOverflowProperty, true);
                if (showMenu || !_slots.ContainsKey(item))
                    AppBarButton.SetPresentation(item, DefaultLabelPosition, false, showMenu, false, false);
            }
            if (showMenu && !_presenter!.Children.SequenceEqual(next))
            {
                // Leave unchanged rows attached, including the row that owns keyboard focus.
                for (int i = 0; i < next.Length; i++)
                {
                    var index = _presenter.Children.IndexOf(next[i]);
                    if (index < 0) _presenter.Children.Insert(i, next[i]);
                    else if (index != i) _presenter.Children.Move(index, i);
                }
            }
            if (showMenu) _presenter!.UpdateColumns();
            if (_popup is not null)
            {
                if (showMenu) ConfigurePopup();
                _popup.IsOpen = showMenu;
            }
        }
        finally { _updating = false; }
        if (_refreshRequested)
        {
            _refreshRequested = false;
            PresentCommands();
        }
    }
}

internal sealed class CommandBarPrimaryPanel : Panel
{
    private readonly Dictionary<Control, Size> _measured = new();
    private readonly HashSet<Control> _hidden = new();
    private bool _pending;
    internal CommandBar? Owner { get; set; }

    public CommandBarPrimaryPanel() => ClipToBounds = true;

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Owner is not { } bar || bar.PrimaryCommands.Count != Children.Count) return default;
        foreach (var old in _measured.Keys.Except(bar.PrimaryCommands).ToArray()) _measured.Remove(old);
        double width = 0, height = 0;
        _hidden.Clear();
        for (int i = 0; i < Children.Count; i++)
        {
            var slot = (Border)Children[i];
            var item = bar.PrimaryCommands[i];
            slot.Measure(new Size(double.PositiveInfinity, availableSize.Height));
            if (slot.Child is not null) _measured[item] = slot.DesiredSize;
            var size = _measured.GetValueOrDefault(item);
            width += size.Width;
            height = Math.Max(height, size.Height);
        }

        if (bar.IsDynamicOverflowEnabled && width > availableSize.Width + bar.RecoverableWidth)
        {
            // Move positive priority groups together, then unprioritized commands from the trailing edge.
            var ordered = bar.PrimaryCommands.GroupBy(item => (item as ICommandBarElement)?.DynamicOverflowOrder ?? 0)
                .OrderBy(group => group.Key == 0 ? long.MaxValue : group.Key);
            foreach (var group in ordered)
            {
                if (width <= availableSize.Width) break;
                foreach (var item in group.Reverse())
                {
                    if (group.Key == 0 && width <= availableSize.Width) break;
                    _hidden.Add(item);
                    width -= _measured.GetValueOrDefault(item).Width;
                }
            }
        }

        // Reparent only after layout, so Avalonia never enumerates a changing visual tree.
        if (!_pending)
        {
            _pending = true;
            Dispatcher.UIThread.Post(() =>
            {
                _pending = false;
                if (Owner == bar) bar.SetOverflowPrimaryCommands(bar.PrimaryCommands.Where(_hidden.Contains).ToArray());
            }, DispatcherPriority.Loaded);
        }
        return new Size(Math.Min(width, availableSize.Width), height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Owner is not { } bar || Children.Count != bar.PrimaryCommands.Count) return finalSize;
        double x = bar is CommandBarFlyoutCommandBar ? 0 : Math.Max(0, finalSize.Width -
            Children.Where((_, i) => !_hidden.Contains(bar.PrimaryCommands[i])).Sum(slot => slot.DesiredSize.Width));
        for (var i = 0; i < Children.Count; i++)
        {
            var slot = Children[i];
            bool hidden = _hidden.Contains(bar.PrimaryCommands[i]);
            slot.IsEnabled = !hidden;
            slot.IsHitTestVisible = !hidden;
            var width = slot.DesiredSize.Width;
            slot.Arrange(new Rect(hidden ? -width : x, 0, width, finalSize.Height));
            if (!hidden) x += width;
        }
        return finalSize;
    }
}
