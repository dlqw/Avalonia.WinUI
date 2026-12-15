using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using System;

namespace WinUI.Avalonia.Controls;

public class RadioButtonsSelectionChangedEventArgs : EventArgs
{
    public RadioButtonsSelectionChangedEventArgs(object? removedItem, object? addedItem)
    {
        RemovedItem = removedItem;
        AddedItem = addedItem;
    }

    public object? RemovedItem { get; }

    public object? AddedItem { get; }
}

public class RadioButtons : ItemsControl
{
    public static readonly StyledProperty<int> SelectedIndexProperty =
        AvaloniaProperty.Register<RadioButtons, int>(nameof(SelectedIndex), -1, defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<RadioButtons, object?>(nameof(SelectedItem), defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<RadioButtons, object?>(nameof(Header));

    public static readonly StyledProperty<int> MaxColumnsProperty =
        AvaloniaProperty.Register<RadioButtons, int>(nameof(MaxColumns), 1);

    public static readonly StyledProperty<string?> DisplayMemberPathProperty =
        AvaloniaProperty.Register<RadioButtons, string?>(nameof(DisplayMemberPath));

    private readonly string _groupName = $"RadioButtons_{Guid.NewGuid():N}";
    private bool _updatingSelection;

    public RadioButtons()
    {
        UpdateItemsPanel();
        Items.CollectionChanged += (_, _) =>
        {
            if (_updatingSelection) return;
            if (SelectedItem is not null)
                SetSelection(Items.IndexOf(SelectedItem), SelectedItem);
            else if (SelectedIndex >= 0 && SelectedIndex < ItemCount)
                SetSelection(SelectedIndex, null);
        };
        AddHandler(KeyDownEvent, OnNavigationKeyDown, RoutingStrategies.Tunnel);
    }

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public int MaxColumns
    {
        get => Math.Max(1, GetValue(MaxColumnsProperty));
        set => SetValue(MaxColumnsProperty, Math.Max(1, value));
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

    public string? DisplayMemberPath
    {
        get => GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    public event EventHandler<RadioButtonsSelectionChangedEventArgs>? SelectionChanged;

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
    {
        recycleKey = typeof(RadioButton);
        return item is not RadioButton;
    }

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey)
        => new RadioButton();

    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        if (container is not RadioButton radio)
            return;

        if (item is not RadioButton)
        {
            radio.Content = DisplayValue(item);
            radio.ContentTemplate = ItemTemplate;
        }
        radio.GroupName = _groupName;
        if (MaxColumns > 1)
            radio.Margin = new Thickness(0, 0, 8, 8);

        radio.IsCheckedChanged -= OnRadioChecked;
        radio.IsCheckedChanged += OnRadioChecked;
        _updatingSelection = true;
        radio.IsChecked = index == SelectedIndex;
        _updatingSelection = false;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (_updatingSelection)
            return;

        if (change.Property == MaxColumnsProperty)
        {
            UpdateItemsPanel();
            for (var i = 0; i < ItemCount; i++)
            {
                if (ContainerFromIndex(i) is Control container)
                    container.Margin = MaxColumns > 1 ? new Thickness(0, 0, 8, 8) : default;
            }
        }
        else if (change.Property == SelectedIndexProperty)
        {
            SetSelection(SelectedIndex, SelectedItem);
        }
        else if (change.Property == SelectedItemProperty)
        {
            SetSelection(SelectedItem is null ? -1 : Items.IndexOf(SelectedItem), change.OldValue);
        }
        else if (change.Property == DisplayMemberPathProperty)
        {
            for (var i = 0; i < ItemCount; i++)
            {
                if (ContainerFromIndex(i) is RadioButton radio && radio.Content != Items[i])
                    radio.Content = DisplayValue(Items[i]);
            }
        }
    }

    private void UpdateItemsPanel()
    {
        var columns = MaxColumns;
        ItemsPanel = new FuncTemplate<Panel?>(() => columns <= 1
            ? new StackPanel { Spacing = 8 }
            : new UniformGrid { Columns = columns });
    }

    private void OnNavigationKeyDown(object? sender, KeyEventArgs e)
    {
        if (ItemCount == 0)
            return;
        var current = SelectedIndex;
        var next = e.Key switch
        {
            Key.Left or Key.Up => current <= 0 ? ItemCount - 1 : current - 1,
            Key.Right or Key.Down => current < 0 || current >= ItemCount - 1 ? 0 : current + 1,
            Key.Home => 0,
            Key.End => ItemCount - 1,
            _ => int.MinValue,
        };
        if (next == int.MinValue)
            return;
        var direction = e.Key is Key.Left or Key.Up or Key.End ? -1 : 1;
        for (var i = 0; i < ItemCount; i++)
        {
            if (ContainerFromIndex(next) is { IsEffectivelyEnabled: true, IsVisible: true } radio)
            {
                SetCurrentValue(SelectedIndexProperty, next);
                radio.Focus();
                break;
            }
            next = (next + direction + ItemCount) % ItemCount;
        }
        e.Handled = true;
    }

    protected override void ClearContainerForItemOverride(Control container)
    {
        if (container is RadioButton radio)
            radio.IsCheckedChanged -= OnRadioChecked;
        base.ClearContainerForItemOverride(container);
    }

    private void SetSelection(int index, object? previous)
    {
        if (index >= ItemCount && ItemCount == 0 && previous is null)
            return;
        if (index < 0 || index >= ItemCount) index = -1;
        var selected = index >= 0 ? Items[index] : null;
        _updatingSelection = true;
        try
        {
            SetCurrentValue(SelectedIndexProperty, index);
            SetCurrentValue(SelectedItemProperty, selected);
            for (var i = 0; i < ItemCount; i++)
                if (ContainerFromIndex(i) is RadioButton radio)
                    radio.SetCurrentValue(ToggleButton.IsCheckedProperty, i == index);
        }
        finally { _updatingSelection = false; }
        if (!Equals(previous, selected))
            SelectionChanged?.Invoke(this, new RadioButtonsSelectionChangedEventArgs(previous, selected));
    }

    private void OnRadioChecked(object? sender, RoutedEventArgs e)
    {
        if (_updatingSelection || sender is not RadioButton radio || radio.IsChecked != true)
            return;

        var index = IndexFromContainer(radio);
        if (index < 0)
            return;

        SetCurrentValue(SelectedIndexProperty, index);
    }

    private object? DisplayValue(object? item)
    {
        if (item is null || string.IsNullOrWhiteSpace(DisplayMemberPath))
            return item;
        var property = item.GetType().GetProperty(DisplayMemberPath);
        return property?.GetValue(item) ?? item;
    }
}
