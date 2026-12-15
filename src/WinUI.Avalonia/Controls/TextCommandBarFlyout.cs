using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input.TextInput;
using AvTextBox = Avalonia.Controls.TextBox;
using FlyoutShowMode = WinUI.Avalonia.Controls.Primitives.FlyoutShowMode;

namespace WinUI.Avalonia.Controls;

public class TextCommandBarFlyout : CommandBarFlyout
{
    private readonly List<AppBarButton> _generated = new();

    public TextCommandBarFlyout()
    {
        ShowMode = FlyoutShowMode.Transient;
        AllowFocusOnInteraction = false;
    }

    protected override void OnOpening(CancelEventArgs e)
    {
        RemoveCommands();
        switch (Target)
        {
            case AvTextBox { IsEffectivelyEnabled: true } box:
                var sensitive = box.PasswordChar != 0 || TextInputOptions.GetIsSensitive(box);
                if (!sensitive && box.CanCut) Add(Symbol.Cut, "Cut", box.Cut);
                if (!sensitive && box.CanCopy) Add(Symbol.Copy, "Copy", box.Copy);
                if (box is PasswordBox password ? password.CanPasteClipboardContent : !box.IsReadOnly)
                    Add(Symbol.Paste, "Paste", box.Paste);
                var length = box.Text?.Length ?? 0;
                if (length > Math.Abs(box.SelectionEnd - box.SelectionStart))
                    Add(Symbol.SelectAll, "Select all", box.SelectAll);
                if (!sensitive && !box.IsReadOnly && box.CanUndo) Add(Symbol.Undo, "Undo", box.Undo);
                if (!sensitive && !box.IsReadOnly && box.CanRedo) Add(Symbol.Redo, "Redo", box.Redo);
                break;
            case RichEditBox { IsEffectivelyEnabled: true } rich:
                var selection = rich.Document.Selection;
                if (!selection.IsEmpty && !TextInputOptions.GetIsSensitive(rich))
                {
                    if (!rich.IsReadOnly) Add(Symbol.Cut, "Cut", rich.CutSelectionToClipboard);
                    Add(Symbol.Copy, "Copy", rich.CopySelectionToClipboard);
                }
                if (!rich.IsReadOnly) Add(Symbol.Paste, "Paste", rich.PasteFromClipboard);
                if (selection.Length < rich.Document.TextLength) Add(Symbol.SelectAll, "Select all", rich.Document.SelectAll);
                break;
            case TextBlock { IsTextSelectionEnabled: true, IsEffectivelyEnabled: true } block:
                if (block.CanCopy) Add(Symbol.Copy, "Copy", block.Copy);
                Add(Symbol.SelectAll, "Select all", block.SelectAll);
                break;
        }
        base.OnOpening(e);
        if (e.Cancel) RemoveCommands();
    }

    protected override void OnClosed()
    {
        base.OnClosed();
        RemoveCommands();
    }

    private void Add(Symbol symbol, string label, Action execute)
    {
        var button = new AppBarButton
        {
            Icon = new SymbolIcon { Symbol = symbol },
            Label = label,
            Focusable = false
        };
        button.Click += (_, _) =>
        {
            if (!_generated.Contains(button)) return;
            Hide();
            execute();
        };
        _generated.Add(button);
        PrimaryCommands.Add(button);
    }

    private void RemoveCommands()
    {
        foreach (var button in _generated) PrimaryCommands.Remove(button);
        _generated.Clear();
    }
}
