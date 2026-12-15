using Avalonia;
using Avalonia.Controls;

namespace WinUI.Avalonia.Controls;

public sealed class NavigationViewItemPresenterTemplateSettings : AvaloniaObject
{
    public static readonly DirectProperty<NavigationViewItemPresenterTemplateSettings, double> IconWidthProperty =
        AvaloniaProperty.RegisterDirect<NavigationViewItemPresenterTemplateSettings, double>(nameof(IconWidth), s => s.IconWidth);

    private double _iconWidth;
    public double IconWidth
    {
        get => _iconWidth;
        internal set => SetAndRaise(IconWidthProperty, ref _iconWidth, value);
    }

    public static readonly DirectProperty<NavigationViewItemPresenterTemplateSettings, double> SmallerIconWidthProperty =
        AvaloniaProperty.RegisterDirect<NavigationViewItemPresenterTemplateSettings, double>(nameof(SmallerIconWidth), s => s.SmallerIconWidth);

    private double _smallerIconWidth;
    public double SmallerIconWidth
    {
        get => _smallerIconWidth;
        internal set => SetAndRaise(SmallerIconWidthProperty, ref _smallerIconWidth, value);
    }
}

public class NavigationViewItemPresenter : ContentControl
{
    public static readonly DirectProperty<NavigationViewItemPresenter, NavigationViewItemPresenterTemplateSettings> TemplateSettingsProperty =
        AvaloniaProperty.RegisterDirect<NavigationViewItemPresenter, NavigationViewItemPresenterTemplateSettings>(
            nameof(TemplateSettings), presenter => presenter.TemplateSettings);
    public NavigationViewItemPresenterTemplateSettings TemplateSettings { get; } = new();

    public static readonly StyledProperty<IconElement?> IconProperty =
        AvaloniaProperty.Register<NavigationViewItemPresenter, IconElement?>(nameof(Icon));

    public IconElement? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public static readonly StyledProperty<object?> InfoBadgeProperty =
        AvaloniaProperty.Register<NavigationViewItemPresenter, object?>(nameof(InfoBadge));

    public object? InfoBadge
    {
        get => GetValue(InfoBadgeProperty);
        set => SetValue(InfoBadgeProperty, value);
    }

    public static readonly StyledProperty<double> CompactPaneLengthProperty =
        AvaloniaProperty.Register<NavigationViewItemPresenter, double>(nameof(CompactPaneLength), 48d);

    public double CompactPaneLength
    {
        get => GetValue(CompactPaneLengthProperty);
        set => SetValue(CompactPaneLengthProperty, value);
    }

    public NavigationViewItemPresenter() => UpdateWidths();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IconProperty) PseudoClasses.Set(":hasicon", Icon != null);
        if (change.Property == CompactPaneLengthProperty) UpdateWidths();
    }

    private void UpdateWidths()
    {
        TemplateSettings.IconWidth = Math.Max(0, CompactPaneLength);
        TemplateSettings.SmallerIconWidth = Math.Max(0, CompactPaneLength - 8);
    }
}
