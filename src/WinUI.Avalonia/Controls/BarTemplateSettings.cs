using System.ComponentModel;
using Avalonia;

namespace WinUI.Avalonia.Controls;

/// <summary>Raises one notification per layout snapshot, after all dependent values are available.</summary>
public abstract class BarTemplateSettings : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void NotifyLayoutChanged() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
}

public sealed class AppBarTemplateSettings : BarTemplateSettings
{
    public Rect ClipRect { get; private set; }
    public Thickness CompactRootMargin { get; private set; }
    public Thickness MinimalRootMargin { get; private set; }
    public Thickness HiddenRootMargin { get; private set; }
    public double CompactVerticalDelta => 48 - ClipRect.Height;
    public double MinimalVerticalDelta => 24 - ClipRect.Height;
    public double HiddenVerticalDelta => -ClipRect.Height;
    public double NegativeCompactVerticalDelta => -CompactVerticalDelta;
    public double NegativeMinimalVerticalDelta => -MinimalVerticalDelta;
    public double NegativeHiddenVerticalDelta => -HiddenVerticalDelta;

    internal void Update(Size content, bool upward)
    {
        if (ClipRect.Size == content && _upward == upward) return;
        ClipRect = new Rect(content);
        _upward = upward;
        CompactRootMargin = Margin(CompactVerticalDelta);
        MinimalRootMargin = Margin(MinimalVerticalDelta);
        HiddenRootMargin = Margin(HiddenVerticalDelta);
        NotifyLayoutChanged();
    }

    private bool _upward;
    private Thickness Margin(double delta) => _upward ? new Thickness(0, delta, 0, 0) : default;
}

public sealed class CommandBarTemplateSettings : BarTemplateSettings
{
    public double ContentHeight { get; private set; }
    public Visibility EffectiveOverflowButtonVisibility { get; private set; } = Visibility.Collapsed;
    public double NegativeOverflowContentHeight => -OverflowContentHeight;
    public Rect OverflowContentClipRect { get; private set; }
    public double OverflowContentCompactYTranslation => NegativeOverflowContentHeight - ContentHeight;
    public double OverflowContentHiddenYTranslation => ContentHeight == 0 ? 0 : OverflowContentCompactYTranslation - 48;
    public double OverflowContentMinimalYTranslation => ContentHeight == 0 ? 0 : OverflowContentCompactYTranslation - 24;
    public double OverflowContentHeight { get; private set; }
    public double OverflowContentHorizontalOffset { get; private set; }
    public double OverflowContentMaxHeight { get; private set; }
    public double OverflowContentMaxWidth { get; internal init; } = 480;
    public double OverflowContentMinWidth { get; private set; }

    internal void SetMore(bool visible)
    {
        var value = visible ? Visibility.Visible : Visibility.Collapsed;
        if (EffectiveOverflowButtonVisibility == value) return;
        EffectiveOverflowButtonVisibility = value;
        NotifyLayoutChanged();
    }

    internal void Update(Size content, Size menu, double maxHeight, bool alignLeft, double inset)
    {
        double offset = alignLeft ? 0 : content.Width - menu.Width;
        var clip = new Rect(0, 0, menu.Width, Math.Max(0, menu.Height - inset));
        if (content.Height == ContentHeight && OverflowContentClipRect == clip &&
            maxHeight == OverflowContentMaxHeight && offset == OverflowContentHorizontalOffset &&
            menu.Height == OverflowContentHeight) return;
        OverflowContentMinWidth = inset == 16 ? 160 : 136;
        ContentHeight = content.Height;
        OverflowContentHeight = menu.Height;
        OverflowContentHorizontalOffset = offset;
        OverflowContentClipRect = clip;
        OverflowContentMaxHeight = maxHeight;
        NotifyLayoutChanged();
    }
}

public abstract class CommandButtonTemplateSettings : BarTemplateSettings
{
    public double KeyboardAcceleratorTextMinWidth { get; private set; }
    internal void SetWidth(double width)
    {
        if (KeyboardAcceleratorTextMinWidth == width) return;
        KeyboardAcceleratorTextMinWidth = width;
        NotifyLayoutChanged();
    }
}

public sealed class AppBarButtonTemplateSettings : CommandButtonTemplateSettings { }
public sealed class AppBarToggleButtonTemplateSettings : CommandButtonTemplateSettings { }

public sealed class CommandBarFlyoutCommandBarTemplateSettings : BarTemplateSettings
{
    private Size _primary, _secondary;
    private double _collapsed;
    private bool _open;

    public double CurrentWidth => _open ? ExpandedWidth : _collapsed;
    public double ExpandedWidth { get; private set; }
    public double WidthExpansionDelta => _collapsed - ExpandedWidth;
    public double WidthExpansionAnimationStartPosition => -WidthExpansionDelta / 2;
    public double WidthExpansionAnimationEndPosition => -WidthExpansionDelta;
    public double WidthExpansionMoreButtonAnimationStartPosition => WidthExpansionDelta / 2;
    public double WidthExpansionMoreButtonAnimationEndPosition => WidthExpansionDelta;
    public double OpenAnimationStartPosition => _open ? -ExpandedWidth / 2 : WidthExpansionDelta - _collapsed / 2;
    public double OpenAnimationEndPosition => _open ? 0 : WidthExpansionDelta;
    public double CloseAnimationEndPosition => -ExpandedWidth;
    public double ExpandUpOverflowVerticalPosition => -_secondary.Height;
    public double ExpandDownOverflowVerticalPosition => _primary.Height;
    public double ExpandUpAnimationStartPosition => _secondary.Height / 2;
    public double ExpandUpAnimationHoldPosition => _secondary.Height;
    public double ExpandUpAnimationEndPosition => 0;
    public double ExpandDownAnimationStartPosition => -_secondary.Height / 2;
    public double ExpandDownAnimationHoldPosition => -_secondary.Height;
    public double ExpandDownAnimationEndPosition => 0;
    public Rect ContentClipRect => new(0, 0, ExpandedWidth, _primary.Height);
    public Rect OverflowContentClipRect => new(0, 0, ExpandedWidth, _secondary.Height + 2);

    internal void Update(Size primary, Size secondary, double maxWidth, bool open)
    {
        var width = Math.Min(maxWidth, Math.Max(primary.Width, secondary.Width));
        if (_primary == primary && _secondary == secondary && _open == open && ExpandedWidth == width) return;
        _primary = primary;
        _secondary = secondary;
        _open = open;
        ExpandedWidth = width;
        _collapsed = primary.Width == 0 ? width : Math.Min(primary.Width, maxWidth);
        NotifyLayoutChanged();
    }
}
