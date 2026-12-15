using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Avalonia.Styling;

namespace WinUI.Avalonia.Controls;

public partial class TableView
{
    public static readonly StyledProperty<object?> ItemsSourceProperty =
        AvaloniaProperty.Register<TableView, object?>(nameof(ItemsSource));
    public object? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }

    public static readonly StyledProperty<TableViewHeadersVisibility> HeadersVisibilityProperty =
        AvaloniaProperty.Register<TableView, TableViewHeadersVisibility>(nameof(HeadersVisibility), TableViewHeadersVisibility.Column);
    public TableViewHeadersVisibility HeadersVisibility { get => GetValue(HeadersVisibilityProperty); set => SetValue(HeadersVisibilityProperty, value); }

    public static readonly StyledProperty<TableViewGridLinesVisibility> GridLinesVisibilityProperty =
        AvaloniaProperty.Register<TableView, TableViewGridLinesVisibility>(nameof(GridLinesVisibility), TableViewGridLinesVisibility.Horizontal);
    public TableViewGridLinesVisibility GridLinesVisibility { get => GetValue(GridLinesVisibilityProperty); set => SetValue(GridLinesVisibilityProperty, value); }

    public static readonly StyledProperty<bool> CanUserResizeColumnsProperty =
        AvaloniaProperty.Register<TableView, bool>(nameof(CanUserResizeColumns), true);
    public bool CanUserResizeColumns { get => GetValue(CanUserResizeColumnsProperty); set => SetValue(CanUserResizeColumnsProperty, value); }

    public static readonly StyledProperty<bool> CanUserSortColumnsProperty =
        AvaloniaProperty.Register<TableView, bool>(nameof(CanUserSortColumns), true);
    public bool CanUserSortColumns { get => GetValue(CanUserSortColumnsProperty); set => SetValue(CanUserSortColumnsProperty, value); }

    public static readonly StyledProperty<IBrush?> RowBackgroundProperty =
        AvaloniaProperty.Register<TableView, IBrush?>(nameof(RowBackground));
    public IBrush? RowBackground { get => GetValue(RowBackgroundProperty); set => SetValue(RowBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> AlternatingRowBackgroundProperty =
        AvaloniaProperty.Register<TableView, IBrush?>(nameof(AlternatingRowBackground));
    public IBrush? AlternatingRowBackground { get => GetValue(AlternatingRowBackgroundProperty); set => SetValue(AlternatingRowBackgroundProperty, value); }

    public static readonly StyledProperty<IDataTemplate?> EmptyTemplateProperty =
        AvaloniaProperty.Register<TableView, IDataTemplate?>(nameof(EmptyTemplate));
    public IDataTemplate? EmptyTemplate { get => GetValue(EmptyTemplateProperty); set => SetValue(EmptyTemplateProperty, value); }

    public static readonly StyledProperty<IDataTemplate?> GroupHeaderTemplateProperty =
        AvaloniaProperty.Register<TableView, IDataTemplate?>(nameof(GroupHeaderTemplate));
    public IDataTemplate? GroupHeaderTemplate { get => GetValue(GroupHeaderTemplateProperty); set => SetValue(GroupHeaderTemplateProperty, value); }

    public static readonly StyledProperty<ControlTheme?> ColumnHeaderStyleProperty =
        AvaloniaProperty.Register<TableView, ControlTheme?>(nameof(ColumnHeaderStyle));
    public ControlTheme? ColumnHeaderStyle { get => GetValue(ColumnHeaderStyleProperty); set => SetValue(ColumnHeaderStyleProperty, value); }

    public static readonly StyledProperty<TableViewDensity> DensityProperty =
        AvaloniaProperty.Register<TableView, TableViewDensity>(nameof(Density), TableViewDensity.Standard);
    public TableViewDensity Density { get => GetValue(DensityProperty); set => SetValue(DensityProperty, value); }

    public static readonly StyledProperty<bool> IsReadOnlyProperty =
        AvaloniaProperty.Register<TableView, bool>(nameof(IsReadOnly), true);
    public bool IsReadOnly { get => GetValue(IsReadOnlyProperty); set => SetValue(IsReadOnlyProperty, value); }

    public static readonly StyledProperty<TableViewSelectionMode> SelectionModeProperty =
        AvaloniaProperty.Register<TableView, TableViewSelectionMode>(nameof(SelectionMode), TableViewSelectionMode.Single);
    public TableViewSelectionMode SelectionMode { get => GetValue(SelectionModeProperty); set => SetValue(SelectionModeProperty, value); }

    public static readonly StyledProperty<double> RowHeightProperty =
        AvaloniaProperty.Register<TableView, double>(nameof(RowHeight), double.NaN);
    public double RowHeight { get => GetValue(RowHeightProperty); set => SetValue(RowHeightProperty, value); }

    public static readonly StyledProperty<DataGridLength> ColumnWidthProperty =
        AvaloniaProperty.Register<TableView, DataGridLength>(nameof(ColumnWidth), DataGridLength.Auto);
    public DataGridLength ColumnWidth { get => GetValue(ColumnWidthProperty); set => SetValue(ColumnWidthProperty, value); }

    public static readonly StyledProperty<int> FrozenColumnCountProperty =
        AvaloniaProperty.Register<TableView, int>(nameof(FrozenColumnCount));
    public int FrozenColumnCount { get => GetValue(FrozenColumnCountProperty); set => SetValue(FrozenColumnCountProperty, value); }

    public static readonly StyledProperty<bool> AutoGenerateColumnsProperty =
        AvaloniaProperty.Register<TableView, bool>(nameof(AutoGenerateColumns), true);
    public bool AutoGenerateColumns { get => GetValue(AutoGenerateColumnsProperty); set => SetValue(AutoGenerateColumnsProperty, value); }
    private bool _isEditing;
    public static readonly DirectProperty<TableView, bool> IsEditingProperty =
        AvaloniaProperty.RegisterDirect<TableView, bool>(nameof(IsEditing), owner => owner.IsEditing);
    public bool IsEditing { get => _isEditing; internal set => SetAndRaise(IsEditingProperty, ref _isEditing, value); }

    private object? _selectedItem;
    public static readonly DirectProperty<TableView, object?> SelectedItemProperty =
        AvaloniaProperty.RegisterDirect<TableView, object?>(nameof(SelectedItem), owner => owner.SelectedItem);
    public object? SelectedItem { get => _selectedItem; internal set => SetAndRaise(SelectedItemProperty, ref _selectedItem, value); }

    private int _selectedIndex = -1;
    public static readonly DirectProperty<TableView, int> SelectedIndexProperty =
        AvaloniaProperty.RegisterDirect<TableView, int>(nameof(SelectedIndex), owner => owner.SelectedIndex);
    public int SelectedIndex { get => _selectedIndex; internal set => SetAndRaise(SelectedIndexProperty, ref _selectedIndex, value); }
}
