using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Metadata;
using Avalonia.Styling;

namespace WinUI.Avalonia.Controls;

public class Flyout : Primitives.FlyoutBase
{
    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<Flyout, object?>(nameof(Content));
    public static readonly StyledProperty<IDataTemplate?> ContentTemplateProperty =
        AvaloniaProperty.Register<Flyout, IDataTemplate?>(nameof(ContentTemplate));
    public static readonly StyledProperty<ControlTheme?> FlyoutPresenterStyleProperty = FlyoutPresenterThemeProperty;

    [Content]
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    public IDataTemplate? ContentTemplate
    {
        get => GetValue(ContentTemplateProperty);
        set => SetValue(ContentTemplateProperty, value);
    }

    public ControlTheme? FlyoutPresenterStyle
    {
        get => FlyoutPresenterTheme;
        set => FlyoutPresenterTheme = value;
    }

    protected override Control CreatePresenter() => new FlyoutPresenter
    {
        [!ContentControl.ContentProperty] = this[!ContentProperty],
        [!ContentControl.ContentTemplateProperty] = this[!ContentTemplateProperty]
    };
}
