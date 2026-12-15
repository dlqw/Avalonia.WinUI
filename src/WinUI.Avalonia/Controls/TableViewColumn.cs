using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

public enum TableViewDensity { Compact, Standard, Comfortable }
public enum TableViewEditAction { Commit, Cancel }
public enum TableViewFrozenEdge { None, Leading, Trailing }
public enum TableViewGridLinesVisibility { All, Horizontal, None, Vertical }
public enum TableViewHeadersVisibility { None, Column }
public enum TableViewSelectionMode { None, Single }
public enum TableViewSortCycle { AscendingDescending, AscendingDescendingNone, DescendingAscending, DescendingAscendingNone }
public enum Visibility { Visible, Collapsed }

public sealed class TableViewBeginningEditEventArgs(object item, TableViewColumn column) : EventArgs
{
    public object Item { get; } = item;
    public TableViewColumn Column { get; } = column;
    public bool Cancel { get; set; }
}

public sealed class TableViewCellEditEndingEventArgs(object item, TableViewColumn column, TableViewEditAction action) : EventArgs
{
    public object Item { get; } = item;
    public TableViewColumn Column { get; } = column;
    public TableViewEditAction EditAction { get; } = action;
    public bool Cancel { get; set; }
}

public sealed class TableViewSortingEventArgs(TableViewColumn? column, SortDirection direction) : EventArgs
{
    public TableViewColumn? Column { get; } = column;
    public SortDirection Direction { get; } = direction;
    public bool Cancel { get; set; }
}

public sealed class TableViewSortedEventArgs(TableViewColumn? column, SortDirection direction) : EventArgs
{
    public TableViewColumn? Column { get; } = column;
    public SortDirection Direction { get; } = direction;
}

public abstract class TableViewColumn : AvaloniaObject
{
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<TableViewColumn, object?>(nameof(Header));
    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }

    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<TableViewColumn, IDataTemplate?>(nameof(HeaderTemplate));
    public IDataTemplate? HeaderTemplate { get => GetValue(HeaderTemplateProperty); set => SetValue(HeaderTemplateProperty, value); }

    public static readonly StyledProperty<IDataTemplateSelector?> HeaderTemplateSelectorProperty =
        AvaloniaProperty.Register<TableViewColumn, IDataTemplateSelector?>(nameof(HeaderTemplateSelector));
    public IDataTemplateSelector? HeaderTemplateSelector { get => GetValue(HeaderTemplateSelectorProperty); set => SetValue(HeaderTemplateSelectorProperty, value); }

    public static readonly StyledProperty<object?> HeaderToolTipProperty =
        AvaloniaProperty.Register<TableViewColumn, object?>(nameof(HeaderToolTip));
    public object? HeaderToolTip { get => GetValue(HeaderToolTipProperty); set => SetValue(HeaderToolTipProperty, value); }

    public static readonly StyledProperty<ControlTheme?> HeaderStyleProperty =
        AvaloniaProperty.Register<TableViewColumn, ControlTheme?>(nameof(HeaderStyle));
    public ControlTheme? HeaderStyle { get => GetValue(HeaderStyleProperty); set => SetValue(HeaderStyleProperty, value); }

    public static readonly StyledProperty<GridLength> WidthProperty =
        AvaloniaProperty.Register<TableViewColumn, GridLength>(nameof(Width), GridLength.Auto);
    public GridLength Width { get => GetValue(WidthProperty); set => SetValue(WidthProperty, value); }

    public static readonly StyledProperty<double> MinWidthProperty =
        AvaloniaProperty.Register<TableViewColumn, double>(nameof(MinWidth), 32);
    public double MinWidth { get => GetValue(MinWidthProperty); set => SetValue(MinWidthProperty, value); }

    public static readonly StyledProperty<double> MaxWidthProperty =
        AvaloniaProperty.Register<TableViewColumn, double>(nameof(MaxWidth), double.PositiveInfinity);
    public double MaxWidth { get => GetValue(MaxWidthProperty); set => SetValue(MaxWidthProperty, value); }

    public static readonly StyledProperty<bool> CanResizeProperty =
        AvaloniaProperty.Register<TableViewColumn, bool>(nameof(CanResize), true);
    public bool CanResize { get => GetValue(CanResizeProperty); set => SetValue(CanResizeProperty, value); }

    public static readonly StyledProperty<TableViewFrozenEdge> FrozenEdgeProperty =
        AvaloniaProperty.Register<TableViewColumn, TableViewFrozenEdge>(nameof(FrozenEdge));
    public TableViewFrozenEdge FrozenEdge { get => GetValue(FrozenEdgeProperty); set => SetValue(FrozenEdgeProperty, value); }

    public static readonly StyledProperty<Visibility> VisibilityProperty =
        AvaloniaProperty.Register<TableViewColumn, Visibility>(nameof(Visibility));
    public Visibility Visibility { get => GetValue(VisibilityProperty); set => SetValue(VisibilityProperty, value); }

    public static readonly StyledProperty<bool> CanSortProperty =
        AvaloniaProperty.Register<TableViewColumn, bool>(nameof(CanSort), true);
    public bool CanSort { get => GetValue(CanSortProperty); set => SetValue(CanSortProperty, value); }

    public static readonly StyledProperty<TableViewSortCycle> SortCycleProperty =
        AvaloniaProperty.Register<TableViewColumn, TableViewSortCycle>(nameof(SortCycle));
    public TableViewSortCycle SortCycle { get => GetValue(SortCycleProperty); set => SetValue(SortCycleProperty, value); }

    public static readonly StyledProperty<string?> SortMemberPathProperty =
        AvaloniaProperty.Register<TableViewColumn, string?>(nameof(SortMemberPath));
    public string? SortMemberPath { get => GetValue(SortMemberPathProperty); set => SetValue(SortMemberPathProperty, value); }

    public static readonly StyledProperty<ITableViewSortComparer?> CustomSortComparerProperty =
        AvaloniaProperty.Register<TableViewColumn, ITableViewSortComparer?>(nameof(CustomSortComparer));
    public ITableViewSortComparer? CustomSortComparer { get => GetValue(CustomSortComparerProperty); set => SetValue(CustomSortComparerProperty, value); }

    public static readonly StyledProperty<bool> IsReadOnlyProperty =
        AvaloniaProperty.Register<TableViewColumn, bool>(nameof(IsReadOnly));
    public bool IsReadOnly { get => GetValue(IsReadOnlyProperty); set => SetValue(IsReadOnlyProperty, value); }

    public static readonly StyledProperty<IDataTemplate?> CellEditingTemplateProperty =
        AvaloniaProperty.Register<TableViewColumn, IDataTemplate?>(nameof(CellEditingTemplate));
    public IDataTemplate? CellEditingTemplate { get => GetValue(CellEditingTemplateProperty); set => SetValue(CellEditingTemplateProperty, value); }

    public static readonly StyledProperty<FlyoutBase?> CellContextFlyoutProperty =
        AvaloniaProperty.Register<TableViewColumn, FlyoutBase?>(nameof(CellContextFlyout));
    public FlyoutBase? CellContextFlyout { get => GetValue(CellContextFlyoutProperty); set => SetValue(CellContextFlyoutProperty, value); }

    public static readonly StyledProperty<FlyoutBase?> HeaderContextFlyoutProperty =
        AvaloniaProperty.Register<TableViewColumn, FlyoutBase?>(nameof(HeaderContextFlyout));
    public FlyoutBase? HeaderContextFlyout { get => GetValue(HeaderContextFlyoutProperty); set => SetValue(HeaderContextFlyoutProperty, value); }
    private SortDirection _sortDirection;
    public static readonly DirectProperty<TableViewColumn, SortDirection> SortDirectionProperty =
        AvaloniaProperty.RegisterDirect<TableViewColumn, SortDirection>(nameof(SortDirection), owner => owner.SortDirection);
    public SortDirection SortDirection { get => _sortDirection; internal set => SetAndRaise(SortDirectionProperty, ref _sortDirection, value); }

    private double _actualWidth;
    public static readonly DirectProperty<TableViewColumn, double> ActualWidthProperty =
        AvaloniaProperty.RegisterDirect<TableViewColumn, double>(nameof(ActualWidth), owner => owner.ActualWidth);
    public double ActualWidth { get => _actualWidth; internal set => SetAndRaise(ActualWidthProperty, ref _actualWidth, value); }

    [AssignBinding]
    public IBinding? CellToolTipBinding { get; set; }

    internal virtual string? Path => SortMemberPath;
    internal bool Sortable => CanSort && (CustomSortComparer is not null || !string.IsNullOrWhiteSpace(Path));
    internal double Constrain(double width) => Math.Clamp(width, Math.Max(0, MinWidth), Math.Max(0, Math.Max(MinWidth, MaxWidth)));
    public abstract Control GenerateElement(object dataItem);
}

public sealed class TableViewTextColumn : TableViewColumn
{
    [AssignBinding]
    public IBinding? Binding { get; set; }
    internal override string? Path => base.Path ?? (Binding as Binding)?.Path;
    public override Control GenerateElement(object dataItem)
    {
        var label = new AvTextBlock
        {
            DataContext = dataItem, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis
        };
        if (Binding is not null) label.Bind(AvTextBlock.TextProperty, Binding);
        else label.Text = dataItem.ToString();
        return label;
    }
}

public sealed class TableViewTemplateColumn : TableViewColumn
{
    public static readonly StyledProperty<IDataTemplate?> CellTemplateProperty =
        AvaloniaProperty.Register<TableViewTemplateColumn, IDataTemplate?>(nameof(CellTemplate));
    public IDataTemplate? CellTemplate { get => GetValue(CellTemplateProperty); set => SetValue(CellTemplateProperty, value); }

    public override Control GenerateElement(object dataItem)
    {
        var element = CellTemplate?.Build(dataItem) ?? new AvTextBlock { Text = dataItem.ToString() };
        element.DataContext = dataItem;
        return element;
    }
}

