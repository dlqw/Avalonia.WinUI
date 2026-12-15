using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace WinUI.Avalonia.Controls;

public class KeyboardAcceleratorInvokedEventArgs : EventArgs
{
    public bool Handled { get; set; }
}

public class KeyboardAccelerator : AvaloniaObject
{
    public static readonly StyledProperty<Key> KeyProperty =
        AvaloniaProperty.Register<KeyboardAccelerator, Key>(nameof(Key));

    public static readonly StyledProperty<KeyModifiers> ModifiersProperty =
        AvaloniaProperty.Register<KeyboardAccelerator, KeyModifiers>(nameof(Modifiers));

    public static readonly StyledProperty<bool> IsEnabledProperty =
        AvaloniaProperty.Register<KeyboardAccelerator, bool>(nameof(IsEnabled), true);

    public Key Key
    {
        get => GetValue(KeyProperty);
        set => SetValue(KeyProperty, value);
    }

    public KeyModifiers Modifiers
    {
        get => GetValue(ModifiersProperty);
        set => SetValue(ModifiersProperty, value);
    }

    public bool IsEnabled
    {
        get => GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, value);
    }

    public event EventHandler<KeyboardAcceleratorInvokedEventArgs>? Invoked;

    public bool Matches(KeyEventArgs args) =>
        IsEnabled && args.Key == Key && args.KeyModifiers == Modifiers;

    internal bool RaiseInvoked()
    {
        var args = new KeyboardAcceleratorInvokedEventArgs();
        Invoked?.Invoke(this, args);
        return args.Handled;
    }

    public KeyGesture ToGesture() => new(Key, Modifiers);
}

internal static class KeyboardAcceleratorHost
{
    internal static bool TryInvoke(IEnumerable<Control> commands, KeyEventArgs e, bool checkAncestors)
    {
        if (e.Handled) return false;
        foreach (var item in commands)
        {
            if (!item.IsVisible || !item.IsEnabled) continue;
            if (checkAncestors && (!item.IsEffectivelyVisible || !item.IsEffectivelyEnabled)) continue;
            var keys = item switch
            {
                AppBarButton button => button.KeyboardAccelerators,
                AppBarToggleButton toggle => toggle.KeyboardAccelerators,
                _ => null
            };
            if (keys?.FirstOrDefault(key => key.Matches(e)) is not { } shortcut) continue;
            if (item is Button command && command.Command?.CanExecute(command.CommandParameter) == false) continue;
            e.Handled = true;
            if (shortcut.RaiseInvoked()) return true;
            if (item is AppBarButton b) b.InvokeAccelerator();
            else if (item is AppBarToggleButton t) t.InvokeAccelerator();
            return true;
        }
        return false;
    }

    public static void Attach(Control owner, AvaloniaList<KeyboardAccelerator> accelerators, Action invokeOwner)
    {
        TopLevel? topLevel = null;
        EventHandler<KeyEventArgs>? handler = null;

        void Detach()
        {
            if (topLevel is not null && handler is not null)
                topLevel.RemoveHandler(InputElement.KeyDownEvent, handler);
            topLevel = null;
            handler = null;
        }

        owner.AttachedToVisualTree += (_, _) =>
        {
            Detach();
            topLevel = TopLevel.GetTopLevel(owner);
            if (topLevel is null)
                return;
            handler = (_, args) =>
            {
                if (args.Handled || !owner.IsEffectivelyEnabled || !owner.IsEffectivelyVisible) return;
                foreach (var accelerator in accelerators)
                {
                    if (!accelerator.Matches(args))
                        continue;
                    var handled = accelerator.RaiseInvoked();
                    if (!handled)
                        invokeOwner();
                    args.Handled = true;
                    break;
                }
            };
            topLevel.AddHandler(InputElement.KeyDownEvent, handler, RoutingStrategies.Tunnel);
        };
        owner.DetachedFromVisualTree += (_, _) => Detach();
    }
}
