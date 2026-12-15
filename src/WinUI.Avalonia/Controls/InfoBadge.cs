using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace WinUI.Avalonia.Controls;

using AvTextBlock = global::Avalonia.Controls.TextBlock;

public class InfoBadge : TemplatedControl
{
    public static readonly StyledProperty<int> ValueProperty =
        AvaloniaProperty.Register<InfoBadge, int>(nameof(Value), -1, validate: value => value >= -1);
    public static readonly StyledProperty<IconSource?> IconSourceProperty =
        AvaloniaProperty.Register<InfoBadge, IconSource?>(nameof(IconSource));

    public static readonly DirectProperty<InfoBadge, InfoBadgeTemplateSettings> TemplateSettingsProperty =
        AvaloniaProperty.RegisterDirect<InfoBadge, InfoBadgeTemplateSettings>(nameof(TemplateSettings), badge => badge.TemplateSettings);
    public InfoBadgeTemplateSettings TemplateSettings { get; } = new();
    private Border? _root;
    private AvTextBlock? _valueText;
    private Viewbox? _icon;

    public int Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public IconSource? IconSource
    {
        get => GetValue(IconSourceProperty);
        set => SetValue(IconSourceProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _root = e.NameScope.Find<Border>("PART_Root");
        _valueText = e.NameScope.Find<AvTextBlock>("PART_Value");
        _icon = e.NameScope.Find<Viewbox>("PART_Icon");
        UpdateVisualState();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IconSourceProperty) TemplateSettings.IconElement = IconSource?.CreateIconElement();
        if (change.Property == ValueProperty || change.Property == IconSourceProperty || change.Property == BackgroundProperty || change.Property == ForegroundProperty)
            UpdateVisualState();
    }

    private void UpdateVisualState()
    {
        if (_root is null || _valueText is null || _icon is null)
            return;

        _icon.IsVisible = Value < 0 && IconSource != null;
        TemplateSettings.InfoBadgeCornerRadius = new CornerRadius(Value < 0 && IconSource == null ? 2 : 8);
        if (Value >= 0)
        {
            _root.Width = double.NaN;
            _root.MinWidth = 16;
            _root.Height = 16;
            _root.Padding = new Thickness(4, 0);
            _root.CornerRadius = new CornerRadius(8);
            _valueText.Text = Value.ToString();
            _valueText.IsVisible = true;
            return;
        }

        if (IconSource is not null)
        {
            _root.Width = 16;
            _root.MinWidth = 16;
            _root.Height = 16;
            _root.Padding = default;
            _root.CornerRadius = new CornerRadius(8);
            _valueText.IsVisible = false;
            return;
        }

        _icon.IsVisible = false;
        _root.Width = 4;
        _root.MinWidth = 4;
        _root.Height = 4;
        _root.Padding = default;
        _root.CornerRadius = new CornerRadius(2);
        _valueText.IsVisible = false;
    }
}
