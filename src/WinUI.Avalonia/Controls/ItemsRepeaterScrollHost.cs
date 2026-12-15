using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace WinUI.Avalonia.Controls;

/// <summary>
/// Hosts an explicit WinUI ScrollViewer, or provides one when an ItemsRepeater
/// is assigned directly. Only the active viewer participates in anchoring.
/// </summary>
public class ItemsRepeaterScrollHost : ContentControl
{
    public static readonly StyledProperty<double> HorizontalAnchorRatioProperty =
        AvaloniaProperty.Register<ItemsRepeaterScrollHost, double>(nameof(HorizontalAnchorRatio));
    public static readonly StyledProperty<double> VerticalAnchorRatioProperty =
        AvaloniaProperty.Register<ItemsRepeaterScrollHost, double>(nameof(VerticalAnchorRatio));
    public static readonly DirectProperty<ItemsRepeaterScrollHost, ScrollViewer?> ScrollViewerProperty =
        AvaloniaProperty.RegisterDirect<ItemsRepeaterScrollHost, ScrollViewer?>(nameof(ScrollViewer),
            h => h.ScrollViewer, (h, value) => h.ScrollViewer = value);
    public static readonly DirectProperty<ItemsRepeaterScrollHost, Control?> CurrentAnchorProperty =
        AvaloniaProperty.RegisterDirect<ItemsRepeaterScrollHost, Control?>(nameof(CurrentAnchor), h => h.CurrentAnchor);

    private ScrollViewer? _viewer;
    private Control? _anchor;

    public double HorizontalAnchorRatio
    {
        get => GetValue(HorizontalAnchorRatioProperty);
        set => SetValue(HorizontalAnchorRatioProperty, value);
    }

    public double VerticalAnchorRatio
    {
        get => GetValue(VerticalAnchorRatioProperty);
        set => SetValue(VerticalAnchorRatioProperty, value);
    }

    public ScrollViewer? ScrollViewer
    {
        get => _viewer;
        set => SetCurrentValue(ContentProperty, value);
    }

    public Control? CurrentAnchor => _anchor;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        SetViewer(Content as ScrollViewer ?? e.NameScope.Find<ScrollViewer>("PART_ScrollViewer"));
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ContentProperty)
        {
            if (change.OldValue is ScrollViewer || change.NewValue is ScrollViewer)
            {
                PseudoClasses.Set(":explicit", Content is ScrollViewer);
                SetViewer(Content as ScrollViewer);
            }
        }
        else if (change.Property == HorizontalAnchorRatioProperty || change.Property == VerticalAnchorRatioProperty)
            _viewer?.ConfigureAnchoring();
    }

    private void SetViewer(ScrollViewer? next)
    {
        if (_viewer == next) return;
        _viewer?.SetRepeaterHost(null);
        SetAndRaise(ScrollViewerProperty, ref _viewer, next);
        _viewer?.SetRepeaterHost(this);
        UpdateAnchor(_viewer?.CurrentAnchor);
    }

    internal void UpdateAnchor(Control? anchor) => SetAndRaise(CurrentAnchorProperty, ref _anchor, anchor);
}

public partial class ScrollViewer
{
    internal ItemsRepeaterScrollHost? RepeaterHost { get; private set; }

    internal void SetRepeaterHost(ItemsRepeaterScrollHost? host)
    {
        RepeaterHost = host;
        ConfigureAnchoring();
    }

    internal void ConfigureAnchoring()
    {
        if (_host == null) return;
        static double Normalize(double? ratio, double fallback) => ratio is >= 0 and <= 1 ? ratio.Value : fallback;
        var horizontal = Normalize(RepeaterHost?.HorizontalAnchorRatio, HorizontalAnchorRatio);
        var vertical = Normalize(RepeaterHost?.VerticalAnchorRatio, VerticalAnchorRatio);
        if (_host.HorizontalAnchorRatio == horizontal && _host.VerticalAnchorRatio == vertical) return;
        _host.HorizontalAnchorRatio = horizontal;
        _host.VerticalAnchorRatio = vertical;
        _host.ResetAnchor();
    }
}
