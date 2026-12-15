using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public enum ListViewItemPresenterCheckMode { Inline, Overlay }
public enum ListViewItemPresenterSelectionIndicatorMode { Inline, Overlay }

public partial class ListViewItemPresenter
{
    public static readonly StyledProperty<IBrush?> PointerOverBackgroundProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(PointerOverBackground));
    public IBrush? PointerOverBackground { get => GetValue(PointerOverBackgroundProperty); set => SetValue(PointerOverBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> PressedBackgroundProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(PressedBackground));
    public IBrush? PressedBackground { get => GetValue(PressedBackgroundProperty); set => SetValue(PressedBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectedBackgroundProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(SelectedBackground));
    public IBrush? SelectedBackground { get => GetValue(SelectedBackgroundProperty); set => SetValue(SelectedBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectedPointerOverBackgroundProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(SelectedPointerOverBackground));
    public IBrush? SelectedPointerOverBackground { get => GetValue(SelectedPointerOverBackgroundProperty); set => SetValue(SelectedPointerOverBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectedPressedBackgroundProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(SelectedPressedBackground));
    public IBrush? SelectedPressedBackground { get => GetValue(SelectedPressedBackgroundProperty); set => SetValue(SelectedPressedBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectedDisabledBackgroundProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(SelectedDisabledBackground));
    public IBrush? SelectedDisabledBackground { get => GetValue(SelectedDisabledBackgroundProperty); set => SetValue(SelectedDisabledBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> PointerOverForegroundProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(PointerOverForeground));
    public IBrush? PointerOverForeground { get => GetValue(PointerOverForegroundProperty); set => SetValue(PointerOverForegroundProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectedForegroundProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(SelectedForeground));
    public IBrush? SelectedForeground { get => GetValue(SelectedForegroundProperty); set => SetValue(SelectedForegroundProperty, value); }

    public static readonly StyledProperty<IBrush?> DragBackgroundProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(DragBackground));
    public IBrush? DragBackground { get => GetValue(DragBackgroundProperty); set => SetValue(DragBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> DragForegroundProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(DragForeground));
    public IBrush? DragForeground { get => GetValue(DragForegroundProperty); set => SetValue(DragForegroundProperty, value); }

    public static readonly StyledProperty<IBrush?> PlaceholderBackgroundProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(PlaceholderBackground));
    public IBrush? PlaceholderBackground { get => GetValue(PlaceholderBackgroundProperty); set => SetValue(PlaceholderBackgroundProperty, value); }

    public static readonly StyledProperty<IBrush?> FocusBorderBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(FocusBorderBrush));
    public IBrush? FocusBorderBrush { get => GetValue(FocusBorderBrushProperty); set => SetValue(FocusBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> FocusSecondaryBorderBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(FocusSecondaryBorderBrush));
    public IBrush? FocusSecondaryBorderBrush { get => GetValue(FocusSecondaryBorderBrushProperty); set => SetValue(FocusSecondaryBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> CheckBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(CheckBrush));
    public IBrush? CheckBrush { get => GetValue(CheckBrushProperty); set => SetValue(CheckBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> CheckHintBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(CheckHintBrush));
    public IBrush? CheckHintBrush { get => GetValue(CheckHintBrushProperty); set => SetValue(CheckHintBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> CheckSelectingBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(CheckSelectingBrush));
    public IBrush? CheckSelectingBrush { get => GetValue(CheckSelectingBrushProperty); set => SetValue(CheckSelectingBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> CheckPressedBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(CheckPressedBrush));
    public IBrush? CheckPressedBrush { get => GetValue(CheckPressedBrushProperty); set => SetValue(CheckPressedBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> CheckDisabledBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(CheckDisabledBrush));
    public IBrush? CheckDisabledBrush { get => GetValue(CheckDisabledBrushProperty); set => SetValue(CheckDisabledBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> CheckBoxBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(CheckBoxBrush));
    public IBrush? CheckBoxBrush { get => GetValue(CheckBoxBrushProperty); set => SetValue(CheckBoxBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> CheckBoxPointerOverBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(CheckBoxPointerOverBrush));
    public IBrush? CheckBoxPointerOverBrush { get => GetValue(CheckBoxPointerOverBrushProperty); set => SetValue(CheckBoxPointerOverBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> CheckBoxPressedBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(CheckBoxPressedBrush));
    public IBrush? CheckBoxPressedBrush { get => GetValue(CheckBoxPressedBrushProperty); set => SetValue(CheckBoxPressedBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> CheckBoxDisabledBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(CheckBoxDisabledBrush));
    public IBrush? CheckBoxDisabledBrush { get => GetValue(CheckBoxDisabledBrushProperty); set => SetValue(CheckBoxDisabledBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> CheckBoxSelectedBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(CheckBoxSelectedBrush));
    public IBrush? CheckBoxSelectedBrush { get => GetValue(CheckBoxSelectedBrushProperty); set => SetValue(CheckBoxSelectedBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> CheckBoxSelectedPointerOverBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(CheckBoxSelectedPointerOverBrush));
    public IBrush? CheckBoxSelectedPointerOverBrush { get => GetValue(CheckBoxSelectedPointerOverBrushProperty); set => SetValue(CheckBoxSelectedPointerOverBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> CheckBoxSelectedPressedBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(CheckBoxSelectedPressedBrush));
    public IBrush? CheckBoxSelectedPressedBrush { get => GetValue(CheckBoxSelectedPressedBrushProperty); set => SetValue(CheckBoxSelectedPressedBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> CheckBoxSelectedDisabledBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(CheckBoxSelectedDisabledBrush));
    public IBrush? CheckBoxSelectedDisabledBrush { get => GetValue(CheckBoxSelectedDisabledBrushProperty); set => SetValue(CheckBoxSelectedDisabledBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> CheckBoxBorderBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(CheckBoxBorderBrush));
    public IBrush? CheckBoxBorderBrush { get => GetValue(CheckBoxBorderBrushProperty); set => SetValue(CheckBoxBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> CheckBoxPointerOverBorderBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(CheckBoxPointerOverBorderBrush));
    public IBrush? CheckBoxPointerOverBorderBrush { get => GetValue(CheckBoxPointerOverBorderBrushProperty); set => SetValue(CheckBoxPointerOverBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> CheckBoxPressedBorderBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(CheckBoxPressedBorderBrush));
    public IBrush? CheckBoxPressedBorderBrush { get => GetValue(CheckBoxPressedBorderBrushProperty); set => SetValue(CheckBoxPressedBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> CheckBoxDisabledBorderBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(CheckBoxDisabledBorderBrush));
    public IBrush? CheckBoxDisabledBorderBrush { get => GetValue(CheckBoxDisabledBorderBrushProperty); set => SetValue(CheckBoxDisabledBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectionIndicatorBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(SelectionIndicatorBrush));
    public IBrush? SelectionIndicatorBrush { get => GetValue(SelectionIndicatorBrushProperty); set => SetValue(SelectionIndicatorBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectionIndicatorPointerOverBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(SelectionIndicatorPointerOverBrush));
    public IBrush? SelectionIndicatorPointerOverBrush { get => GetValue(SelectionIndicatorPointerOverBrushProperty); set => SetValue(SelectionIndicatorPointerOverBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectionIndicatorPressedBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(SelectionIndicatorPressedBrush));
    public IBrush? SelectionIndicatorPressedBrush { get => GetValue(SelectionIndicatorPressedBrushProperty); set => SetValue(SelectionIndicatorPressedBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectionIndicatorDisabledBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(SelectionIndicatorDisabledBrush));
    public IBrush? SelectionIndicatorDisabledBrush { get => GetValue(SelectionIndicatorDisabledBrushProperty); set => SetValue(SelectionIndicatorDisabledBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectedBorderBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(SelectedBorderBrush));
    public IBrush? SelectedBorderBrush { get => GetValue(SelectedBorderBrushProperty); set => SetValue(SelectedBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectedPointerOverBorderBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(SelectedPointerOverBorderBrush));
    public IBrush? SelectedPointerOverBorderBrush { get => GetValue(SelectedPointerOverBorderBrushProperty); set => SetValue(SelectedPointerOverBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectedPressedBorderBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(SelectedPressedBorderBrush));
    public IBrush? SelectedPressedBorderBrush { get => GetValue(SelectedPressedBorderBrushProperty); set => SetValue(SelectedPressedBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectedDisabledBorderBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(SelectedDisabledBorderBrush));
    public IBrush? SelectedDisabledBorderBrush { get => GetValue(SelectedDisabledBorderBrushProperty); set => SetValue(SelectedDisabledBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> SelectedInnerBorderBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(SelectedInnerBorderBrush));
    public IBrush? SelectedInnerBorderBrush { get => GetValue(SelectedInnerBorderBrushProperty); set => SetValue(SelectedInnerBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> PointerOverBorderBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(PointerOverBorderBrush));
    public IBrush? PointerOverBorderBrush { get => GetValue(PointerOverBorderBrushProperty); set => SetValue(PointerOverBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> RevealBorderBrushProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(RevealBorderBrush));
    public IBrush? RevealBorderBrush { get => GetValue(RevealBorderBrushProperty); set => SetValue(RevealBorderBrushProperty, value); }

    public static readonly StyledProperty<IBrush?> RevealBackgroundProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, IBrush?>(nameof(RevealBackground));
    public IBrush? RevealBackground { get => GetValue(RevealBackgroundProperty); set => SetValue(RevealBackgroundProperty, value); }

    public static readonly StyledProperty<double> DisabledOpacityProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, double>(nameof(DisabledOpacity), 0.5);
    public double DisabledOpacity { get => GetValue(DisabledOpacityProperty); set => SetValue(DisabledOpacityProperty, value); }

    public static readonly StyledProperty<double> DragOpacityProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, double>(nameof(DragOpacity), 0.65);
    public double DragOpacity { get => GetValue(DragOpacityProperty); set => SetValue(DragOpacityProperty, value); }

    public static readonly StyledProperty<double> ReorderHintOffsetProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, double>(nameof(ReorderHintOffset), 8);
    public double ReorderHintOffset { get => GetValue(ReorderHintOffsetProperty); set => SetValue(ReorderHintOffsetProperty, value); }

    public static readonly StyledProperty<Thickness> ContentMarginProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, Thickness>(nameof(ContentMargin));
    public Thickness ContentMargin { get => GetValue(ContentMarginProperty); set => SetValue(ContentMarginProperty, value); }

    public static readonly StyledProperty<Thickness> PointerOverBackgroundMarginProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, Thickness>(nameof(PointerOverBackgroundMargin));
    public Thickness PointerOverBackgroundMargin { get => GetValue(PointerOverBackgroundMarginProperty); set => SetValue(PointerOverBackgroundMarginProperty, value); }

    public static readonly StyledProperty<Thickness> RevealBorderThicknessProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, Thickness>(nameof(RevealBorderThickness));
    public Thickness RevealBorderThickness { get => GetValue(RevealBorderThicknessProperty); set => SetValue(RevealBorderThicknessProperty, value); }

    public static readonly StyledProperty<bool> RevealBackgroundShowsAboveContentProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, bool>(nameof(RevealBackgroundShowsAboveContent));
    public bool RevealBackgroundShowsAboveContent { get => GetValue(RevealBackgroundShowsAboveContentProperty); set => SetValue(RevealBackgroundShowsAboveContentProperty, value); }

    public static readonly StyledProperty<Thickness> SelectedBorderThicknessProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, Thickness>(nameof(SelectedBorderThickness));
    public Thickness SelectedBorderThickness { get => GetValue(SelectedBorderThicknessProperty); set => SetValue(SelectedBorderThicknessProperty, value); }

    public static readonly StyledProperty<CornerRadius> CheckBoxCornerRadiusProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, CornerRadius>(nameof(CheckBoxCornerRadius), new CornerRadius(4));
    public CornerRadius CheckBoxCornerRadius { get => GetValue(CheckBoxCornerRadiusProperty); set => SetValue(CheckBoxCornerRadiusProperty, value); }

    public static readonly StyledProperty<CornerRadius> SelectionIndicatorCornerRadiusProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, CornerRadius>(nameof(SelectionIndicatorCornerRadius), new CornerRadius(2));
    public CornerRadius SelectionIndicatorCornerRadius { get => GetValue(SelectionIndicatorCornerRadiusProperty); set => SetValue(SelectionIndicatorCornerRadiusProperty, value); }

    public static readonly StyledProperty<bool> SelectionCheckMarkVisualEnabledProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, bool>(nameof(SelectionCheckMarkVisualEnabled), true);
    public bool SelectionCheckMarkVisualEnabled { get => GetValue(SelectionCheckMarkVisualEnabledProperty); set => SetValue(SelectionCheckMarkVisualEnabledProperty, value); }

    public static readonly StyledProperty<bool> SelectionIndicatorVisualEnabledProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, bool>(nameof(SelectionIndicatorVisualEnabled), true);
    public bool SelectionIndicatorVisualEnabled { get => GetValue(SelectionIndicatorVisualEnabledProperty); set => SetValue(SelectionIndicatorVisualEnabledProperty, value); }

    public static readonly StyledProperty<ListViewItemPresenterCheckMode> CheckModeProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, ListViewItemPresenterCheckMode>(nameof(CheckMode));
    public ListViewItemPresenterCheckMode CheckMode { get => GetValue(CheckModeProperty); set => SetValue(CheckModeProperty, value); }

    public static readonly StyledProperty<ListViewItemPresenterSelectionIndicatorMode> SelectionIndicatorModeProperty =
        AvaloniaProperty.Register<ListViewItemPresenter, ListViewItemPresenterSelectionIndicatorMode>(nameof(SelectionIndicatorMode));
    public ListViewItemPresenterSelectionIndicatorMode SelectionIndicatorMode { get => GetValue(SelectionIndicatorModeProperty); set => SetValue(SelectionIndicatorModeProperty, value); }

    public static readonly StyledProperty<Thickness> ListViewItemPresenterPaddingProperty = PaddingProperty;
    public Thickness ListViewItemPresenterPadding { get => Padding; set => Padding = value; }
    public static readonly StyledProperty<HorizontalAlignment> ListViewItemPresenterHorizontalContentAlignmentProperty = HorizontalContentAlignmentProperty;
    public HorizontalAlignment ListViewItemPresenterHorizontalContentAlignment { get => HorizontalContentAlignment; set => HorizontalContentAlignment = value; }
    public static readonly StyledProperty<VerticalAlignment> ListViewItemPresenterVerticalContentAlignmentProperty = VerticalContentAlignmentProperty;
    public VerticalAlignment ListViewItemPresenterVerticalContentAlignment { get => VerticalContentAlignment; set => VerticalContentAlignment = value; }
}

public partial class GridViewItemPresenter
{
    public static readonly StyledProperty<Thickness> GridViewItemPresenterPaddingProperty = PaddingProperty;
    public Thickness GridViewItemPresenterPadding { get => Padding; set => Padding = value; }
    public static readonly StyledProperty<HorizontalAlignment> GridViewItemPresenterHorizontalContentAlignmentProperty = HorizontalContentAlignmentProperty;
    public HorizontalAlignment GridViewItemPresenterHorizontalContentAlignment { get => HorizontalContentAlignment; set => HorizontalContentAlignment = value; }
    public static readonly StyledProperty<VerticalAlignment> GridViewItemPresenterVerticalContentAlignmentProperty = VerticalContentAlignmentProperty;
    public VerticalAlignment GridViewItemPresenterVerticalContentAlignment { get => VerticalContentAlignment; set => VerticalContentAlignment = value; }
}
