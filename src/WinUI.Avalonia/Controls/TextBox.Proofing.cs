using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.VisualTree;
using System.Globalization;

namespace WinUI.Avalonia.Controls;

public sealed class ContextMenuOpeningEventArgs(Point cursor) : EventArgs
{
    public double CursorLeft => cursor.X;
    public double CursorTop => cursor.Y;
    public bool Handled { get; set; }
}

public sealed class ProofreadingFailedEventArgs(Exception exception) : EventArgs
{
    public Exception Exception { get; } = exception;
}

public partial class TextBox
{
    public static readonly StyledProperty<bool> IsSpellCheckEnabledProperty =
        AvaloniaProperty.Register<TextBox, bool>(nameof(IsSpellCheckEnabled), true);
    public static readonly StyledProperty<bool> IsTextPredictionEnabledProperty =
        AvaloniaProperty.Register<TextBox, bool>(nameof(IsTextPredictionEnabled), true);
    public static readonly StyledProperty<TextInputContentType> InputScopeProperty =
        AvaloniaProperty.Register<TextBox, TextInputContentType>(nameof(InputScope));
    public static readonly StyledProperty<string?> ProofreadingLanguageProperty =
        AvaloniaProperty.Register<TextBox, string?>(nameof(ProofreadingLanguage));
    public static readonly StyledProperty<ITextProofreader?> ProofreaderProperty =
        AvaloniaProperty.Register<TextBox, ITextProofreader?>(nameof(Proofreader),
            OperatingSystem.IsWindows() ? new WindowsProofreader() : null);
    public static readonly StyledProperty<FlyoutBase?> ProofingMenuFlyoutProperty =
        AvaloniaProperty.Register<TextBox, FlyoutBase?>(nameof(ProofingMenuFlyout));
    public static readonly StyledProperty<FlyoutBase?> SelectionFlyoutProperty =
        AvaloniaProperty.Register<TextBox, FlyoutBase?>(nameof(SelectionFlyout));

    public bool IsSpellCheckEnabled
    {
        get => GetValue(IsSpellCheckEnabledProperty);
        set => SetValue(IsSpellCheckEnabledProperty, value);
    }

    public bool IsTextPredictionEnabled
    {
        get => GetValue(IsTextPredictionEnabledProperty);
        set => SetValue(IsTextPredictionEnabledProperty, value);
    }

    public TextInputContentType InputScope
    {
        get => GetValue(InputScopeProperty);
        set => SetValue(InputScopeProperty, value);
    }

    public string? ProofreadingLanguage
    {
        get => GetValue(ProofreadingLanguageProperty);
        set => SetValue(ProofreadingLanguageProperty, value);
    }

    public ITextProofreader? Proofreader
    {
        get => GetValue(ProofreaderProperty);
        set => SetValue(ProofreaderProperty, value);
    }

    public FlyoutBase? ProofingMenuFlyout
    {
        get => GetValue(ProofingMenuFlyoutProperty);
        set => SetValue(ProofingMenuFlyoutProperty, value);
    }

    internal FlyoutBase? DefaultSelectionFlyout { get; set; }

    public FlyoutBase? SelectionFlyout
    {
        get => GetValue(SelectionFlyoutProperty);
        set => SetValue(SelectionFlyoutProperty, value);
    }

    public event EventHandler<ContextMenuOpeningEventArgs>? ContextMenuOpening;
    public event EventHandler<ProofreadingFailedEventArgs>? ProofreadingFailed;
    public IReadOnlyList<SpellingIssue> SpellingIssues { get; private set; } = [];
    private CancellationTokenSource? _pendingCheck;
    private SpellingLayer? _spellingLayer;
    private int _contextRequest;
    private string Language => ProofreadingLanguage ?? CultureInfo.CurrentCulture.Name;
    private bool CanCheck => IsSpellCheckEnabled && PasswordChar == default &&
        !TextInputOptions.GetIsSensitive(this) && TextInputOptions.GetContentType(this) is not
            (TextInputContentType.Pin or TextInputContentType.Password) && Proofreader != null;

    static TextBox()
    {
        // An editing menu takes focus while it operates on the selection.
        ClearSelectionOnLostFocusProperty.OverrideDefaultValue<TextBox>(false);
    }

    public TextBox()
    {
        ContextRequested += OnContextMenuRequested;
        AddHandler(TextInputMethodClientRequestedEvent, (_, e) =>
        {
            if (_deferKeyboard) e.Client = null;
        });
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ScheduleProofreading();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        CancelProofreading();
        base.OnDetachedFromVisualTree(e);
    }

    private void CancelProofreading()
    {
        ++_contextRequest;
        _pendingCheck?.Cancel();
        _pendingCheck = null;
        ShowIssues([]);
    }

    private void ShowIssues(IReadOnlyList<SpellingIssue> issues)
    {
        SpellingIssues = issues;
        if (_spellingLayer == null) return;
        _spellingLayer.Issues = issues;
        _spellingLayer.InvalidateVisual();
    }

    private async void ScheduleProofreading()
    {
        CancelProofreading();
        if (!this.IsAttachedToVisualTree() || !CanCheck || IsReadOnly ||
            Text is not { Length: > 0 } value || !value.Any(char.IsLetter)) return;
        using var request = new CancellationTokenSource();
        _pendingCheck = request;
        try
        {
            await Task.Delay(260, request.Token);
            var issues = await Proofreader!.CheckAsync(value, Language, request.Token);
            if (_pendingCheck == request && value == Text && CanCheck)
                ShowIssues(issues.Where(i => i.Start >= 0 && i.Length > 0 && i.Start <= value.Length - i.Length).ToArray());
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception failure)
        {
            if (_pendingCheck == request) ProofreadingFailed?.Invoke(this, new(failure));
        }
        finally { if (_pendingCheck == request) _pendingCheck = null; }
    }

    private SpellingIssue WordAt(int position)
    {
        foreach (var issue in SpellingIssues)
            if (issue.Start <= position && position <= issue.Start + issue.Length) return issue;
        var value = Text ?? "";
        var start = Math.Clamp(position, 0, value.Length);
        var end = start;
        while (start > 0 && char.IsLetter(value[start - 1])) start--;
        while (end < value.Length && char.IsLetter(value[end])) end++;
        return new(start, end - start);
    }

    public Task<IReadOnlyList<string>> GetLinguisticAlternativesAsync()
    {
        var span = SelectionLength > 0 ? new SpellingIssue(SelectionStart, SelectionLength) : WordAt(CaretIndex);
        return CanCheck && span.Length > 0 && Text != null ?
            Proofreader!.SuggestAsync(Text.Substring(span.Start, span.Length), Language, CancellationToken.None) :
            Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.InitialPressMouseButton == MouseButton.Left && SelectionLength > 0 &&
            (e.Pointer.Type != PointerType.Mouse || SelectionFlyout != DefaultSelectionFlyout))
            SelectionFlyout?.ShowAt(this);
    }

    private async void OnContextMenuRequested(object? sender, ContextRequestedEventArgs e)
    {
        var request = ++_contextRequest;
        var pointer = e.TryGetPosition(this, out var position);
        var args = new ContextMenuOpeningEventArgs(position);
        ContextMenuOpening?.Invoke(this, args);
        if (args.Handled) { e.Handled = true; return; }
        if (!CanCheck || IsReadOnly || e.Handled || Text == null || _presenter == null) return;
        var index = pointer && e.TryGetPosition(_presenter, out var p)
            ? _presenter.TextLayout.HitTestPoint(p).TextPosition : CaretIndex;
        var issue = WordAt(index);
        if (!SpellingIssues.Contains(issue)) return;
        e.Handled = true;
        Select(issue.Start, issue.Length);
        if (SelectionStart != issue.Start || SelectionLength != issue.Length) return;
        if (ProofingMenuFlyout != null) { ProofingMenuFlyout.ShowAt(this); return; }
        var original = Text;
        IReadOnlyList<string> suggestions;
        try { suggestions = await GetLinguisticAlternativesAsync(); }
        catch (Exception failure)
        {
            if (_contextRequest == request) ProofreadingFailed?.Invoke(this, new(failure));
            return;
        }
        if (_contextRequest != request || original != Text || !CanCheck || !this.IsAttachedToVisualTree() ||
            SelectionStart != issue.Start || SelectionLength != issue.Length) return;
        var menu = new MenuFlyout();
        foreach (var word in suggestions)
        {
            var entry = new MenuFlyoutItem { Text = word };
            entry.Click += (_, _) =>
            {
                if (!IsReadOnly && original == Text && CanCheck)
                {
                    Select(issue.Start, issue.Length);
                    if (SelectionStart == issue.Start && SelectionLength == issue.Length) SelectedText = word;
                }
            };
            menu.Items.Add(entry);
        }
        if (suggestions.Count > 0) menu.Items.Add(new MenuFlyoutSeparator());
        var ignore = new MenuFlyoutItem { Text = "Ignore once" };
        ignore.Click += (_, _) =>
        {
            if (Text == original) ShowIssues(SpellingIssues.Where(i => i != issue).ToArray());
        };
        menu.Items.Add(ignore);
        menu.ShowAt(this, pointer);
    }
}

