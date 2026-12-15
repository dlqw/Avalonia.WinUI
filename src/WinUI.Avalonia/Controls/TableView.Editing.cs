using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public partial class TableView
{
    private sealed record Edit(TableViewRow Row, TableViewColumn Column, Border Cell, Control Original, Control Editor, object Item);
    private Edit? _edit;
    private TableViewColumn? _activeColumn;
    private bool _endingEdit;

    private void OnTableKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _drag is { } drag)
        {
            _drag = null;
            drag.Column.SetCurrentValue(TableViewColumn.WidthProperty, drag.Original);
            e.Handled = true;
            return;
        }
        if (_edit is not null)
        {
            if (e.Key is Key.Enter or Key.Escape)
            {
                EndEdit(e.Key == Key.Enter);
                e.Handled = true;
            }
            return;
        }
        if (e.Key == Key.Space && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            DeselectAll();
            e.Handled = true;
        }
        if (e.Key is Key.Down or Key.Up && _groups.Count != 0)
        {
            var step = e.Key == Key.Down ? 1 : -1;
            var next = SelectedIndex + step;
            while (next >= 0 && next < _display.Count && _display[next].Item is TableViewGroupInfo) next += step;
            if (next >= 0 && next < _display.Count)
            {
                Select(next);
                _rows.ScrollIntoView(next);
                _rows.ContainerFromIndex(next)?.Focus();
            }
            e.Handled = true;
        }
        if (e.Key != Key.F2) return;
        var row = (e.Source as Control)?.FindAncestorOfType<TableViewRow>(includeSelf: true)
            ?? _rows.ContainerFromIndex(SelectedIndex) as TableViewRow;
        if (row?.Content is not TableViewCellsPanel cells) return;
        var index = Array.IndexOf(VisibleColumns, _activeColumn);
        if (index < 0) index = Array.FindIndex(VisibleColumns, c => !c.IsReadOnly &&
            (c is TableViewTextColumn || c.CellEditingTemplate is not null));
        if (index >= 0 && cells.Children[index] is Border cell)
            e.Handled = BeginCellEdit(row, VisibleColumns[index], cell);
    }

    private bool BeginCellEdit(TableViewRow row, TableViewColumn column, Border cell)
    {
        if (IsReadOnly || column.IsReadOnly || cell.DataContext is not { } item || cell.Child is not { } original ||
            _edit?.Cell == cell || IsEditing && !CommitEdit()) return false;
        var args = new TableViewBeginningEditEventArgs(item, column);
        BeginningEdit?.Invoke(this, args);
        if (args.Cancel) return false;
        var editor = column.CellEditingTemplate?.Build(item);
        if (editor is null && column is TableViewTextColumn { Binding: Binding binding })
        {
            // Use an independent binding so a canceled edit never writes to the model.
            var text = new TextBox { DataContext = item, MinWidth = 0, VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center };
            text.Bind(TextBox.TextProperty, new Binding(binding.Path)
            {
                Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
                Converter = binding.Converter, ConverterParameter = binding.ConverterParameter,
                ConverterCulture = binding.ConverterCulture, StringFormat = binding.StringFormat
            });
            editor = text;
        }
        if (editor is null) return false;
        editor.DataContext = item;
        _edit = new(row, column, cell, original, editor, item);
        IsEditing = true;
        cell.Child = editor;
        editor.LostFocus += EditorLostFocus;
        if (!editor.Focus()) editor.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Focusable)?.Focus();
        if (editor is TextBox box) box.SelectAll();
        return true;
    }

    private void EditorLostFocus(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (_edit?.Editor == sender && sender is Control { IsKeyboardFocusWithin: false })
                CommitEdit();
        });
    }

    public bool CommitEdit() => EndEdit(true);
    public bool CancelEdit() => EndEdit(false);

    private bool EndEdit(bool commit, bool force = false)
    {
        if (_edit is not { } edit || _endingEdit) return false;
        _endingEdit = true;
        try
        {
            if (!force)
            {
                var args = new TableViewCellEditEndingEventArgs(edit.Item, edit.Column,
                    commit ? TableViewEditAction.Commit : TableViewEditAction.Cancel);
                CellEditEnding?.Invoke(this, args);
                if (args.Cancel) { edit.Editor.Focus(); return false; }
            }
            if (commit && edit.Editor is TextBox text && edit.Column.CellEditingTemplate is null)
            {
                BindingOperations.GetBindingExpressionBase(text, TextBox.TextProperty)?.UpdateSource();
                if (DataValidationErrors.GetHasErrors(text)) { text.Focus(); return false; }
            }
            _edit = null;
            IsEditing = false;
            edit.Editor.LostFocus -= EditorLostFocus;
            var hadFocus = edit.Editor.IsKeyboardFocusWithin;
            edit.Cell.Child = edit.Original;
            if (hadFocus && !force) edit.Row.Focus();
            if (commit)
            {
                if (_source?.IsLiveShaping == true) Rebuild();
                else PrepareRow(edit.Row, _rows.IndexFromContainer(edit.Row));
            }
            return true;
        }
        finally { _endingEdit = false; }
    }
}
