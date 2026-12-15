using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

using AvaloniaScrollViewer = global::Avalonia.Controls.ScrollViewer;

public sealed class TableViewGroupInfo : INotifyPropertyChanged
{
    public object Key { get; private set; } = "";
    public int ItemCount { get; private set; }
    public int Level => 0;
    public bool IsExpandable => ItemCount > 0;
    private bool _expanded = true;
    public bool IsExpanded
    {
        get => _expanded;
        internal set
        {
            if (_expanded == value) return;
            _expanded = value;
            PropertyChanged?.Invoke(this, new(nameof(IsExpanded)));
        }
    }
    public string KeyText => Key.ToString() ?? string.Empty;
    public string ItemCountText => ItemCount.ToString("N0");
    public event PropertyChangedEventHandler? PropertyChanged;
    internal void Update(object key, int count)
    {
        if (Equals(Key, key) && ItemCount == count) return;
        Key = key;
        ItemCount = count;
        PropertyChanged?.Invoke(this, new(null));
    }

    public override string ToString() => $"{KeyText} ({ItemCountText})";
}

public sealed class TableViewGroupHeaderToggleRequestedEventArgs(object groupKey) : EventArgs
{
    public object GroupKey { get; } = groupKey;
}

public sealed class TableViewGroupHeader : Button
{
    protected override Type StyleKeyOverride => typeof(Button);
    public bool IsExpanded { get; internal set; }
    public bool IsExpandable { get; internal set; }
    public event EventHandler<TableViewGroupHeaderToggleRequestedEventArgs>? ToggleRequested;
    protected override void OnClick()
    {
        base.OnClick();
        if (IsExpandable && DataContext is TableViewGroupInfo group)
            ToggleRequested?.Invoke(this, new(group.Key));
    }
}

public sealed class TableViewColumnHeader : Button
{
    protected override Type StyleKeyOverride => typeof(Button);
    public TableViewColumn? Column { get; internal set; }
}

public class TableViewRow : ListBoxItem
{
    protected override Type StyleKeyOverride => typeof(ListBoxItem);
    public int Level { get; internal set; }
    public bool IsExpandable { get; internal set; }
    public bool IsExpanded { get; internal set; }

    public TableViewRow()
    {
        Padding = Margin = new Thickness(0);
        BorderThickness = new Thickness(0);
        CornerRadius = new CornerRadius(0);
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Stretch;
    }
}

internal sealed class TableViewRows : ListBox
{
    private readonly TableView _owner;
    protected override Type StyleKeyOverride => typeof(ListBox);
    public TableViewRows(TableView owner)
    {
        _owner = owner;
        Background = Brushes.Transparent;
        Padding = BorderThickness = new Thickness(0);
        AvaloniaScrollViewer.SetHorizontalScrollBarVisibility(this, ScrollBarVisibility.Disabled);
        AutoScrollToSelectedItem = false;
    }

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey)
        => new TableViewRow();

    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        _owner.PrepareRow((TableViewRow)container, index);
    }

    protected override void ClearContainerForItemOverride(Control container)
    {
        _owner.ReleaseRow((TableViewRow)container);
        base.ClearContainerForItemOverride(container);
    }
}

public sealed class TableViewCellsPanel : Panel
{
    private readonly TableView _table;
    internal TableViewCellsPanel(TableView table)
    {
        _table = table;
        ClipToBounds = true;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        double height = 0;
        for (var i = 0; i < Math.Min(Children.Count, _table.VisibleColumns.Length); i++)
        {
            var child = Children[i];
            child.Measure(new Size(_table.VisibleColumns[i].ActualWidth, availableSize.Height));
            height = Math.Max(height, child.DesiredSize.Height);
        }
        return new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : 0, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var left = 0d;
        var frozen = 0d;
        for (var i = 0; i < Math.Min(Children.Count, _table.VisibleColumns.Length); i++)
        {
            var width = _table.VisibleColumns[i].ActualWidth;
            var x = i < _table.FrozenCount ? left : left - _table.ScrollOffset;
            var child = Children[i];
            var cut = Math.Clamp(frozen - x, 0, width);
            child.Clip = cut <= 0 ? null : new RectangleGeometry(new Rect(cut, 0, width - cut, finalSize.Height));
            child.Arrange(new Rect(x, 0, width, finalSize.Height));
            left += width;
            if (i < _table.FrozenCount) frozen = left;
        }
        return finalSize;
    }
}
