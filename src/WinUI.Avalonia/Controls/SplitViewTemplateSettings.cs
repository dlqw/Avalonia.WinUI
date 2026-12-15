using Avalonia;
using Avalonia.Controls;

namespace WinUI.Avalonia.Controls.Primitives;

public sealed class SplitViewTemplateSettings : AvaloniaObject
{
    public static readonly DirectProperty<SplitViewTemplateSettings, double> OpenPaneLengthProperty =
        AvaloniaProperty.RegisterDirect<SplitViewTemplateSettings, double>(nameof(OpenPaneLength), s => s.OpenPaneLength);
    public static readonly DirectProperty<SplitViewTemplateSettings, double> NegativeOpenPaneLengthProperty =
        AvaloniaProperty.RegisterDirect<SplitViewTemplateSettings, double>(nameof(NegativeOpenPaneLength), s => s.NegativeOpenPaneLength);
    public static readonly DirectProperty<SplitViewTemplateSettings, double> OpenPaneLengthMinusCompactLengthProperty =
        AvaloniaProperty.RegisterDirect<SplitViewTemplateSettings, double>(nameof(OpenPaneLengthMinusCompactLength), s => s.OpenPaneLengthMinusCompactLength);
    public static readonly DirectProperty<SplitViewTemplateSettings, double> NegativeOpenPaneLengthMinusCompactLengthProperty =
        AvaloniaProperty.RegisterDirect<SplitViewTemplateSettings, double>(nameof(NegativeOpenPaneLengthMinusCompactLength), s => s.NegativeOpenPaneLengthMinusCompactLength);
    public static readonly DirectProperty<SplitViewTemplateSettings, GridLength> OpenPaneGridLengthProperty =
        AvaloniaProperty.RegisterDirect<SplitViewTemplateSettings, GridLength>(nameof(OpenPaneGridLength), s => s.OpenPaneGridLength);
    public static readonly DirectProperty<SplitViewTemplateSettings, GridLength> CompactPaneGridLengthProperty =
        AvaloniaProperty.RegisterDirect<SplitViewTemplateSettings, GridLength>(nameof(CompactPaneGridLength), s => s.CompactPaneGridLength);

    private double _open, _compact;

    public double OpenPaneLength => _open;
    public double NegativeOpenPaneLength => -_open;
    public double OpenPaneLengthMinusCompactLength => _open - _compact;
    public double NegativeOpenPaneLengthMinusCompactLength => _compact - _open;
    public GridLength OpenPaneGridLength => new GridLength(_open);
    public GridLength CompactPaneGridLength => new GridLength(_compact);

    internal void Update(double open, double compact)
    {
        double previous = _open, oldCompact = _compact;
        _open = open;
        _compact = compact;
        if (previous != open)
        {
            RaisePropertyChanged(OpenPaneLengthProperty, previous, open);
            RaisePropertyChanged(NegativeOpenPaneLengthProperty, -previous, -open);
            RaisePropertyChanged(OpenPaneGridLengthProperty, new GridLength(previous), OpenPaneGridLength);
        }
        if (oldCompact != compact)
            RaisePropertyChanged(CompactPaneGridLengthProperty, new GridLength(oldCompact), CompactPaneGridLength);

        var oldDelta = previous - oldCompact;
        if (oldDelta == open - compact) return;
        RaisePropertyChanged(OpenPaneLengthMinusCompactLengthProperty, oldDelta, open - compact);
        RaisePropertyChanged(NegativeOpenPaneLengthMinusCompactLengthProperty, -oldDelta, compact - open);
    }
}
