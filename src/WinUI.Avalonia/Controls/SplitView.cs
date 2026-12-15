using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public enum SplitViewDisplayMode { Overlay, Inline, CompactOverlay, CompactInline }
public enum SplitViewPanePlacement { Left, Right }

public sealed class SplitViewPaneClosingEventArgs : EventArgs
{
    public bool Cancel { get; set; }
}

public partial class SplitView : ContentControl
{
    public static readonly StyledProperty<double> CompactPaneLengthProperty =
        AvaloniaProperty.Register<SplitView, double>(nameof(CompactPaneLength), 48, validate: ValidLength);
    public static readonly StyledProperty<double> OpenPaneLengthProperty =
        AvaloniaProperty.Register<SplitView, double>(nameof(OpenPaneLength), 320, validate: ValidLength);
    public static readonly StyledProperty<SplitViewDisplayMode> DisplayModeProperty =
        AvaloniaProperty.Register<SplitView, SplitViewDisplayMode>(nameof(DisplayMode));
    public static readonly StyledProperty<SplitViewPanePlacement> PanePlacementProperty =
        AvaloniaProperty.Register<SplitView, SplitViewPanePlacement>(nameof(PanePlacement));
    public static readonly StyledProperty<LightDismissOverlayMode> LightDismissOverlayModeProperty =
        AvaloniaProperty.Register<SplitView, LightDismissOverlayMode>(nameof(LightDismissOverlayMode));
    public static readonly StyledProperty<bool> IsPaneOpenProperty =
        AvaloniaProperty.Register<SplitView, bool>(nameof(IsPaneOpen), defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<Control?> PaneProperty =
        AvaloniaProperty.Register<SplitView, Control?>(nameof(Pane));
    public static readonly StyledProperty<IBrush?> PaneBackgroundProperty =
        AvaloniaProperty.Register<SplitView, IBrush?>(nameof(PaneBackground));
    public static readonly DirectProperty<SplitView, Primitives.SplitViewTemplateSettings> TemplateSettingsProperty =
        AvaloniaProperty.RegisterDirect<SplitView, Primitives.SplitViewTemplateSettings>(nameof(TemplateSettings), s => s.TemplateSettings);

    public SplitView() => TemplateSettings.Update(OpenPaneLength, CompactPaneLength);

    private static bool ValidLength(double value) => double.IsFinite(value) && value >= 0;

    public double CompactPaneLength
    {
        get => GetValue(CompactPaneLengthProperty);
        set => SetValue(CompactPaneLengthProperty, value);
    }

    public double OpenPaneLength
    {
        get => GetValue(OpenPaneLengthProperty);
        set => SetValue(OpenPaneLengthProperty, value);
    }

    public SplitViewDisplayMode DisplayMode
    {
        get => GetValue(DisplayModeProperty);
        set => SetValue(DisplayModeProperty, value);
    }

    public SplitViewPanePlacement PanePlacement
    {
        get => GetValue(PanePlacementProperty);
        set => SetValue(PanePlacementProperty, value);
    }

    public LightDismissOverlayMode LightDismissOverlayMode
    {
        get => GetValue(LightDismissOverlayModeProperty);
        set => SetValue(LightDismissOverlayModeProperty, value);
    }

    public bool IsPaneOpen
    {
        get => GetValue(IsPaneOpenProperty);
        set => SetValue(IsPaneOpenProperty, value);
    }

    public Control? Pane
    {
        get => GetValue(PaneProperty);
        set => SetValue(PaneProperty, value);
    }

    public IBrush? PaneBackground
    {
        get => GetValue(PaneBackgroundProperty);
        set => SetValue(PaneBackgroundProperty, value);
    }

    public Primitives.SplitViewTemplateSettings TemplateSettings { get; } = new();

    public event EventHandler? PaneOpening;
    public event EventHandler? PaneOpened;
    public event EventHandler<SplitViewPaneClosingEventArgs>? PaneClosing;
    public event EventHandler? PaneClosed;

    private Border? _pane, _dismiss;
    private Panel? _body;
    private bool _requestingClose;
    private bool IsOverlay => DisplayMode is SplitViewDisplayMode.Overlay or SplitViewDisplayMode.CompactOverlay;
    private bool IsCompact => DisplayMode is SplitViewDisplayMode.CompactInline or SplitViewDisplayMode.CompactOverlay;

    protected override bool RegisterContentPresenter(ContentPresenter presenter) =>
        presenter.Name == "PART_PanePresenter" || base.RegisterContentPresenter(presenter);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        StopMotion();
        if (_dismiss != null)
            _dismiss.PointerPressed -= OnDismiss;
        base.OnApplyTemplate(e);
        _pane = e.NameScope.Find<Border>("PART_PaneRoot");
        _body = e.NameScope.Find<Panel>("PART_ContentRoot");
        _dismiss = e.NameScope.Find<Border>("PART_LightDismissLayer");
        if (_dismiss != null)
            _dismiss.PointerPressed += OnDismiss;
        SyncLayout();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        SyncLayout();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopMotion();
        WatchDismissal(null);
        _previousFocus = null;
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var property = change.Property;
        if (property == PaneProperty)
        {
            if (change.OldValue is Control old) LogicalChildren.Remove(old);
            if (change.NewValue is Control pane) LogicalChildren.Add(pane);
        }
        else if (property == IsPaneOpenProperty)
        {
            var opening = change.GetNewValue<bool>();
            if (opening) PaneOpening?.Invoke(this, EventArgs.Empty);
            else if (!_requestingClose)
            {
                // A binding or application has already set IsPaneOpen. Only user-initiated
                // dismissals consult Cancel before committing the property change.
                PaneClosing?.Invoke(this, new SplitViewPaneClosingEventArgs());
            }
            if (opening == IsPaneOpen) Transition(opening);
        }
        else if (property == OpenPaneLengthProperty || property == CompactPaneLengthProperty ||
                 property == DisplayModeProperty || property == PanePlacementProperty ||
                 property == LightDismissOverlayModeProperty)
        {
            TemplateSettings.Update(OpenPaneLength, CompactPaneLength);
            SyncLayout();
        }
    }

    private void RequestClose()
    {
        if (_requestingClose || !IsPaneOpen || !IsOverlay) return;
        _requestingClose = true;
        try
        {
            var args = new SplitViewPaneClosingEventArgs();
            PaneClosing?.Invoke(this, args);
            if (!args.Cancel && IsOverlay) SetCurrentValue(IsPaneOpenProperty, false);
        }
        finally { _requestingClose = false; }
    }
}
