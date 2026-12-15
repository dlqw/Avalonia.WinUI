using Avalonia;

namespace WinUI.Avalonia.Controls.Primitives;

public sealed class ToggleSwitchTemplateSettings : AvaloniaObject
{
    public static readonly DirectProperty<ToggleSwitchTemplateSettings, double> KnobCurrentToOffOffsetProperty =
        AvaloniaProperty.RegisterDirect<ToggleSwitchTemplateSettings, double>(nameof(KnobCurrentToOffOffset), s => s.KnobCurrentToOffOffset);
    public static readonly DirectProperty<ToggleSwitchTemplateSettings, double> KnobCurrentToOnOffsetProperty =
        AvaloniaProperty.RegisterDirect<ToggleSwitchTemplateSettings, double>(nameof(KnobCurrentToOnOffset), s => s.KnobCurrentToOnOffset);
    public static readonly DirectProperty<ToggleSwitchTemplateSettings, double> KnobOffToOnOffsetProperty =
        AvaloniaProperty.RegisterDirect<ToggleSwitchTemplateSettings, double>(nameof(KnobOffToOnOffset), s => s.KnobOffToOnOffset);
    public static readonly DirectProperty<ToggleSwitchTemplateSettings, double> KnobOnToOffOffsetProperty =
        AvaloniaProperty.RegisterDirect<ToggleSwitchTemplateSettings, double>(nameof(KnobOnToOffOffset), s => s.KnobOnToOffOffset);
    public static readonly DirectProperty<ToggleSwitchTemplateSettings, double> CurtainCurrentToOffOffsetProperty =
        AvaloniaProperty.RegisterDirect<ToggleSwitchTemplateSettings, double>(nameof(CurtainCurrentToOffOffset), s => s.CurtainCurrentToOffOffset);
    public static readonly DirectProperty<ToggleSwitchTemplateSettings, double> CurtainCurrentToOnOffsetProperty =
        AvaloniaProperty.RegisterDirect<ToggleSwitchTemplateSettings, double>(nameof(CurtainCurrentToOnOffset), s => s.CurtainCurrentToOnOffset);
    public static readonly DirectProperty<ToggleSwitchTemplateSettings, double> CurtainOffToOnOffsetProperty =
        AvaloniaProperty.RegisterDirect<ToggleSwitchTemplateSettings, double>(nameof(CurtainOffToOnOffset), s => s.CurtainOffToOnOffset);
    public static readonly DirectProperty<ToggleSwitchTemplateSettings, double> CurtainOnToOffOffsetProperty =
        AvaloniaProperty.RegisterDirect<ToggleSwitchTemplateSettings, double>(nameof(CurtainOnToOffOffset), s => s.CurtainOnToOffOffset);

    private double _knobRange, _curtainRange;
    private double _knobToOff, _knobToOn, _curtainToOff, _curtainToOn;

    public double KnobCurrentToOffOffset => _knobToOff;
    public double KnobCurrentToOnOffset => _knobToOn;
    public double KnobOffToOnOffset => -_knobRange;
    public double KnobOnToOffOffset => _knobRange;
    public double CurtainCurrentToOffOffset => _curtainToOff;
    public double CurtainCurrentToOnOffset => _curtainToOn;
    public double CurtainOffToOnOffset => -_curtainRange;
    public double CurtainOnToOffOffset => _curtainRange;

    internal void SetRanges(double knob, double curtain)
    {
        if (knob != _knobRange)
        {
            var old = _knobRange;
            _knobRange = knob;
            RaisePropertyChanged(KnobOnToOffOffsetProperty, old, knob);
            RaisePropertyChanged(KnobOffToOnOffsetProperty, -old, -knob);
        }
        if (curtain != _curtainRange)
        {
            var old = _curtainRange;
            _curtainRange = curtain;
            RaisePropertyChanged(CurtainOnToOffOffsetProperty, old, curtain);
            RaisePropertyChanged(CurtainOffToOnOffsetProperty, -old, -curtain);
        }
    }

    internal void SetProgress(double progress)
    {
        SetAndRaise(KnobCurrentToOffOffsetProperty, ref _knobToOff, _knobRange * progress);
        SetAndRaise(KnobCurrentToOnOffsetProperty, ref _knobToOn, _knobRange * (progress - 1));
        SetAndRaise(CurtainCurrentToOffOffsetProperty, ref _curtainToOff, _curtainRange * progress);
        SetAndRaise(CurtainCurrentToOnOffsetProperty, ref _curtainToOn, _curtainRange * (progress - 1));
    }
}
