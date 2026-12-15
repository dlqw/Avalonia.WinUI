using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public enum InkToolbarButtonFlyoutPlacement { Auto, Top, Bottom, Left, Right }
public enum InkToolbarFlyoutItemKind { Simple, Radio, Check, RadioCheck }
public enum InkToolbarInitialControls { All, None, PensOnly, AllExceptPens }
public enum InkToolbarMenuKind { Stencil }
public enum InkToolbarStencilKind { Ruler, Protractor }
public enum InkToolbarToggle { Ruler, Custom }
public enum InkToolbarTool { BallpointPen, Pencil, Highlighter, Eraser, CustomPen, CustomTool }

public sealed class InkToolbarIsStencilButtonCheckedChangedEventArgs(InkToolbarStencilButton button) : EventArgs
{
    public InkToolbarStencilButton StencilButton { get; } = button;
    public InkToolbarStencilKind StencilKind { get; } = button.SelectedStencil;
}

public abstract class InkToolbarButton : ToggleButton
{
    protected override Type StyleKeyOverride => typeof(ToggleButton);
    protected InkToolbarButton(string label, string geometry)
    {
        Width = Height = 36;
        MinWidth = MinHeight = 0;
        Padding = new Thickness(7);
        VerticalAlignment = VerticalAlignment.Center;
        HorizontalAlignment = HorizontalAlignment.Center;
        Margin = new Thickness(0);
        ToolTip.SetTip(this, label);
        AutomationProperties.SetName(this, label);
        Content = new PathIcon { Data = Geometry.Parse(geometry), Width = 20, Height = 20 };
    }
}

public class InkToolbarToolButton : InkToolbarButton
{
    public InkToolbarTool ToolKind { get; }
    public bool IsExtensionGlyphShown { get; set; } = true;
    protected InkToolbarToolButton(InkToolbarTool kind, string label, string icon) : base(label, icon) => ToolKind = kind;
}

public class InkToolbarPenButton : InkToolbarToolButton
{
    public static readonly StyledProperty<double> MinStrokeWidthProperty =
        AvaloniaProperty.Register<InkToolbarPenButton, double>(nameof(MinStrokeWidth), 1);
    public double MinStrokeWidth { get => GetValue(MinStrokeWidthProperty); set => SetValue(MinStrokeWidthProperty, value); }

    public static readonly StyledProperty<double> MaxStrokeWidthProperty =
        AvaloniaProperty.Register<InkToolbarPenButton, double>(nameof(MaxStrokeWidth), 12);
    public double MaxStrokeWidth { get => GetValue(MaxStrokeWidthProperty); set => SetValue(MaxStrokeWidthProperty, value); }

    public static readonly StyledProperty<int> SelectedBrushIndexProperty =
        AvaloniaProperty.Register<InkToolbarPenButton, int>(nameof(SelectedBrushIndex));
    public int SelectedBrushIndex { get => GetValue(SelectedBrushIndexProperty); set => SetValue(SelectedBrushIndexProperty, value); }

    public static readonly StyledProperty<double> SelectedStrokeWidthProperty =
        AvaloniaProperty.Register<InkToolbarPenButton, double>(nameof(SelectedStrokeWidth), 3);
    public double SelectedStrokeWidth { get => GetValue(SelectedStrokeWidthProperty); set => SetValue(SelectedStrokeWidthProperty, value); }

    public ObservableCollection<IBrush> Palette { get; } = [];
    public IBrush? SelectedBrush => SelectedBrushIndex >= 0 && SelectedBrushIndex < Palette.Count
        ? Palette[SelectedBrushIndex] : null;

    protected InkToolbarPenButton(InkToolbarTool kind, string label, string icon) : base(kind, label, icon)
    {
        foreach (var color in new[] { Colors.DodgerBlue, Colors.SeaGreen, Colors.OrangeRed, Colors.Goldenrod, Colors.MediumPurple, Colors.Black })
            Palette.Add(new SolidColorBrush(color));
    }

    internal void SelectColor(Color color)
    {
        var brush = Palette.FirstOrDefault(b => b is ISolidColorBrush solid && solid.Color == color);
        if (brush is null)
        {
            brush = new SolidColorBrush(color);
            Palette.Add(brush);
        }
        SetCurrentValue(SelectedBrushIndexProperty, Palette.IndexOf(brush));
    }

    internal virtual InkDrawingAttributes Attributes() => new()
    {
        Color = (SelectedBrush as ISolidColorBrush)?.Color ?? Colors.Black,
        Size = new Size(SelectedStrokeWidth, SelectedStrokeWidth),
        DrawAsHighlighter = ToolKind == InkToolbarTool.Highlighter,
        Kind = ToolKind == InkToolbarTool.Pencil ? InkDrawingAttributesKind.Pencil : InkDrawingAttributesKind.Default
    };
}

public sealed class InkToolbarBallpointPenButton : InkToolbarPenButton
{
    public InkToolbarBallpointPenButton() : base(InkToolbarTool.BallpointPen, "Ballpoint pen",
        "M2 22 L4 15 L16 3 Q18 1 21 4 Q23 6 21 8 L9 20 Z M5 16 L4 20 L8 19 Z M14 5 L19 10 L20 9 L15 4 Z") { }
}

public sealed class InkToolbarPencilButton : InkToolbarPenButton
{
    public InkToolbarPencilButton() : base(InkToolbarTool.Pencil, "Pencil",
        "M2 22 L4 14 L17 1 L23 7 L10 20 Z M5 15 L4 20 L9 19 Z M8 15 L17 6 L16 5 L7 14 Z M10 17 L19 8 L18 7 L9 16 Z")
    {
        SelectedBrushIndex = 5;
        SelectedStrokeWidth = 2;
    }
}

public sealed class InkToolbarHighlighterButton : InkToolbarPenButton
{
    public InkToolbarHighlighterButton() : base(InkToolbarTool.Highlighter, "Highlighter",
        "M0 22 L4 18 L7 21 L6 22 Z M4 16 L5 13 L15 3 L22 10 L12 20 L9 21 Z M7 13 L12 18 L13 17 L8 12 Z")
    {
        MinStrokeWidth = 4;
        MaxStrokeWidth = 32;
        SelectedBrushIndex = 3;
        SelectedStrokeWidth = 16;
    }
}

public class InkToolbarCustomPen
{
    public virtual InkDrawingAttributes CreateInkDrawingAttributes(IBrush brush, double strokeWidth) => new()
    {
        Color = (brush as ISolidColorBrush)?.Color ?? Colors.Black, Size = new Size(strokeWidth, strokeWidth)
    };
}

public sealed class InkToolbarCustomPenButton : InkToolbarPenButton
{
    public InkToolbarCustomPenButton() : base(InkToolbarTool.CustomPen, "Custom pen", "M0 18 L8 4 L20 0 L16 12 L2 20 Z") { }
    public InkToolbarCustomPen? CustomPen { get; set; }
    public Control? ConfigurationContent { get; set; }
    internal override InkDrawingAttributes Attributes() =>
        CustomPen?.CreateInkDrawingAttributes(SelectedBrush ?? Brushes.Black, SelectedStrokeWidth) ?? base.Attributes();
}

public sealed class InkToolbarCustomToolButton : InkToolbarToolButton
{
    public InkToolbarCustomToolButton() : base(InkToolbarTool.CustomTool, "Custom tool",
        "M9 0 H11 V9 H20 V11 H11 V20 H9 V11 H0 V9 H9 Z") { }
    public Control? ConfigurationContent { get; set; }
}

public sealed class InkToolbarEraserButton : InkToolbarToolButton
{
    public InkToolbarEraserButton() : base(InkToolbarTool.Eraser, "Eraser",
        "M1 14 L13 2 Q15 0 17 2 L22 7 Q24 9 22 11 L12 21 H8 Z M4 14 L9 19 H11 L15 15 L9 9 Z M15 21 L17 19 H23 V21 Z") { }
    public bool IsClearAllVisible { get; set; } = true;
}

public class InkToolbarToggleButton : InkToolbarButton
{
    public InkToolbarToggle ToggleKind { get; }
    protected InkToolbarToggleButton(InkToolbarToggle kind, string label, string icon) : base(label, icon) => ToggleKind = kind;
}

public sealed class InkToolbarCustomToggleButton : InkToolbarToggleButton
{
    public InkToolbarCustomToggleButton() : base(InkToolbarToggle.Custom, "Custom toggle", "M0 0 H20 V20 H0 Z M3 3 V17 H17 V3 Z") { }
}

public class InkToolbarRulerButton : InkToolbarToggleButton
{
    public InkToolbarRulerButton() : base(InkToolbarToggle.Ruler, "Ruler",
        "M0 15 L15 0 L22 7 L7 22 Z M3 15 L7 19 L19 7 L15 3 L14 4 L16 6 L15 7 L13 5 L11 7 L13 9 L12 10 L10 8 L8 10 L10 12 L9 13 L7 11 Z") { }
}

public class InkToolbarMenuButton : InkToolbarRulerButton
{
    public InkToolbarMenuKind MenuKind => InkToolbarMenuKind.Stencil;
    public bool IsExtensionGlyphShown { get; set; } = true;
}

public sealed class InkToolbarStencilButton : InkToolbarMenuButton
{
    public InkPresenterRuler? Ruler { get; internal set; }
    public InkPresenterProtractor? Protractor { get; internal set; }
    public static readonly StyledProperty<InkToolbarStencilKind> SelectedStencilProperty =
        AvaloniaProperty.Register<InkToolbarStencilButton, InkToolbarStencilKind>(nameof(SelectedStencil));
    public InkToolbarStencilKind SelectedStencil { get => GetValue(SelectedStencilProperty); set => SetValue(SelectedStencilProperty, value); }

    public static readonly StyledProperty<bool> IsRulerItemVisibleProperty =
        AvaloniaProperty.Register<InkToolbarStencilButton, bool>(nameof(IsRulerItemVisible), true);
    public bool IsRulerItemVisible { get => GetValue(IsRulerItemVisibleProperty); set => SetValue(IsRulerItemVisibleProperty, value); }

    public static readonly StyledProperty<bool> IsProtractorItemVisibleProperty =
        AvaloniaProperty.Register<InkToolbarStencilButton, bool>(nameof(IsProtractorItemVisible), true);
    public bool IsProtractorItemVisible { get => GetValue(IsProtractorItemVisibleProperty); set => SetValue(IsProtractorItemVisibleProperty, value); }
}

public sealed class InkToolbarFlyoutItem : ToggleButton
{
    protected override Type StyleKeyOverride => typeof(ToggleButton);
    public InkToolbarFlyoutItemKind Kind { get; set; }
    protected override void Toggle()
    {
        if (Kind == InkToolbarFlyoutItemKind.Simple) return;
        if (Kind == InkToolbarFlyoutItemKind.Radio && IsChecked == true) return;
        base.Toggle();
    }
}
