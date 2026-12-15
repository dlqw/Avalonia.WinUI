using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public partial class Frame : TransitioningContentControl
{
    public static readonly StyledProperty<bool> IsNavigationStackEnabledProperty =
        AvaloniaProperty.Register<Frame, bool>(nameof(IsNavigationStackEnabled), true);
    public static readonly StyledProperty<TransitionCollection?> ContentTransitionsProperty =
        AvaloniaProperty.Register<Frame, TransitionCollection?>(nameof(ContentTransitions));
    public static readonly StyledProperty<int> CacheSizeProperty =
        AvaloniaProperty.Register<Frame, int>(nameof(CacheSize), 10, validate: size => size >= 0);
    public static readonly StyledProperty<Type?> SourcePageTypeProperty =
        AvaloniaProperty.Register<Frame, Type?>(nameof(SourcePageType));
    public static readonly DirectProperty<Frame, Type?> CurrentSourcePageTypeProperty =
        AvaloniaProperty.RegisterDirect<Frame, Type?>(nameof(CurrentSourcePageType), frame => frame.CurrentSourcePageType);
    public static readonly DirectProperty<Frame, int> BackStackDepthProperty =
        AvaloniaProperty.RegisterDirect<Frame, int>(nameof(BackStackDepth), frame => frame.BackStackDepth);
    public static readonly DirectProperty<Frame, bool> CanGoBackProperty =
        AvaloniaProperty.RegisterDirect<Frame, bool>(nameof(CanGoBack), frame => frame.CanGoBack);
    public static readonly DirectProperty<Frame, bool> CanGoForwardProperty =
        AvaloniaProperty.RegisterDirect<Frame, bool>(nameof(CanGoForward), frame => frame.CanGoForward);

    private readonly ObservableCollection<PageStackEntry> _backStack = new();
    private readonly ObservableCollection<PageStackEntry> _forwardStack = new();
    private PageStackEntry? _currentEntry;
    private Type? _currentSourcePageType;
    private int _depth;
    private bool _canGoBack;
    private bool _canGoForward;
    private bool _navigating;

    public Frame()
    {
        _backStack.CollectionChanged += (_, _) =>
        {
            SetAndRaise(BackStackDepthProperty, ref _depth, _backStack.Count);
            SetAndRaise(CanGoBackProperty, ref _canGoBack, _backStack.Count != 0);
        };
        _forwardStack.CollectionChanged += (_, _) =>
            SetAndRaise(CanGoForwardProperty, ref _canGoForward, _forwardStack.Count != 0);
    }

    protected override Type StyleKeyOverride => typeof(TransitioningContentControl);

    public bool IsNavigationStackEnabled
    {
        get => GetValue(IsNavigationStackEnabledProperty);
        set => SetValue(IsNavigationStackEnabledProperty, value);
    }

    public TransitionCollection? ContentTransitions
    {
        get => GetValue(ContentTransitionsProperty);
        set => SetValue(ContentTransitionsProperty, value);
    }

    public int CacheSize
    {
        get => GetValue(CacheSizeProperty);
        set => SetValue(CacheSizeProperty, value);
    }

    public Type? SourcePageType
    {
        get => GetValue(SourcePageTypeProperty);
        set => SetValue(SourcePageTypeProperty, value);
    }

    public IList<PageStackEntry> BackStack => _backStack;
    public IList<PageStackEntry> ForwardStack => _forwardStack;
    public int BackStackDepth => _depth;
    public bool CanGoBack => _canGoBack;
    public bool CanGoForward => _canGoForward;
    public Type? CurrentSourcePageType => _currentSourcePageType;

    public event EventHandler<NavigatingCancelEventArgs>? Navigating;
    public event EventHandler<NavigatedEventArgs>? Navigated;
    public event EventHandler<NavigationFailedEventArgs>? NavigationFailed;
    public event EventHandler<NavigationEventArgs>? NavigationStopped;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == ContentProperty) StopNavigationMotion();
        base.OnPropertyChanged(change);
        if (change.Property == CacheSizeProperty) TrimCache();
        if (change.Property == SourcePageTypeProperty && !_navigating && change.NewValue is Type type)
            Navigate(type);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopNavigationMotion();
        base.OnDetachedFromVisualTree(e);
    }

    private void StopNavigationMotion()
    {
        foreach (var presenter in this.GetVisualChildren())
            NavigationMotion.Stop(presenter);
        if (Presenter?.GetVisualParent() is { } host && !ReferenceEquals(host, this))
            foreach (var child in host.GetVisualChildren()) NavigationMotion.Stop(child);
    }

    public bool Navigate(Type sourcePageType, object? parameter = null, NavigationTransitionInfo? transitionInfo = null) =>
        NavigateCore(new PageStackEntry(sourcePageType, parameter, transitionInfo), NavigationMode.New, transitionInfo);

    public bool Navigate(Type sourcePageType, NavigationTransitionInfo? transitionInfo) =>
        Navigate(sourcePageType, null, transitionInfo);

    public bool Navigate(Type sourcePageType, bool parameter) => Navigate(sourcePageType, parameter, null);

    public bool NavigateToType(Type sourcePageType, object? parameter, FrameNavigationOptions? navigationOptions)
    {
        var transition = navigationOptions?.TransitionInfoOverride;
        return NavigateCore(new PageStackEntry(sourcePageType, parameter, transition), NavigationMode.New, transition,
            record: navigationOptions?.IsNavigationStackEnabled ?? true);
    }

    public bool Navigate(object? content, bool reverse = false) => Navigate(content, null, reverse);

    public bool Navigate(object? content, NavigationTransitionInfo? transitionInfo, bool reverse = false) =>
        NavigateCore(new PageStackEntry(content?.GetType() ?? typeof(object), null, transitionInfo) { Content = content },
            reverse ? NavigationMode.Back : NavigationMode.New, transitionInfo, supplied: true);

    public bool GoBack() => GoBack(null as NavigationTransitionInfo);

    public bool GoBack(NavigationTransitionInfo? transitionInfoOverride) =>
        CanGoBack && NavigateCore(_backStack[^1], NavigationMode.Back,
            transitionInfoOverride ?? _currentEntry?.NavigationTransitionInfo, traversal: true);

    public bool GoForward() =>
        CanGoForward && NavigateCore(_forwardStack[^1], NavigationMode.Forward,
            _forwardStack[^1].NavigationTransitionInfo, traversal: true);

    public bool GoBack(object? content) =>
        NavigateCore(new PageStackEntry(content?.GetType() ?? typeof(object), null, null) { Content = content },
            NavigationMode.Back, null, supplied: true, traversal: true);

    private bool NavigateCore(PageStackEntry entry, NavigationMode mode, NavigationTransitionInfo? transition,
        bool supplied = false, bool traversal = false, bool record = true)
    {
        if (_navigating) return false;

        _navigating = true;
        try
        {
            var previous = Content as Page;
            var request = new NavigatingCancelEventArgs
            {
                SourcePageType = entry.SourcePageType, Parameter = entry.Parameter,
                NavigationMode = mode, NavigationTransitionInfo = transition
            };
            Navigating?.Invoke(this, request);
            if (!request.Cancel) previous?.RaiseNavigatingFrom(request);
            if (request.Cancel)
            {
                NavigationStopped?.Invoke(this, EventFor(entry, mode, transition, null));
                return false;
            }

            var target = supplied || entry.HasContent ? entry.Content : ResolvePage(entry.SourcePageType);
            var history = mode == NavigationMode.Back ? _backStack : _forwardStack;
            if (traversal && !supplied && (history.Count == 0 || history[^1] != entry))
                throw new InvalidOperationException("The navigation target was removed during navigation.");

            var snapshot = Capture();
            var page = target as Page;
            var owner = page?.Frame;
            try
            {
                if (page != null) page.Frame = this;
                PageTransition = CreateTransition(transition ?? ResolveDefaultTransition(mode));
                IsTransitionReversed = mode == NavigationMode.Back;
                SetCurrentValue(ContentProperty, target);
                if (record && IsNavigationStackEnabled)
                {
                    if (traversal && !supplied) history.RemoveAt(history.Count - 1);
                    if (!traversal) _forwardStack.Clear();
                    if (_currentEntry != null)
                    {
                        if (traversal && mode == NavigationMode.Back) _forwardStack.Add(_currentEntry);
                        else _backStack.Add(_currentEntry);
                    }
                    SetCurrentEntry(entry);
                }

                var args = EventFor(entry, mode, transition, target);
                Navigated?.Invoke(this, args);
                previous?.RaiseNavigatedFrom(args);
                page?.RaiseNavigatedTo(args);
                if (page != null && !entry.HasContent) UpdateCacheMode(page);
                return true;
            }
            catch
            {
                if (page != null) page.Frame = owner;
                Restore(snapshot);
                throw;
            }
        }
        catch (Exception ex)
        {
            var failed = new NavigationFailedEventArgs { SourcePageType = entry.SourcePageType, Exception = ex };
            NavigationFailed?.Invoke(this, failed);
            if (traversal && !failed.Handled) throw;
            return false;
        }
        finally
        {
            _navigating = false;
        }
    }

    private static NavigatedEventArgs EventFor(PageStackEntry entry, NavigationMode mode,
        NavigationTransitionInfo? transition, object? content) => new()
    {
        SourcePageType = entry.SourcePageType, Parameter = entry.Parameter, NavigationMode = mode,
        NavigationTransitionInfo = transition, Content = content
    };

    private void SetCurrentEntry(PageStackEntry? entry)
    {
        _currentEntry = entry;
        SetAndRaise(CurrentSourcePageTypeProperty, ref _currentSourcePageType, entry?.SourcePageType);
        SetCurrentValue(SourcePageTypeProperty, entry?.SourcePageType);
    }

    private sealed record Snapshot(PageStackEntry[] Back, PageStackEntry[] Forward, PageStackEntry? Active,
        Type? CurrentType, Type? SourceType, object? Content, IPageTransition? Transition, bool Reversed);

    private Snapshot Capture() => new(_backStack.ToArray(), _forwardStack.ToArray(), _currentEntry,
        CurrentSourcePageType, SourcePageType, Content, PageTransition, IsTransitionReversed);

    private void Restore(Snapshot state)
    {
        PageTransition = null;
        SetCurrentValue(ContentProperty, state.Content);
        PageTransition = state.Transition;
        IsTransitionReversed = state.Reversed;
        ReplaceHistory(_backStack, state.Back);
        ReplaceHistory(_forwardStack, state.Forward);
        _currentEntry = state.Active;
        SetAndRaise(CurrentSourcePageTypeProperty, ref _currentSourcePageType, state.CurrentType);
        SetCurrentValue(SourcePageTypeProperty, state.SourceType);
    }

    private static void ReplaceHistory(IList<PageStackEntry> history, IEnumerable<PageStackEntry> entries)
    {
        if (history.SequenceEqual(entries)) return;
        history.Clear();
        foreach (var item in entries) history.Add(item);
    }

    private NavigationTransitionInfo? ResolveDefaultTransition(NavigationMode mode)
    {
        var theme = ContentTransitions?.OfType<NavigationThemeTransition>().FirstOrDefault();
        if (mode == NavigationMode.Back)
            return _currentEntry?.NavigationTransitionInfo ??
                   theme?.DefaultNavigationTransitionInfo ??
                   new EntranceNavigationTransitionInfo();
        if (theme?.DefaultNavigationTransitionInfo is { } defaultInfo)
            return defaultInfo;
        if (_currentEntry is not null || _backStack.Count > 0)
            return new EntranceNavigationTransitionInfo();
        if (theme is not null)
            return new EntranceNavigationTransitionInfo();
        return null;
    }

    private static IPageTransition? CreateTransition(NavigationTransitionInfo? transitionInfo)
    {
        return transitionInfo switch
        {
            null => null,
            SuppressNavigationTransitionInfo => null,
            EntranceNavigationTransitionInfo => new EntrancePageTransition(),
            DrillInNavigationTransitionInfo => new DrillInPageTransition(),
            SlideNavigationTransitionInfo slide => new SlidePageTransition { Effect = slide.Effect },
            ContinuumNavigationTransitionInfo => new ContinuumPageTransition(),
            CommonNavigationTransitionInfo => new CommonPageTransition(),
            _ => null,
        };
    }
}
