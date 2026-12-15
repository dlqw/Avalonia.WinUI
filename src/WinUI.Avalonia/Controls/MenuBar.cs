using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace WinUI.Avalonia.Controls;

public class MenuBar : Menu
{
    private TopLevel? _root;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _root = TopLevel.GetTopLevel(this);
        _root?.AddHandler(KeyDownEvent, OnKey, RoutingStrategies.Tunnel);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _root?.RemoveHandler(KeyDownEvent, OnKey);
        _root = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnKey(object? sender, KeyEventArgs e)
    {
        if (!e.Handled && IsEffectivelyEnabled && IsEffectivelyVisible)
            MenuFlyout.TryInvoke(Items, e, () => { if (IsOpen) Close(); });
    }
}

public class MenuBarItem : MenuItem
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<MenuBarItem, string?>(nameof(Title));

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TitleProperty)
            Header = Title;
    }
}
