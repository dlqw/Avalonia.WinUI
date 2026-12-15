using Avalonia;
using Avalonia.Styling;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Avalonia.Controls.Presenters;
using System.Runtime.CompilerServices;
using Avalonia.Threading;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace WinUI.Avalonia.Controls;

public enum ContentDialogResult
{
    None,
    Primary,
    Secondary
}

public enum ContentDialogButton
{
    None,
    Primary,
    Secondary,
    Close
}

public enum ContentDialogPlacement
{
    Popup,
    InPlace,
    UnconstrainedPopup
}

public sealed class ContentDialogOpenedEventArgs : EventArgs { }

public class ContentDialogDeferral : IDisposable
{
    private Action? _complete;
    internal ContentDialogDeferral(Action complete) => _complete = complete;
    public void Complete() => Interlocked.Exchange(ref _complete, null)?.Invoke();
    public void Dispose() => Complete();
}

public sealed class ContentDialogButtonClickDeferral : ContentDialogDeferral
{
    internal ContentDialogButtonClickDeferral(Action complete) : base(complete) { }
}

public sealed class ContentDialogClosingDeferral : ContentDialogDeferral
{
    internal ContentDialogClosingDeferral(Action complete) : base(complete) { }
}

public abstract class ContentDialogCancelableEventArgs : EventArgs
{
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _pending = 1;
    private bool _sealed;

    public virtual ContentDialogDeferral GetDeferral() => new(RegisterDeferral());

    private protected Action RegisterDeferral()
    {
        if (_sealed)
            throw new InvalidOperationException("Request deferrals during the event.");
        Interlocked.Increment(ref _pending);
        return Release;
    }

    private void Release()
    {
        if (Interlocked.Decrement(ref _pending) == 0)
            _ready.TrySetResult();
    }

    internal Task WaitAsync()
    {
        _sealed = true;
        Release();
        return _ready.Task;
    }

    public bool Cancel { get; set; }
}

public sealed class ContentDialogClosingEventArgs(ContentDialogResult result) : ContentDialogCancelableEventArgs
{
    public ContentDialogResult Result { get; } = result;
    public override ContentDialogClosingDeferral GetDeferral() => new(RegisterDeferral());
}

public class ContentDialogButtonClickEventArgs : ContentDialogCancelableEventArgs
{
    public override ContentDialogButtonClickDeferral GetDeferral() => new(RegisterDeferral());
}

public class ContentDialogClosedEventArgs : EventArgs
{
    public ContentDialogClosedEventArgs(ContentDialogResult result) => Result = result;

    public ContentDialogResult Result { get; }
}

public class ContentDialog : ContentControl
{
    public static readonly StyledProperty<ControlTheme?> PrimaryButtonStyleProperty =
        AvaloniaProperty.Register<ContentDialog, ControlTheme?>(nameof(PrimaryButtonStyle));

    public ControlTheme? PrimaryButtonStyle
    {
        get => GetValue(PrimaryButtonStyleProperty);
        set => SetValue(PrimaryButtonStyleProperty, value);
    }

    public static readonly StyledProperty<ControlTheme?> SecondaryButtonStyleProperty =
        AvaloniaProperty.Register<ContentDialog, ControlTheme?>(nameof(SecondaryButtonStyle));

    public ControlTheme? SecondaryButtonStyle
    {
        get => GetValue(SecondaryButtonStyleProperty);
        set => SetValue(SecondaryButtonStyleProperty, value);
    }

    public static readonly StyledProperty<ControlTheme?> CloseButtonStyleProperty =
        AvaloniaProperty.Register<ContentDialog, ControlTheme?>(nameof(CloseButtonStyle));

    public ControlTheme? CloseButtonStyle
    {
        get => GetValue(CloseButtonStyleProperty);
        set => SetValue(CloseButtonStyleProperty, value);
    }

    public static readonly StyledProperty<object?> TitleProperty =
        AvaloniaProperty.Register<ContentDialog, object?>(nameof(Title));

    public static readonly StyledProperty<global::Avalonia.Controls.Templates.IDataTemplate?> TitleTemplateProperty =
        AvaloniaProperty.Register<ContentDialog, global::Avalonia.Controls.Templates.IDataTemplate?>(nameof(TitleTemplate));

    public static readonly StyledProperty<string?> PrimaryButtonTextProperty =
        AvaloniaProperty.Register<ContentDialog, string?>(nameof(PrimaryButtonText));

    public static readonly StyledProperty<string?> SecondaryButtonTextProperty =
        AvaloniaProperty.Register<ContentDialog, string?>(nameof(SecondaryButtonText));

    public static readonly StyledProperty<string?> CloseButtonTextProperty =
        AvaloniaProperty.Register<ContentDialog, string?>(nameof(CloseButtonText));

    public static readonly StyledProperty<bool> IsPrimaryButtonEnabledProperty =
        AvaloniaProperty.Register<ContentDialog, bool>(nameof(IsPrimaryButtonEnabled), true);

    public static readonly StyledProperty<bool> IsSecondaryButtonEnabledProperty =
        AvaloniaProperty.Register<ContentDialog, bool>(nameof(IsSecondaryButtonEnabled), true);

    public static readonly StyledProperty<ICommand?> PrimaryButtonCommandProperty =
        AvaloniaProperty.Register<ContentDialog, ICommand?>(nameof(PrimaryButtonCommand));

    public static readonly StyledProperty<object?> PrimaryButtonCommandParameterProperty =
        AvaloniaProperty.Register<ContentDialog, object?>(nameof(PrimaryButtonCommandParameter));

    public static readonly StyledProperty<ICommand?> SecondaryButtonCommandProperty =
        AvaloniaProperty.Register<ContentDialog, ICommand?>(nameof(SecondaryButtonCommand));

    public static readonly StyledProperty<object?> SecondaryButtonCommandParameterProperty =
        AvaloniaProperty.Register<ContentDialog, object?>(nameof(SecondaryButtonCommandParameter));

    public static readonly StyledProperty<ICommand?> CloseButtonCommandProperty =
        AvaloniaProperty.Register<ContentDialog, ICommand?>(nameof(CloseButtonCommand));

    public static readonly StyledProperty<object?> CloseButtonCommandParameterProperty =
        AvaloniaProperty.Register<ContentDialog, object?>(nameof(CloseButtonCommandParameter));

    public static readonly StyledProperty<ContentDialogButton> DefaultButtonProperty =
        AvaloniaProperty.Register<ContentDialog, ContentDialogButton>(nameof(DefaultButton));

    public static readonly StyledProperty<bool> FullSizeDesiredProperty =
        AvaloniaProperty.Register<ContentDialog, bool>(nameof(FullSizeDesired));

    private TaskCompletionSource<ContentDialogResult>? _completionSource;
    private static readonly ConditionalWeakTable<TopLevel, ContentDialog> Active = new();
    private OverlayLayer? _overlay;
    private Decorator? _mount;
    private Control? _surface;
    private Control? _popupSurface;
    private ContentPresenter? _contentHost;
    private ContentPresenter? _titleHost;
    private double _originalWidth;
    private double _originalHeight;
    private Button? _primaryButton;
    private Button? _secondaryButton;
    private Button? _closeButton;
    private Grid? _buttonGrid;
    private Border? _dialogRoot;
    private ScaleTransform? _dialogScale;
    private bool _closing;
    private IInputElement? _previousFocus;
    private TopLevel? _owner;

    public ContentDialog()
    {
        Focusable = true;
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
        Classes.Set("fullSize", FullSizeDesired);
    }

    public object? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public global::Avalonia.Controls.Templates.IDataTemplate? TitleTemplate
    {
        get => GetValue(TitleTemplateProperty);
        set => SetValue(TitleTemplateProperty, value);
    }

    public string? PrimaryButtonText
    {
        get => GetValue(PrimaryButtonTextProperty);
        set => SetValue(PrimaryButtonTextProperty, value);
    }

    public string? SecondaryButtonText
    {
        get => GetValue(SecondaryButtonTextProperty);
        set => SetValue(SecondaryButtonTextProperty, value);
    }

    public string? CloseButtonText
    {
        get => GetValue(CloseButtonTextProperty);
        set => SetValue(CloseButtonTextProperty, value);
    }

    public bool IsPrimaryButtonEnabled
    {
        get => GetValue(IsPrimaryButtonEnabledProperty);
        set => SetValue(IsPrimaryButtonEnabledProperty, value);
    }

    public bool IsSecondaryButtonEnabled
    {
        get => GetValue(IsSecondaryButtonEnabledProperty);
        set => SetValue(IsSecondaryButtonEnabledProperty, value);
    }

    public ICommand? PrimaryButtonCommand
    {
        get => GetValue(PrimaryButtonCommandProperty);
        set => SetValue(PrimaryButtonCommandProperty, value);
    }

    public object? PrimaryButtonCommandParameter
    {
        get => GetValue(PrimaryButtonCommandParameterProperty);
        set => SetValue(PrimaryButtonCommandParameterProperty, value);
    }

    public ICommand? SecondaryButtonCommand
    {
        get => GetValue(SecondaryButtonCommandProperty);
        set => SetValue(SecondaryButtonCommandProperty, value);
    }

    public object? SecondaryButtonCommandParameter
    {
        get => GetValue(SecondaryButtonCommandParameterProperty);
        set => SetValue(SecondaryButtonCommandParameterProperty, value);
    }

    public ICommand? CloseButtonCommand
    {
        get => GetValue(CloseButtonCommandProperty);
        set => SetValue(CloseButtonCommandProperty, value);
    }

    public object? CloseButtonCommandParameter
    {
        get => GetValue(CloseButtonCommandParameterProperty);
        set => SetValue(CloseButtonCommandParameterProperty, value);
    }

    public ContentDialogButton DefaultButton
    {
        get => GetValue(DefaultButtonProperty);
        set => SetValue(DefaultButtonProperty, value);
    }

    public bool FullSizeDesired
    {
        get => GetValue(FullSizeDesiredProperty);
        set => SetValue(FullSizeDesiredProperty, value);
    }

    public event EventHandler<ContentDialogButtonClickEventArgs>? PrimaryButtonClick;
    public event EventHandler<ContentDialogButtonClickEventArgs>? SecondaryButtonClick;
    public event EventHandler<ContentDialogButtonClickEventArgs>? CloseButtonClick;
    public event EventHandler<ContentDialogOpenedEventArgs>? Opened;
    public event EventHandler<ContentDialogClosingEventArgs>? Closing;
    public event EventHandler<ContentDialogClosedEventArgs>? Closed;

    public static bool IsOpen(TopLevel owner) => Active.TryGetValue(owner, out _);

    public Task<ContentDialogResult> ShowAsync() => ShowAsync(ContentDialogPlacement.Popup);

    public Task<ContentDialogResult> ShowAsync(ContentDialogPlacement placement)
    {
        var owner = TopLevel.GetTopLevel(this)
            ?? throw new InvalidOperationException("Pass the owning TopLevel when the dialog is not in a visual tree.");
        return ShowAsync(owner, placement);
    }

    public Task<ContentDialogResult> ShowAsync(TopLevel owner) => ShowAsync(owner, ContentDialogPlacement.Popup);

    public Task<ContentDialogResult> ShowAsync(TopLevel owner, ContentDialogPlacement placement)
    {
        ArgumentNullException.ThrowIfNull(owner);
        Dispatcher.UIThread.VerifyAccess();
        if (!Enum.IsDefined(placement))
            throw new ArgumentOutOfRangeException(nameof(placement));
        if (_completionSource != null || IsOpen(owner))
            throw new InvalidOperationException("The owner or dialog already has an active presentation.");
        var attached = Parent is not null;
        if (attached && TopLevel.GetTopLevel(this) != owner)
            throw new InvalidOperationException("The dialog must belong to the owning TopLevel.");

        _originalWidth = Width;
        _originalHeight = Height;
        var inline = attached && placement == ContentDialogPlacement.InPlace;
        if (!inline)
            _overlay = OverlayLayer.GetOverlayLayer(owner)
                ?? throw new InvalidOperationException("The owner has no overlay layer.");
        _previousFocus = owner.FocusManager?.GetFocusedElement();
        _owner = owner;
        Active.Add(owner, this);
        owner.Closed += OnOwnerClosed;
        var session = _completionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            PseudoClasses.Set(":open", true);
            if (!attached)
            {
                _overlay!.Children.Add(this);
            }
            ApplyTemplate();
            if (attached && !inline)
            {
                // Leave the declaration and any bindings in their original logical tree.
                // Only the template's presentation layer moves to the window overlay.
                if (_mount?.Child is not Control surface)
                    throw new InvalidOperationException("A dialog declared in the page requires PART_Mount to show as a popup.");
                _mount.Child = null;
                _popupSurface = surface;
                _overlay!.Children.Add(surface);
                surface.KeyDown += OnPopupKeyDown;
            }
            if (_overlay != null)
            {
                _overlay.SizeChanged += OnOverlaySizeChanged;
                ResizePresentation(_overlay.Bounds.Size);
            }
            if (_surface != null)
            {
                _surface.Transitions = new Transitions
                {
                    new DoubleTransition
                    {
                        Property = OpacityProperty,
                        Duration = TimeSpan.FromMilliseconds(83),
                        Easing = new SplineEasing { X1 = 0, Y1 = 0, X2 = 0, Y2 = 1 }
                    }
                };
                _surface.Opacity = 0;
            }
            PrepareDialogAnimation();
            Dispatcher.UIThread.Post(() =>
            {
                if (session != _completionSource) return;
                if (_surface != null) _surface.Opacity = 1;
                if (_dialogRoot != null) _dialogRoot.Opacity = 1;
                if (_dialogScale != null) _dialogScale.ScaleX = _dialogScale.ScaleY = 1;
                UpdateButtonLayout();
                FocusDefaultButton();
                // Focusing a text field scrolls only that field into view. Keep
                // the action row reachable when the host is near a viewport edge.
                if (inline && _dialogRoot != null)
                    _dialogRoot.BringIntoView(new Rect(_dialogRoot.Bounds.Size).Inflate(12));
                try { Opened?.Invoke(this, new ContentDialogOpenedEventArgs()); }
                catch (Exception ex) { Finish(ContentDialogResult.None, ex); }
            }, DispatcherPriority.Loaded);
        }
        catch
        {
            Finish(ContentDialogResult.None, notify: false);
            throw;
        }
        return session.Task;
    }

    private void OnPopupKeyDown(object? sender, KeyEventArgs e) => HandleKey(e);

    private void ResizePresentation(Size size)
    {
        var target = _popupSurface ?? this;
        target.SetCurrentValue(WidthProperty, size.Width);
        target.SetCurrentValue(HeightProperty, size.Height);
    }

    private void PrepareDialogAnimation()
    {
        if (_dialogRoot is null)
            return;

        _dialogRoot.Opacity = 0;
        _dialogScale = new ScaleTransform(0.96, 0.96);
        _dialogRoot.RenderTransform = _dialogScale;
        _dialogRoot.Transitions = new Transitions
        {
            new DoubleTransition
            {
                Property = OpacityProperty,
                Duration = TimeSpan.FromMilliseconds(167),
                Easing = new SplineEasing { X1 = 0, Y1 = 0, X2 = 0, Y2 = 1 }
            }
        };
        _dialogScale.Transitions = new Transitions
        {
            new DoubleTransition
            {
                Property = ScaleTransform.ScaleXProperty,
                Duration = TimeSpan.FromMilliseconds(167),
                Easing = new SplineEasing { X1 = 0, Y1 = 0, X2 = 0, Y2 = 1 }
            },
            new DoubleTransition
            {
                Property = ScaleTransform.ScaleYProperty,
                Duration = TimeSpan.FromMilliseconds(167),
                Easing = new SplineEasing { X1 = 0, Y1 = 0, X2 = 0, Y2 = 1 }
            }
        };
    }

    public void Hide() => RequestClose(ContentDialogResult.None);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_primaryButton is not null)
            _primaryButton.Click -= OnPrimaryButtonClick;
        if (_secondaryButton is not null)
            _secondaryButton.Click -= OnSecondaryButtonClick;
        if (_closeButton is not null)
            _closeButton.Click -= OnCloseButtonClick;

        _mount = e.NameScope.Find<Decorator>("PART_Mount");
        _surface = _mount?.Child;
        _titleHost = e.NameScope.Find<ContentPresenter>("PART_Title");
        _contentHost = e.NameScope.Find<ContentPresenter>("PART_Content");
        _primaryButton = e.NameScope.Find<Button>("PART_PrimaryButton");
        _secondaryButton = e.NameScope.Find<Button>("PART_SecondaryButton");
        _closeButton = e.NameScope.Find<Button>("PART_CloseButton");
        _buttonGrid = e.NameScope.Find<Grid>("PART_ButtonGrid");
        _dialogRoot = e.NameScope.Find<Border>("PART_Dialog");

        if (_primaryButton is not null)
            _primaryButton.Click += OnPrimaryButtonClick;
        if (_secondaryButton is not null)
            _secondaryButton.Click += OnSecondaryButtonClick;
        if (_closeButton is not null)
            _closeButton.Click += OnCloseButtonClick;

        UpdateButtonLayout();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TitleProperty || change.Property == PrimaryButtonTextProperty ||
            change.Property == SecondaryButtonTextProperty ||
            change.Property == CloseButtonTextProperty || change.Property == DefaultButtonProperty)
        {
            Dispatcher.UIThread.Post(UpdateButtonLayout, DispatcherPriority.Loaded);
        }
        else if (change.Property == FullSizeDesiredProperty)
        {
            Classes.Set("fullSize", change.GetNewValue<bool>());
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        HandleKey(e);
        base.OnKeyDown(e);
    }

    private void HandleKey(KeyEventArgs e)
    {
        if (e.Handled || _completionSource is null) return;
        if (e.Key == Key.Escape)
        {
            ClickClose();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Enter)
        {
            var handled = DefaultButton switch
            {
                ContentDialogButton.Primary when IsButtonVisible(_primaryButton) && IsPrimaryButtonEnabled => ClickPrimary(),
                ContentDialogButton.Secondary when IsButtonVisible(_secondaryButton) && IsSecondaryButtonEnabled => ClickSecondary(),
                ContentDialogButton.Close when IsButtonVisible(_closeButton) => ClickClose(),
                _ => false
            };

            if (handled)
                e.Handled = true;
        }
    }

    private void OnPrimaryButtonClick(object? sender, RoutedEventArgs e) => ClickPrimary();

    private void OnSecondaryButtonClick(object? sender, RoutedEventArgs e) => ClickSecondary();

    private void OnCloseButtonClick(object? sender, RoutedEventArgs e) => ClickClose();

    private bool ClickPrimary() => RequestClose(ContentDialogResult.Primary, PrimaryButtonClick,
        PrimaryButtonCommand, PrimaryButtonCommandParameter);

    private bool ClickSecondary() => RequestClose(ContentDialogResult.Secondary, SecondaryButtonClick,
        SecondaryButtonCommand, SecondaryButtonCommandParameter);

    private bool ClickClose() => RequestClose(ContentDialogResult.None, CloseButtonClick,
        CloseButtonCommand, CloseButtonCommandParameter);

    private void OnOverlaySizeChanged(object? sender, SizeChangedEventArgs e)
    {
        ResizePresentation(e.NewSize);
    }

    private static bool IsButtonVisible(Button? button)
        => button is not null && button.IsVisible && !string.IsNullOrEmpty(button.Content as string);

    private void FocusDefaultButton()
    {
        if (_contentHost != null)
        {
            foreach (var element in _contentHost.GetVisualDescendants().OfType<Control>())
            {
                if (element is { Focusable: true, IsTabStop: true, IsEffectivelyEnabled: true, IsEffectivelyVisible: true }
                    && element.Focus()) return;
            }
        }

        Button? target = DefaultButton switch
        {
            ContentDialogButton.Primary => _primaryButton,
            ContentDialogButton.Secondary => _secondaryButton,
            ContentDialogButton.Close => _closeButton,
            _ => null
        };

        if (target is { IsVisible: true, IsEffectivelyEnabled: true } && target.Focus())
            return;
        var fallback = new[] { _primaryButton, _secondaryButton, _closeButton }
            .FirstOrDefault(b => b is { IsVisible: true, IsEffectivelyEnabled: true });
        if (fallback is null || !fallback.Focus())
            Focus();
    }

    private void UpdateButtonLayout()
    {
        if (_titleHost != null) _titleHost.IsVisible = Title is not null and not "";
        if (_buttonGrid is null || _buttonGrid.ColumnDefinitions.Count < 5)
            return;
        var columns = _buttonGrid.ColumnDefinitions;
        var buttons = new[] { _primaryButton, _secondaryButton, _closeButton };
        var hasPrevious = false;
        for (var i = 0; i < buttons.Length; i++)
        {
            var visible = IsButtonVisible(buttons[i]);
            buttons[i]?.Classes.Set("accent", (int)DefaultButton == i + 1);
            columns[i * 2].Width = visible ? GridLength.Star : new GridLength(0);
            if (i > 0)
                columns[i * 2 - 1].Width = new GridLength(hasPrevious && visible ? 8 : 0);
            hasPrevious |= visible;
        }
        _buttonGrid.IsVisible = hasPrevious;
    }

    private bool RequestClose(ContentDialogResult result,
        EventHandler<ContentDialogButtonClickEventArgs>? click = null,
        ICommand? command = null, object? parameter = null)
    {
        if (_completionSource is not { } session || _closing || command?.CanExecute(parameter) == false)
            return false;
        _closing = true;
        _ = CloseAsync(session, result, click, command, parameter);
        return true;
    }

    private async Task CloseAsync(TaskCompletionSource<ContentDialogResult> session, ContentDialogResult result,
        EventHandler<ContentDialogButtonClickEventArgs>? click, ICommand? command, object? parameter)
    {
        try
        {
            if (click is not null)
            {
                var args = new ContentDialogButtonClickEventArgs();
                click(this, args);
                await args.WaitAsync();
                if (args.Cancel || session != _completionSource || command?.CanExecute(parameter) == false)
                    return;
            }

            command?.Execute(parameter);
            if (session != _completionSource) return;
            var closing = new ContentDialogClosingEventArgs(result);
            Closing?.Invoke(this, closing);
            await closing.WaitAsync();
            if (closing.Cancel || session != _completionSource) return;

            if (_dialogRoot is not null)
            {
                _dialogRoot.Opacity = 0;
                if (_dialogScale is not null)
                    _dialogScale.ScaleX = _dialogScale.ScaleY = 0.96;
                await Task.Delay(167);
            }
            if (session == _completionSource)
                Finish(result);
        }
        catch (Exception error)
        {
            if (session == _completionSource)
                Finish(result, error);
            else
                session.TrySetException(error);
        }
        finally
        {
            if (session == _completionSource) _closing = false;
        }
    }

    private void OnOwnerClosed(object? sender, EventArgs e) => Finish(ContentDialogResult.None);

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (_owner == null || _completionSource is not { } session) return;
        // Restore the presenter only after the template children have detached.
        _closing = true;
        Dispatcher.UIThread.Post(() =>
        {
            if (session == _completionSource) Finish(ContentDialogResult.None);
        }, DispatcherPriority.Send);
    }

    private void Finish(ContentDialogResult result, Exception? error = null, bool notify = true)
    {
        if (_completionSource is not { } session || _owner is not { } owner) return;
        _owner = null;
        owner.Closed -= OnOwnerClosed;
        Active.Remove(owner);
        PseudoClasses.Set(":open", false);
        if (_overlay != null)
        {
            _overlay.SizeChanged -= OnOverlaySizeChanged;
            if (_popupSurface != null)
            {
                _popupSurface.KeyDown -= OnPopupKeyDown;
                _overlay.Children.Remove(_popupSurface);
                _popupSurface.ClearValue(WidthProperty);
                _popupSurface.ClearValue(HeightProperty);
                _mount!.Child = _popupSurface;
                _popupSurface = null;
            }
            else
            {
                _overlay.Children.Remove(this);
                SetCurrentValue(WidthProperty, _originalWidth);
                SetCurrentValue(HeightProperty, _originalHeight);
            }
            _overlay = null;
        }
        var previous = _previousFocus;
        _previousFocus = null;
        _completionSource = null;
        _closing = false;
        try
        {
            previous?.Focus();
            if (notify) Closed?.Invoke(this, new ContentDialogClosedEventArgs(result));
        }
        catch (Exception callbackError) { error ??= callbackError; }
        if (error is null) session.TrySetResult(result);
        else session.TrySetException(error);
    }
}
