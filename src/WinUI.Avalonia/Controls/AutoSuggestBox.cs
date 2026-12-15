using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Data;
using Avalonia.Threading;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Avalonia.Interactivity;
using Avalonia.Controls.Templates;
using System;
using System.Collections;
using System.Collections.Specialized;
using System.Linq;

namespace WinUI.Avalonia.Controls;

public enum LightDismissOverlayMode
{
    Auto,
    On,
    Off
}

public enum DesiredCandidateWindowAlignment
{
    Default,
    BottomEdge,
    TopEdge
}

public class AutoSuggestBoxQuerySubmittedEventArgs : EventArgs
{
    public AutoSuggestBoxQuerySubmittedEventArgs(string? queryText, object? chosenSuggestion)
    {
        QueryText = queryText;
        ChosenSuggestion = chosenSuggestion;
    }

    public string? QueryText { get; }
    public object? ChosenSuggestion { get; }
}

public enum AutoSuggestionBoxTextChangeReason
{
    UserInput,
    SuggestionChosen,
    ProgrammaticChange
}

public class AutoSuggestBoxTextChangedEventArgs : TextChangedEventArgs
{
    private readonly WeakReference<AutoSuggestBox>? _owner;
    private readonly long _revision;

    public AutoSuggestBoxTextChangedEventArgs(AutoSuggestionBoxTextChangeReason reason) : base(null) => Reason = reason;

    internal AutoSuggestBoxTextChangedEventArgs(AutoSuggestBox owner, long revision, AutoSuggestionBoxTextChangeReason reason)
        : this(reason)
    {
        _owner = new(owner);
        _revision = revision;
    }

    public AutoSuggestionBoxTextChangeReason Reason { get; }

    public bool CheckCurrent() => _owner != null && _owner.TryGetTarget(out var owner) && owner.TextRevision == _revision;
}

public class AutoSuggestBoxSuggestionChosenEventArgs : EventArgs
{
    public AutoSuggestBoxSuggestionChosenEventArgs(object? selectedItem) => SelectedItem = selectedItem;

    public object? SelectedItem { get; }
}

public class AutoSuggestBox : AutoCompleteBox
{
    public static readonly StyledProperty<string?> PlaceholderTextProperty =
        AvaloniaProperty.Register<AutoSuggestBox, string?>(nameof(PlaceholderText));

    public static readonly StyledProperty<IconSource?> QueryIconProperty =
        AvaloniaProperty.Register<AutoSuggestBox, IconSource?>(nameof(QueryIcon));

    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<AutoSuggestBox, object?>(nameof(Header));

    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<AutoSuggestBox, IDataTemplate?>(nameof(HeaderTemplate));

    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<AutoSuggestBox, string?>(nameof(Description));

    public static readonly StyledProperty<bool> IsSuggestionListOpenProperty =
        AvaloniaProperty.Register<AutoSuggestBox, bool>(nameof(IsSuggestionListOpen));

    public static readonly StyledProperty<double> MaxSuggestionListHeightProperty =
        AvaloniaProperty.Register<AutoSuggestBox, double>(nameof(MaxSuggestionListHeight), double.PositiveInfinity, validate: v => v >= 0);

    public static readonly StyledProperty<bool> UpdateTextOnSelectProperty =
        AvaloniaProperty.Register<AutoSuggestBox, bool>(nameof(UpdateTextOnSelect), true);

    public static readonly StyledProperty<string?> TextMemberPathProperty =
        AvaloniaProperty.Register<AutoSuggestBox, string?>(nameof(TextMemberPath));

    public static readonly StyledProperty<string?> DisplayMemberPathProperty =
        AvaloniaProperty.Register<AutoSuggestBox, string?>(nameof(DisplayMemberPath));

    public static readonly StyledProperty<string> NoResultsTextProperty =
        AvaloniaProperty.Register<AutoSuggestBox, string>(nameof(NoResultsText), "No results");

    public static readonly StyledProperty<bool> HasSuggestionsProperty =
        AvaloniaProperty.Register<AutoSuggestBox, bool>(nameof(HasSuggestions));

    public static readonly StyledProperty<bool> IsEmptyPopupOpenProperty =
        AvaloniaProperty.Register<AutoSuggestBox, bool>(nameof(IsEmptyPopupOpen));

    public static readonly StyledProperty<bool> AutoMaximizeSuggestionAreaProperty =
        AvaloniaProperty.Register<AutoSuggestBox, bool>(nameof(AutoMaximizeSuggestionArea), true);

    public static readonly StyledProperty<LightDismissOverlayMode> LightDismissOverlayModeProperty =
        AvaloniaProperty.Register<AutoSuggestBox, LightDismissOverlayMode>(nameof(LightDismissOverlayMode));

    public static readonly StyledProperty<DesiredCandidateWindowAlignment> DesiredCandidateWindowAlignmentProperty =
        AvaloniaProperty.Register<AutoSuggestBox, DesiredCandidateWindowAlignment>(nameof(DesiredCandidateWindowAlignment));

    public static readonly StyledProperty<bool> KeepInteriorCornersSquareProperty =
        Primitives.AutoSuggestBoxHelper.KeepInteriorCornersSquareProperty.AddOwner<AutoSuggestBox>();

    public static readonly StyledProperty<ControlTheme?> TextBoxStyleProperty =
        AvaloniaProperty.Register<AutoSuggestBox, ControlTheme?>(nameof(TextBoxStyle));

    public ControlTheme? TextBoxStyle
    {
        get => GetValue(TextBoxStyleProperty);
        set => SetValue(TextBoxStyleProperty, value);
    }

    private readonly DispatcherTimer _notifications = new() { Interval = TimeSpan.FromMilliseconds(150) };
    private readonly DropDownSurface _surface = new();
    private AutoSuggestBoxTextChangedEventArgs? _pending;
    private global::Avalonia.Controls.TextBox? _editor;
    private Popup? _popup;
    private bool _clearRequest;
    private bool _editorChanged;
    private bool _selectionWrite;
    private bool _choice;
    private string? _beforeSelection;
    private object? _chosen;
    private IDisposable? _heightLimit;
    private Button? _queryButton;
    private Button? _clearButton;
    private bool _syncingSuggestionOpen;
    private IEnumerable? _suggestionSource;
    internal long TextRevision { get; private set; }

    public AutoSuggestBox()
    {
        FilterMode = AutoCompleteFilterMode.Contains;
        MinimumPrefixLength = 0;
        _notifications.Tick += NotifyTextChanged;
        AddHandler(KeyDownEvent, OnTunnelKeyDown, RoutingStrategies.Tunnel);
        ItemSelector = (query, item) =>
        {
            _choice = true;
            _beforeSelection ??= query;
            var value = (UpdateTextOnSelect ? ItemDisplayText(item) : Text) ?? string.Empty;
            _selectionWrite = value != Text;
            return value;
        };
        SelectionChanged += OnChoice;
    }

    private void OnChoice(object? sender, SelectionChangedEventArgs e)
    {
        // Avalonia also selects an exact match while typing. Only a choice in the suggestion list
        // (or an explicit selection) should raise SuggestionChosen.
        if (e.AddedItems.Count == 0 || !_choice && SelectionAdapter?.SelectedItem == null) return;
        _selectionWrite = _choice = false;
        _chosen = e.AddedItems[0];
        SuggestionChosen?.Invoke(this, new AutoSuggestBoxSuggestionChosenEventArgs(_chosen));
    }

    private void NotifyTextChanged(object? sender, EventArgs e)
    {
        _notifications.Stop();
        var args = _pending;
        _pending = null;
        if (args?.CheckCurrent() == true) TextChanged?.Invoke(this, args);
    }

    private void RecordTextChange(string? text)
    {
        var reason = _selectionWrite ? AutoSuggestionBoxTextChangeReason.SuggestionChosen :
            _clearRequest || _editorChanged && _editor?.Text == text ?
                AutoSuggestionBoxTextChangeReason.UserInput : AutoSuggestionBoxTextChangeReason.ProgrammaticChange;
        _selectionWrite = _editorChanged = false;
        if (reason != AutoSuggestionBoxTextChangeReason.SuggestionChosen)
        {
            _chosen = null;
            _beforeSelection = null;
        }

        _notifications.Stop();
        var args = new AutoSuggestBoxTextChangedEventArgs(this, ++TextRevision, reason);
        _pending = args;
        if (reason != AutoSuggestionBoxTextChangeReason.SuggestionChosen) UpdateHasSuggestions();
        if (this.IsAttachedToVisualTree()) _notifications.Start();
        SuggestionTextChanged?.Invoke(this, args);
    }

    public new event EventHandler<AutoSuggestBoxTextChangedEventArgs>? TextChanged;

    public string? PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public IconSource? QueryIcon
    {
        get => GetValue(QueryIconProperty);
        set => SetValue(QueryIconProperty, value);
    }

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public IDataTemplate? HeaderTemplate
    {
        get => GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public bool IsSuggestionListOpen
    {
        get => GetValue(IsSuggestionListOpenProperty);
        set => SetValue(IsSuggestionListOpenProperty, value);
    }

    public double MaxSuggestionListHeight
    {
        get => GetValue(MaxSuggestionListHeightProperty);
        set => SetValue(MaxSuggestionListHeightProperty, value);
    }

    public bool UpdateTextOnSelect
    {
        get => GetValue(UpdateTextOnSelectProperty);
        set => SetValue(UpdateTextOnSelectProperty, value);
    }

    public string? TextMemberPath
    {
        get => GetValue(TextMemberPathProperty);
        set => SetValue(TextMemberPathProperty, value);
    }

    public string? DisplayMemberPath
    {
        get => GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    public string NoResultsText
    {
        get => GetValue(NoResultsTextProperty);
        set => SetValue(NoResultsTextProperty, value);
    }

    public bool HasSuggestions
    {
        get => GetValue(HasSuggestionsProperty);
        private set => SetCurrentValue(HasSuggestionsProperty, value);
    }

    public bool IsEmptyPopupOpen
    {
        get => GetValue(IsEmptyPopupOpenProperty);
        private set => SetCurrentValue(IsEmptyPopupOpenProperty, value);
    }

    public bool AutoMaximizeSuggestionArea
    {
        get => GetValue(AutoMaximizeSuggestionAreaProperty);
        set => SetValue(AutoMaximizeSuggestionAreaProperty, value);
    }

    public LightDismissOverlayMode LightDismissOverlayMode
    {
        get => GetValue(LightDismissOverlayModeProperty);
        set => SetValue(LightDismissOverlayModeProperty, value);
    }

    public DesiredCandidateWindowAlignment DesiredCandidateWindowAlignment
    {
        get => GetValue(DesiredCandidateWindowAlignmentProperty);
        set => SetValue(DesiredCandidateWindowAlignmentProperty, value);
    }

    public bool KeepInteriorCornersSquare
    {
        get => GetValue(KeepInteriorCornersSquareProperty);
        set => SetValue(KeepInteriorCornersSquareProperty, value);
    }

    public event EventHandler<AutoSuggestBoxQuerySubmittedEventArgs>? QuerySubmitted;

    public event EventHandler<AutoSuggestBoxSuggestionChosenEventArgs>? SuggestionChosen;

    public event EventHandler<AutoSuggestBoxTextChangedEventArgs>? SuggestionTextChanged;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (SelectionAdapter != null)
        {
            SelectionAdapter.Commit -= OnCommit;
            SelectionAdapter.SelectionChanged -= OnListSelectionChanged;
        }
        if (_popup != null)
        {
            _popup.Opened -= OnOpen;
            _popup.Closed -= OnClose;
            _popup.IsOpen = false;
            ReleasePopup();
        }
        if (_queryButton != null) _queryButton.Click -= OnQueryButtonClick;
        if (_clearButton != null) _clearButton.Click -= OnClearButtonClick;
        if (_editor != null) _editor.PropertyChanged -= EditorChanged;
        _editor = e.NameScope.Find<global::Avalonia.Controls.TextBox>("PART_TextBox");
        if (_editor != null) _editor.PropertyChanged += EditorChanged;
        _popup = e.NameScope.Find<Popup>("PART_Popup");
        _queryButton = e.NameScope.Find<Button>("PART_QueryButton");
        _clearButton = e.NameScope.Find<Button>("PART_ClearButton");
        if (_queryButton != null) _queryButton.Click += OnQueryButtonClick;
        if (_clearButton != null) _clearButton.Click += OnClearButtonClick;
        if (_popup != null)
        {
            _popup.Opened += OnOpen;
            _popup.Closed += OnClose;
        }
        base.OnApplyTemplate(e);
        if (SelectionAdapter != null)
        {
            SelectionAdapter.Commit += OnCommit;
            SelectionAdapter.SelectionChanged += OnListSelectionChanged;
        }
        UpdateEmptyPopup();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        TrackSuggestionSource();
        UpdateHasSuggestions();
        if (_pending != null) _notifications.Start();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _notifications.Stop();
        _pending = null;
        TextRevision++;
        CloseSuggestions();
        ReleasePopup();
        if (_suggestionSource is INotifyCollectionChanged old) old.CollectionChanged -= OnSuggestionSourceChanged;
        _suggestionSource = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void EditorChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        // The editor leads user input. Model writes reach Text before the template part.
        if (change.Property == global::Avalonia.Controls.TextBox.TextProperty)
            _editorChanged = _editor?.Text != Text;
    }

    private void OnOpen(object? sender, EventArgs args)
    {
        if (_popup?.Child is not { } child) return;
        child.LayoutUpdated -= OnPopupLayout;
        child.LayoutUpdated += OnPopupLayout;
        RefreshPopup();
    }

    private void OnPopupLayout(object? sender, EventArgs args) => RefreshPopup();

    private void RefreshPopup()
    {
        if (_popup is not { IsOpen: true, Child: Border surface } || _editor == null ||
            !_editor.IsAttachedToVisualTree()) return;
        _surface.Update(this, _editor, surface, KeepInteriorCornersSquare, LightDismissOverlayMode);
        var limit = MaxDropDownHeight;
        if (AutoMaximizeSuggestionArea && TopLevel.GetTopLevel(this) is { } root &&
            root.Screens?.ScreenFromVisual(this) is { } screen)
        {
            var top = _editor.PointToScreen(default).Y;
            var bottom = _editor.PointToScreen(new Point(0, _editor.Bounds.Height)).Y;
            var area = screen.WorkingArea;
            var available = Math.Max(top - area.Y, area.Bottom - bottom) / root.RenderScaling;
            if (available > 0) limit = Math.Min(limit, available);
        }
        if (_popup.MaxHeight == limit) return;
        var old = _heightLimit;
        _heightLimit = _popup.SetValue(Layoutable.MaxHeightProperty, limit, BindingPriority.Animation);
        old?.Dispose();
    }

    private void OnClose(object? sender, EventArgs args)
    {
        ReleasePopup();
        if (!_syncingSuggestionOpen) SetCurrentValue(IsSuggestionListOpenProperty, false);
    }

    private void ReleasePopup()
    {
        if (_popup?.Child is { } child) child.LayoutUpdated -= OnPopupLayout;
        _surface.Close();
        _heightLimit?.Dispose();
        _heightLimit = null;
    }

    private void CloseSuggestions()
    {
        SetCurrentValue(IsSuggestionListOpenProperty, false);
        SetCurrentValue(IsDropDownOpenProperty, false);
        if (_popup != null) _popup.IsOpen = false;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PlaceholderTextProperty)
        {
            Watermark = change.GetNewValue<string?>();
        }
        else if (change.Property == HeaderProperty)
        {
            FluentHeader.SetHeader(this, change.GetNewValue<object?>());
        }
        else if (change.Property == HeaderTemplateProperty)
        {
            FluentHeader.SetHeaderTemplate(this, change.GetNewValue<IDataTemplate?>());
        }
        else if (change.Property == DescriptionProperty)
        {
            FluentHeader.SetDescription(this, change.GetNewValue<string?>());
        }
        else if (change.Property == IsSuggestionListOpenProperty && !_syncingSuggestionOpen)
        {
            _syncingSuggestionOpen = true;
            try
            {
                SetCurrentValue(IsDropDownOpenProperty, IsSuggestionListOpen && HasSuggestions);
                UpdateEmptyPopup();
            }
            finally { _syncingSuggestionOpen = false; }
        }
        else if (change.Property == IsDropDownOpenProperty && !_syncingSuggestionOpen)
        {
            _syncingSuggestionOpen = true;
            try
            {
                SetCurrentValue(IsSuggestionListOpenProperty, change.GetNewValue<bool>());
                UpdateEmptyPopup();
            }
            finally { _syncingSuggestionOpen = false; }
        }
        else if (change.Property == MaxSuggestionListHeightProperty)
        {
            SetCurrentValue(MaxDropDownHeightProperty, MaxSuggestionListHeight);
        }
        else if (change.Property == MaxDropDownHeightProperty || change.Property == KeepInteriorCornersSquareProperty ||
            change.Property == LightDismissOverlayModeProperty || change.Property == AutoMaximizeSuggestionAreaProperty ||
            change.Property == CornerRadiusProperty)
        {
            RefreshPopup();
        }
        else if (change.Property == TextFilterProperty || change.Property == ItemFilterProperty ||
            change.Property == FilterModeProperty)
        {
            UpdateHasSuggestions();
        }
        else if (change.Property == ItemsSourceProperty)
        {
            TrackSuggestionSource();
            UpdateHasSuggestions();
        }
        else if (change.Property == TextMemberPathProperty || change.Property == DisplayMemberPathProperty)
        {
            ApplyValueMemberBinding();
            UpdateHasSuggestions();
        }
        else if (change.Property == TextProperty)
        {
            RecordTextChange(change.GetNewValue<string?>());
        }
    }

    private void ApplyValueMemberBinding()
    {
        var path = DisplayMemberPath ?? TextMemberPath;
        ValueMemberBinding = string.IsNullOrWhiteSpace(path)
            ? null
            : new global::Avalonia.Data.Binding(path);
    }

    private void OnTunnelKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || !IsEffectivelyEnabled) return;
        if (e.Key == Key.Escape && IsSuggestionListOpen)
        {
            var restore = _beforeSelection;
            _beforeSelection = null;
            _chosen = null;
            CloseSuggestions();
            if (restore != null)
            {
                _selectionWrite = Text != restore;
                SetCurrentValue(TextProperty, restore);
                if (_editor != null) _editor.CaretIndex = restore.Length;
            }
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            SubmitQuery(_chosen);
            e.Handled = true;
        }
    }

    private void OnListSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        // An exact text match already sets SelectedItem. Picking the same object in the list
        // then changes only the adapter selection, bypassing ItemSelector and OnChoice.
        if (e.AddedItems.Count == 0 || SelectionAdapter?.SelectedItem is not { } item || Equals(_chosen, item))
            return;
        _beforeSelection ??= Text;
        _chosen = item;
        SuggestionChosen?.Invoke(this, new AutoSuggestBoxSuggestionChosenEventArgs(item));
    }

    private void OnCommit(object? sender, RoutedEventArgs e)
    {
        if (_chosen != null) SubmitQuery(_chosen);
    }

    private void TrackSuggestionSource()
    {
        if (_suggestionSource is INotifyCollectionChanged oldCollection)
            oldCollection.CollectionChanged -= OnSuggestionSourceChanged;
        _suggestionSource = ItemsSource;
        if (_suggestionSource is INotifyCollectionChanged newCollection)
            newCollection.CollectionChanged += OnSuggestionSourceChanged;
    }

    private void OnSuggestionSourceChanged(object? sender, NotifyCollectionChangedEventArgs e)
        => UpdateHasSuggestions();

    private void UpdateHasSuggestions()
    {
        if (ItemsSource is not IEnumerable source)
        {
            HasSuggestions = false;
            UpdateEmptyPopup();
            return;
        }

        var query = Text ?? string.Empty;
        HasSuggestions = source.Cast<object?>().Any(item =>
        {
            if (TextFilter != null) return TextFilter(query, SuggestionText.Read(item, DisplayMemberPath ?? TextMemberPath));
            return FilterMode != AutoCompleteFilterMode.Custom || ItemFilter?.Invoke(query, item) == true;
        });
        UpdateEmptyPopup();
    }

    private void UpdateEmptyPopup()
    {
        var wasEmpty = IsEmptyPopupOpen;
        IsEmptyPopupOpen = IsSuggestionListOpen && !HasSuggestions;
        if (_popup == null) return;
        if (IsEmptyPopupOpen) _popup.IsOpen = true;
        else if (wasEmpty && !IsSuggestionListOpen) _popup.IsOpen = false;
        else if (wasEmpty && HasSuggestions)
        {
            // Let AutoCompleteBox finish rebuilding its filtered view before asking it to open.
            Dispatcher.UIThread.Post(() =>
            {
                if (IsSuggestionListOpen && HasSuggestions && _popup?.IsOpen == true)
                    SetCurrentValue(IsDropDownOpenProperty, true);
            });
        }
    }

    private string? ItemDisplayText(object? item) => SuggestionText.Read(item, TextMemberPath ?? DisplayMemberPath);

    private void OnQueryButtonClick(object? sender, RoutedEventArgs e) => SubmitQuery(_chosen);

    private void OnClearButtonClick(object? sender, RoutedEventArgs e)
    {
        _clearRequest = true;
        try
        {
            SetCurrentValue(SelectedItemProperty, null);
            SetCurrentValue(TextProperty, string.Empty);
            _chosen = null;
            _beforeSelection = null;
            _editor?.Focus();
        }
        finally { _clearRequest = false; }
    }

    private void SubmitQuery(object? chosen)
    {
        _chosen = null;
        _beforeSelection = null;
        try { QuerySubmitted?.Invoke(this, new AutoSuggestBoxQuerySubmittedEventArgs(Text, chosen)); }
        finally { CloseSuggestions(); }
    }
}

internal static class SuggestionText
{
    internal static string? Read(object? item, string? path)
    {
        if (item is null || string.IsNullOrWhiteSpace(path))
            return item?.ToString();

        foreach (var segment in path.Split('.'))
        {
            if (item is null)
                return null;
            item = System.ComponentModel.TypeDescriptor.GetProperties(item)[segment]?.GetValue(item);
        }
        return item?.ToString();
    }
}
