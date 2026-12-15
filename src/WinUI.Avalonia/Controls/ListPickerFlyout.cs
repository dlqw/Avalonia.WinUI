using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public enum ListPickerFlyoutSelectionMode { Single, Multiple }

public sealed class ItemsPickedEventArgs(IReadOnlyList<object> addedItems, IReadOnlyList<object> removedItems) : EventArgs
{
    public IReadOnlyList<object> AddedItems { get; } = addedItems;
    public IReadOnlyList<object> RemovedItems { get; } = removedItems;
}

public class ListPickerFlyout : PickerFlyoutBase
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        ItemsControl.ItemsSourceProperty.AddOwner<ListPickerFlyout>();
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        ItemsControl.ItemTemplateProperty.AddOwner<ListPickerFlyout>();
    public static readonly StyledProperty<string?> DisplayMemberPathProperty =
        AvaloniaProperty.Register<ListPickerFlyout, string?>(nameof(DisplayMemberPath));
    public static readonly StyledProperty<string?> SelectedValuePathProperty =
        AvaloniaProperty.Register<ListPickerFlyout, string?>(nameof(SelectedValuePath));
    public static readonly StyledProperty<ListPickerFlyoutSelectionMode> SelectionModeProperty =
        AvaloniaProperty.Register<ListPickerFlyout, ListPickerFlyoutSelectionMode>(nameof(SelectionMode));
    public static readonly StyledProperty<int> SelectedIndexProperty =
        AvaloniaProperty.Register<ListPickerFlyout, int>(nameof(SelectedIndex), -1, defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<ListPickerFlyout, object?>(nameof(SelectedItem), defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<object?> SelectedValueProperty =
        AvaloniaProperty.Register<ListPickerFlyout, object?>(nameof(SelectedValue), defaultBindingMode: BindingMode.TwoWay);

    public IEnumerable? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public IDataTemplate? ItemTemplate { get => GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    public string? DisplayMemberPath { get => GetValue(DisplayMemberPathProperty); set => SetValue(DisplayMemberPathProperty, value); }
    public string? SelectedValuePath { get => GetValue(SelectedValuePathProperty); set => SetValue(SelectedValuePathProperty, value); }
    public ListPickerFlyoutSelectionMode SelectionMode { get => GetValue(SelectionModeProperty); set => SetValue(SelectionModeProperty, value); }
    public int SelectedIndex { get => GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }
    public object? SelectedItem { get => GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    public object? SelectedValue { get => GetValue(SelectedValueProperty); set => SetValue(SelectedValueProperty, value); }
    public IList SelectedItems => _selection.SelectedItems!;
    public event EventHandler<ItemsPickedEventArgs>? ItemsPicked;

    // Use Avalonia's selection and binding implementation for both committed and pending values.
    private readonly ListBox _selection = new();
    private ListBox? _editor;
    private bool _syncing;

    public ListPickerFlyout()
    {
        _selection.PropertyChanged += (_, e) =>
        {
            if (e.Property == SelectingItemsControl.SelectedIndexProperty ||
                e.Property == SelectingItemsControl.SelectedItemProperty ||
                e.Property == SelectingItemsControl.SelectedValueProperty)
                Publish();
        };
    }

    private void Publish()
    {
        if (_syncing) return;
        _syncing = true;
        try
        {
            SetCurrentValue(SelectedIndexProperty, _selection.SelectedIndex);
            SetCurrentValue(SelectedItemProperty, _selection.SelectedItem);
            SetCurrentValue(SelectedValueProperty, _selection.SelectedValue);
        }
        finally { _syncing = false; }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (_syncing) return;
        _syncing = true;
        try
        {
            if (change.Property == ItemsSourceProperty)
            {
                _selection.ItemsSource = ItemsSource;
                if (_editor != null) _editor.ItemsSource = ItemsSource;
                if (SelectedValue != null) _selection.SelectedValue = SelectedValue;
                else if (SelectedItem != null) _selection.SelectedItem = SelectedItem;
                else if (SelectedIndex >= 0) _selection.SelectedIndex = SelectedIndex;
            }
            else if (change.Property == SelectionModeProperty)
            {
                _selection.SelectionMode = SelectionMode == ListPickerFlyoutSelectionMode.Multiple
                    ? global::Avalonia.Controls.SelectionMode.Multiple | global::Avalonia.Controls.SelectionMode.Toggle
                    : global::Avalonia.Controls.SelectionMode.Single;
                if (_editor != null) _editor.SelectionMode = _selection.SelectionMode;
            }
            else if (change.Property == SelectedValuePathProperty)
                _selection.SelectedValueBinding = string.IsNullOrEmpty(SelectedValuePath) ? null : new Binding(SelectedValuePath);
            else if (change.Property == SelectedIndexProperty) _selection.SelectedIndex = SelectedIndex;
            else if (change.Property == SelectedItemProperty) _selection.SelectedItem = SelectedItem;
            else if (change.Property == SelectedValueProperty) _selection.SelectedValue = SelectedValue;
            else return;
        }
        finally { _syncing = false; }
        if (ItemsSource != null) Publish();
    }

    public async Task<IReadOnlyList<object>?> ShowAtAsync(Control target) =>
        (IReadOnlyList<object>?)await ShowPickerAsync(target);

    protected override Control CreateEditor()
    {
        var list = _editor = new ListBox
        {
            ItemsSource = ItemsSource, ItemTemplate = ItemTemplate, SelectionMode = _selection.SelectionMode,
            MaxHeight = 320, MinHeight = 40, BorderThickness = default, Padding = default
        };
        if (ItemTemplate == null && !string.IsNullOrEmpty(DisplayMemberPath))
            list.DisplayMemberBinding = new Binding(DisplayMemberPath);
        CopySelection(_selection, list);
        list.KeyDown += (_, args) =>
        {
            if (args.Key != Key.Enter) return;
            args.Handled = true;
            Confirm();
        };
        list.AddHandler(InputElement.PointerReleasedEvent, (_, args) =>
        {
            if (SelectionMode == ListPickerFlyoutSelectionMode.Single &&
                args.InitialPressMouseButton == MouseButton.Left &&
                args.Source is Visual source && source.FindAncestorOfType<ListBoxItem>(true) is { IsSelected: true })
                Confirm();
        }, handledEventsToo: true);
        return AddActions(new ListPickerFlyoutPresenter(), list, SelectionMode == ListPickerFlyoutSelectionMode.Multiple);
    }

    private static void CopySelection(ListBox from, ListBox to)
    {
        var model = to.Selection;
        model.BeginBatchUpdate();
        try
        {
            model.Clear();
            foreach (var index in from.Selection.SelectedIndexes) model.Select(index);
        }
        finally { model.EndBatchUpdate(); }
    }

    protected override object Commit()
    {
        var previous = SelectedItems.Cast<object>().ToArray();
        CopySelection(_editor!, _selection);
        Publish();
        var result = SelectedItems.Cast<object>().ToArray();
        ItemsPicked?.Invoke(this, new ItemsPickedEventArgs(result.Except(previous).ToArray(), previous.Except(result).ToArray()));
        return result;
    }

    protected override void OnClosed()
    {
        try { base.OnClosed(); }
        finally { _editor = null; }
    }
}
