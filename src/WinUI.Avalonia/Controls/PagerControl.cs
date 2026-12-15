using System.Windows.Input;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

/// <summary>Page indices are zero-based. Editors and page buttons present one-based page numbers.</summary>
public partial class PagerControl : TemplatedControl
{
    private Button? _first, _previous, _next, _last;
    private Control? _boxes, _suffix, _total;
    private ComboBox? _combo;
    private NumberBox? _number;
    private StackPanel? _panel;
    private Border? _indicator;
    private bool _synchronizing;
    private bool _initialized;
    private readonly HashSet<ICommand> _observed = new();

    internal PagerControlDisplayMode EffectiveMode => DisplayMode switch
    {
        PagerControlDisplayMode.Auto => NumberOfPages is >= 0 and < 10
            ? PagerControlDisplayMode.ComboBox : PagerControlDisplayMode.NumberBox,
        PagerControlDisplayMode.Number or PagerControlDisplayMode.All => PagerControlDisplayMode.ButtonPanel,
        _ => DisplayMode
    };

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        UnhookTemplate();
        base.OnApplyTemplate(e);
        var names = e.NameScope;
        _first = names.Find<Button>("PART_FirstButton");
        _previous = names.Find<Button>("PART_PreviousButton");
        _next = names.Find<Button>("PART_NextButton");
        _last = names.Find<Button>("PART_LastButton");
        _boxes = names.Find<Control>("BoxPanels");
        _suffix = names.Find<Control>("PART_SuffixText");
        _total = names.Find<Control>("TotalNumberOfPagesLabel");
        _combo = names.Find<ComboBox>("ComboBoxDisplay");
        _number = names.Find<NumberBox>("NumberBoxDisplay");
        _panel = names.Find<StackPanel>("PART_PageButtons");
        _indicator = names.Find<Border>("NumberPanelCurrentPageIndicator");

        if (PrefixText == null) SetCurrentValue(PrefixTextProperty, "Page");
        if (SuffixText == null) SetCurrentValue(SuffixTextProperty, "of");
        foreach (var button in NavigationButtons())
            button.Click += Navigate;
        if (_combo != null) _combo.SelectionChanged += OnComboChanged;
        if (_number != null) _number.ValueChanged += OnNumberChanged;
        if (_panel != null) _panel.LayoutUpdated += PositionIndicator;
        Synchronize();
        if (!_initialized)
        {
            _initialized = true;
            SelectedIndexChanged?.Invoke(this, new(-1, SelectedPageIndex));
        }
    }

    private IEnumerable<Button> NavigationButtons()
    {
        if (_first != null) yield return _first;
        if (_previous != null) yield return _previous;
        if (_next != null) yield return _next;
        if (_last != null) yield return _last;
    }

    private void UnhookTemplate()
    {
        foreach (var button in NavigationButtons())
            button.Click -= Navigate;
        if (_combo != null)
        {
            _combo.SelectionChanged -= OnComboChanged;
            _combo.ItemsSource = null;
        }
        if (_number != null) _number.ValueChanged -= OnNumberChanged;
        if (_panel != null)
        {
            _panel.LayoutUpdated -= PositionIndicator;
            _panel.Children.Clear();
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ObserveCommands();
        UpdateButtons();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Unsubscribe();
        base.OnDetachedFromVisualTree(e);
    }

    private void Unsubscribe()
    {
        foreach (var command in _observed) command.CanExecuteChanged -= CanExecuteChanged;
        _observed.Clear();
    }

    private void ObserveCommands()
    {
        Unsubscribe();
        if (!this.IsAttachedToVisualTree()) return;
        foreach (var command in new[] { FirstButtonCommand, PreviousButtonCommand, NextButtonCommand, LastButtonCommand })
            if (command != null && _observed.Add(command)) command.CanExecuteChanged += CanExecuteChanged;
    }

    private void CanExecuteChanged(object? sender, EventArgs e)
    {
        if (Dispatcher.UIThread.CheckAccess()) UpdateButtons();
        else Dispatcher.UIThread.Post(UpdateButtons);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var property = change.Property;
        if (property == NumberOfPagesProperty)
        {
            if (NumberOfPages == 0 || NumberOfPages > 0 && SelectedPageIndex >= NumberOfPages)
                SetCurrentValue(SelectedPageIndexProperty, Math.Max(0, NumberOfPages - 1));
            Synchronize();
        }
        else if (property == SelectedPageIndexProperty)
        {
            Synchronize();
            if (_initialized) SelectedIndexChanged?.Invoke(this, new(change.GetOldValue<int>(), change.GetNewValue<int>()));
            PageChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (property == DisplayModeProperty || property == ButtonPanelAlwaysShowFirstLastPageIndexProperty ||
                 property == SuffixTextProperty)
            Synchronize();
        else if (property == FirstButtonCommandProperty || property == PreviousButtonCommandProperty ||
                 property == NextButtonCommandProperty || property == LastButtonCommandProperty)
        {
            ObserveCommands();
            UpdateButtons();
        }
        else if (property == ButtonVisibilityProperty || property == FirstButtonVisibilityProperty ||
                 property == PreviousButtonVisibilityProperty || property == NextButtonVisibilityProperty ||
                 property == LastButtonVisibilityProperty || property == FirstButtonStyleProperty ||
                 property == PreviousButtonStyleProperty || property == NextButtonStyleProperty || property == LastButtonStyleProperty)
            UpdateButtons();
    }

    private void Synchronize()
    {
        if (_synchronizing) return;
        _synchronizing = true;
        try
        {
            var mode = EffectiveMode;
            bool combo = mode == PagerControlDisplayMode.ComboBox;
            bool number = mode == PagerControlDisplayMode.NumberBox;
            if (_boxes != null) _boxes.IsVisible = combo || number;
            if (_total != null) _total.IsVisible = NumberOfPages >= 0;
            if (_suffix != null) _suffix.IsVisible = NumberOfPages >= 0 && !string.IsNullOrEmpty(SuffixText);
            if (_combo != null && !combo) _combo.ItemsSource = null;
            TemplateSettings.UpdatePages(NumberOfPages, SelectedPageIndex);
            if (_combo != null)
            {
                _combo.IsVisible = combo;
                _combo.IsEnabled = NumberOfPages != 0;
                if (combo)
                {
                    _combo.ItemsSource = TemplateSettings.Pages;
                    _combo.SelectedIndex = NumberOfPages == 0 ? -1 : SelectedPageIndex;
                }
            }
            if (_number != null)
            {
                _number.IsVisible = number;
                _number.IsEnabled = NumberOfPages != 0;
                _number.Maximum = NumberOfPages < 0 ? double.PositiveInfinity : Math.Max(1, NumberOfPages);
                _number.Value = SelectedPageIndex + 1d;
            }
            UpdatePanel(mode == PagerControlDisplayMode.ButtonPanel);
            UpdateButtons();
        }
        finally { _synchronizing = false; }
    }

    private void OnComboChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!_synchronizing && _combo is { IsVisible: true, SelectedIndex: >= 0 })
            Choose(_combo.SelectedIndex);
    }

    private void OnNumberChanged(object? sender, RoutedEventArgs e)
    {
        if (_synchronizing || _number is not { IsVisible: true } || NumberOfPages == 0) return;
        if (double.IsFinite(_number.Value))
            Choose((int)Math.Clamp(Math.Truncate(_number.Value), 1, int.MaxValue) - 1);
        if (_number.Value != SelectedPageIndex + 1d) Synchronize();
    }

    private void Choose(int index)
    {
        if (NumberOfPages == 0 || index == SelectedPageIndex) return;
        if (PagerInputCommand?.CanExecute(null) == false)
        {
            Synchronize();
            return;
        }
        SetCurrentValue(SelectedPageIndexProperty, index);
        PagerInputCommand?.Execute(null);
    }

    private void Navigate(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { IsEffectivelyEnabled: true, IsVisible: true } button) return;
        var (index, command) = button == _first ? (0, FirstButtonCommand) :
            button == _previous ? (SelectedPageIndex - 1, PreviousButtonCommand) :
            button == _next ? (SelectedPageIndex + 1, NextButtonCommand) : (NumberOfPages - 1, LastButtonCommand);
        if (command?.CanExecute(null) == false) return;
        SetCurrentValue(SelectedPageIndexProperty, index);
        command?.Execute(null);
    }

    private void UpdateButtons()
    {
        bool back = SelectedPageIndex > 0 && NumberOfPages != 0;
        bool forward = SelectedPageIndex < (NumberOfPages < 0 ? int.MaxValue : NumberOfPages) - 1;
        UpdateButton(_first, FirstButtonVisibility, FirstButtonCommand, FirstButtonStyle, back);
        UpdateButton(_previous, PreviousButtonVisibility, PreviousButtonCommand, PreviousButtonStyle, back);
        UpdateButton(_next, NextButtonVisibility, NextButtonCommand, NextButtonStyle, forward);
        UpdateButton(_last, LastButtonVisibility, LastButtonCommand, LastButtonStyle, forward, NumberOfPages < 0);
    }

    private void UpdateButton(Button? button, PagerControlButtonVisibility visibility, ICommand? command,
        ControlTheme? style, bool available, bool collapse = false)
    {
        if (button == null) return;
        if (ButtonVisibility != PagerControlButtonVisibility.Visible) visibility = ButtonVisibility;
        bool hidden = !available && visibility == PagerControlButtonVisibility.HiddenOnEdge;
        button.IsVisible = !collapse && visibility != PagerControlButtonVisibility.Hidden;
        button.IsEnabled = button.IsVisible && available && visibility != PagerControlButtonVisibility.Disabled &&
                           command?.CanExecute(null) != false;
        button.Opacity = hidden ? 0 : 1;
        button.IsHitTestVisible = !hidden;
        if (style != null) button.Theme = style;
        else button.ClearValue(ThemeProperty);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.Key is not (Key.Left or Key.Right) || _combo?.IsDropDownOpen == true ||
            _number?.IsKeyboardFocusWithin == true) return;
        var targets = new List<Control?> { _first, _previous, _combo };
        targets.AddRange(TemplateSettings.NumberPanelItems.OfType<Button>());
        targets.Add(_next);
        targets.Add(_last);
        var choices = targets.OfType<Control>().Where(x => x.IsEffectivelyVisible && x.IsEffectivelyEnabled).ToList();
        int current = choices.FindIndex(x => x.IsKeyboardFocusWithin);
        int step = e.Key == Key.Left ? -1 : 1;
        if (FlowDirection == global::Avalonia.Media.FlowDirection.RightToLeft) step *= -1;
        if (current >= 0 && (uint)(current + step) < choices.Count)
            e.Handled = choices[current + step].Focus(NavigationMethod.Directional);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new PagerControlAutomationPeer(this);
}
