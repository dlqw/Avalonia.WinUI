using Avalonia;
using Avalonia.Controls;

namespace WinUI.Avalonia.Controls.Primitives;

public enum AnimationDirection { Left, Top, Right, Bottom }

public sealed class ComboBoxTemplateSettings : AvaloniaObject
{
    public static readonly DirectProperty<ComboBoxTemplateSettings, double> DropDownOpenedHeightProperty =
        AvaloniaProperty.RegisterDirect<ComboBoxTemplateSettings, double>(nameof(DropDownOpenedHeight), s => s.DropDownOpenedHeight);

    private double _dropDownOpenedHeight;
    public double DropDownOpenedHeight
    {
        get => _dropDownOpenedHeight;
        internal set => SetAndRaise(DropDownOpenedHeightProperty, ref _dropDownOpenedHeight, value);
    }

    public static readonly DirectProperty<ComboBoxTemplateSettings, double> DropDownClosedHeightProperty =
        AvaloniaProperty.RegisterDirect<ComboBoxTemplateSettings, double>(nameof(DropDownClosedHeight), s => s.DropDownClosedHeight);

    private double _dropDownClosedHeight;
    public double DropDownClosedHeight
    {
        get => _dropDownClosedHeight;
        internal set => SetAndRaise(DropDownClosedHeightProperty, ref _dropDownClosedHeight, value);
    }

    public static readonly DirectProperty<ComboBoxTemplateSettings, double> DropDownContentMinWidthProperty =
        AvaloniaProperty.RegisterDirect<ComboBoxTemplateSettings, double>(nameof(DropDownContentMinWidth), s => s.DropDownContentMinWidth);

    private double _dropDownContentMinWidth;
    public double DropDownContentMinWidth
    {
        get => _dropDownContentMinWidth;
        internal set => SetAndRaise(DropDownContentMinWidthProperty, ref _dropDownContentMinWidth, value);
    }

    public static readonly DirectProperty<ComboBoxTemplateSettings, double> DropDownOffsetProperty =
        AvaloniaProperty.RegisterDirect<ComboBoxTemplateSettings, double>(nameof(DropDownOffset), s => s.DropDownOffset);

    private double _dropDownOffset;
    public double DropDownOffset
    {
        get => _dropDownOffset;
        internal set => SetAndRaise(DropDownOffsetProperty, ref _dropDownOffset, value);
    }

    public static readonly DirectProperty<ComboBoxTemplateSettings, AnimationDirection> SelectedItemDirectionProperty =
        AvaloniaProperty.RegisterDirect<ComboBoxTemplateSettings, AnimationDirection>(nameof(SelectedItemDirection), s => s.SelectedItemDirection);

    private AnimationDirection _selectedItemDirection = AnimationDirection.Top;
    public AnimationDirection SelectedItemDirection
    {
        get => _selectedItemDirection;
        internal set => SetAndRaise(SelectedItemDirectionProperty, ref _selectedItemDirection, value);
    }
}

public sealed class ComboBoxHelper : AvaloniaObject
{
    public static readonly AttachedProperty<bool> KeepInteriorCornersSquareProperty =
        AvaloniaProperty.RegisterAttached<ComboBoxHelper, Control, bool>("KeepInteriorCornersSquare", true);

    public static bool GetKeepInteriorCornersSquare(Control target) => target.GetValue(KeepInteriorCornersSquareProperty);
    public static void SetKeepInteriorCornersSquare(Control target, bool value) => target.SetValue(KeepInteriorCornersSquareProperty, value);
}

public sealed class AutoSuggestBoxHelper : AvaloniaObject
{
    public static readonly AttachedProperty<bool> KeepInteriorCornersSquareProperty =
        AvaloniaProperty.RegisterAttached<AutoSuggestBoxHelper, Control, bool>("KeepInteriorCornersSquare", false);

    public static bool GetKeepInteriorCornersSquare(Control target) => target.GetValue(KeepInteriorCornersSquareProperty);
    public static void SetKeepInteriorCornersSquare(Control target, bool value) => target.SetValue(KeepInteriorCornersSquareProperty, value);
}
