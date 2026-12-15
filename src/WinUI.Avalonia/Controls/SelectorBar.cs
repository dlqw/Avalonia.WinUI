using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;

namespace WinUI.Avalonia.Controls;

public class SelectorBarSelectionChangedEventArgs : EventArgs
{
    public object? SelectedItem { get; init; }

    public IReadOnlyList<object?> AddedItems { get; init; } = Array.Empty<object?>();

    public IReadOnlyList<object?> RemovedItems { get; init; } = Array.Empty<object?>();
}

public class SelectorBar : ListBox
{
    public SelectorBar()
    {
        SelectionMode = SelectionMode.Single;
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Once);
        ItemsPanel = new FuncTemplate<Panel?>(() => new StackPanel { Orientation = Orientation.Horizontal });
        base.SelectionChanged += (_, args) => SelectionChanged?.Invoke(this,
            new SelectorBarSelectionChangedEventArgs
            {
                SelectedItem = SelectedItem,
                AddedItems = args.AddedItems.Cast<object?>().ToArray(),
                RemovedItems = args.RemovedItems.Cast<object?>().ToArray(),
            });
    }

    public new event EventHandler<SelectorBarSelectionChangedEventArgs>? SelectionChanged;

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
    {
        recycleKey = typeof(SelectorBarItem);
        return item is not SelectorBarItem;
    }

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey)
    {
        return new SelectorBarItem();
    }
}

public class SelectorBarItem : ListBoxItem
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<SelectorBarItem, string?>(nameof(Text));

    public static readonly StyledProperty<Symbol> IconProperty =
        AvaloniaProperty.Register<SelectorBarItem, Symbol>(nameof(Icon));

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public Symbol Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TextProperty)
            Content = change.GetNewValue<string?>();
    }
}
