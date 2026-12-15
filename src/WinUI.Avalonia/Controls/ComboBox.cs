using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Controls.Primitives;
using ComboBoxHelper = WinUI.Avalonia.Controls.Primitives.ComboBoxHelper;
using ComboBoxTemplateSettings = WinUI.Avalonia.Controls.Primitives.ComboBoxTemplateSettings;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public enum ComboBoxSelectionChangedTrigger { Committed, Always }

public class ComboBoxTextSubmittedEventArgs : EventArgs
{
    public ComboBoxTextSubmittedEventArgs(string? text) => Text = text;

    public string? Text { get; }

    public bool Handled { get; set; }
}

public class ComboBox : global::Avalonia.Controls.ComboBox
{
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<ComboBox, object?>(nameof(Header));

    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<ComboBox, IDataTemplate?>(nameof(HeaderTemplate));

    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<ComboBox, string?>(nameof(Description));

    public static readonly StyledProperty<string?> DisplayMemberPathProperty =
        AvaloniaProperty.Register<ComboBox, string?>(nameof(DisplayMemberPath));

    public static readonly StyledProperty<ControlTheme?> TextBoxStyleProperty =
        AvaloniaProperty.Register<ComboBox, ControlTheme?>(nameof(TextBoxStyle));

    public ControlTheme? TextBoxStyle
    {
        get => GetValue(TextBoxStyleProperty);
        set => SetValue(TextBoxStyleProperty, value);
    }

    public static readonly StyledProperty<ComboBoxSelectionChangedTrigger> SelectionChangedTriggerProperty =
        AvaloniaProperty.Register<ComboBox, ComboBoxSelectionChangedTrigger>(nameof(SelectionChangedTrigger));
    public static readonly StyledProperty<LightDismissOverlayMode> LightDismissOverlayModeProperty =
        AvaloniaProperty.Register<ComboBox, LightDismissOverlayMode>(nameof(LightDismissOverlayMode));
    public static readonly DirectProperty<ComboBox, bool> IsSelectionBoxHighlightedProperty =
        AvaloniaProperty.RegisterDirect<ComboBox, bool>(nameof(IsSelectionBoxHighlighted), c => c.IsSelectionBoxHighlighted);
    public static readonly DirectProperty<ComboBox, ComboBoxTemplateSettings> TemplateSettingsProperty =
        AvaloniaProperty.RegisterDirect<ComboBox, ComboBoxTemplateSettings>(nameof(TemplateSettings), c => c.TemplateSettings);

    private readonly DropDownSurface _surface = new();
    private Border? _background;
    private Border? _popupSurface;
    private global::Avalonia.Controls.TextBox? _editor;
    private global::Avalonia.Controls.TextBlock? _previewText;
    private IDisposable? _editorOpacity;
    private bool _highlighted;
    private int _previewIndex = -1;

    public ComboBox()
    {
        AddHandler(KeyDownEvent, OnKeyDownTunnel, RoutingStrategies.Tunnel);
        DropDownOpened += OnOpened;
        DropDownClosed += OnClosed;
        ContainerPrepared += (_, args) => UpdatePreviewStyle(args.Container, args.Index);
        ContainerClearing += (_, args) => ClearPreviewStyle(args.Container);
        Items.CollectionChanged += (_, _) =>
        {
            if (IsDropDownOpen) Preview(SelectedIndex, false);
        };
    }

    public ComboBoxSelectionChangedTrigger SelectionChangedTrigger
    {
        get => GetValue(SelectionChangedTriggerProperty);
        set => SetValue(SelectionChangedTriggerProperty, value);
    }

    public LightDismissOverlayMode LightDismissOverlayMode
    {
        get => GetValue(LightDismissOverlayModeProperty);
        set => SetValue(LightDismissOverlayModeProperty, value);
    }

    public ComboBoxTemplateSettings TemplateSettings { get; } = new();
    public bool IsSelectionBoxHighlighted => _highlighted;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ResetPopup();
        _background = e.NameScope.Find<Border>("PART_Background");
        _popupSurface = e.NameScope.Find<Border>("PART_PopupSurface");
        _editor = e.NameScope.Find<global::Avalonia.Controls.TextBox>("PART_EditableTextBox");
        _previewText = e.NameScope.Find<global::Avalonia.Controls.TextBlock>("PART_PreviewText");
        base.OnApplyTemplate(e);
    }

    private void OnOpened(object? sender, EventArgs args)
    {
        if (_popupSurface != null)
        {
            _popupSurface.LayoutUpdated -= OnPopupLayout;
            _popupSurface.LayoutUpdated += OnPopupLayout;
        }
        if (!IsKeyboardFocusWithin) Focus();
        Preview(SelectedIndex >= 0 ? SelectedIndex : NextEnabled(0, 1), false);
        UpdatePopup();
    }

    private void OnClosed(object? sender, EventArgs args) => ResetPopup();

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        SetCurrentValue(IsDropDownOpenProperty, false);
        ResetPopup();
        base.OnDetachedFromVisualTree(e);
    }

    private void ResetPopup()
    {
        if (_popupSurface != null) _popupSurface.LayoutUpdated -= OnPopupLayout;
        _surface.Close();
        _previewIndex = -1;
        ClearEditorPreview();
        foreach (var container in GetRealizedContainers()) ClearPreviewStyle(container);
        SetAndRaise(IsSelectionBoxHighlightedProperty, ref _highlighted, false);
    }

    private void OnPopupLayout(object? sender, EventArgs args) => UpdatePopup();

    private void UpdatePopup()
    {
        if (!IsDropDownOpen) return;
        SetAndRaise(IsSelectionBoxHighlightedProperty, ref _highlighted, IsKeyboardFocusWithin);
        if (_background == null || _popupSurface == null || !_popupSurface.IsAttachedToVisualTree() ||
            !_background.IsAttachedToVisualTree() || _popupSurface.Bounds.Height == 0) return;
        _surface.Update(this, _background, _popupSurface,
            ComboBoxHelper.GetKeepInteriorCornersSquare(this), LightDismissOverlayMode);

        var scale = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
        var center = _background.PointToScreen(new Point(0, _background.Bounds.Height / 2));
        var offset = (center.Y - _popupSurface.PointToScreen(default).Y) / scale - _popupSurface.Bounds.Height / 2;
        TemplateSettings.DropDownOffset = offset;
        TemplateSettings.DropDownClosedHeight = _background.Bounds.Height;
        TemplateSettings.DropDownOpenedHeight = _popupSurface.Bounds.Height;
        TemplateSettings.DropDownContentMinWidth = Math.Min(80, TopLevel.GetTopLevel(this)?.ClientSize.Width ?? 80);
        TemplateSettings.SelectedItemDirection = offset > 0 ? Primitives.AnimationDirection.Bottom : Primitives.AnimationDirection.Top;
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

    public string? DisplayMemberPath
    {
        get => GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    public event EventHandler<ComboBoxTextSubmittedEventArgs>? TextSubmitted;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsKeyboardFocusWithinProperty || change.Property == LightDismissOverlayModeProperty ||
            change.Property == ComboBoxHelper.KeepInteriorCornersSquareProperty || change.Property == CornerRadiusProperty)
            UpdatePopup();
        else if (change.Property == SelectedIndexProperty && IsDropDownOpen && SelectedIndex != _previewIndex)
            Preview(SelectedIndex, false);
        else if (change.Property == TextProperty && IsEditable && IsDropDownOpen)
        {
            ClearEditorPreview();
            _previewIndex = SelectedIndex;
        }
        else if (change.Property == IsEffectivelyEnabledProperty && !IsEffectivelyEnabled)
            SetCurrentValue(IsDropDownOpenProperty, false);
        else if (change.Property == HeaderProperty)
            FluentHeader.SetHeader(this, Header);
        else if (change.Property == HeaderTemplateProperty)
            FluentHeader.SetHeaderTemplate(this, HeaderTemplate);
        else if (change.Property == DescriptionProperty)
            FluentHeader.SetDescription(this, Description);
        else if (change.Property == DisplayMemberPathProperty)
        {
            var path = DisplayMemberPath;
            DisplayMemberBinding = string.IsNullOrWhiteSpace(path) ? null : new Binding(path);
        }
    }

    private int NextEnabled(int start, int step)
    {
        for (var i = start; i >= 0 && i < ItemCount; i += step)
        {
            var candidate = ContainerFromIndex(i) ?? ItemsView[i] as Control;
            if (candidate == null || candidate.IsEffectivelyEnabled && candidate.IsVisible && candidate.Focusable)
                return i;
        }
        return -1;
    }

    private void ClearEditorPreview()
    {
        if (_previewText != null) _previewText.IsVisible = false;
        _editorOpacity?.Dispose();
        _editorOpacity = null;
    }

    private void Preview(int index, bool keyboard)
    {
        ClearEditorPreview();
        _previewIndex = index;
        if (index >= 0 && index < ItemCount)
        {
            if (SelectionChangedTrigger == ComboBoxSelectionChangedTrigger.Always)
                SetCurrentValue(SelectedIndexProperty, index);
            if (keyboard)
            {
                ScrollIntoView(index);
                if (!IsEditable) ContainerFromIndex(index)?.Focus(NavigationMethod.Directional);
                else if (_editor != null && _previewText != null && index != SelectedIndex)
                {
                    var item = ItemsView[index];
                    _previewText.Text = item is ComboBoxItem entry ? entry.Content?.ToString() :
                        SuggestionText.Read(item, DisplayMemberPath);
                    _previewText.IsVisible = true;
                    _editorOpacity = _editor.SetValue(OpacityProperty, 0d, BindingPriority.Animation);
                }
            }
        }
        foreach (var control in GetRealizedContainers()) UpdatePreviewStyle(control, IndexFromContainer(control));
    }

    private static void ClearPreviewStyle(Control control)
    {
        control.Classes.Remove("winui-preview");
        control.Classes.Remove("winui-unselected");
    }

    private void UpdatePreviewStyle(Control control, int index)
    {
        var pending = IsDropDownOpen && _previewIndex >= 0 && _previewIndex != SelectedIndex;
        control.Classes.Set("winui-preview", pending && index == _previewIndex);
        control.Classes.Set("winui-unselected", pending && index == SelectedIndex);
    }

    private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        if (e.Handled || !IsEffectivelyEnabled) return;
        if (IsDropDownOpen && !e.KeyModifiers.HasFlag(KeyModifiers.Alt))
        {
            var step = e.Key is Key.Up or Key.End or Key.PageUp ? -1 : 1;
            if (e.Key is Key.Down or Key.Up or Key.PageDown or Key.PageUp ||
                !IsEditable && e.Key is Key.Home or Key.End)
            {
                var rowHeight = ContainerFromIndex(_previewIndex)?.Bounds.Height ?? 36;
                var rows = Math.Max(1, (int)(TemplateSettings.DropDownOpenedHeight / Math.Max(1, rowHeight)) - 1);
                var start = e.Key switch
                {
                    Key.Home => 0,
                    Key.End => ItemCount - 1,
                    Key.PageDown or Key.PageUp => Math.Clamp(_previewIndex + step * rows, 0, Math.Max(0, ItemCount - 1)),
                    _ => _previewIndex + step
                };
                var next = NextEnabled(start, step);
                if (next >= 0) Preview(next, true);
                e.Handled = true;
                return;
            }
            if (e.Key == Key.Escape || e.Key == Key.Tab)
            {
                SetCurrentValue(IsDropDownOpenProperty, false);
                Focus(NavigationMethod.Directional);
                e.Handled = e.Key == Key.Escape;
                return;
            }
            if ((e.Key == Key.Enter || !IsEditable && e.Key == Key.Space) && _previewIndex >= 0)
            {
                var deselect = e.KeyModifiers.HasFlag(KeyModifiers.Control) && _previewIndex == SelectedIndex;
                SetCurrentValue(SelectedIndexProperty, deselect ? -1 : _previewIndex);
                SetCurrentValue(IsDropDownOpenProperty, false);
                Focus(NavigationMethod.Directional);
                e.Handled = true;
                return;
            }
        }

        if (!IsEditable || e.Key != Key.Enter || e.Source is not Visual visual ||
            visual.FindAncestorOfType<global::Avalonia.Controls.TextBox>(includeSelf: true) == null) return;
        var args = new ComboBoxTextSubmittedEventArgs(Text);
        TextSubmitted?.Invoke(this, args);
        if (args.Handled) e.Handled = true;
    }
}
