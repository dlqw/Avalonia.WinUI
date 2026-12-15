using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;

namespace WinUI.Avalonia.Controls;

public enum PivotSlideInAnimationGroup { Default, GroupOne, GroupTwo, GroupThree }
public enum PivotHeaderFocusVisualPlacement { ItemHeaders, SelectedItemHeader }
public sealed class PivotItemEventArgs(PivotItem item) : EventArgs
{
    public PivotItem Item { get; } = item;
}

public partial class Pivot
{
    public static readonly StyledProperty<object?> TitleProperty =
        AvaloniaProperty.Register<Pivot, object?>(nameof(Title));

    public object? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public static readonly StyledProperty<IDataTemplate?> TitleTemplateProperty =
        AvaloniaProperty.Register<Pivot, IDataTemplate?>(nameof(TitleTemplate));

    public IDataTemplate? TitleTemplate
    {
        get => GetValue(TitleTemplateProperty);
        set => SetValue(TitleTemplateProperty, value);
    }

    public static readonly StyledProperty<object?> LeftHeaderProperty =
        AvaloniaProperty.Register<Pivot, object?>(nameof(LeftHeader));

    public object? LeftHeader
    {
        get => GetValue(LeftHeaderProperty);
        set => SetValue(LeftHeaderProperty, value);
    }

    public static readonly StyledProperty<IDataTemplate?> LeftHeaderTemplateProperty =
        AvaloniaProperty.Register<Pivot, IDataTemplate?>(nameof(LeftHeaderTemplate));

    public IDataTemplate? LeftHeaderTemplate
    {
        get => GetValue(LeftHeaderTemplateProperty);
        set => SetValue(LeftHeaderTemplateProperty, value);
    }

    public static readonly StyledProperty<object?> RightHeaderProperty =
        AvaloniaProperty.Register<Pivot, object?>(nameof(RightHeader));

    public object? RightHeader
    {
        get => GetValue(RightHeaderProperty);
        set => SetValue(RightHeaderProperty, value);
    }

    public static readonly StyledProperty<IDataTemplate?> RightHeaderTemplateProperty =
        AvaloniaProperty.Register<Pivot, IDataTemplate?>(nameof(RightHeaderTemplate));

    public IDataTemplate? RightHeaderTemplate
    {
        get => GetValue(RightHeaderTemplateProperty);
        set => SetValue(RightHeaderTemplateProperty, value);
    }

    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<Pivot, IDataTemplate?>(nameof(HeaderTemplate));

    public IDataTemplate? HeaderTemplate
    {
        get => GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    public static readonly StyledProperty<bool> IsLockedProperty =
        AvaloniaProperty.Register<Pivot, bool>(nameof(IsLocked));

    public bool IsLocked
    {
        get => GetValue(IsLockedProperty);
        set => SetValue(IsLockedProperty, value);
    }

    public static readonly StyledProperty<bool> IsHeaderItemsCarouselEnabledProperty =
        AvaloniaProperty.Register<Pivot, bool>(nameof(IsHeaderItemsCarouselEnabled), true);

    public bool IsHeaderItemsCarouselEnabled
    {
        get => GetValue(IsHeaderItemsCarouselEnabledProperty);
        set => SetValue(IsHeaderItemsCarouselEnabledProperty, value);
    }

    public static readonly StyledProperty<PivotHeaderFocusVisualPlacement> HeaderFocusVisualPlacementProperty =
        AvaloniaProperty.Register<Pivot, PivotHeaderFocusVisualPlacement>(nameof(HeaderFocusVisualPlacement));

    public PivotHeaderFocusVisualPlacement HeaderFocusVisualPlacement
    {
        get => GetValue(HeaderFocusVisualPlacementProperty);
        set => SetValue(HeaderFocusVisualPlacementProperty, value);
    }

    public static readonly AttachedProperty<PivotSlideInAnimationGroup> SlideInAnimationGroupProperty =
        AvaloniaProperty.RegisterAttached<Pivot, Control, PivotSlideInAnimationGroup>("SlideInAnimationGroup");

    public static PivotSlideInAnimationGroup GetSlideInAnimationGroup(Control element) =>
        element.GetValue(SlideInAnimationGroupProperty);

    public static void SetSlideInAnimationGroup(Control element, PivotSlideInAnimationGroup value) =>
        element.SetValue(SlideInAnimationGroupProperty, value);

    public event EventHandler<PivotItemEventArgs>? PivotItemLoading;
    public event EventHandler<PivotItemEventArgs>? PivotItemLoaded;
    public event EventHandler<PivotItemEventArgs>? PivotItemUnloading;
    public event EventHandler<PivotItemEventArgs>? PivotItemUnloaded;
}

public class PivotHeaderItem : ListBoxItem { }

public class PivotItem : PivotHeaderItem
{
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<PivotItem, object?>(nameof(Header));

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<PivotItem, IDataTemplate?>(nameof(HeaderTemplate));

    public IDataTemplate? HeaderTemplate
    {
        get => GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    internal void UpdateHeader(Pivot owner)
    {
        EffectiveHeaderTemplate = HeaderTemplate ?? owner.HeaderTemplate;
        bool inactive = owner.IsLocked && !IsSelected;
        Classes.Set("lockedInactive", inactive);
        Classes.Set("individualFocus", owner.HeaderFocusVisualPlacement == PivotHeaderFocusVisualPlacement.SelectedItemHeader);
    }

    private IDataTemplate? _effectiveHeaderTemplate;
    public static readonly DirectProperty<PivotItem, IDataTemplate?> EffectiveHeaderTemplateProperty =
        AvaloniaProperty.RegisterDirect<PivotItem, IDataTemplate?>(nameof(EffectiveHeaderTemplate), item => item.EffectiveHeaderTemplate);
    public IDataTemplate? EffectiveHeaderTemplate
    {
        get => _effectiveHeaderTemplate;
        private set => SetAndRaise(EffectiveHeaderTemplateProperty, ref _effectiveHeaderTemplate, value);
    }
}
