using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input.TextInput;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public partial class RichEditBox
{
    private CancellationTokenSource? _check;
    private int _menuRequest;
    private FlyoutBase? _editingMenu;
    public IReadOnlyList<SpellingIssue> SpellingIssues { get; private set; } = [];

    private bool CanCheck => IsSpellCheckEnabled && Proofreader != null &&
        !TextInputOptions.GetIsSensitive(this) &&
        TextInputOptions.GetContentType(this) is not (TextInputContentType.Password or TextInputContentType.Pin);

    private string Language => ProofreadingLanguage ?? CultureInfo.CurrentCulture.Name;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ScheduleCheck();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _caretTimer.Stop();
        _editingMenu?.Hide();
        _editingMenu = null;
        CancelCheck();
        base.OnDetachedFromVisualTree(e);
    }

    private void CancelCheck()
    {
        _menuRequest++;
        _check?.Cancel();
        _check = null;
        SpellingIssues = [];
        InvalidateVisual();
    }

    private async void ScheduleCheck()
    {
        CancelCheck();
        if (!this.IsAttachedToVisualTree() || !CanCheck || IsReadOnly ||
            Text is not { Length: > 0 } text || !text.Any(char.IsLetter)) return;
        using var request = new CancellationTokenSource();
        _check = request;
        try
        {
            await Task.Delay(260, request.Token);
            var issues = await Proofreader!.CheckAsync(text, Language, request.Token);
            if (_check != request || text != Text || !CanCheck) return;
            SpellingIssues = issues.Where(i => i.Start >= 0 && i.Length > 0 && i.Start <= text.Length - i.Length).ToArray();
            InvalidateVisual();
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception failure)
        {
            if (_check == request) ProofreadingFailed?.Invoke(this, new(failure));
        }
        finally { if (_check == request) _check = null; }
    }

    public Task<IReadOnlyList<string>> GetLinguisticAlternativesAsync()
    {
        var selected = Document.Selection;
        if (!CanCheck) return Task.FromResult<IReadOnlyList<string>>([]);
        var text = Document.Text;
        int start = selected.StartPosition, end = selected.EndPosition;
        if (selected.IsEmpty)
        {
            while (start > 0 && char.IsLetter(text[start - 1])) start--;
            while (end < text.Length && char.IsLetter(text[end])) end++;
        }
        return start == end ? Task.FromResult<IReadOnlyList<string>>([]) :
            Proofreader!.SuggestAsync(text[start..end], Language, CancellationToken.None);
    }

    private async void OpenEditingMenu(object? sender, ContextRequestedEventArgs e)
    {
        if (e.Handled) return;
        var request = ++_menuRequest;
        bool pointer = e.TryGetPosition(this, out var point);
        var opening = new ContextMenuOpeningEventArgs(point);
        ContextMenuOpening?.Invoke(this, opening);
        if (opening.Handled) { e.Handled = true; return; }
        if (ContextMenu is not null || ContextFlyout is not null) return;
        e.Handled = true;
        _editingMenu?.Hide();
        var selected = Document.Selection;
        int index = pointer ? GetIndexAt(point) : selected.ActivePosition;
        var issue = SpellingIssues.FirstOrDefault(i => i.Start <= index && index < i.Start + i.Length);
        var revision = _revision;
        var menu = new MenuFlyout();
        void Add(string name, Action action, bool enabled = true)
        {
            var item = new MenuFlyoutItem { Text = name, IsEnabled = enabled };
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }
        if (CanCheck && !IsReadOnly && issue.Length > 0)
        {
            selected.SetRange(issue.Start, issue.Start + issue.Length);
            bool Current() => _menuRequest == request && _revision == revision && !IsReadOnly && CanCheck &&
                selected.StartPosition == issue.Start && selected.Length == issue.Length;
            if (!Current()) return;
            if (ProofingMenuFlyout is { } custom)
            {
                _editingMenu = custom;
                custom.ShowAt(this);
                return;
            }
            try
            {
                var suggestions = await GetLinguisticAlternativesAsync();
                if (!Current()) return;
                foreach (var word in suggestions)
                    Add(word, () =>
                    {
                        if (!Current()) return;
                        var fragment = new RichEditDocument();
                        fragment.SetTypingFormat(Document.GetFormatAt(issue.Start));
                        fragment.Text = word;
                        InsertFragment(fragment);
                    });
            }
            catch (Exception failure)
            {
                if (!Current()) return;
                ProofreadingFailed?.Invoke(this, new(failure));
            }
            Add("Ignore once", () =>
            {
                if (!Current()) return;
                SpellingIssues = SpellingIssues.Where(i => i != issue).ToArray();
                InvalidateVisual();
            });
            menu.Items.Add(new MenuFlyoutSeparator());
        }
        Add("Cut", CutSelection, !IsReadOnly && !selected.IsEmpty);
        Add("Copy", CopySelection, !selected.IsEmpty);
        Add("Paste", PasteClipboard, !IsReadOnly);
        Add("Select all", selected.SelectAll, Document.TextLength != 0);
        _editingMenu = menu;
        menu.ShowAt(this, pointer);
    }
}
