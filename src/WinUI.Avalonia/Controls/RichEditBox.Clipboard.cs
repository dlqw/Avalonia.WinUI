using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;

namespace WinUI.Avalonia.Controls;

public partial class RichEditBox
{
    private static readonly DataFormat<byte[]> RichFormat = DataFormat.CreateBytesPlatformFormat(
        OperatingSystem.IsWindows() ? "Rich Text Format" : OperatingSystem.IsMacOS() ? "public.rtf" : "text/rtf");

    public event EventHandler<Exception>? ClipboardOperationFailed;

    public void CopySelectionToClipboard() => CopySelection();
    public void CutSelectionToClipboard() => CutSelection();
    public void PasteFromClipboard() => PasteClipboard();

    private void CopySelection() => CopyOrCut(false);
    private void CutSelection() => CopyOrCut(true);

    private async void CopyOrCut(bool cut)
    {
        var selection = Document.Selection;
        if (selection.IsEmpty || cut && IsReadOnly) return;
        if (cut)
        {
            var args = new TextControlCuttingToClipboardEventArgs();
            CuttingToClipboard?.Invoke(this, args);
            if (args.Handled) return;
        }
        else
        {
            var args = new TextControlCopyingToClipboardEventArgs();
            CopyingToClipboard?.Invoke(this, args);
            if (args.Handled) return;
        }
        if (TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard || selection.IsEmpty) return;
        var range = (_revision, selection.StartPosition, selection.EndPosition);
        try
        {
            var item = DataTransferItem.CreateText(selection.Text);
            if (ClipboardCopyFormat == RichEditClipboardFormat.AllFormats)
            {
                var fragment = new RichEditDocument();
                fragment.LoadRuns(Document.Slice(selection.StartPosition, selection.EndPosition));
                using var stream = new MemoryStream();
                fragment.SaveToStream(stream);
                item.Set(RichFormat, stream.ToArray());
            }
            var transfer = new DataTransfer();
            transfer.Add(item);
            await clipboard.SetDataAsync(transfer);
            // A slow clipboard must never delete a newer selection.
            if (cut && !IsReadOnly && range == (_revision, selection.StartPosition, selection.EndPosition))
            {
                Document.DeleteSelection();
                _selectionAnchor = selection.StartPosition;
            }
        }
        catch (Exception ex) when (ex is ExternalException or IOException or InvalidOperationException or NotSupportedException)
        {
            ClipboardOperationFailed?.Invoke(this, ex);
        }
    }

    private async void PasteClipboard()
    {
        if (IsReadOnly) return;
        var args = new TextControlPasteEventArgs();
        Paste?.Invoke(this, args);
        if (args.Handled || TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard) return;
        var selection = Document.Selection;
        var range = (_revision, selection.StartPosition, selection.EndPosition);
        bool Current() => !IsReadOnly && range == (_revision, selection.StartPosition, selection.EndPosition)
            && TopLevel.GetTopLevel(this)?.Clipboard == clipboard;
        try
        {
            var bytes = await clipboard.TryGetValueAsync(RichFormat);
            if (!Current()) return;
            if (bytes is { Length: > 5 } && bytes.AsSpan().StartsWith("{\\rtf"u8))
            {
                var fragment = new RichEditDocument();
                try
                {
                    using var stream = new MemoryStream(bytes, writable: false);
                    fragment.LoadFromStream(stream);
                    InsertFragment(fragment);
                    return;
                }
                catch (Exception ex) when (ex is ArgumentException or FormatException or InvalidDataException or OverflowException)
                {
                    // Malformed rich data can still have a usable plain text representation.
                }
            }
            var text = await clipboard.TryGetTextAsync();
            if (Current() && !string.IsNullOrEmpty(text)) ReplaceSelection(text);
        }
        catch (Exception ex) when (ex is ExternalException or IOException or InvalidOperationException or NotSupportedException)
        {
            ClipboardOperationFailed?.Invoke(this, ex);
        }
    }

    internal void InsertFragment(RichEditDocument fragment)
    {
        if (IsReadOnly) return;
        var text = InputText(fragment.Text);
        if (text.Length == 0) return;
        var runs = new List<RichEditRun>();
        int length = 0;
        foreach (var run in fragment.Runs)
        {
            int count = Math.Min(text.Length - length, AcceptsReturn
                ? run.Text.Length : run.Text.Count(c => c is not ('\n' or '\r')));
            if (count > 0) runs.Add(new(text.Substring(length, count), run.Format));
            length += count;
            if (length == text.Length) break;
        }
        Document.ReplaceSelection(runs);
        _selectionAnchor = Document.Selection.StartPosition;
        EnsureCaretVisible();
    }
}
