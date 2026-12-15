using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using System.Windows.Input;

namespace WinUI.Avalonia.Controls;

public sealed class TitleBarTemplateSettings : AvaloniaObject
{
    public static readonly DirectProperty<TitleBarTemplateSettings, IconElement?> IconElementProperty =
        AvaloniaProperty.RegisterDirect<TitleBarTemplateSettings, IconElement?>(nameof(IconElement), settings => settings.IconElement);

    private IconElement? _icon;
    public IconElement? IconElement
    {
        get => _icon;
        internal set => SetAndRaise(IconElementProperty, ref _icon, value);
    }
}

public class TitleBar : TemplatedControl
{
    public static readonly StyledProperty<object?> TitleProperty =
        AvaloniaProperty.Register<TitleBar, object?>(nameof(Title));

    public static readonly StyledProperty<string?> SubtitleProperty =
        AvaloniaProperty.Register<TitleBar, string?>(nameof(Subtitle));

    public static readonly StyledProperty<IconSource?> IconSourceProperty =
        AvaloniaProperty.Register<TitleBar, IconSource?>(nameof(IconSource));

    public static readonly StyledProperty<bool> IsBackButtonVisibleProperty =
        AvaloniaProperty.Register<TitleBar, bool>(nameof(IsBackButtonVisible));

    public static readonly StyledProperty<bool> IsPaneToggleButtonVisibleProperty =
        AvaloniaProperty.Register<TitleBar, bool>(nameof(IsPaneToggleButtonVisible));

    public static readonly StyledProperty<bool> IsBackButtonEnabledProperty =
        AvaloniaProperty.Register<TitleBar, bool>(nameof(IsBackButtonEnabled), true);

    public static readonly StyledProperty<ICommand?> BackButtonCommandProperty =
        AvaloniaProperty.Register<TitleBar, ICommand?>(nameof(BackButtonCommand));

    public static readonly StyledProperty<ICommand?> PaneToggleCommandProperty =
        AvaloniaProperty.Register<TitleBar, ICommand?>(nameof(PaneToggleCommand));

    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<TitleBar, object?>(nameof(Content));

    public static readonly StyledProperty<object?> LeftHeaderProperty =
        AvaloniaProperty.Register<TitleBar, object?>(nameof(LeftHeader));

    public static readonly StyledProperty<object?> RightHeaderProperty =
        AvaloniaProperty.Register<TitleBar, object?>(nameof(RightHeader));

    public static readonly StyledProperty<bool> AutoRefreshDragRegionsProperty =
        AvaloniaProperty.Register<TitleBar, bool>(nameof(AutoRefreshDragRegions), true);

    public static readonly StyledProperty<bool> IsSystemCaptionButtonsVisibleProperty =
        AvaloniaProperty.Register<TitleBar, bool>(nameof(IsSystemCaptionButtonsVisible));

    public static readonly StyledProperty<bool> IsMinimizeButtonVisibleProperty =
        AvaloniaProperty.Register<TitleBar, bool>(nameof(IsMinimizeButtonVisible), true);

    public static readonly StyledProperty<bool> IsMaximizeButtonVisibleProperty =
        AvaloniaProperty.Register<TitleBar, bool>(nameof(IsMaximizeButtonVisible), true);

    public static readonly StyledProperty<bool> IsCloseButtonVisibleProperty =
        AvaloniaProperty.Register<TitleBar, bool>(nameof(IsCloseButtonVisible), true);

    public static readonly AttachedProperty<bool?> IsDragRegionProperty =
        AvaloniaProperty.RegisterAttached<TitleBar, Control, bool?>("IsDragRegion");

    public static readonly StyledProperty<global::Avalonia.Controls.Templates.IDataTemplate?> ContentTemplateProperty =
        AvaloniaProperty.Register<TitleBar, global::Avalonia.Controls.Templates.IDataTemplate?>(nameof(ContentTemplate));

    public object? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Subtitle
    {
        get => GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public IconSource? IconSource
    {
        get => GetValue(IconSourceProperty);
        set => SetValue(IconSourceProperty, value);
    }

    public bool IsBackButtonVisible
    {
        get => GetValue(IsBackButtonVisibleProperty);
        set => SetValue(IsBackButtonVisibleProperty, value);
    }

    public bool IsPaneToggleButtonVisible
    {
        get => GetValue(IsPaneToggleButtonVisibleProperty);
        set => SetValue(IsPaneToggleButtonVisibleProperty, value);
    }

    public bool IsBackButtonEnabled
    {
        get => GetValue(IsBackButtonEnabledProperty);
        set => SetValue(IsBackButtonEnabledProperty, value);
    }

    public ICommand? BackButtonCommand
    {
        get => GetValue(BackButtonCommandProperty);
        set => SetValue(BackButtonCommandProperty, value);
    }

    public ICommand? PaneToggleCommand
    {
        get => GetValue(PaneToggleCommandProperty);
        set => SetValue(PaneToggleCommandProperty, value);
    }

    public object? LeftHeader
    {
        get => GetValue(LeftHeaderProperty);
        set => SetValue(LeftHeaderProperty, value);
    }

    public object? RightHeader
    {
        get => GetValue(RightHeaderProperty);
        set => SetValue(RightHeaderProperty, value);
    }

    public bool AutoRefreshDragRegions
    {
        get => GetValue(AutoRefreshDragRegionsProperty);
        set => SetValue(AutoRefreshDragRegionsProperty, value);
    }

    public bool IsSystemCaptionButtonsVisible
    {
        get => GetValue(IsSystemCaptionButtonsVisibleProperty);
        set => SetValue(IsSystemCaptionButtonsVisibleProperty, value);
    }

    public bool IsMinimizeButtonVisible
    {
        get => GetValue(IsMinimizeButtonVisibleProperty);
        set => SetValue(IsMinimizeButtonVisibleProperty, value);
    }

    public bool IsMaximizeButtonVisible
    {
        get => GetValue(IsMaximizeButtonVisibleProperty);
        set => SetValue(IsMaximizeButtonVisibleProperty, value);
    }

    public bool IsCloseButtonVisible
    {
        get => GetValue(IsCloseButtonVisibleProperty);
        set => SetValue(IsCloseButtonVisibleProperty, value);
    }

    public static bool? GetIsDragRegion(Control element) => element.GetValue(IsDragRegionProperty);

    public static void SetIsDragRegion(Control element, bool? value) => element.SetValue(IsDragRegionProperty, value);

    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    public global::Avalonia.Controls.Templates.IDataTemplate? ContentTemplate
    {
        get => GetValue(ContentTemplateProperty);
        set => SetValue(ContentTemplateProperty, value);
    }

    public event EventHandler<RoutedEventArgs>? BackRequested;
    public event EventHandler<RoutedEventArgs>? PaneToggleRequested;

    private Window? _window;
    private Button? _minimizeButton;
    private Button? _maximizeButton;
    private Button? _closeButton;
    private FontIcon? _maximizeGlyph;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _window = TopLevel.GetTopLevel(this) as Window;
        if (_window is not null)
            _window.PropertyChanged += OnWindowPropertyChanged;
        UpdateMaximizeGlyph();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_window is not null)
            _window.PropertyChanged -= OnWindowPropertyChanged;
        _interactive.Clear();
        _regionsDirty = true;
        _window = null;
        base.OnDetachedFromVisualTree(e);
    }

    private Button? _backButton;
    private Button? _paneButton;
    private IconSourceElement? _icon;
    private readonly HashSet<Visual> _interactive = new();
    private bool _regionsDirty = true;
    public TitleBarTemplateSettings TemplateSettings { get; } = new();

    static TitleBar()
    {
        IsDragRegionProperty.Changed.AddClassHandler<Control>((element, _) =>
        {
            if (element.FindAncestorOfType<TitleBar>() is { } bar)
                bar._regionsDirty = true;
        });
    }

    public TitleBar()
    {
        AddHandler(PointerPressedEvent, HandlePress, RoutingStrategies.Tunnel);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        void Bind(ref Button? field, string name, EventHandler<RoutedEventArgs> handler)
        {
            if (field != null) field.Click -= handler;
            field = e.NameScope.Find<Button>(name);
            if (field != null) field.Click += handler;
        }
        Bind(ref _backButton, "PART_BackButton", OnBackClick);
        Bind(ref _paneButton, "PART_PaneToggleButton", OnPaneClick);
        Bind(ref _minimizeButton, "PART_MinimizeButton", OnMinimizeClick);
        Bind(ref _maximizeButton, "PART_MaximizeButton", OnMaximizeClick);
        Bind(ref _closeButton, "PART_CloseButton", OnCloseClick);
        _maximizeGlyph = e.NameScope.Find<FontIcon>("PART_MaximizeGlyph");
        if (_icon != null) _icon.PropertyChanged -= OnIconChanged;
        _icon = e.NameScope.Find<IconSourceElement>("PART_Icon");
        if (_icon != null) _icon.PropertyChanged += OnIconChanged;
        TemplateSettings.IconElement = _icon?.Child as IconElement;
        _regionsDirty = true;
        UpdateMaximizeGlyph();
    }

    private void OnIconChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Decorator.ChildProperty) TemplateSettings.IconElement = _icon?.Child as IconElement;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ContentProperty || change.Property == ContentTemplateProperty ||
            change.Property == LeftHeaderProperty || change.Property == RightHeaderProperty ||
            change.Property == AutoRefreshDragRegionsProperty || change.Property == IsBackButtonVisibleProperty ||
            change.Property == IsPaneToggleButtonVisibleProperty || change.Property == IsSystemCaptionButtonsVisibleProperty ||
            change.Property == IsMaximizeButtonVisibleProperty || change.Property == IsMinimizeButtonVisibleProperty ||
            change.Property == IsCloseButtonVisibleProperty)
        {
            _interactive.Clear();
            _regionsDirty = true;
        }
    }

    private void HandlePress(object? sender, PointerPressedEventArgs e)
    {
        if (_window is not { } window || e.Handled || e.Source is not Visual source ||
            e.GetCurrentPoint(this).Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed ||
            !CanDragFrom(source)) return;
        if (e.ClickCount == 2)
        {
            if (!window.CanResize || !IsMaximizeButtonVisible) return;
            OnMaximizeClick(this, e);
        }
        else window.BeginMoveDrag(e);
        e.Handled = true;
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        Classes.Set("compact", e.NewSize.Width < 400);
        Classes.Set("narrow", e.NewSize.Width < 320);
        _regionsDirty = true;
    }

    public void RecomputeDragRegions()
    {
        UpdateLayout();
        RebuildRegions();
    }

    private void RebuildRegions()
    {
        _interactive.Clear();
        Collect(this, false);
        _regionsDirty = false;

        void Collect(Visual element, bool drag)
        {
            if (!element.IsVisible || element is Control { IsHitTestVisible: false }) return;
            if (element is Control control && element != this)
            {
                bool? explicitDrag = GetIsDragRegion(control);
                if (explicitDrag == false || ReferenceEquals(element, LeftHeader) || ReferenceEquals(element, RightHeader))
                {
                    _interactive.Add(element);
                    return;
                }
                if (explicitDrag == true)
                {
                    if (control is TemplatedControl) return;
                    drag = true;
                }
                if (!drag && control.IsEffectivelyEnabled && (control is TemplatedControl || control.Focusable))
                {
                    _interactive.Add(element);
                    return;
                }
            }
            foreach (var child in element.GetVisualChildren()) Collect(child, drag);
        }
    }

    internal bool CanDragFrom(Visual source)
    {
        // Avalonia supplies the hit visual, so no native rectangle cache or per-frame walk is needed.
        if (_regionsDirty || AutoRefreshDragRegions) RebuildRegions();
        for (Visual? element = source; element != null; element = element.GetVisualParent())
        {
            if (element == this) return true;
            if (_interactive.Contains(element)) return false;
        }
        return false;
    }

    private void OnBackClick(object? sender, RoutedEventArgs e)
    {
        if (BackButtonCommand is { } command && command.CanExecute(null)) command.Execute(null);
        BackRequested?.Invoke(this, e);
    }

    private void OnPaneClick(object? sender, RoutedEventArgs e)
    {
        if (PaneToggleCommand is { } command && command.CanExecute(null)) command.Execute(null);
        PaneToggleRequested?.Invoke(this, e);
    }

    private void OnMinimizeClick(object? sender, RoutedEventArgs e)
    {
        if (_window is not null)
            _window.WindowState = WindowState.Minimized;
    }

    private void OnMaximizeClick(object? sender, RoutedEventArgs e)
    {
        if (_window is not { CanResize: true })
            return;
        _window.WindowState = _window.WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => _window?.Close();

    private void OnWindowPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Window.WindowStateProperty)
            UpdateMaximizeGlyph();
    }

    private void UpdateMaximizeGlyph()
    {
        if (_maximizeGlyph is not null)
            _maximizeGlyph.Glyph = _window?.WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
    }
}
