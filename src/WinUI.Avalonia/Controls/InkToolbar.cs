using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Metadata;

namespace WinUI.Avalonia.Controls;

public class InkToolbar : TemplatedControl
{
    public static readonly StyledProperty<InkCanvas?> TargetInkCanvasProperty =
        AvaloniaProperty.Register<InkToolbar, InkCanvas?>(nameof(TargetInkCanvas));
    public InkCanvas? TargetInkCanvas { get => GetValue(TargetInkCanvasProperty); set => SetValue(TargetInkCanvasProperty, value); }

    public static readonly StyledProperty<InkPresenter?> TargetInkPresenterProperty =
        AvaloniaProperty.Register<InkToolbar, InkPresenter?>(nameof(TargetInkPresenter));
    public InkPresenter? TargetInkPresenter { get => GetValue(TargetInkPresenterProperty); set => SetValue(TargetInkPresenterProperty, value); }

    public static readonly StyledProperty<InkToolbarInitialControls> InitialControlsProperty =
        AvaloniaProperty.Register<InkToolbar, InkToolbarInitialControls>(nameof(InitialControls));
    public InkToolbarInitialControls InitialControls { get => GetValue(InitialControlsProperty); set => SetValue(InitialControlsProperty, value); }

    public static readonly StyledProperty<InkToolbarToolButton?> ActiveToolProperty =
        AvaloniaProperty.Register<InkToolbar, InkToolbarToolButton?>(nameof(ActiveTool));
    public InkToolbarToolButton? ActiveTool { get => GetValue(ActiveToolProperty); set => SetValue(ActiveToolProperty, value); }

    public static readonly StyledProperty<Color> SelectedColorProperty =
        AvaloniaProperty.Register<InkToolbar, Color>(nameof(SelectedColor), Colors.DodgerBlue);
    public Color SelectedColor { get => GetValue(SelectedColorProperty); set => SetValue(SelectedColorProperty, value); }

    public static readonly StyledProperty<double> SelectedThicknessProperty =
        AvaloniaProperty.Register<InkToolbar, double>(nameof(SelectedThickness), 3);
    public double SelectedThickness { get => GetValue(SelectedThicknessProperty); set => SetValue(SelectedThicknessProperty, value); }

    public static readonly StyledProperty<InkToolbarButtonFlyoutPlacement> ButtonFlyoutPlacementProperty =
        AvaloniaProperty.Register<InkToolbar, InkToolbarButtonFlyoutPlacement>(nameof(ButtonFlyoutPlacement));
    public InkToolbarButtonFlyoutPlacement ButtonFlyoutPlacement { get => GetValue(ButtonFlyoutPlacementProperty); set => SetValue(ButtonFlyoutPlacementProperty, value); }

    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<InkToolbar, Orientation>(nameof(Orientation), Orientation.Horizontal);
    public Orientation Orientation { get => GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }

    public static readonly StyledProperty<bool> IsStencilButtonCheckedProperty =
        AvaloniaProperty.Register<InkToolbar, bool>(nameof(IsStencilButtonChecked));
    public bool IsStencilButtonChecked { get => GetValue(IsStencilButtonCheckedProperty); set => SetValue(IsStencilButtonCheckedProperty, value); }

    public static readonly StyledProperty<bool> IsRulerButtonCheckedProperty =
        AvaloniaProperty.Register<InkToolbar, bool>(nameof(IsRulerButtonChecked));
    public bool IsRulerButtonChecked { get => GetValue(IsRulerButtonCheckedProperty); set => SetValue(IsRulerButtonCheckedProperty, value); }
    private InkDrawingAttributes _inkDrawingAttributes = new();
    public static readonly DirectProperty<InkToolbar, InkDrawingAttributes> InkDrawingAttributesProperty =
        AvaloniaProperty.RegisterDirect<InkToolbar, InkDrawingAttributes>(nameof(InkDrawingAttributes), owner => owner.InkDrawingAttributes);
    public InkDrawingAttributes InkDrawingAttributes { get => _inkDrawingAttributes; internal set => SetAndRaise(InkDrawingAttributesProperty, ref _inkDrawingAttributes, value); }

    public event EventHandler? ActiveToolChanged;
    public event EventHandler? InkDrawingAttributesChanged;
    public event EventHandler? EraseAllClicked;
    public event EventHandler<InkToolbarIsStencilButtonCheckedChangedEventArgs>? IsStencilButtonCheckedChanged;

    [Content]
    public ObservableCollection<InkToolbarButton> Children { get; } = [];
    private readonly InkToolbarButton[] _defaults =
    [
        new InkToolbarBallpointPenButton(), new InkToolbarPencilButton(), new InkToolbarHighlighterButton(),
        new InkToolbarEraserButton(), new InkToolbarStencilButton()
    ];
    private readonly List<InkToolbarButton> _buttons = [];
    private StackPanel? _tools;
    private InkToolbarPenConfigurationControl? _configuration;
    private InkPresenter? _presenter;
    private bool _updating;
    private InkToolbarStencilButton? Stencil => GetMenuButton(InkToolbarMenuKind.Stencil) as InkToolbarStencilButton;

    public InkToolbar()
    {
        Children.CollectionChanged += (_, _) => BuildTools();
        BuildTools();
    }

    public InkToolbarToolButton? GetToolButton(InkToolbarTool tool) =>
        _buttons.OfType<InkToolbarToolButton>().FirstOrDefault(b => b.ToolKind == tool);
    public InkToolbarToggleButton? GetToggleButton(InkToolbarToggle toggle) =>
        _buttons.OfType<InkToolbarToggleButton>().FirstOrDefault(b => b.ToggleKind == toggle);
    public InkToolbarMenuButton? GetMenuButton(InkToolbarMenuKind menu) =>
        _buttons.OfType<InkToolbarMenuButton>().FirstOrDefault(b => b.MenuKind == menu);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        _tools?.Children.Clear();
        base.OnApplyTemplate(e);
        _tools = e.NameScope.Find<StackPanel>("PART_Tools");
        _configuration = e.NameScope.Find<InkToolbarPenConfigurationControl>("PART_Configuration");
        BuildTools();
    }

    private void BuildTools()
    {
        _tools?.Children.Clear();
        foreach (var button in _buttons)
        {
            button.Click -= ToolClicked;
            button.PropertyChanged -= ToolChanged;
        }
        _buttons.Clear();
        _buttons.AddRange(_defaults.Where(button => InitialControls switch
        {
            InkToolbarInitialControls.None => false,
            InkToolbarInitialControls.PensOnly => button is InkToolbarPenButton,
            InkToolbarInitialControls.AllExceptPens => button is not InkToolbarPenButton,
            _ => true
        }));
        _buttons.AddRange(Children);
        foreach (var button in _buttons)
        {
            button.Click += ToolClicked;
            button.PropertyChanged += ToolChanged;
            _tools?.Children.Add(button);
        }
        if (Stencil is { } stencil && _tools is not null)
        {
            var more = new Button
            {
                Content = new FontIcon { Glyph = "\uE70D", FontSize = 10 }, Width = 20, Height = 36,
                MinWidth = 0, MinHeight = 0, Padding = default, VerticalAlignment = VerticalAlignment.Center
            };
            more.Classes.Add("subtle");
            AutomationProperties.SetName(more, "Drawing guides");
            ToolTip.SetTip(more, "Drawing guides");
            more.Click += (_, _) => ShowGuides(stencil, more);
            _tools.Children.Add(more);
        }
        if (ActiveTool is null || !_buttons.Contains(ActiveTool))
            SetCurrentValue(ActiveToolProperty, _buttons.OfType<InkToolbarToolButton>().FirstOrDefault());
        ApplyActiveTool();
        ApplyStencil();
    }

    private void ToolClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is InkToolbarRulerButton ruler)
        {
            SetCurrentValue(IsStencilButtonCheckedProperty, ruler.IsChecked == true);
            return;
        }
        if (sender is not InkToolbarToolButton tool) return;
        var repeated = tool == ActiveTool;
        SetCurrentValue(ActiveToolProperty, tool);
        tool.IsChecked = true;
        if (!repeated || !tool.IsExtensionGlyphShown) return;
        if (tool is InkToolbarEraserButton { IsClearAllVisible: true })
        {
            var clear = new Button { Content = "Erase all ink" };
            var flyout = ShowMenu(tool, clear);
            clear.Click += (_, _) =>
            {
                _presenter?.StrokeContainer.Clear();
                EraseAllClicked?.Invoke(this, EventArgs.Empty);
                flyout.Hide();
            };
        }
        else if (tool is InkToolbarCustomToolButton { ConfigurationContent: { } custom })
            ShowMenu(tool, custom);
        else if (tool is InkToolbarCustomPenButton { ConfigurationContent: { } content })
            ShowMenu(tool, content);
        else if (tool is InkToolbarPenButton pen)
            ShowMenu(tool, new InkToolbarPenConfigurationControl { PenButton = pen });
    }

    private Flyout ShowMenu(Control anchor, Control content)
    {
        var flyout = new Flyout
        {
            Content = content,
            Placement = ButtonFlyoutPlacement switch
            {
                InkToolbarButtonFlyoutPlacement.Top => Primitives.FlyoutPlacementMode.Top,
                InkToolbarButtonFlyoutPlacement.Left => Primitives.FlyoutPlacementMode.Left,
                InkToolbarButtonFlyoutPlacement.Right => Primitives.FlyoutPlacementMode.Right,
                _ => Primitives.FlyoutPlacementMode.Bottom
            }
        };
        flyout.Closed += (_, _) => flyout.Content = null;
        flyout.ShowAt(anchor);
        return flyout;
    }

    private void ShowGuides(InkToolbarStencilButton stencil, Button more)
    {
        var list = new StackPanel { Spacing = 4 };
        Flyout? menu = null;
        void Add(string label, InkToolbarStencilKind kind)
        {
            var option = new InkToolbarFlyoutItem
            {
                Kind = InkToolbarFlyoutItemKind.Radio, Content = label, HorizontalAlignment = HorizontalAlignment.Stretch,
                IsChecked = IsStencilButtonChecked && stencil.SelectedStencil == kind
            };
            option.Click += (_, _) =>
            {
                stencil.SelectedStencil = kind;
                SetCurrentValue(IsStencilButtonCheckedProperty, true);
                menu?.Hide();
            };
            list.Children.Add(option);
        }
        if (stencil.IsRulerItemVisible) Add("Ruler", InkToolbarStencilKind.Ruler);
        if (stencil.IsProtractorItemVisible) Add("Protractor", InkToolbarStencilKind.Protractor);
        if (list.Children.Count != 0) menu = ShowMenu(more, list);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (_updating || _buttons is null) return;
        var property = change.Property;
        if (property == InitialControlsProperty) BuildTools();
        else if (property == ActiveToolProperty)
        {
            ApplyActiveTool();
            ActiveToolChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (property == TargetInkCanvasProperty || property == TargetInkPresenterProperty)
        {
            if (_presenter?.Canvas.Stencil is { } old) old.IsVisible = false;
            _presenter = TargetInkPresenter ?? TargetInkCanvas?.InkPresenter;
            ApplyActiveTool();
            ApplyStencil();
        }
        else if (property == SelectedColorProperty || property == SelectedThicknessProperty)
        {
            if (ActiveTool is not InkToolbarPenButton pen) return;
            _updating = true;
            try
            {
                if (property == SelectedColorProperty) pen.SelectColor(SelectedColor);
                else pen.SetCurrentValue(InkToolbarPenButton.SelectedStrokeWidthProperty,
                    Math.Clamp(SelectedThickness, pen.MinStrokeWidth, Math.Max(pen.MinStrokeWidth, pen.MaxStrokeWidth)));
            }
            finally { _updating = false; }
            ApplyActiveTool();
        }
        else if (property == IsRulerButtonCheckedProperty)
        {
            if (Stencil is { } stencil) stencil.SelectedStencil = InkToolbarStencilKind.Ruler;
            SetCurrentValue(IsStencilButtonCheckedProperty, IsRulerButtonChecked);
        }
        else if (property == IsStencilButtonCheckedProperty)
        {
            ApplyStencil();
            if (Stencil is { } stencil) IsStencilButtonCheckedChanged?.Invoke(this, new(stencil));
        }
        else if (property == OrientationProperty && _configuration is not null) _configuration.Orientation = Orientation;
    }

    private void ToolChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (_updating) return;
        if (sender == ActiveTool && (e.Property == InkToolbarPenButton.SelectedBrushIndexProperty ||
            e.Property == InkToolbarPenButton.SelectedStrokeWidthProperty)) ApplyActiveTool();
        if (e.Property == InkToolbarStencilButton.SelectedStencilProperty) ApplyStencil();
    }

    private void ApplyActiveTool()
    {
        if (_updating) return;
        _updating = true;
        try
        {
            foreach (var tool in _buttons.OfType<InkToolbarToolButton>()) tool.IsChecked = tool == ActiveTool;
            if (_configuration is not null)
            {
                _configuration.Orientation = Orientation;
                _configuration.PenButton = ActiveTool as InkToolbarPenButton;
                _configuration.IsVisible = _configuration.PenButton is not null;
            }
            if (_presenter is not null)
                _presenter.InputProcessingConfiguration.Mode = ActiveTool switch
                {
                    InkToolbarEraserButton => InkInputProcessingMode.Erasing,
                    InkToolbarCustomToolButton => InkInputProcessingMode.None,
                    _ => InkInputProcessingMode.Inking
                };
            if (ActiveTool is not InkToolbarPenButton pen) return;
            var attributes = pen.Attributes();
            InkDrawingAttributes = attributes;
            SetCurrentValue(SelectedColorProperty, attributes.Color);
            SetCurrentValue(SelectedThicknessProperty, attributes.Size.Width);
            _presenter?.UpdateDefaultDrawingAttributes(attributes);
        }
        finally { _updating = false; }
        InkDrawingAttributesChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ApplyStencil()
    {
        var stencil = Stencil;
        if (stencil is null || _presenter is null)
        {
            if (_presenter?.Canvas.Stencil is { } previous) previous.IsVisible = false;
            return;
        }
        _updating = true;
        try
        {
            if (stencil.Ruler?.Canvas != _presenter.Canvas)
            {
                stencil.Ruler = new InkPresenterRuler(_presenter);
                stencil.Protractor = new InkPresenterProtractor(_presenter);
            }
            var ruler = stencil.SelectedStencil == InkToolbarStencilKind.Ruler;
            stencil.Ruler.IsVisible = ruler && IsStencilButtonChecked;
            stencil.Protractor!.IsVisible = !ruler && IsStencilButtonChecked;
            stencil.IsChecked = IsStencilButtonChecked;
            SetCurrentValue(IsRulerButtonCheckedProperty, ruler && IsStencilButtonChecked);
        }
        finally { _updating = false; }
    }
}
