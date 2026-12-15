using System.Windows.Input;
using Avalonia;
using Avalonia.Data;
using Avalonia.Styling;

namespace WinUI.Avalonia.Controls;

public enum PagerControlDisplayMode
{
    Auto, ComboBox, NumberBox, ButtonPanel,
    // Legacy names accepted by ButtonPanelDisplayMode.
    None, Number, All
}

public enum PagerControlButtonVisibility { Visible, HiddenOnEdge, Hidden, Disabled }

public sealed class PagerControlSelectedIndexChangedEventArgs(int previousPageIndex, int newPageIndex) : EventArgs
{
    public int PreviousPageIndex { get; } = previousPageIndex;
    public int NewPageIndex { get; } = newPageIndex;
}

public partial class PagerControl
{
    public static readonly StyledProperty<int> NumberOfPagesProperty =
        AvaloniaProperty.Register<PagerControl, int>(nameof(NumberOfPages), 0, coerce: (_, value) => Math.Max(-1, value));

    public int NumberOfPages
    {
        get => GetValue(NumberOfPagesProperty);
        set => SetValue(NumberOfPagesProperty, value);
    }

    public static readonly StyledProperty<int> SelectedPageIndexProperty =
        AvaloniaProperty.Register<PagerControl, int>(nameof(SelectedPageIndex), 0,
            defaultBindingMode: BindingMode.TwoWay, coerce: CoerceSelectedPageIndex);

    public int SelectedPageIndex
    {
        get => GetValue(SelectedPageIndexProperty);
        set => SetValue(SelectedPageIndexProperty, value);
    }

    public static readonly StyledProperty<PagerControlDisplayMode> DisplayModeProperty =
        AvaloniaProperty.Register<PagerControl, PagerControlDisplayMode>(nameof(DisplayMode));

    public PagerControlDisplayMode DisplayMode
    {
        get => GetValue(DisplayModeProperty);
        set => SetValue(DisplayModeProperty, value);
    }

    public static readonly StyledProperty<bool> ButtonPanelAlwaysShowFirstLastPageIndexProperty =
        AvaloniaProperty.Register<PagerControl, bool>(nameof(ButtonPanelAlwaysShowFirstLastPageIndex), true);

    public bool ButtonPanelAlwaysShowFirstLastPageIndex
    {
        get => GetValue(ButtonPanelAlwaysShowFirstLastPageIndexProperty);
        set => SetValue(ButtonPanelAlwaysShowFirstLastPageIndexProperty, value);
    }

    public static readonly StyledProperty<PagerControlButtonVisibility> ButtonVisibilityProperty =
        AvaloniaProperty.Register<PagerControl, PagerControlButtonVisibility>(nameof(ButtonVisibility));

    public PagerControlButtonVisibility ButtonVisibility
    {
        get => GetValue(ButtonVisibilityProperty);
        set => SetValue(ButtonVisibilityProperty, value);
    }

    public static readonly StyledProperty<string?> PrefixTextProperty =
        AvaloniaProperty.Register<PagerControl, string?>(nameof(PrefixText));

    public string? PrefixText
    {
        get => GetValue(PrefixTextProperty);
        set => SetValue(PrefixTextProperty, value);
    }

    public static readonly StyledProperty<string?> SuffixTextProperty =
        AvaloniaProperty.Register<PagerControl, string?>(nameof(SuffixText));

    public string? SuffixText
    {
        get => GetValue(SuffixTextProperty);
        set => SetValue(SuffixTextProperty, value);
    }

    public static readonly StyledProperty<ICommand?> PagerInputCommandProperty =
        AvaloniaProperty.Register<PagerControl, ICommand?>(nameof(PagerInputCommand));

    public ICommand? PagerInputCommand
    {
        get => GetValue(PagerInputCommandProperty);
        set => SetValue(PagerInputCommandProperty, value);
    }

    public static readonly StyledProperty<PagerControlButtonVisibility> FirstButtonVisibilityProperty =
        AvaloniaProperty.Register<PagerControl, PagerControlButtonVisibility>(nameof(FirstButtonVisibility));

    public PagerControlButtonVisibility FirstButtonVisibility
    {
        get => GetValue(FirstButtonVisibilityProperty);
        set => SetValue(FirstButtonVisibilityProperty, value);
    }

    public static readonly StyledProperty<PagerControlButtonVisibility> FirstPageButtonVisibilityProperty =
        FirstButtonVisibilityProperty;

    public PagerControlButtonVisibility FirstPageButtonVisibility
    {
        get => FirstButtonVisibility;
        set => FirstButtonVisibility = value;
    }

    public static readonly StyledProperty<ControlTheme?> FirstButtonStyleProperty =
        AvaloniaProperty.Register<PagerControl, ControlTheme?>(nameof(FirstButtonStyle));

    public ControlTheme? FirstButtonStyle
    {
        get => GetValue(FirstButtonStyleProperty);
        set => SetValue(FirstButtonStyleProperty, value);
    }

    public static readonly StyledProperty<ICommand?> FirstButtonCommandProperty =
        AvaloniaProperty.Register<PagerControl, ICommand?>(nameof(FirstButtonCommand));

    public ICommand? FirstButtonCommand
    {
        get => GetValue(FirstButtonCommandProperty);
        set => SetValue(FirstButtonCommandProperty, value);
    }

    public static readonly StyledProperty<PagerControlButtonVisibility> PreviousButtonVisibilityProperty =
        AvaloniaProperty.Register<PagerControl, PagerControlButtonVisibility>(nameof(PreviousButtonVisibility));

    public PagerControlButtonVisibility PreviousButtonVisibility
    {
        get => GetValue(PreviousButtonVisibilityProperty);
        set => SetValue(PreviousButtonVisibilityProperty, value);
    }

    public static readonly StyledProperty<PagerControlButtonVisibility> PreviousPageButtonVisibilityProperty =
        PreviousButtonVisibilityProperty;

    public PagerControlButtonVisibility PreviousPageButtonVisibility
    {
        get => PreviousButtonVisibility;
        set => PreviousButtonVisibility = value;
    }

    public static readonly StyledProperty<ControlTheme?> PreviousButtonStyleProperty =
        AvaloniaProperty.Register<PagerControl, ControlTheme?>(nameof(PreviousButtonStyle));

    public ControlTheme? PreviousButtonStyle
    {
        get => GetValue(PreviousButtonStyleProperty);
        set => SetValue(PreviousButtonStyleProperty, value);
    }

    public static readonly StyledProperty<ICommand?> PreviousButtonCommandProperty =
        AvaloniaProperty.Register<PagerControl, ICommand?>(nameof(PreviousButtonCommand));

    public ICommand? PreviousButtonCommand
    {
        get => GetValue(PreviousButtonCommandProperty);
        set => SetValue(PreviousButtonCommandProperty, value);
    }

    public static readonly StyledProperty<PagerControlButtonVisibility> NextButtonVisibilityProperty =
        AvaloniaProperty.Register<PagerControl, PagerControlButtonVisibility>(nameof(NextButtonVisibility));

    public PagerControlButtonVisibility NextButtonVisibility
    {
        get => GetValue(NextButtonVisibilityProperty);
        set => SetValue(NextButtonVisibilityProperty, value);
    }

    public static readonly StyledProperty<PagerControlButtonVisibility> NextPageButtonVisibilityProperty =
        NextButtonVisibilityProperty;

    public PagerControlButtonVisibility NextPageButtonVisibility
    {
        get => NextButtonVisibility;
        set => NextButtonVisibility = value;
    }

    public static readonly StyledProperty<ControlTheme?> NextButtonStyleProperty =
        AvaloniaProperty.Register<PagerControl, ControlTheme?>(nameof(NextButtonStyle));

    public ControlTheme? NextButtonStyle
    {
        get => GetValue(NextButtonStyleProperty);
        set => SetValue(NextButtonStyleProperty, value);
    }

    public static readonly StyledProperty<ICommand?> NextButtonCommandProperty =
        AvaloniaProperty.Register<PagerControl, ICommand?>(nameof(NextButtonCommand));

    public ICommand? NextButtonCommand
    {
        get => GetValue(NextButtonCommandProperty);
        set => SetValue(NextButtonCommandProperty, value);
    }

    public static readonly StyledProperty<PagerControlButtonVisibility> LastButtonVisibilityProperty =
        AvaloniaProperty.Register<PagerControl, PagerControlButtonVisibility>(nameof(LastButtonVisibility));

    public PagerControlButtonVisibility LastButtonVisibility
    {
        get => GetValue(LastButtonVisibilityProperty);
        set => SetValue(LastButtonVisibilityProperty, value);
    }

    public static readonly StyledProperty<PagerControlButtonVisibility> LastPageButtonVisibilityProperty =
        LastButtonVisibilityProperty;

    public PagerControlButtonVisibility LastPageButtonVisibility
    {
        get => LastButtonVisibility;
        set => LastButtonVisibility = value;
    }

    public static readonly StyledProperty<ControlTheme?> LastButtonStyleProperty =
        AvaloniaProperty.Register<PagerControl, ControlTheme?>(nameof(LastButtonStyle));

    public ControlTheme? LastButtonStyle
    {
        get => GetValue(LastButtonStyleProperty);
        set => SetValue(LastButtonStyleProperty, value);
    }

    public static readonly StyledProperty<ICommand?> LastButtonCommandProperty =
        AvaloniaProperty.Register<PagerControl, ICommand?>(nameof(LastButtonCommand));

    public ICommand? LastButtonCommand
    {
        get => GetValue(LastButtonCommandProperty);
        set => SetValue(LastButtonCommandProperty, value);
    }

    public static readonly DirectProperty<PagerControl, PagerControlTemplateSettings> TemplateSettingsProperty =
        AvaloniaProperty.RegisterDirect<PagerControl, PagerControlTemplateSettings>(nameof(TemplateSettings), p => p.TemplateSettings);

    public PagerControlTemplateSettings TemplateSettings { get; } = new();

    public static readonly StyledProperty<PagerControlDisplayMode> ButtonPanelDisplayModeProperty = DisplayModeProperty;

    public PagerControlDisplayMode ButtonPanelDisplayMode
    {
        get => DisplayMode;
        set => DisplayMode = value;
    }

    public event EventHandler<PagerControlSelectedIndexChangedEventArgs>? SelectedIndexChanged;
    public event EventHandler? PageChanged;

    private static int CoerceSelectedPageIndex(AvaloniaObject sender, int value)
    {
        int count = sender.GetValue(NumberOfPagesProperty);
        return Math.Clamp(value, 0, count <= 0 ? int.MaxValue - 1 : count - 1);
    }
}
