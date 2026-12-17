using Avalonia.Controls;
using Avalonia.Interactivity;

namespace WinUI.Avalonia.Gallery;

public partial class GalleryControlExample : UserControl
{
    public GalleryControlExample()
    {
        InitializeComponent();
    }

    private double _originalMaxWidth;

    protected override global::Avalonia.Size MeasureOverride(global::Avalonia.Size availableSize)
    {
        var width = availableSize.Width - Card.BorderThickness.Left - Card.BorderThickness.Right;
        var padding = SampleHost.Padding.Left + SampleHost.Padding.Right;
        var sampleWidth = 320d;
        if (Sample is Control sample)
        {
            var margin = sample.Margin.Left + sample.Margin.Right;
            if (double.IsFinite(sample.Width))
            {
                sampleWidth = Math.Min(sample.Width, _originalMaxWidth);
                // Preserve the authored width so wider windows can restore the full example.
                sample.SetCurrentValue(MaxWidthProperty, Math.Min(_originalMaxWidth, Math.Max(0, width - padding - margin)));
            }
            sampleWidth = Math.Max(sample.MinWidth, sampleWidth) + margin;
        }

        // Reserve the side columns before arranging. A stacked panel fills the card, so
        // using its current bounds here would prevent switching back on window growth.
        var required = sampleWidth + padding;
        if (Options is not null && !_optionsBelow)
            required += Math.Min(_optionsWidth, Options is Control options && double.IsFinite(options.Width)
                ? options.Width : _optionsWidth) + 33;
        if (Output is not null && !_outputBelow)
            required += 320;
        var stack = width < 610 || width < required;
        if (stack != _stackPanels)
        {
            _stackPanels = stack;
            UpdateSidePanel();
        }
        return base.MeasureOverride(availableSize);
    }

    public string Header
    {
        get => HeaderText.Text ?? string.Empty;
        set => HeaderText.Text = value;
    }

    public object? Sample
    {
        get => SampleHost.Content;
        set
        {
            if (SampleHost.Content is Control old && double.IsFinite(old.Width))
                old.SetCurrentValue(MaxWidthProperty, _originalMaxWidth);
            _originalMaxWidth = value is Control control ? control.MaxWidth : double.PositiveInfinity;
            SampleHost.Content = value;
        }
    }

    public bool StretchSample
    {
        get => SampleHost.HorizontalContentAlignment == global::Avalonia.Layout.HorizontalAlignment.Stretch;
        set => SampleHost.HorizontalContentAlignment = value
            ? global::Avalonia.Layout.HorizontalAlignment.Stretch
            : global::Avalonia.Layout.HorizontalAlignment.Left;
    }

    public object? Output
    {
        get => OutputHost.Content;
        set
        {
            OutputHost.Content = value;
            UpdateSidePanel();
        }
    }

    public object? Options
    {
        get => OptionsHost.Content;
        set
        {
            OptionsHost.Content = value;
            UpdateSidePanel();
        }
    }

    public bool OptionsBelow
    {
        get => _optionsBelow;
        set
        {
            _optionsBelow = value;
            UpdateOptionsPlacement();
        }
    }

    private bool _stackPanels;
    private bool _optionsBelow;
    private bool _outputBelow;
    private double _optionsWidth = 320;

    public bool OutputBelow
    {
        get => _outputBelow;
        set
        {
            _outputBelow = value;
            UpdateSidePanel();
        }
    }

    public double OptionsWidth
    {
        get => _optionsWidth;
        set
        {
            _optionsWidth = value;
            UpdateOptionsPlacement();
        }
    }

    private string _source = string.Empty;

    public string Source
    {
        get => _source;
        set
        {
            _source = value ?? string.Empty;
            SourceContent.Content = SourcePanel.IsVisible ? _source : null;
            SourceToggle.IsVisible = !string.IsNullOrWhiteSpace(value);
        }
    }

    private void UpdateSidePanel()
    {
        OutputPanel.IsVisible = Output is not null;
        OptionsPanel.IsVisible = Options is not null;
        UpdateOutputPlacement();
        UpdateOptionsPlacement();
    }

    private void UpdateOutputPlacement()
    {
        if (OutputPanel is null)
            return;

        if (_outputBelow || _stackPanels)
        {
            Grid.SetRow(OutputPanel, 1);
            Grid.SetColumn(OutputPanel, 0);
            Grid.SetColumnSpan(OutputPanel, _stackPanels || _outputBelowSpanAll || Options is null ? 3 : 2);
            OutputPanel.MaxWidth = double.PositiveInfinity;
            OutputPanel.MinWidth = 0;
            OutputPanel.MinHeight = 0;
            OutputPanel.HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Stretch;
            OutputPanel.Padding = new global::Avalonia.Thickness(12);
            OutputPanel.Margin = new global::Avalonia.Thickness(0);
            OutputPanel.CornerRadius = new global::Avalonia.CornerRadius(0);
            OutputPanel.BorderThickness = new global::Avalonia.Thickness(0);
        }
        else
        {
            Grid.SetRow(OutputPanel, 0);
            Grid.SetColumn(OutputPanel, 1);
            Grid.SetColumnSpan(OutputPanel, 1);
            OutputPanel.MaxWidth = 308;
            OutputPanel.MinWidth = 76;
            OutputPanel.MinHeight = 72;
            OutputPanel.HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Right;
            OutputPanel.Padding = new global::Avalonia.Thickness(16);
            OutputPanel.Margin = new global::Avalonia.Thickness(0, 12, 12, 12);
            OutputPanel.CornerRadius = new global::Avalonia.CornerRadius(8);
            OutputPanel.BorderThickness = new global::Avalonia.Thickness(0);
        }
    }

    private void UpdateOptionsPlacement()
    {
        if (OptionsPanel is null)
            return;

        if (_optionsBelow || _stackPanels)
        {
            Grid.SetRow(OptionsPanel, _outputBelow || _stackPanels ? 2 : 1);
            Grid.SetColumn(OptionsPanel, 0);
            Grid.SetColumnSpan(OptionsPanel, 3);
            Grid.SetRowSpan(OptionsPanel, 1);
            OptionsPanel.Width = double.NaN;
            OptionsPanel.MaxWidth = double.PositiveInfinity;
            OptionsPanel.MinWidth = 0;
            OptionsPanel.BorderThickness = new global::Avalonia.Thickness(0, 1, 0, 0);
            OptionsPanel.CornerRadius = new global::Avalonia.CornerRadius(0);
            OptionsPanel.Margin = new global::Avalonia.Thickness(0);
        }
        else
        {
            Grid.SetRow(OptionsPanel, 0);
            Grid.SetColumn(OptionsPanel, 2);
            Grid.SetColumnSpan(OptionsPanel, 1);
            Grid.SetRowSpan(OptionsPanel, 1);
            OptionsPanel.Width = double.NaN;
            // The option width describes the content, excluding its divider and insets.
            OptionsPanel.MaxWidth = _optionsWidth + OptionsPanel.Padding.Left + OptionsPanel.Padding.Right + 1;
            OptionsPanel.MinWidth = 0;
            OptionsPanel.BorderThickness = new global::Avalonia.Thickness(1, 0, 0, 0);
            OptionsPanel.CornerRadius = new global::Avalonia.CornerRadius(0, 8, 0, 0);
            OptionsPanel.Margin = new global::Avalonia.Thickness(0);
        }
    }

    public bool OutputBelowSpanAll
    {
        get => _outputBelowSpanAll;
        set
        {
            _outputBelowSpanAll = value;
            UpdateOutputPlacement();
        }
    }

    private bool _outputBelowSpanAll;

    private void OnSourceToggleClick(object? sender, RoutedEventArgs e)
    {
        if (!SourcePanel.IsVisible)
            SourceContent.Content = Source;
        SourcePanel.IsVisible = !SourcePanel.IsVisible;
        SourceChevron.Glyph = SourcePanel.IsVisible ? "\uE70E" : "\uE70D";
    }
}
