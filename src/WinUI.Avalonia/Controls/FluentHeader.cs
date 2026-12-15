using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;

namespace WinUI.Avalonia.Controls;

public sealed class FluentHeader
{
    public static readonly AttachedProperty<object?> HeaderProperty =
        AvaloniaProperty.RegisterAttached<FluentHeader, Control, object?>("Header");

    public static readonly AttachedProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.RegisterAttached<FluentHeader, Control, IDataTemplate?>("HeaderTemplate");

    public static readonly AttachedProperty<string?> DescriptionProperty =
        AvaloniaProperty.RegisterAttached<FluentHeader, Control, string?>("Description");

    public static object? GetHeader(Control control) => control.GetValue(HeaderProperty);
    public static void SetHeader(Control control, object? value) => control.SetValue(HeaderProperty, value);
    public static IDataTemplate? GetHeaderTemplate(Control control) => control.GetValue(HeaderTemplateProperty);
    public static void SetHeaderTemplate(Control control, IDataTemplate? value) => control.SetValue(HeaderTemplateProperty, value);
    public static string? GetDescription(Control control) => control.GetValue(DescriptionProperty);
    public static void SetDescription(Control control, string? value) => control.SetValue(DescriptionProperty, value);
}
