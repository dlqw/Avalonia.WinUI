namespace WinUI.Avalonia.Controls;

public enum NavigationMode { New, Back, Forward, Refresh }
public enum NavigationCacheMode { Disabled, Required, Enabled }

public sealed class FrameNavigationOptions
{
    public bool IsNavigationStackEnabled { get; set; }
    public NavigationTransitionInfo? TransitionInfoOverride { get; set; }
}

public class Transition { }

public class TransitionCollection : List<Transition> { }

public sealed class NavigationThemeTransition : Transition
{
    public NavigationTransitionInfo? DefaultNavigationTransitionInfo { get; set; }
}

public class PageStackEntry(Type sourcePageType, object? parameter, NavigationTransitionInfo? navigationTransitionInfo)
{
    public Type SourcePageType { get; } = sourcePageType ?? throw new ArgumentNullException(nameof(sourcePageType));
    public object? Parameter { get; } = parameter;
    public NavigationTransitionInfo? NavigationTransitionInfo { get; } = navigationTransitionInfo;
    private readonly object? _content;
    internal bool HasContent { get; private init; }
    public object? Content { get => _content; init { _content = value; HasContent = true; } }
}

public class NavigatingCancelEventArgs : EventArgs
{
    public Type? SourcePageType { get; init; }
    public object? Parameter { get; init; }
    public NavigationMode NavigationMode { get; init; }
    public NavigationTransitionInfo? NavigationTransitionInfo { get; init; }
    public bool Cancel { get; set; }
}

public class NavigationEventArgs : EventArgs
{
    public Type? SourcePageType { get; init; }
    public object? Parameter { get; init; }
    public NavigationMode NavigationMode { get; init; }
    public NavigationTransitionInfo? NavigationTransitionInfo { get; init; }
    public object? Content { get; init; }
}

public class NavigatedEventArgs : NavigationEventArgs { }

public class NavigationFailedEventArgs : EventArgs
{
    public Type? SourcePageType { get; init; }
    public Exception Exception { get; init; } = new InvalidOperationException();
    public bool Handled { get; set; }
}
