using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Selection;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public sealed record ItemIndexRange
{
    public ItemIndexRange(int firstIndex, uint length)
    {
        if (firstIndex < 0) throw new ArgumentOutOfRangeException(nameof(firstIndex));
        if (length == 0 || firstIndex + (long)length - 1 > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(length));
        FirstIndex = firstIndex;
        Length = length;
    }

    public int FirstIndex { get; }
    public uint Length { get; }
    public int LastIndex => (int)(FirstIndex + (long)Length - 1);
}

public class ListViewItemTemplateSettings : AvaloniaObject
{
    public static readonly DirectProperty<ListViewItemTemplateSettings, int> DragItemsCountProperty =
        AvaloniaProperty.RegisterDirect<ListViewItemTemplateSettings, int>(nameof(DragItemsCount), obj => obj.DragItemsCount);
    private int _count;
    public int DragItemsCount { get => _count; internal set => SetAndRaise(DragItemsCountProperty, ref _count, value); }
}

public sealed class GridViewItemTemplateSettings : ListViewItemTemplateSettings { }

public class ListViewItem : ListBoxItem
{
    public virtual ListViewItemTemplateSettings TemplateSettings { get; } = new();
    private IPointer? _pressed;
    private Point _origin;
    private int _index = -1;
    private int _clickCount;

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (ItemsControl.ItemsControlFromItemContainer(this) is not ListViewBase owner)
        {
            base.OnPointerPressed(e);
            return;
        }
        if (e.Handled || !IsEffectivelyEnabled || this is GroupItem) return;
        var point = e.GetCurrentPoint(this);
        if (point.Properties.PointerUpdateKind == PointerUpdateKind.RightButtonPressed)
        {
            if (owner.SelectionMode != ListViewSelectionMode.None) base.OnPointerPressed(e);
            return;
        }
        if (point.Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed) return;
        _pressed = e.Pointer;
        _clickCount = e.ClickCount;
        _origin = point.Position;
        _index = owner.IndexFromContainer(this);
        if (e.Pointer.Type == PointerType.Mouse)
        {
            Focus(NavigationMethod.Pointer, e.KeyModifiers);
            e.Handled = true;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (_pressed != e.Pointer)
        {
            base.OnPointerReleased(e);
            return;
        }
        var index = _index;
        CancelPress();
        if (e.Handled || e.InitialPressMouseButton != MouseButton.Left || !IsEffectivelyEnabled ||
            ItemsControl.ItemsControlFromItemContainer(this) is not ListViewBase owner ||
            index < 0 || owner.IndexFromContainer(this) != index) return;
        var point = e.GetPosition(this);
        if (!new Rect(Bounds.Size).ContainsExclusive(point)) return;
        if (e.Pointer.Type != PointerType.Mouse)
        {
            var tap = TopLevel.GetTopLevel(this)?.PlatformSettings?.GetTapSize(e.Pointer.Type) ?? new Size(4, 4);
            if (Math.Abs(point.X - _origin.X) > tap.Width || Math.Abs(point.Y - _origin.Y) > tap.Height) return;
        }
        owner.Activate(this, index, e.KeyModifiers, _clickCount);
        e.Handled = true;
    }

    internal void CancelPress()
    {
        _pressed = null;
        _index = -1;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        if (_pressed == e.Pointer) CancelPress();
        base.OnPointerCaptureLost(e);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        CancelPress();
        base.OnDetachedFromVisualTree(e);
    }
}

public partial class ListViewBase
{
    public static readonly StyledProperty<bool> IsMultiSelectCheckBoxEnabledProperty =
        AvaloniaProperty.Register<ListViewBase, bool>(nameof(IsMultiSelectCheckBoxEnabled), true);
    public static readonly StyledProperty<bool> SingleSelectionFollowsFocusProperty =
        AvaloniaProperty.Register<ListViewBase, bool>(nameof(SingleSelectionFollowsFocus), true);

    public bool IsMultiSelectCheckBoxEnabled
    {
        get => GetValue(IsMultiSelectCheckBoxEnabledProperty);
        set => SetValue(IsMultiSelectCheckBoxEnabledProperty, value);
    }

    public bool SingleSelectionFollowsFocus
    {
        get => GetValue(SingleSelectionFollowsFocusProperty);
        set => SetValue(SingleSelectionFollowsFocusProperty, value);
    }

    public IReadOnlyList<ItemIndexRange> SelectedRanges
    {
        get
        {
            var ranges = new List<ItemIndexRange>();
            int start = -1, previous = -1;
            foreach (int index in Selection.SelectedIndexes.Order())
            {
                if (index != previous + 1 && start >= 0)
                    ranges.Add(new(start, (uint)(previous - start + 1)));
                if (start < 0 || index != previous + 1) start = index;
                previous = index;
            }
            if (start >= 0) ranges.Add(new(start, (uint)(previous - start + 1)));
            return ranges;
        }
    }

    public void SelectRange(ItemIndexRange itemIndexRange) => ChangeRange(itemIndexRange, true);
    public void DeselectRange(ItemIndexRange itemIndexRange) => ChangeRange(itemIndexRange, false);

    public new void SelectAll()
    {
        if (ItemCount > 0 && SelectionMode is ListViewSelectionMode.Multiple or ListViewSelectionMode.Extended)
            SelectRange(new(0, (uint)ItemCount));
    }

    private void ChangeRange(ItemIndexRange range, bool select)
    {
        ArgumentNullException.ThrowIfNull(range);
        if (SelectionMode == ListViewSelectionMode.None || range.FirstIndex >= ItemCount) return;
        int last = Math.Min(ItemCount - 1, range.LastIndex);
        using var batch = Selection.BatchUpdate();
        if (!select)
        {
            Selection.DeselectRange(range.FirstIndex, last);
            return;
        }
        if (SelectionMode == ListViewSelectionMode.Single)
        {
            if (Items[range.FirstIndex] is not ListViewGroupHeader) Selection.SelectedIndex = range.FirstIndex;
            return;
        }
        if (GroupStyle is null)
        {
            Selection.SelectRange(range.FirstIndex, last);
            return;
        }
        int first = range.FirstIndex;
        for (int i = first; i <= last; i++)
        {
            if (Items[i] is not ListViewGroupHeader) continue;
            if (i > first) Selection.SelectRange(first, i - 1);
            first = i + 1;
        }
        if (first <= last) Selection.SelectRange(first, last);
    }

    internal void Activate(ListViewItem item, int index, KeyModifiers keys, int clickCount)
    {
        if (index < 0 || index >= ItemCount || item is GroupItem || !item.IsEffectivelyEnabled) return;
        var data = Items[index];
        if (item is not ItemContainer { CanUserSelect: ItemContainerUserSelectMode.UserCannotSelect })
            SelectFromInput(index, keys);
        if (index < ItemCount && Equals(data, Items[index]) && item == ContainerFromIndex(index))
            OnItemActivated(item, index, clickCount);
    }

    protected virtual void OnItemActivated(ListViewItem item, int index, int clickCount)
    {
        if (IsItemClickEnabled && clickCount >= 0) ItemClick?.Invoke(this, new ItemClickEventArgs(Items[index]) { Source = this });
    }

    private void SelectFromInput(int index, KeyModifiers keys)
    {
        if (SelectionMode == ListViewSelectionMode.None) return;
        bool control = keys.HasFlag(KeyModifiers.Control);
        if (SelectionMode != ListViewSelectionMode.Single && keys.HasFlag(KeyModifiers.Shift))
        {
            int anchor = Selection.AnchorIndex;
            if (anchor < 0 || anchor >= ItemCount) anchor = index;
            using var batch = Selection.BatchUpdate();
            if (!control && SelectionMode == ListViewSelectionMode.Extended) Selection.Clear();
            SelectRange(new(Math.Min(index, anchor), (uint)Math.Abs(index - anchor) + 1));
            Selection.AnchorIndex = anchor;
            return;
        }
        UpdateSelection(index, toggleModifier: control);
        Selection.AnchorIndex = index;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Handled) return;
        if (e.Source != this && (e.Source is not ListViewItem row || IndexFromContainer(row) < 0))
            return; // Child editors own their keyboard commands.
        var current = e.Source as ListViewItem ?? ContainerFromIndex(SelectedIndex) as ListViewItem;
        bool ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        if (ctrl && e.Key == Key.A)
        {
            SelectAll();
            e.Handled = true;
            return;
        }
        if (e.Key is Key.Enter or Key.Space)
        {
            if (current != null) Activate(current, IndexFromContainer(current), e.KeyModifiers, e.Key == Key.Enter ? 0 : -1);
            e.Handled = true;
            return;
        }
        NavigationDirection? direction = e.Key switch
        {
            Key.Up => NavigationDirection.Up, Key.Down => NavigationDirection.Down,
            Key.Right => NavigationDirection.Right, Key.Left => NavigationDirection.Left,
            Key.Home => NavigationDirection.First, Key.End => NavigationDirection.Last,
            Key.PageUp => NavigationDirection.PageUp, Key.PageDown => NavigationDirection.PageDown,
            _ => null
        };
        if (direction == null)
        {
            base.OnKeyDown(e);
            return;
        }
        if (ItemsPanelRoot is not INavigableContainer panel) return;
        var move = direction.Value;
        if (current == null) move = e.Key is Key.Up or Key.Left or Key.End ? NavigationDirection.Last : NavigationDirection.First;
        IInputElement? from = current;
        for (int i = 0; i < ItemCount; i++)
        {
            if (panel.GetControl(move, from, WrapSelection) is not ListViewItem next || next == from) break;
            from = next;
            if (move == NavigationDirection.First) move = NavigationDirection.Next;
            if (move == NavigationDirection.Last) move = NavigationDirection.Previous;
            if (next is GroupItem || !next.Focusable || !next.IsEffectivelyEnabled || !next.IsVisible) continue;
            int index = IndexFromContainer(next);
            if (index < 0 || !next.Focus(NavigationMethod.Directional, e.KeyModifiers)) break;
            next.BringIntoView();
            bool range = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            if (SelectionMode == ListViewSelectionMode.Single && SingleSelectionFollowsFocus && !ctrl ||
                SelectionMode == ListViewSelectionMode.Extended && (!ctrl || range) ||
                SelectionMode == ListViewSelectionMode.Multiple && range)
                SelectFromInput(index, e.KeyModifiers);
            e.Handled = true;
            break;
        }
    }

    public bool IsDragSource() => _dragging;

    private void Reorder(IList list, int[] moved, int targetIndex)
    {
        // Preserve data identity for equal-valued rows by tracking original indices.
        var order = Enumerable.Range(0, list.Count).ToList();
        var selected = Selection.SelectedIndexes.ToArray();
        var values = moved.Select(index => list[index]).ToArray();
        int insertion = targetIndex - moved.Count(index => index < targetIndex);
        if (targetIndex > moved[0] && !moved.Contains(targetIndex)) insertion++;
        insertion = Math.Clamp(insertion, 0, list.Count - moved.Length);
        for (int i = moved.Length - 1; i >= 0; i--)
        {
            order.RemoveAt(moved[i]);
            list.RemoveAt(moved[i]);
        }
        order.InsertRange(insertion, moved);
        for (int i = 0; i < moved.Length; i++) list.Insert(insertion + i, values[i]);
        using var batch = Selection.BatchUpdate();
        Selection.Clear();
        foreach (int index in selected) Selection.Select(order.IndexOf(index));
    }
}
