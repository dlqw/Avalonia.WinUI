using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.Gallery;

using ScrollViewer = global::Avalonia.Controls.ScrollViewer;

internal sealed class BackdropDemoWindow : Window
{
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap };
    private readonly SystemBackdropController? _controller;
    private SystemBackdropKind _current;

    public BackdropDemoWindow(SystemBackdropKind initialKind = SystemBackdropKind.Mica, bool useController = false)
    {
        _current = initialKind;
        if (useController)
            _controller = initialKind is SystemBackdropKind.Mica or SystemBackdropKind.MicaAlt
                ? new MicaController() : new DesktopAcrylicController();

        Title = _controller?.GetType().Name ?? "System backdrop";
        Width = 740;
        Height = 420;
        MinHeight = 320;
        MinWidth = 380;
        var buttons = new WrapPanel { ItemSpacing = 8, LineSpacing = 8 };
        void Add(string label, SystemBackdropKind kind)
        {
            var button = new Button { Content = label };
            button.Click += (_, _) => Select(kind);
            buttons.Children.Add(button);
        }
        if (_controller is not DesktopAcrylicController)
        {
            Add("Mica", SystemBackdropKind.Mica);
            Add("Mica Alt", SystemBackdropKind.MicaAlt);
        }
        if (_controller is not MicaController)
        {
            Add("Acrylic", SystemBackdropKind.Acrylic);
            Add("Acrylic Thin", SystemBackdropKind.AcrylicThin);
        }
        Add("None", SystemBackdropKind.None);
        var body = new StackPanel { Spacing = 16, Children =
        {
            new TextBlock { Text = Title, FontSize = 24, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap },
            buttons
        } };
        if (_controller != null)
        {
            var energy = new CheckBox { Content = "Simulate energy saver" };
            energy.IsCheckedChanged += (_, _) =>
            {
                _controller.Configuration.IsEnergySaver = energy.IsChecked == true;
                UpdateStatus();
            };
            body.Children.Add(energy);
        }
        body.Children.Add(_status);
        var card = new Border
        {
            Margin = new Thickness(32), CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1),
            Padding = new Thickness(24), Child = body, VerticalAlignment = VerticalAlignment.Center
        };
        card.Bind(Border.BackgroundProperty, new DynamicResourceExtension("CardBackgroundFillColorDefaultBrush"));
        card.Bind(Border.BorderBrushProperty, new DynamicResourceExtension("CardStrokeColorDefaultBrush"));
        Content = new ScrollViewer { Content = card };
        Opened += (_, _) => Select(initialKind);
        Closed += (_, _) => _controller?.Dispose();
        PropertyChanged += (_, e) =>
        {
            if (e.Property == ActualTransparencyLevelProperty && IsVisible) UpdateStatus();
        };
    }

    private void Select(SystemBackdropKind kind)
    {
        _current = kind;
        if (_controller == null) SystemBackdrop.Apply(this, kind);
        else if (kind == SystemBackdropKind.None) _controller.RemoveSystemBackdropTarget(this);
        else
        {
            if (_controller is MicaController mica)
                mica.Kind = kind == SystemBackdropKind.MicaAlt ? MicaKind.Alt : MicaKind.Base;
            if (_controller is DesktopAcrylicController acrylic)
                acrylic.Kind = kind == SystemBackdropKind.AcrylicThin ? DesktopAcrylicKind.Thin : DesktopAcrylicKind.Base;
            _controller.AddSystemBackdropTarget(this);
        }
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        var status = SystemBackdrop.GetStatus(this);
        _status.Text = _current == SystemBackdropKind.None
            ? "The original window background has been restored."
            : $"{_current}   ·   {(status.IsApplied ? "Active" : "Inactive")}   ·   {status.ActualLevel}" +
              (status.FallbackReason is { } reason ? Environment.NewLine + reason : "");
    }
}
