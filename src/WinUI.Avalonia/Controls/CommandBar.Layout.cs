using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public partial class CommandBar
{
    private TopLevel? _shortcutRoot;
    private double _contentHeight;
    private bool _expandUp;

    protected override Size MeasureOverride(Size availableSize)
    {
        var desired = base.MeasureOverride(availableSize);
        _contentHeight = desired.Height;
        if (Floating) return desired;
        // An expanded app bar overlays adjacent content without reflowing the page.
        var height = ClosedDisplayMode switch
        {
            AppBarClosedDisplayMode.Hidden => 0,
            AppBarClosedDisplayMode.Minimal => 24,
            _ => 48
        };
        return desired.WithHeight(Math.Min(height, desired.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Floating)
        {
            TemplateSettings.Update(finalSize, false);
            return base.ArrangeOverride(finalSize);
        }
        var fullHeight = Math.Max(_contentHeight, finalSize.Height);
        if (TopLevel.GetTopLevel(this) is { } root && this.TranslatePoint(default, root) is { } origin)
        {
            var below = root.ClientSize.Height - origin.Y;
            _expandUp = below < fullHeight + (_popup?.Child?.DesiredSize.Height ?? 0) && origin.Y > below;
        }
        TemplateSettings.Update(new Size(finalSize.Width, fullHeight), _expandUp);
        if (_bar is null || !IsOpen) return base.ArrangeOverride(finalSize);
        _bar.Arrange(new Rect(0, _expandUp ? finalSize.Height - fullHeight : 0, finalSize.Width, fullHeight));
        ConfigurePopup();
        RefreshMetrics();
        return finalSize;
    }

    private void ConfigurePopup()
    {
        if (_popup is null) return;
        _popup.Placement = _expandUp ? PlacementMode.TopEdgeAlignedRight : PlacementMode.BottomEdgeAlignedRight;
        if (_menuScroll is not null && TopLevel.GetTopLevel(this) is { } root)
            _menuScroll.MaxHeight = Math.Max(32, Math.Min(640, root.ClientSize.Height - _contentHeight - 16));
    }

    private void OnMenuSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        RefreshMetrics();
        InvalidateArrange();
    }

    private void RefreshMetrics()
    {
        if (!IsOpen || _bar is null) return;
        // The WinUI overflow animation includes eight pixels of shadow bleed on each vertical edge.
        var panel = _popup?.Child?.Bounds.Size ?? default;
        var bounds = panel.Height > 0 ? panel.WithHeight(panel.Height + 16) : default;
        CommandBarTemplateSettings.Update(_bar.Bounds.Size, bounds,
            _menuScroll?.MaxHeight ?? 640, FlowDirection == FlowDirection.RightToLeft, 16);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _shortcutRoot = TopLevel.GetTopLevel(this);
        _shortcutRoot?.AddHandler(KeyDownEvent, OnAccelerator, RoutingStrategies.Tunnel);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _shortcutRoot?.RemoveHandler(KeyDownEvent, OnAccelerator);
        _shortcutRoot = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnAccelerator(object? sender, KeyEventArgs e)
    {
        // Overflow commands can be detached or inside disabled measurement slots.
        if (e.Handled || !IsEffectivelyEnabled || !IsEffectivelyVisible) return;
        KeyboardAcceleratorHost.TryInvoke(OverflowCommands, e, false);
    }
}
