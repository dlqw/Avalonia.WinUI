using System.ComponentModel;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyoutShowMode = WinUI.Avalonia.Controls.Primitives.FlyoutShowMode;

namespace WinUI.Avalonia.Controls;

public class CommandBarFlyout : Flyout
{
    public static readonly StyledProperty<bool> AlwaysExpandedProperty =
        AvaloniaProperty.Register<CommandBarFlyout, bool>(nameof(AlwaysExpanded));

    private readonly CommandBarFlyoutSurface _surface;
    private bool _closing;

    public CommandBarFlyout()
    {
        var menu = new CommandBarOverflowPresenter { MinWidth = 128 };
        CommandBar = new CommandBarFlyoutCommandBar { InlineMenu = menu };
        _surface = new CommandBarFlyoutSurface(CommandBar, menu);
        Content = _surface;
        ShouldConstrainToRootBounds = false;
        AreOpenCloseAnimationsEnabled = false;
        CommandBar[!CommandBarFlyoutCommandBar.SystemBackdropProperty] = this[!SystemBackdropProperty];
        CommandBar.OverflowCommandInvoked += (_, _) => Hide();
        CommandBar.Opened += (_, _) =>
        {
            if (IsOpen) SetCurrentValue(ShowModeProperty, FlyoutShowMode.Standard);
        };
        CommandBar.Closing += (_, _) =>
        {
            if (!_closing && IsOpen && AlwaysExpanded) CommandBar.IsOpen = true;
        };
        _surface.AddHandler(InputElement.KeyDownEvent, OnKey, RoutingStrategies.Tunnel);
    }

    public CommandBarFlyoutCommandBar CommandBar { get; }
    public AvaloniaList<Control> PrimaryCommands => CommandBar.PrimaryCommands;
    public AvaloniaList<Control> SecondaryCommands => CommandBar.SecondaryCommands;

    public bool AlwaysExpanded
    {
        get => GetValue(AlwaysExpandedProperty);
        set => SetValue(AlwaysExpandedProperty, value);
    }

    public override bool TryInvokeKeyboardAccelerator(KeyEventArgs args) =>
        KeyboardAcceleratorHost.TryInvoke(PrimaryCommands.Concat(SecondaryCommands), args, false);

    protected override Control CreatePresenter()
    {
        var presenter = (global::Avalonia.Controls.FlyoutPresenter)base.CreatePresenter();
        presenter.Padding = default;
        presenter.BorderThickness = new Thickness(1);
        presenter.MinWidth = 0;
        presenter.MinHeight = 0;
        presenter.MaxWidth = double.PositiveInfinity;
        presenter.MaxHeight = double.PositiveInfinity;
        presenter.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        presenter.VerticalContentAlignment = VerticalAlignment.Stretch;
        return presenter;
    }

    protected override void OnOpening(CancelEventArgs e)
    {
        base.OnOpening(e);
        if (e.Cancel) return;
        if (PrimaryCommands.Count + SecondaryCommands.Count == 0)
        {
            e.Cancel = true;
            return;
        }
        if (AlwaysExpanded || PrimaryCommands.Count == 0) SetCurrentValue(ShowModeProperty, FlyoutShowMode.Standard);
        UpdateMode();
        _surface.SetTarget(Target, EffectivePlacement, ShouldConstrainToRootBounds);
        CommandBar.IsOpen = AlwaysExpanded || ShowMode == FlyoutShowMode.Standard || PrimaryCommands.Count == 0;
    }

    protected override void OnOpened()
    {
        base.OnOpened();
        if (AllowFocusOnInteraction && ShowMode == FlyoutShowMode.Standard)
            Dispatcher.UIThread.Post(() =>
            {
                if (!IsOpen || _surface.IsKeyboardFocusWithin) return;
                CommandBarFlyoutCommandBar.FocusRelative(PrimaryCommands.Concat(CommandBar.OverflowCommands), Key.Home);
            }, DispatcherPriority.Loaded);
    }

    protected override void OnClosed()
    {
        _closing = true;
        try
        {
            CommandBar.IsOpen = false;
            base.OnClosed();
        }
        finally { _closing = false; }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != AlwaysExpandedProperty) return;
        UpdateMode();
        if (AlwaysExpanded && IsOpen) CommandBar.IsOpen = true;
    }

    private void UpdateMode()
    {
        CommandBar.OverflowButtonVisibility = AlwaysExpanded
            ? CommandBarOverflowButtonVisibility.Collapsed : CommandBarOverflowButtonVisibility.Auto;
    }

    private void OnKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            Hide();
        }
        else if (e.Key == Key.Tab && PrimaryCommands.Count > 0 && CommandBar.OverflowCommands.Count > 0)
        {
            if (CommandBar.IsKeyboardFocusWithin)
            {
                CommandBar.IsOpen = true;
                Dispatcher.UIThread.Post(() =>
                {
                    if (IsOpen) CommandBarFlyoutCommandBar.FocusRelative(CommandBar.OverflowCommands, Key.Home);
                });
                e.Handled = true;
            }
            else e.Handled = CommandBarFlyoutCommandBar.FocusRelative(PrimaryCommands, Key.Home);
        }
    }
}

public sealed class CommandBarFlyoutCommandBar : CommandBar
{
    public static readonly StyledProperty<SystemBackdrop?> SystemBackdropProperty =
        Primitives.FlyoutBase.SystemBackdropProperty.AddOwner<CommandBarFlyoutCommandBar>();

    public SystemBackdrop? SystemBackdrop
    {
        get => GetValue(SystemBackdropProperty);
        set => SetValue(SystemBackdropProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(CommandBar);
    public CommandBarFlyoutCommandBarTemplateSettings FlyoutTemplateSettings { get; } = new();

    public CommandBarFlyoutCommandBar()
    {
        Classes.Add("flyout");
        DefaultLabelPosition = CommandBarDefaultLabelPosition.Collapsed;
        MaxWidth = 440;
    }
}

/// <summary>Both rows share one popup and one light-dismiss boundary.</summary>
internal sealed class CommandBarFlyoutSurface : Panel
{
    private readonly CommandBarFlyoutCommandBar _bar;
    private readonly global::Avalonia.Controls.ScrollViewer _scroll;
    private readonly Border _divider = new() { Height = 1, IsHitTestVisible = false };
    private bool _above;
    private double _heightLimit = 480;

    public CommandBarFlyoutSurface(CommandBarFlyoutCommandBar bar, CommandBarOverflowPresenter menu)
    {
        _bar = bar;
        menu.Margin = new Thickness(4);
        _scroll = new global::Avalonia.Controls.ScrollViewer
        {
            Content = menu, MaxHeight = 480,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        Children.Add(_bar);
        _divider[!Border.BackgroundProperty] = this.GetResourceObservable("CardStrokeColorDefaultBrush")
            .ToBinding();
        Children.Add(_scroll);
        Children.Add(_divider);
        ClipToBounds = true;
        bar.PrimaryCommands.CollectionChanged += (_, _) => InvalidateMeasure();
        bar.SecondaryCommands.CollectionChanged += (_, _) => InvalidateMeasure();
        bar.PropertyChanged += (_, e) =>
        {
            if (e.Property == AppBar.IsOpenProperty) InvalidateMeasure();
        };
    }

    internal void SetTarget(Control? target, PlacementMode placement, bool constrain)
    {
        _above = placement is PlacementMode.Top or PlacementMode.TopEdgeAlignedLeft or PlacementMode.TopEdgeAlignedRight;
        _heightLimit = 480;
        if (constrain && target is not null && TopLevel.GetTopLevel(target) is { } root &&
            target.TranslatePoint(default, root) is { } origin)
        {
            var above = origin.Y;
            var below = root.ClientSize.Height - origin.Y - target.Bounds.Height;
            if ((_above ? above : below) < 60 + Math.Min(480, 8 + 32 * _bar.SecondaryCommands.Count))
                _above = above > below;
            _heightLimit = Math.Clamp((_above ? above : below) - 68, 40, 480);
        }
        InvalidateMeasure();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var maxWidth = Math.Min(availableSize.Width, _bar.MaxWidth);
        _bar.Measure(new Size(maxWidth, availableSize.Height));
        var primary = _bar.PrimaryCommands.Count > 0 ? _bar.DesiredSize : default;
        var showMenu = _bar.IsOpen && _bar.InlineMenu is { IsVisible: true };
        _divider.IsVisible = showMenu && primary.Height > 0;
        _scroll.IsVisible = showMenu;
        _scroll.MaxHeight = _heightLimit;
        _scroll.Measure(new Size(maxWidth, Math.Max(0, availableSize.Height - primary.Height)));
        var secondary = showMenu ? _scroll.DesiredSize : default;
        var settings = _bar.FlyoutTemplateSettings;
        settings.Update(primary, secondary, maxWidth, showMenu);
        return new Size(settings.CurrentWidth, primary.Height + secondary.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double height = _bar.PrimaryCommands.Count > 0 ? Math.Min(finalSize.Height, _bar.DesiredSize.Height) : 0;
        double menu = Math.Max(0, finalSize.Height - height);
        _bar.Arrange(new Rect(0, _above ? menu : 0, finalSize.Width, height));
        _scroll.Arrange(new Rect(0, _above ? 0 : height, finalSize.Width, menu));
        _divider.Arrange(new Rect(0, _above ? menu : height, finalSize.Width, 1));
        _bar.CommandBarTemplateSettings.Update(new Size(finalSize.Width, height),
            _scroll.IsVisible ? new Size(finalSize.Width, menu) : default, _heightLimit, true, 8);
        return finalSize;
    }
}
