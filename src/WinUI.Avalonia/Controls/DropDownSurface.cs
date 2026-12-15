using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

/// <summary>Coordinates the two adjoining edges even when the system flips the popup above the input.</summary>
internal sealed class DropDownSurface
{
    private readonly PickerOverlay _overlay = new();
    private IDisposable? _inputEdge;
    private IDisposable? _popupEdge;
    private Control? _editor;
    private Border? _surface;
    private LightDismissOverlayMode? _mode;
    private bool _above;
    private bool _square;
    private CornerRadius _radius;

    public void Update(Control owner, Control editor, Border surface, bool square, LightDismissOverlayMode mode)
    {
        if (!editor.IsAttachedToVisualTree() || !surface.IsAttachedToVisualTree()) return;
        if (_mode != mode)
        {
            _overlay.Show(owner, mode);
            _mode = mode;
        }

        bool above = surface.PointToScreen(default).Y < editor.PointToScreen(default).Y;
        var radius = owner is TemplatedControl input ? input.CornerRadius : new CornerRadius(4);
        if (_editor == editor && _surface == surface && _above == above && _square == square && _radius == radius) return;
        ClearEdges();
        _editor = editor;
        _surface = surface;
        _above = above;
        _square = square;
        _radius = radius;
        if (!square) return;

        var boxRadius = above ? new CornerRadius(0, 0, radius.BottomRight, radius.BottomLeft) :
            new CornerRadius(radius.TopLeft, radius.TopRight, 0, 0);
        var outer = surface.CornerRadius;
        var popupRadius = above ? new CornerRadius(outer.TopLeft, outer.TopRight, 0, 0) :
            new CornerRadius(0, 0, outer.BottomRight, outer.BottomLeft);
        _popupEdge = surface.SetValue(Border.CornerRadiusProperty, popupRadius, BindingPriority.Animation);
        _inputEdge = editor switch
        {
            Border border => border.SetValue(Border.CornerRadiusProperty, boxRadius, BindingPriority.Animation),
            TemplatedControl control => control.SetValue(TemplatedControl.CornerRadiusProperty, boxRadius, BindingPriority.Animation),
            _ => null
        };
    }

    private void ClearEdges()
    {
        _inputEdge?.Dispose();
        _popupEdge?.Dispose();
        _inputEdge = _popupEdge = null;
        _editor = _surface = null;
    }

    public void Close()
    {
        ClearEdges();
        _overlay.Hide();
        _mode = null;
    }
}
