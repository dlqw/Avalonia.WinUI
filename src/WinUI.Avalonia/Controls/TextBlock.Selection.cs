using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;

namespace WinUI.Avalonia.Controls;

public partial class TextBlock
{
    private int _anchor;
    private int _active;
    private string _selected = string.Empty;
    private IPointer? _drag;

    public static readonly DirectProperty<TextBlock, TextPointer?> SelectionStartProperty =
        AvaloniaProperty.RegisterDirect<TextBlock, TextPointer?>(nameof(SelectionStart), view => view.SelectionStart);
    public static readonly DirectProperty<TextBlock, TextPointer?> SelectionEndProperty =
        AvaloniaProperty.RegisterDirect<TextBlock, TextPointer?>(nameof(SelectionEnd), view => view.SelectionEnd);
    public static readonly DirectProperty<TextBlock, string> SelectedTextProperty =
        AvaloniaProperty.RegisterDirect<TextBlock, string>(nameof(SelectedText), view => view.SelectedText);
    public static readonly RoutedEvent<RoutedEventArgs> CopyingToClipboardEvent =
        RoutedEvent.Register<TextBlock, RoutedEventArgs>(nameof(CopyingToClipboard), RoutingStrategies.Bubble);

    public TextPointer? SelectionStart => Root.IsTextSelectionEnabled
        ? new TextPointer(Root, Math.Min(Root._anchor, Root._active), LogicalDirection.Forward) : null;
    public TextPointer? SelectionEnd => Root.IsTextSelectionEnabled
        ? new TextPointer(Root, Math.Max(Root._anchor, Root._active), LogicalDirection.Backward) : null;
    public string SelectedText => Root._selected;
    public bool CanCopy => Root.IsTextSelectionEnabled && SelectedText.Length > 0;

    public event EventHandler<RoutedEventArgs> CopyingToClipboard
    {
        add => AddHandler(CopyingToClipboardEvent, value);
        remove => RemoveHandler(CopyingToClipboardEvent, value);
    }

    public event EventHandler? SelectionChanged;
    public event EventHandler<ContextMenuOpeningEventArgs>? ContextMenuOpening;

    public void Select(TextPointer start, TextPointer end)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(end);
        if (start.Owner != Root || end.Owner != Root)
            throw new ArgumentException("Both positions must belong to this document.");
        if (Root.IsTextSelectionEnabled) Root.SetSelection(start.Offset, end.Offset);
    }

    public void SelectAll()
    {
        if (!Root.IsTextSelectionEnabled) return;
        Root.SetSelection(0, Root is RichTextBlock ? Document.End : Math.Max(0, Document.End - 1));
    }

    public void ClearSelection() => Root.SetSelection(Root._active, Root._active);
    public void Copy() => CopySelectionToClipboard();

    public async void CopySelectionToClipboard()
    {
        if (!CanCopy) return;
        var text = SelectedText;
        var args = new RoutedEventArgs(CopyingToClipboardEvent);
        Root.RaiseEvent(args);
        if (!args.Handled && TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
        {
            try { await clipboard.SetTextAsync(text); }
            catch (System.Runtime.InteropServices.ExternalException) { /* Clipboard is in use. */ }
        }
    }

    private void SetSelection(int anchor, int active)
    {
        var doc = Document;
        anchor = Math.Clamp(anchor, 0, doc.End);
        active = Math.Clamp(active, 0, doc.End);
        if (_anchor == anchor && _active == active) return;
        var oldStart = SelectionStart;
        var oldEnd = SelectionEnd;
        _anchor = anchor;
        _active = active;
        var selected = doc.Extract(Math.Min(anchor, active), Math.Max(anchor, active));
        SetAndRaise(SelectedTextProperty, ref _selected, selected);
        RaisePropertyChanged(SelectionStartProperty, oldStart, SelectionStart);
        RaisePropertyChanged(SelectionEndProperty, oldEnd, SelectionEnd);
        InvalidateTextLayout();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    internal void UpdateSelectionMode()
    {
        bool enabled = Root.IsTextSelectionEnabled;
        if (!enabled) ReleaseDrag();
        SetCurrentValue(FocusableProperty, enabled);
        SetCurrentValue(CursorProperty, enabled ? new Cursor(StandardCursorType.Ibeam) : null);
        ContextRequested -= ShowCommands;
        if (enabled) ContextRequested += ShowCommands;
    }

    private void ShowCommands(object? sender, ContextRequestedEventArgs e)
    {
        e.TryGetPosition(this, out var point);
        var opening = new ContextMenuOpeningEventArgs(point);
        Root.ContextMenuOpening?.Invoke(Root, opening);
        if (opening.Handled) { e.Handled = true; return; }
        if (ContextFlyout != null || ContextMenu != null || e.Handled) return;
        e.Handled = true;
        if (Root.SelectionFlyout is { } custom)
        {
            custom.ShowAt(this);
            return;
        }
        var copy = new MenuFlyoutItem { Text = "Copy", IsEnabled = CanCopy };
        var all = new MenuFlyoutItem { Text = "Select all" };
        copy.Click += (_, _) => CopySelectionToClipboard();
        all.Click += (_, _) => SelectAll();
        new MenuFlyout { Items = { copy, all } }.ShowAt(this, true);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Handled || !Root.IsTextSelectionEnabled || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        Focus();
        int offset = GetPositionFromPoint(e.GetPosition(this)).Offset;
        if (e.ClickCount >= 3) SelectAll();
        else if (e.ClickCount == 2)
        {
            int from = Document.IndexAt(offset), to = from;
            string text = Document.Text;
            while (from > 0 && !char.IsWhiteSpace(text[from - 1])) from--;
            while (to < text.Length && !char.IsWhiteSpace(text[to])) to++;
            Root.SetSelection(Document.OffsetAt(from), to == text.Length ? Document.End - 2 : Document.OffsetAt(to));
        }
        else Root.SetSelection(e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? Root._anchor : offset, offset);
        _drag = e.Pointer;
        _drag.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_drag != e.Pointer || !Root.IsTextSelectionEnabled) return;
        var point = e.GetPosition(this);
        TextBlock target = this;
        for (TextBlock? view = Root; view != null; view = view.Next)
        {
            if (view._emptyColumn || this.TranslatePoint(point, view) is not { } local ||
                !new Rect(view.Bounds.Size).Contains(local)) continue;
            target = view;
            point = local;
            break;
        }
        Root.SetSelection(Root._anchor, target.GetPositionFromPoint(point).Offset);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_drag != e.Pointer) return;
        ReleaseDrag();
        if (CanCopy && e.Pointer.Type == PointerType.Touch) Root.SelectionFlyout?.ShowAt(this);
        e.Handled = true;
    }

    private void ReleaseDrag()
    {
        if (_drag?.Captured == this) _drag.Capture(null);
        _drag = null;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        _drag = null;
        base.OnPointerCaptureLost(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !Root.IsTextSelectionEnabled) return;
        bool command = (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        if (command && e.Key == Key.A) SelectAll();
        else if (command && e.Key == Key.C) CopySelectionToClipboard();
        else if (e.Key == Key.Escape) ClearSelection();
        else if (e.Key is Key.Left or Key.Right or Key.Home or Key.End or Key.Up or Key.Down)
        {
            var doc = Document;
            int current = doc.IndexAt(Root._active);
            int destination;
            if (e.Key is Key.Home or Key.End && command) destination = e.Key == Key.Home ? 0 : doc.End;
            else if (e.Key is Key.Left or Key.Right)
            {
                var stops = StringInfo.ParseCombiningCharacters(doc.Text);
                if (stops.Length == 0) return;
                int position = Array.BinarySearch(stops, current);
                int step = e.Key == Key.Left ? -1 : 1;
                if (Root.ReadingDirection() == global::Avalonia.Media.FlowDirection.RightToLeft) step *= -1;
                int next = (position < 0 ? ~position : position) + step;
                destination = next >= stops.Length ? doc.End - 2 : doc.OffsetAt(stops[Math.Max(0, next)]);
            }
            else
            {
                var view = Root.ViewAt(Root._active, LogicalDirection.Forward);
                var caret = view.CaretRect(current, LogicalDirection.Forward);
                var point = e.Key switch
                {
                    Key.Home => new Point(0, caret.Center.Y),
                    Key.End => new Point(view.Bounds.Width, caret.Center.Y),
                    Key.Up => new Point(caret.X, caret.Y - 1),
                    _ => new Point(caret.X, caret.Bottom + 1)
                };
                destination = view.GetPositionFromPoint(point).Offset;
            }
            Root.SetSelection(e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? Root._anchor : destination, destination);
        }
        else return;
        e.Handled = true;
    }
}
