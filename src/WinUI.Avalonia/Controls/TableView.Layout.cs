using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

public partial class TableView
{
    internal TableViewColumn[] VisibleColumns { get; private set; } = [];
    internal int FrozenCount { get; private set; }
    internal double ScrollOffset => _horizontal.Value;
    private readonly Dictionary<TableViewColumn, double> _autoWidths = [];
    private (TableViewColumn Column, GridLength Original, double Start, double X, Control Grip)? _drag;

    private double ItemHeight => double.IsFinite(RowHeight) && RowHeight > 0 ? RowHeight :
        Density switch { TableViewDensity.Compact => 32, TableViewDensity.Comfortable => 48, _ => 40 };

    private IEnumerable<TableViewRow> Realized => _rows.GetRealizedContainers().OfType<TableViewRow>();

    private void RefreshVisuals()
    {
        if (_edit is not null) EndEdit(false, true);
        VisibleColumns = EffectiveColumns.Where(c => c.Visibility == Visibility.Visible).ToArray();
        _autoWidths.Clear();
        _header.Children.Clear();
        _header.IsVisible = HeadersVisibility == TableViewHeadersVisibility.Column;
        _header.Height = ItemHeight;
        foreach (var column in VisibleColumns) _header.Children.Add(BuildHeader(column));
        foreach (var row in Realized.ToArray()) PrepareRow(row, _rows.IndexFromContainer(row));
        MeasureColumns();
    }

    private void MeasureColumns()
    {
        var available = Math.Max(0, Bounds.Width);
        var stars = new List<TableViewColumn>();
        foreach (var column in VisibleColumns)
        {
            if (column.Width.IsStar) { stars.Add(column); continue; }
            if (column.Width.IsAuto && !_autoWidths.ContainsKey(column))
                _autoWidths[column] = FitWidth(column);
            column.ActualWidth = column.Constrain(column.Width.IsAuto ? _autoWidths[column] : column.Width.Value);
            available -= column.ActualWidth;
        }
        // Distribute the remaining space again after a star column reaches a limit.
        while (stars.Count != 0)
        {
            var weight = stars.Sum(c => c.Width.Value);
            var unit = weight > 0 ? Math.Max(0, available) / weight : 0;
            var limited = stars.FirstOrDefault(c => unit * c.Width.Value < c.MinWidth)
                ?? stars.FirstOrDefault(c => unit * c.Width.Value > c.MaxWidth);
            if (limited is null)
            {
                foreach (var column in stars) column.ActualWidth = unit * column.Width.Value;
                break;
            }
            limited.ActualWidth = limited.Constrain(unit * limited.Width.Value);
            available -= limited.ActualWidth;
            stars.Remove(limited);
        }
        FrozenCount = Math.Clamp(Math.Max(FrozenColumnCount,
            VisibleColumns.TakeWhile(c => c.FrozenEdge == TableViewFrozenEdge.Leading).Count()), 0, VisibleColumns.Length);
        var total = VisibleColumns.Sum(c => c.ActualWidth);
        var frozen = VisibleColumns.Take(FrozenCount).Sum(c => c.ActualWidth);
        _horizontal.ViewportSize = Math.Max(0, Bounds.Width - frozen);
        _horizontal.Maximum = Math.Max(0, total - Bounds.Width);
        _horizontal.IsVisible = _horizontal.Maximum > 0.5;
        _horizontal.LargeChange = _horizontal.ViewportSize;
        _header.InvalidateMeasure();
        foreach (var row in Realized) (row.Content as TableViewCellsPanel)?.InvalidateMeasure();
        PositionCells();
    }

    private void PositionCells()
    {
        _header.InvalidateArrange();
        foreach (var row in Realized) (row.Content as TableViewCellsPanel)?.InvalidateArrange();
    }

    private double FitWidth(TableViewColumn column)
    {
        var index = Array.IndexOf(VisibleColumns, column);
        if (index < 0) return column.MinWidth;
        double desired = 0;
        void Measure(Control control)
        {
            control.Measure(Size.Infinity);
            desired = Math.Max(desired, control.DesiredSize.Width);
        }
        if (_header.IsVisible && index < _header.Children.Count) Measure(_header.Children[index]);
        foreach (var row in Realized)
            if (row.Content is TableViewCellsPanel cells && index < cells.Children.Count)
                Measure(cells.Children[index]);
        return column.Constrain(Math.Ceiling(desired + 2));
    }

    private void OnTableWheel(object? sender, PointerWheelEventArgs e)
    {
        if (!_horizontal.IsVisible) return;
        var delta = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? e.Delta.Y : e.Delta.X;
        if (delta == 0) return;
        _horizontal.Value -= delta * 48;
        e.Handled = true;
    }

    private void SetGridLines(Border border, bool header)
    {
        var right = GridLinesVisibility is TableViewGridLinesVisibility.All or TableViewGridLinesVisibility.Vertical;
        var bottom = header || GridLinesVisibility is TableViewGridLinesVisibility.All or TableViewGridLinesVisibility.Horizontal;
        border.BorderThickness = new Thickness(0, 0, right ? 1 : 0, bottom ? 1 : 0);
        border.Bind(Border.BorderBrushProperty, border.GetResourceObservable("CardStrokeColorDefaultBrush"));
    }

    private Border BuildHeader(TableViewColumn column)
    {
        var header = new TableViewColumnHeader
        {
            Column = column, Padding = new Thickness(12, 0, 8, 0),
            HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch, MinWidth = 0, MinHeight = 0,
            FontWeight = FontWeight.SemiBold, ContextFlyout = column.HeaderContextFlyout,
            Focusable = false, Theme = column.HeaderStyle ?? ColumnHeaderStyle
        };
        header.Classes.Add("subtle");
        var label = new ContentControl
        {
            Content = column.Header, VerticalAlignment = VerticalAlignment.Center,
            ContentTemplate = column.HeaderTemplateSelector?.SelectTemplate(column.Header, header) ?? column.HeaderTemplate,
            HorizontalContentAlignment = HorizontalAlignment.Left, ClipToBounds = true
        };
        var arrow = new AvTextBlock
        {
            Text = column.SortDirection switch { SortDirection.Ascending => "↑", SortDirection.Descending => "↓", _ => "" },
            Width = column.Sortable ? 16 : 0, VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(arrow, 1);
        header.Content = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { label, arrow } };
        if (column.HeaderToolTip is not null) ToolTip.SetTip(header, column.HeaderToolTip);
        header.Click += (_, _) => { if (CanUserSortColumns && column.Sortable) ToggleSortDirection(column); };
        var grid = new Grid { Children = { header } };
        if (CanUserResizeColumns && column.CanResize)
        {
            var grip = new Border
            {
                Background = Brushes.Transparent, Width = 7, HorizontalAlignment = HorizontalAlignment.Right,
                Cursor = new Cursor(StandardCursorType.SizeWestEast)
            };
            grid.Children.Add(grip);
            grip.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
                e.Handled = true;
                if (e.ClickCount == 2 && e.Pointer.Type == PointerType.Mouse)
                {
                    column.SetCurrentValue(TableViewColumn.WidthProperty, new GridLength(FitWidth(column)));
                    return;
                }
                _drag = (column, column.Width, column.ActualWidth, e.GetPosition(this).X, grip);
                e.Pointer.Capture(grip);
                _rows.Focus();
            };
            grip.PointerMoved += (_, e) =>
            {
                if (_drag is not { } drag || drag.Grip != grip) return;
                var next = column.Constrain(drag.Start + e.GetPosition(this).X - drag.X);
                column.SetCurrentValue(TableViewColumn.WidthProperty, new GridLength(next));
            };
            grip.PointerReleased += (_, e) =>
            {
                _drag = null;
                e.Pointer.Capture(null);
            };
            grip.PointerCaptureLost += (_, _) => _drag = null;
        }
        var border = new Border { Child = grid };
        SetGridLines(border, true);
        return border;
    }

    internal void ReleaseRow(TableViewRow row)
    {
        if (_edit?.Row == row) EndEdit(false, true);
        row.Content = null;
    }

    internal void PrepareRow(TableViewRow row, int index)
    {
        if (index < 0 || index >= _display.Count) return;
        var entry = _display[index];
        row.Height = ItemHeight;
        row.MinHeight = 0;
        row.Level = entry.Level;
        row.IsExpandable = entry.Expandable;
        row.IsExpanded = entry.Expandable && !_collapsed.Contains(entry.Key!);
        row.DataContext = entry.Item;
        row.Background = index % 2 == 1 ? AlternatingRowBackground ?? RowBackground : RowBackground;
        if (entry.Item is TableViewGroupInfo group)
        {
            var button = new TableViewGroupHeader
            {
                DataContext = group, IsExpanded = group.IsExpanded, IsExpandable = group.IsExpandable,
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left,
                MinHeight = 0, Padding = new Thickness(12, 0), FontWeight = FontWeight.SemiBold,
                Content = new StackPanel
                {
                    Orientation = Orientation.Horizontal, Spacing = 12,
                    Children =
                    {
                        Chevron(group.IsExpanded),
                        new ContentControl { Content = group, ContentTemplate = GroupHeaderTemplate }
                    }
                }
            };
            button.Classes.Add("subtle");
            button.ToggleRequested += (_, _) => { group.IsExpanded = !group.IsExpanded; Rebuild(); };
            row.Content = button;
            return;
        }
        var cells = new TableViewCellsPanel(this);
        for (var i = 0; i < VisibleColumns.Length; i++)
        {
            var column = VisibleColumns[i];
            var cell = new Border
            {
                ClipToBounds = true, Background = Brushes.Transparent, Padding = new Thickness(12, 0),
                ContextFlyout = column.CellContextFlyout, DataContext = entry.Item
            };
            SetGridLines(cell, false);
            if (column.CellToolTipBinding is not null) cell.Bind(ToolTip.TipProperty, column.CellToolTipBinding);
            var element = column.GenerateElement(entry.Item);
            if (i == 0 && _source?.RowKey is not null)
            {
                var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("28,*"), Margin = new Thickness(16 * entry.Level, 0, 0, 0) };
                if (entry.Expandable)
                {
                    var toggle = new Button { Content = Chevron(row.IsExpanded), MinWidth = 0, Padding = new Thickness(0), Width = 24 };
                    toggle.Classes.Add("subtle");
                    toggle.Click += (_, _) =>
                    {
                        if (!_collapsed.Add(entry.Key!)) _collapsed.Remove(entry.Key!);
                        Rebuild();
                    };
                    grid.Children.Add(toggle);
                }
                Grid.SetColumn(element, 1);
                grid.Children.Add(element);
                element = grid;
            }
            cell.Child = element;
            cell.AddHandler(PointerPressedEvent, (_, _) => _activeColumn = column, RoutingStrategies.Tunnel);
            cell.DoubleTapped += (_, e) => { if (BeginCellEdit(row, column, cell)) e.Handled = true; };
            cells.Children.Add(cell);
        }
        row.Content = cells;
        if (VisibleColumns.Any(c => c.Width.IsAuto)) QueueAutoSize();
    }

    private bool _sizing;
    private void QueueAutoSize()
    {
        if (_sizing) return;
        _sizing = true;
        global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            _sizing = false;
            foreach (var column in VisibleColumns.Where(c => c.Width.IsAuto))
                _autoWidths[column] = Math.Max(_autoWidths.GetValueOrDefault(column), FitWidth(column));
            MeasureColumns();
        });
    }

    private static FontIcon Chevron(bool expanded) => new()
    {
        Glyph = expanded ? "\uE70D" : "\uE76C", FontSize = 12, VerticalAlignment = VerticalAlignment.Center
    };
}
