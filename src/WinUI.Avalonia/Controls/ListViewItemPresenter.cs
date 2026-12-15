using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

/// <summary>Draws selection above the item content without adding another input target.</summary>
public partial class ListViewItemPresenter : ContentControl
{
    private ListViewItem? _item;
    private ListViewBase? _owner;
    private Panel? _surface;
    private Border? _root, _indicator, _check, _outline, _inner, _reveal;
    private FontIcon? _mark;
    private ContentPresenter? _content;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _surface = e.NameScope.Find<Panel>("PART_Surface");
        _root = e.NameScope.Find<Border>("PART_Root");
        _content = e.NameScope.Find<ContentPresenter>("PART_ContentPresenter");
        _indicator = e.NameScope.Find<Border>("PART_SelectionIndicator");
        _check = e.NameScope.Find<Border>("PART_CheckBox");
        _mark = e.NameScope.Find<FontIcon>("PART_CheckMark");
        _outline = e.NameScope.Find<Border>("PART_Outline");
        _inner = e.NameScope.Find<Border>("PART_Inner");
        _reveal = e.NameScope.Find<Border>("PART_Reveal");
        UpdateVisuals();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _item = TemplatedParent as ListViewItem ?? this.FindAncestorOfType<ListViewItem>();
        _owner = _item?.FindAncestorOfType<ListViewBase>();
        if (_item != null) _item.Classes.CollectionChanged += OnClassesChanged;
        if (_owner != null) _owner.PropertyChanged += OnOwnerChanged;
        UpdateVisuals();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_item != null) _item.Classes.CollectionChanged -= OnClassesChanged;
        if (_owner != null) _owner.PropertyChanged -= OnOwnerChanged;
        _item = null;
        _owner = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnOwnerChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ListViewBase.SelectionModeProperty || e.Property == ListViewBase.IsMultiSelectCheckBoxEnabledProperty)
            UpdateVisuals();
    }

    private void OnClassesChanged(object? sender, NotifyCollectionChangedEventArgs e) => UpdateVisuals();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property.OwnerType == typeof(ListViewItemPresenter) ||
            change.Property == BackgroundProperty || change.Property == ForegroundProperty ||
            change.Property == BorderBrushProperty || change.Property == BorderThicknessProperty ||
            change.Property == PaddingProperty || change.Property == IsEffectivelyEnabledProperty)
            UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        if (_surface == null || _root == null || _content == null || _outline == null ||
            _indicator == null || _check == null || _mark == null || _inner == null || _reveal == null) return;

        bool enabled = IsEffectivelyEnabled;
        bool selected = _item?.IsSelected == true;
        bool over = enabled && _item?.IsPointerOver == true;
        bool pressed = enabled && _item?.Classes.Contains(":pressed") == true;
        bool dragging = _item?.Classes.Contains("dragging") == true;
        bool focused = _item?.Classes.Contains(":focus-visible") == true;
        bool multi = SelectionCheckMarkVisualEnabled && _owner is
            { SelectionMode: ListViewSelectionMode.Multiple, IsMultiSelectCheckBoxEnabled: true };
        if (_item is ItemContainer { MultiSelectMode: not ItemContainerMultiSelectMode.Auto } container)
            multi = SelectionCheckMarkVisualEnabled && container.MultiSelectMode == ItemContainerMultiSelectMode.Multiple;
        bool inline = CheckMode == ListViewItemPresenterCheckMode.Inline;

        _surface.Opacity = !enabled ? DisabledOpacity : dragging ? DragOpacity : 1;
        _surface.RenderTransform = _item?.Classes.Contains("reorderTarget") == true
            ? new TranslateTransform(0, ReorderHintOffset) : null;
        _root.Background = dragging ? DragBackground :
            _item?.Classes.Contains("placeholder") == true ? PlaceholderBackground :
            selected ? !enabled ? SelectedDisabledBackground : pressed ? SelectedPressedBackground :
                over ? SelectedPointerOverBackground : SelectedBackground :
            pressed ? PressedBackground : over ? PointerOverBackground : Background;
        _root.Margin = PointerOverBackgroundMargin;
        _content.Foreground = dragging ? DragForeground : selected ? SelectedForeground ?? Foreground :
            over ? PointerOverForeground ?? Foreground : Foreground;
        double start = multi && inline ? 28 :
            !multi && SelectionIndicatorVisualEnabled && SelectionIndicatorMode == ListViewItemPresenterSelectionIndicatorMode.Inline ? 3 : 0;
        _content.Margin = new Thickness(ContentMargin.Left + Padding.Left + start, ContentMargin.Top + Padding.Top,
            ContentMargin.Right + Padding.Right, ContentMargin.Bottom + Padding.Bottom);

        _indicator.IsVisible = SelectionIndicatorVisualEnabled && !multi;
        _indicator.Background = !enabled ? SelectionIndicatorDisabledBrush : pressed ? SelectionIndicatorPressedBrush :
            over ? SelectionIndicatorPointerOverBrush : SelectionIndicatorBrush;
        _indicator.Opacity = selected ? 1 : 0;
        _indicator.Height = pressed ? 10 : 16;
        _indicator.Margin = new Thickness(PointerOverBackgroundMargin.Left, 0, 0, 0);

        _check.IsVisible = multi;
        _check.HorizontalAlignment = inline ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        _check.VerticalAlignment = inline ? VerticalAlignment.Center : VerticalAlignment.Top;
        _check.Margin = inline ? new Thickness(14, 0, 0, 0) : new Thickness(0, 4, 4, 0);
        _check.Background = selected ?
            !enabled ? CheckBoxSelectedDisabledBrush : pressed ? CheckBoxSelectedPressedBrush :
            over ? CheckBoxSelectedPointerOverBrush : CheckBoxSelectedBrush :
            !enabled ? CheckBoxDisabledBrush : pressed ? CheckBoxPressedBrush : over ? CheckBoxPointerOverBrush : CheckBoxBrush;
        _check.BorderBrush = selected ? Brushes.Transparent :
            !enabled ? CheckBoxDisabledBorderBrush : pressed ? CheckBoxPressedBorderBrush :
            over ? CheckBoxPointerOverBorderBrush : CheckBoxBorderBrush;
        _mark.Opacity = selected || pressed ? 1 : 0;
        _mark.Foreground = !enabled ? CheckDisabledBrush : !selected ? CheckHintBrush :
            pressed ? CheckPressedBrush : over ? CheckSelectingBrush : CheckBrush;

        _outline.Margin = PointerOverBackgroundMargin;
        _outline.BorderThickness = focused ? new Thickness(2) : selected ? SelectedBorderThickness : BorderThickness;
        _outline.BorderBrush = focused ? FocusBorderBrush :
            selected ? !enabled ? SelectedDisabledBorderBrush : pressed ? SelectedPressedBorderBrush :
            over ? SelectedPointerOverBorderBrush : SelectedBorderBrush : over ? PointerOverBorderBrush : BorderBrush;
        _inner.IsVisible = focused || selected && SelectedBorderThickness != default;
        _inner.Margin = new Thickness(_outline.Margin.Left + _outline.BorderThickness.Left,
            _outline.Margin.Top + _outline.BorderThickness.Top, _outline.Margin.Right + _outline.BorderThickness.Right,
            _outline.Margin.Bottom + _outline.BorderThickness.Bottom);
        _inner.BorderBrush = focused ? FocusSecondaryBorderBrush : SelectedInnerBorderBrush;
        _reveal.IsVisible = over && (RevealBackground != null || RevealBorderBrush != null);
        _reveal.ZIndex = RevealBackgroundShowsAboveContent ? 1 : 0;
    }
}

public partial class GridViewItemPresenter : ListViewItemPresenter { }

public class RevealListViewItemPresenter : ListViewItemPresenter
{
    protected override Type StyleKeyOverride => typeof(ListViewItemPresenter);
}
