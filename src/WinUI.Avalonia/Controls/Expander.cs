using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Interactivity;

namespace WinUI.Avalonia.Controls;

public sealed class ExpanderTemplateSettings : AvaloniaObject
{
    public static readonly DirectProperty<ExpanderTemplateSettings, double> ContentHeightProperty =
        AvaloniaProperty.RegisterDirect<ExpanderTemplateSettings, double>(nameof(ContentHeight), s => s.ContentHeight);
    public static readonly DirectProperty<ExpanderTemplateSettings, double> NegativeContentHeightProperty =
        AvaloniaProperty.RegisterDirect<ExpanderTemplateSettings, double>(nameof(NegativeContentHeight), s => s.NegativeContentHeight);

    private double _height;
    public double ContentHeight => _height;
    public double NegativeContentHeight => -_height;

    internal void Update(double height)
    {
        var old = _height;
        if (SetAndRaise(ContentHeightProperty, ref _height, height))
            RaisePropertyChanged(NegativeContentHeightProperty, -old, -height);
    }
}

public sealed class ExpanderExpandingEventArgs : EventArgs { }
public sealed class ExpanderCollapsedEventArgs : EventArgs { }

public class Expander : global::Avalonia.Controls.Expander
{
    public static readonly StyledProperty<IDataTemplateSelector?> HeaderTemplateSelectorProperty =
        AvaloniaProperty.Register<Expander, IDataTemplateSelector?>(nameof(HeaderTemplateSelector));
    public static readonly DirectProperty<Expander, ExpanderTemplateSettings> TemplateSettingsProperty =
        AvaloniaProperty.RegisterDirect<Expander, ExpanderTemplateSettings>(nameof(TemplateSettings), control => control.TemplateSettings);

    public ExpanderTemplateSettings TemplateSettings { get; } = new();
    public IDataTemplateSelector? HeaderTemplateSelector
    {
        get => GetValue(HeaderTemplateSelectorProperty);
        set => SetValue(HeaderTemplateSelectorProperty, value);
    }

    public new event EventHandler<ExpanderExpandingEventArgs>? Expanding;
    public new event EventHandler<ExpanderCollapsedEventArgs>? Collapsed;

    private ContentPresenter? _header;
    private IDisposable? _selectedTemplate;
    private bool _pendingCollapse;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _header = e.NameScope.Find<ContentPresenter>("HeaderPresenter");
        ApplyHeaderTemplate();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == IsExpandedProperty)
        {
            _pendingCollapse = !IsExpanded;
            if (IsExpanded) Expanding?.Invoke(this, new());
        }
        base.OnPropertyChanged(change);
        if (change.Property == HeaderProperty || change.Property == HeaderTemplateProperty ||
            change.Property == HeaderTemplateSelectorProperty) ApplyHeaderTemplate();
    }

    protected override void OnCollapsed(RoutedEventArgs eventArgs)
    {
        base.OnCollapsed(eventArgs);
        if (IsExpanded || !_pendingCollapse) return;
        _pendingCollapse = false;
        Collapsed?.Invoke(this, new());
    }

    private void ApplyHeaderTemplate()
    {
        _selectedTemplate?.Dispose();
        _selectedTemplate = null;
        if (_header != null && HeaderTemplate == null &&
            HeaderTemplateSelector?.SelectTemplate(Header, _header) is { } template)
            _selectedTemplate = _header.SetValue(ContentPresenter.ContentTemplateProperty, template, BindingPriority.Animation);
    }
}
