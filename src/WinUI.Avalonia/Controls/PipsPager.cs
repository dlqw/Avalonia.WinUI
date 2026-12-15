using Avalonia.Automation;
using Avalonia.Controls.Primitives;
using Avalonia.Styling;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public enum PipsPagerButtonVisibility
{
    Visible,
    VisibleOnPointerOver,
    Collapsed
}

public enum PipsPagerWrapMode
{
    None,
    Wrap
}

public sealed class PipsPagerSelectedIndexChangedEventArgs : RoutedEventArgs { }

public sealed class PipsPagerTemplateSettings : AvaloniaObject
{
    private readonly PageList _pages = new();
    public IReadOnlyList<int> PipsPagerItems => _pages;

    internal void Update(int count, int visible, int index, bool reset)
    {
        if (count >= 0) _pages.Reset(count);
        else
        {
            int length = reset ? visible : Math.Max(_pages.Count, visible);
            if (index >= length && index < int.MaxValue) length = index + 1;
            else if (index == length - 1 && length < int.MaxValue) length++;
            _pages.Reset(length);
        }
    }
}

public class PipsPager : TemplatedControl
{
    public static readonly StyledProperty<int> NumberOfPagesProperty =
        AvaloniaProperty.Register<PipsPager, int>(nameof(NumberOfPages), -1, coerce: (_, v) => Math.Max(-1, v));
    public static readonly StyledProperty<int> SelectedPageIndexProperty =
        AvaloniaProperty.Register<PipsPager, int>(nameof(SelectedPageIndex), 0, coerce: (o, v) =>
        {
            var pager = (PipsPager)o;
            return Math.Clamp(v, 0, pager.NumberOfPages < 0 ? int.MaxValue - 1 : Math.Max(0, pager.NumberOfPages - 1));
        });
    public static readonly StyledProperty<int> MaxVisiblePipsProperty =
        AvaloniaProperty.Register<PipsPager, int>(nameof(MaxVisiblePips), 5, coerce: (_, v) => Math.Max(0, v));
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<PipsPager, Orientation>(nameof(Orientation), Orientation.Horizontal);
    public static readonly StyledProperty<PipsPagerButtonVisibility> PreviousButtonVisibilityProperty =
        AvaloniaProperty.Register<PipsPager, PipsPagerButtonVisibility>(
            nameof(PreviousButtonVisibility), PipsPagerButtonVisibility.Collapsed);
    public static readonly StyledProperty<PipsPagerButtonVisibility> NextButtonVisibilityProperty =
        AvaloniaProperty.Register<PipsPager, PipsPagerButtonVisibility>(
            nameof(NextButtonVisibility), PipsPagerButtonVisibility.Collapsed);
    public static readonly StyledProperty<PipsPagerWrapMode> WrapModeProperty =
        AvaloniaProperty.Register<PipsPager, PipsPagerWrapMode>(nameof(WrapMode));

    public int NumberOfPages
    {
        get => GetValue(NumberOfPagesProperty);
        set => SetValue(NumberOfPagesProperty, value);
    }

    public int SelectedPageIndex
    {
        get => GetValue(SelectedPageIndexProperty);
        set => SetValue(SelectedPageIndexProperty, value);
    }

    public int MaxVisiblePips
    {
        get => GetValue(MaxVisiblePipsProperty);
        set => SetValue(MaxVisiblePipsProperty, value);
    }

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public PipsPagerButtonVisibility PreviousButtonVisibility
    {
        get => GetValue(PreviousButtonVisibilityProperty);
        set => SetValue(PreviousButtonVisibilityProperty, value);
    }

    public PipsPagerButtonVisibility NextButtonVisibility
    {
        get => GetValue(NextButtonVisibilityProperty);
        set => SetValue(NextButtonVisibilityProperty, value);
    }

    public PipsPagerWrapMode WrapMode
    {
        get => GetValue(WrapModeProperty);
        set => SetValue(WrapModeProperty, value);
    }

    public static readonly StyledProperty<ControlTheme?> NormalPipStyleProperty =
        AvaloniaProperty.Register<PipsPager, ControlTheme?>(nameof(NormalPipStyle));

    public ControlTheme? NormalPipStyle
    {
        get => GetValue(NormalPipStyleProperty);
        set => SetValue(NormalPipStyleProperty, value);
    }

    public static readonly StyledProperty<ControlTheme?> SelectedPipStyleProperty =
        AvaloniaProperty.Register<PipsPager, ControlTheme?>(nameof(SelectedPipStyle));

    public ControlTheme? SelectedPipStyle
    {
        get => GetValue(SelectedPipStyleProperty);
        set => SetValue(SelectedPipStyleProperty, value);
    }

    public static readonly StyledProperty<ControlTheme?> PreviousButtonStyleProperty =
        AvaloniaProperty.Register<PipsPager, ControlTheme?>(nameof(PreviousButtonStyle));

    public ControlTheme? PreviousButtonStyle
    {
        get => GetValue(PreviousButtonStyleProperty);
        set => SetValue(PreviousButtonStyleProperty, value);
    }

    public static readonly StyledProperty<ControlTheme?> NextButtonStyleProperty =
        AvaloniaProperty.Register<PipsPager, ControlTheme?>(nameof(NextButtonStyle));

    public ControlTheme? NextButtonStyle
    {
        get => GetValue(NextButtonStyleProperty);
        set => SetValue(NextButtonStyleProperty, value);
    }

    public static readonly DirectProperty<PipsPager, PipsPagerTemplateSettings> TemplateSettingsProperty =
        AvaloniaProperty.RegisterDirect<PipsPager, PipsPagerTemplateSettings>(nameof(TemplateSettings), x => x.TemplateSettings);

    public PipsPagerTemplateSettings TemplateSettings { get; } = new();
    public event EventHandler<PipsPagerSelectedIndexChangedEventArgs>? SelectedIndexChanged;

    private Button? _previous, _next;
    private StackPanel? _pips;
    private int _first;
    private int _capacity;
    private bool HasPrevious => PreviousButtonVisibility != PipsPagerButtonVisibility.Collapsed;
    private bool HasNext => NextButtonVisibility != PipsPagerButtonVisibility.Collapsed;

    static PipsPager()
    {
        FocusableProperty.OverrideDefaultValue<PipsPager>(true);
        AffectsMeasure<PipsPager>(OrientationProperty, MaxVisiblePipsProperty, NumberOfPagesProperty,
            PreviousButtonVisibilityProperty, NextButtonVisibilityProperty);
    }

    public PipsPager() => TemplateSettings.Update(NumberOfPages, MaxVisiblePips, SelectedPageIndex, true);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_previous != null) _previous.Click -= OnArrow;
        if (_next != null) _next.Click -= OnArrow;
        if (_pips != null)
            foreach (var pip in _pips.Children.OfType<Button>()) pip.Click -= OnPip;
        base.OnApplyTemplate(e);
        _previous = e.NameScope.Find<Button>("PreviousPageButton");
        _next = e.NameScope.Find<Button>("NextPageButton");
        _pips = e.NameScope.Find<StackPanel>("PART_Pips");
        if (_previous != null) _previous.Click += OnArrow;
        if (_next != null) _next.Click += OnArrow;
        UpdateArrows();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var property = change.Property;
        if (property == NumberOfPagesProperty && NumberOfPages >= 0 && SelectedPageIndex >= NumberOfPages)
            SetCurrentValue(SelectedPageIndexProperty, Math.Max(0, NumberOfPages - 1));
        if (property == SelectedPageIndexProperty || property == NumberOfPagesProperty ||
            property == MaxVisiblePipsProperty || property == OrientationProperty ||
            property == NormalPipStyleProperty || property == SelectedPipStyleProperty)
        {
            if (property == SelectedPageIndexProperty || property == NumberOfPagesProperty || property == MaxVisiblePipsProperty)
                TemplateSettings.Update(NumberOfPages, MaxVisiblePips, SelectedPageIndex, property != SelectedPageIndexProperty);
            UpdatePips();
            UpdateArrows();
            if (property == SelectedPageIndexProperty) SelectedIndexChanged?.Invoke(this, new());
        }
        else if (property == IsPointerOverProperty || property == IsKeyboardFocusWithinProperty ||
                 property == PreviousButtonVisibilityProperty || property == NextButtonVisibilityProperty ||
                 property == NextButtonStyleProperty || property == PreviousButtonStyleProperty || property == WrapModeProperty)
            UpdateArrows();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var length = Orientation == Orientation.Horizontal ? availableSize.Width : availableSize.Height;
        double space = length - (HasPrevious ? 24 : 0) - (HasNext ? 24 : 0);
        _capacity = (int)Math.Clamp(Math.Floor(space / 12), 0, int.MaxValue);
        UpdatePips();
        return base.MeasureOverride(availableSize);
    }

    private void UpdatePips()
    {
        if (_pips == null) return;
        int length = TemplateSettings.PipsPagerItems.Count;
        int count = Math.Min(length, Math.Min(MaxVisiblePips, _capacity));
        _first = Math.Clamp(SelectedPageIndex - count / 2, 0, length - count);
        var children = _pips.Children;
        while (children.Count > count)
        {
            var last = (Button)children[^1];
            last.Click -= OnPip;
            children.RemoveAt(children.Count - 1);
        }

        for (int i = 0; i < count; i++)
        {
            int page = _first + i;
            bool selected = page == SelectedPageIndex;
            if (children.Count == i)
            {
                var pip = new Button { Focusable = false, IsTabStop = false };
                pip.Click += OnPip;
                children.Add(pip);
            }
            var button = (Button)children[i];
            var style = selected ? SelectedPipStyle : NormalPipStyle;
            ApplyTheme(button, style ?? this.FindResource(selected ? "SelectedPip" : "NormalPip") as ControlTheme);
            button.Classes.Set("vertical", Orientation == Orientation.Vertical);
            if (!Equals(button.Tag, page))
            {
                button.Tag = page;
                AutomationProperties.SetName(button, $"Page {page + 1}");
                AutomationProperties.SetPositionInSet(button, page + 1);
            }
            AutomationProperties.SetSizeOfSet(button, Math.Max(0, NumberOfPages));
        }
    }

    private static void ApplyTheme(Button button, ControlTheme? theme)
    {
        if (button.Theme != theme) button.Theme = theme;
    }

    private void UpdateArrows()
    {
        bool loop = WrapMode == PipsPagerWrapMode.Wrap && NumberOfPages > 1;
        UpdateArrow(_previous, PreviousButtonVisibility, PreviousButtonStyle, loop || SelectedPageIndex > 0, true);
        UpdateArrow(_next, NextButtonVisibility, NextButtonStyle,
            loop || SelectedPageIndex < (NumberOfPages < 0 ? int.MaxValue : NumberOfPages) - 1, false);
    }

    private void UpdateArrow(Button? button, PipsPagerButtonVisibility mode, ControlTheme? theme, bool available, bool previous)
    {
        if (button == null) return;
        // Keep the hit area and pip centers fixed while switching between hover and rest.
        button.IsVisible = mode != PipsPagerButtonVisibility.Collapsed;
        bool show = available && (mode == PipsPagerButtonVisibility.Visible || IsPointerOver || IsKeyboardFocusWithin);
        button.Opacity = show ? 1 : 0;
        button.IsHitTestVisible = show;
        button.IsEnabled = available;
        ApplyTheme(button, theme ?? this.FindResource("PipsPagerArrow") as ControlTheme);
        if (button.Content is FontIcon icon)
        {
            icon.Glyph = previous ? "\uEDDB" : "\uEDDC";
            if (Orientation == Orientation.Vertical) icon.RenderTransform = null;
            else if (icon.RenderTransform is not RotateTransform) icon.RenderTransform = new RotateTransform(-90);
        }
    }

    private void OnPip(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: int index }) return;
        Focus(NavigationMethod.Pointer);
        SetCurrentValue(SelectedPageIndexProperty, index);
    }

    private void OnArrow(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { IsEffectivelyEnabled: true }) return;
        Focus(NavigationMethod.Pointer);
        Move(sender == _previous ? -1 : 1);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || NumberOfPages == 0) return;
        switch (e.Key)
        {
            case Key.Left:
            case Key.Up: Move(-1); break;
            case Key.Right:
            case Key.Down: Move(1); break;
            case Key.Home: SetCurrentValue(SelectedPageIndexProperty, 0); break;
            case Key.End when NumberOfPages > 0: SetCurrentValue(SelectedPageIndexProperty, NumberOfPages - 1); break;
            default: return;
        }
        e.Handled = true;
    }

    private void Move(int delta)
    {
        if (NumberOfPages == 0) return;
        int next = SelectedPageIndex + delta;
        if (WrapMode == PipsPagerWrapMode.Wrap && NumberOfPages > 0)
        {
            if (next == NumberOfPages) next = 0;
            if (next == -1) next = NumberOfPages - 1;
        }
        SetCurrentValue(SelectedPageIndexProperty, next);
    }
}
