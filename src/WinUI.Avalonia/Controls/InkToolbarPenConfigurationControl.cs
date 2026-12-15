using System.Collections.Specialized;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Utilities;

namespace WinUI.Avalonia.Controls;

public sealed class InkToolbarPenConfigurationControl : UserControl,
    IWeakEventSubscriber<AvaloniaPropertyChangedEventArgs>, IWeakEventSubscriber<NotifyCollectionChangedEventArgs>
{
    public static readonly StyledProperty<InkToolbarPenButton?> PenButtonProperty =
        AvaloniaProperty.Register<InkToolbarPenConfigurationControl, InkToolbarPenButton?>(nameof(PenButton));

    public InkToolbarPenButton? PenButton { get => GetValue(PenButtonProperty); set => SetValue(PenButtonProperty, value); }
    private readonly StackPanel _panel = new() { Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
    private readonly StackPanel _colors = new() { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
    private readonly InkToolbarStrokeWidthSlider _thickness = new() { Width = 96, MinWidth = 0, VerticalAlignment = VerticalAlignment.Center };
    private bool _sync;

    public InkToolbarPenConfigurationControl()
    {
        Content = _panel;
        ActualThemeVariantChanged += (_, _) => Refresh();
        _panel.Children.Add(_colors);
        _panel.Children.Add(_thickness);
        Orientation = Orientation.Horizontal;
        AutomationProperties.SetName(_thickness, "Stroke width");
        _thickness.ValueChanged += (_, e) =>
        {
            if (!_sync && PenButton is { } pen) pen.SetCurrentValue(InkToolbarPenButton.SelectedStrokeWidthProperty, e.NewValue);
        };
    }

    public Orientation Orientation
    {
        get => _panel.Orientation;
        set
        {
            _colors.Orientation = _panel.Orientation = _thickness.Orientation = value;
            _thickness.Width = value == Orientation.Horizontal ? 96 : 32;
            _thickness.Height = value == Orientation.Horizontal ? 32 : 96;
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != PenButtonProperty) return;
        if (change.OldValue is InkToolbarPenButton old)
        {
            WeakEvents.AvaloniaPropertyChanged.Unsubscribe(old, this);
            WeakEvents.CollectionChanged.Unsubscribe(old.Palette, this);
        }
        if (PenButton is { } current)
        {
            WeakEvents.AvaloniaPropertyChanged.Subscribe(current, this);
            WeakEvents.CollectionChanged.Subscribe(current.Palette, this);
        }
        Rebuild();
    }

    void IWeakEventSubscriber<NotifyCollectionChangedEventArgs>.OnEvent(object? sender, WeakEvent ev,
        NotifyCollectionChangedEventArgs e) => Rebuild();

    void IWeakEventSubscriber<AvaloniaPropertyChangedEventArgs>.OnEvent(object? sender, WeakEvent ev,
        AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == InkToolbarPenButton.MinStrokeWidthProperty || e.Property == InkToolbarPenButton.MaxStrokeWidthProperty ||
            e.Property == InkToolbarPenButton.SelectedBrushIndexProperty || e.Property == InkToolbarPenButton.SelectedStrokeWidthProperty)
            Refresh();
    }

    private void Rebuild()
    {
        _colors.Children.Clear();
        if (PenButton is not { } pen) return;
        foreach (var brush in pen.Palette)
        {
            var index = _colors.Children.Count;
            var circle = new Border { Background = brush, CornerRadius = new CornerRadius(9), Width = 18, Height = 18 };
            var button = new Button
            {
                Width = 26, Height = 26, MinHeight = 0, MinWidth = 0, Padding = default, Content = circle,
                CornerRadius = new CornerRadius(13), BorderThickness = new Thickness(2), Background = Brushes.Transparent
            };
            AutomationProperties.SetName(button, $"Color {brush}");
            ToolTip.SetTip(button, brush.ToString());
            button.Click += (_, _) => pen.SetCurrentValue(InkToolbarPenButton.SelectedBrushIndexProperty, index);
            _colors.Children.Add(button);
        }
        Refresh();
    }

    private void Refresh()
    {
        if (PenButton is not { } pen) return;
        _sync = true;
        try
        {
            _thickness.Minimum = pen.MinStrokeWidth;
            _thickness.Maximum = pen.MaxStrokeWidth;
            _thickness.Value = pen.SelectedStrokeWidth;
            for (var i = 0; i < _colors.Children.Count; i++)
            {
                var button = (Button)_colors.Children[i];
                button.BorderBrush = i == pen.SelectedBrushIndex &&
                    this.TryFindResource("TextFillColorPrimaryBrush", ActualThemeVariant, out var resource)
                    && resource is IBrush brush ? brush : Brushes.Transparent;
            }
        }
        finally { _sync = false; }
    }
}
