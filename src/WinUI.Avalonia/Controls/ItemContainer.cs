using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Metadata;

namespace WinUI.Avalonia.Controls;

public enum ItemContainerUserSelectMode { Auto, UserCanSelect, UserCannotSelect }
public enum ItemContainerUserInvokeMode { Auto, UserCanInvoke, UserCannotInvoke }
public enum ItemContainerMultiSelectMode { Auto, Single, Extended, Multiple }
public enum ItemContainerInteractionTrigger { PointerPressed, PointerReleased, Tap, DoubleTap, EnterKey, SpaceKey, AutomationInvoke }

public sealed class ItemContainerInvokedEventArgs(object originalSource, ItemContainerInteractionTrigger interactionTrigger) : EventArgs
{
    public object OriginalSource { get; } = originalSource;
    public ItemContainerInteractionTrigger InteractionTrigger { get; } = interactionTrigger;
    public bool Handled { get; set; }
}

public class ItemContainer : ListViewItem
{
    public static readonly StyledProperty<ItemContainerUserSelectMode> CanUserSelectProperty =
        AvaloniaProperty.Register<ItemContainer, ItemContainerUserSelectMode>(nameof(CanUserSelect));
    public static readonly StyledProperty<ItemContainerUserInvokeMode> CanUserInvokeProperty =
        AvaloniaProperty.Register<ItemContainer, ItemContainerUserInvokeMode>(nameof(CanUserInvoke));
    public static readonly StyledProperty<ItemContainerMultiSelectMode> MultiSelectModeProperty =
        AvaloniaProperty.Register<ItemContainer, ItemContainerMultiSelectMode>(nameof(MultiSelectMode));
    public static readonly DirectProperty<ItemContainer, Control?> ChildProperty =
        AvaloniaProperty.RegisterDirect<ItemContainer, Control?>(nameof(Child), row => row.Child, (row, value) => row.Child = value);

    [Content]
    public Control? Child { get => Content as Control; set => Content = value; }
    public ItemContainerUserSelectMode CanUserSelect
    {
        get => GetValue(CanUserSelectProperty);
        set => SetValue(CanUserSelectProperty, value);
    }
    public ItemContainerUserInvokeMode CanUserInvoke
    {
        get => GetValue(CanUserInvokeProperty);
        set => SetValue(CanUserInvokeProperty, value);
    }
    public ItemContainerMultiSelectMode MultiSelectMode
    {
        get => GetValue(MultiSelectModeProperty);
        set => SetValue(MultiSelectModeProperty, value);
    }
    public event EventHandler<ItemContainerInvokedEventArgs>? ItemInvoked;
    private bool Standalone => ItemsControl.ItemsControlFromItemContainer(this) == null;
    private IPointer? _standalonePress;
    private int _clickCount;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ContentProperty)
            RaisePropertyChanged(ChildProperty, change.OldValue as Control, change.NewValue as Control);
        if (change.Property == MultiSelectModeProperty)
            PseudoClasses.Set(":multiple", MultiSelectMode == ItemContainerMultiSelectMode.Multiple);
    }

    internal bool Invoke(object source, int clickCount)
    {
        if (CanUserInvoke == ItemContainerUserInvokeMode.UserCannotInvoke) return false;
        var args = new ItemContainerInvokedEventArgs(source, clickCount switch
        {
            -1 => ItemContainerInteractionTrigger.SpaceKey,
            0 => ItemContainerInteractionTrigger.EnterKey,
            1 => ItemContainerInteractionTrigger.Tap,
            _ => ItemContainerInteractionTrigger.DoubleTap
        });
        ItemInvoked?.Invoke(this, args);
        return !args.Handled;
    }

    private void Toggle(object source, int clickCount)
    {
        if (CanUserSelect != ItemContainerUserSelectMode.UserCannotSelect)
            SetCurrentValue(IsSelectedProperty, !IsSelected);
        if (CanUserInvoke == ItemContainerUserInvokeMode.UserCanInvoke ||
            CanUserSelect == ItemContainerUserSelectMode.UserCannotSelect)
            Invoke(source, clickCount);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (Standalone && !e.Handled && e.GetCurrentPoint(this).Properties.PointerUpdateKind == PointerUpdateKind.LeftButtonPressed)
        {
            _standalonePress = e.Pointer;
            _clickCount = e.ClickCount;
        }
        base.OnPointerPressed(e);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        if (e.Pointer == _standalonePress) _standalonePress = null;
        base.OnPointerCaptureLost(e);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (e.Pointer == _standalonePress)
        {
            _standalonePress = null;
            if (!e.Handled && new Rect(Bounds.Size).ContainsExclusive(e.GetPosition(this)))
            {
                Toggle(e.Source ?? this, _clickCount);
                e.Handled = true;
            }
        }
        base.OnPointerReleased(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (Standalone && !e.Handled && e.Key is Key.Space or Key.Enter && e.Source == this)
        {
            Toggle(this, e.Key == Key.Space ? -1 : 0);
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }
}
