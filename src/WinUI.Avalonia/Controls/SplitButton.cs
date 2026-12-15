using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using System.Windows.Input;

namespace WinUI.Avalonia.Controls;

public class DropDownButton : Button
{
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled)
            return;
        if (e.Key == Key.F4 || (e.KeyModifiers.HasFlag(KeyModifiers.Alt) && e.Key == Key.Down))
        {
            Flyout?.ShowAt(this);
            e.Handled = true;
        }
    }
}

public class ToggleSplitButton : SplitButton
{
    public static readonly StyledProperty<bool> IsCheckedProperty =
        AvaloniaProperty.Register<ToggleSplitButton, bool>(nameof(IsChecked));

    public ToggleSplitButton()
    {
        Click += (_, _) => IsChecked = !IsChecked;
    }

    public event EventHandler? IsCheckedChanged;

    public bool IsChecked
    {
        get => GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsCheckedProperty)
        {
            PseudoClasses.Set(":checked", IsChecked);
            IsCheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}

public class SplitButton : ContentControl
{
    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<SplitButton, ICommand?>(nameof(Command));

    public static readonly StyledProperty<object?> CommandParameterProperty =
        AvaloniaProperty.Register<SplitButton, object?>(nameof(CommandParameter));

    public static readonly StyledProperty<FlyoutBase?> FlyoutProperty =
        AvaloniaProperty.Register<SplitButton, FlyoutBase?>(nameof(Flyout));

    public static readonly DirectProperty<SplitButton, bool> IsFlyoutOpenProperty =
        AvaloniaProperty.RegisterDirect<SplitButton, bool>(nameof(IsFlyoutOpen), o => o.IsFlyoutOpen);

    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    public FlyoutBase? Flyout
    {
        get => GetValue(FlyoutProperty);
        set => SetValue(FlyoutProperty, value);
    }

    public event EventHandler<RoutedEventArgs>? Click;
    public event EventHandler? FlyoutOpened;
    public event EventHandler? FlyoutClosed;

    private bool _isFlyoutOpen;
    private FlyoutBase? _subscribedFlyout;

    public SplitButton()
    {
        Focusable = true;
        AddHandler(KeyDownEvent, OnSplitButtonKeyDown, RoutingStrategies.Tunnel);
    }

    private void OnSplitButtonKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.F4 || (e.KeyModifiers.HasFlag(KeyModifiers.Alt) && e.Key == Key.Down))
        {
            OpenFlyout();
            e.Handled = true;
        }
    }

    public bool IsFlyoutOpen
    {
        get => _isFlyoutOpen;
        private set => SetAndRaise(IsFlyoutOpenProperty, ref _isFlyoutOpen, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == FlyoutProperty)
        {
            if (_subscribedFlyout is not null)
            {
                _subscribedFlyout.Opened -= OnFlyoutOpened;
                _subscribedFlyout.Closed -= OnFlyoutClosed;
            }
            _subscribedFlyout = Flyout;
            if (_subscribedFlyout is not null)
            {
                _subscribedFlyout.Opened += OnFlyoutOpened;
                _subscribedFlyout.Closed += OnFlyoutClosed;
            }
        }
        else if (change.Property == CommandProperty)
        {
            if (change.GetOldValue<ICommand?>() is { } old)
                old.CanExecuteChanged -= OnCanExecuteChanged;
            if (change.GetNewValue<ICommand?>() is { } current)
                current.CanExecuteChanged += OnCanExecuteChanged;
            UpdateCanExecute();
        }
        else if (change.Property == CommandParameterProperty)
        {
            UpdateCanExecute();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled)
            return;
        if (e.Key == Key.F4 || (e.KeyModifiers.HasFlag(KeyModifiers.Alt) && e.Key == Key.Down))
        {
            OpenFlyout();
            e.Handled = true;
        }
    }

    private void OnFlyoutOpened(object? sender, EventArgs e)
    {
        IsFlyoutOpen = true;
        FlyoutOpened?.Invoke(this, EventArgs.Empty);
    }

    private void OnFlyoutClosed(object? sender, EventArgs e)
    {
        IsFlyoutOpen = false;
        FlyoutClosed?.Invoke(this, EventArgs.Empty);
    }

    private void OnCanExecuteChanged(object? sender, EventArgs e) => UpdateCanExecute();

    private void UpdateCanExecute()
    {
        if (Command is { } command)
            IsEnabled = command.CanExecute(CommandParameter);
    }

    private void OpenFlyout()
    {
        if (Flyout is not null)
            Flyout.ShowAt(this);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        var primary = e.NameScope.Find<Button>("PART_PrimaryButton");
        var chevron = e.NameScope.Find<Button>("PART_ChevronButton");
        if (primary is not null)
        {
            primary.Click -= OnPrimaryClick;
            primary.Click += OnPrimaryClick;
        }
        if (chevron is not null)
        {
            chevron.Click -= OnChevronClick;
            chevron.Click += OnChevronClick;
        }
    }

    private void OnPrimaryClick(object? sender, RoutedEventArgs e)
    {
        if (Command?.CanExecute(CommandParameter) == true)
            Command.Execute(CommandParameter);
        Click?.Invoke(this, e);
    }

    private void OnChevronClick(object? sender, RoutedEventArgs e) => OpenFlyout();
}
