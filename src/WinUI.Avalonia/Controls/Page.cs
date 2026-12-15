using Avalonia;
using Avalonia.Controls;

namespace WinUI.Avalonia.Controls;

public class Page : UserControl
{
    public static readonly DirectProperty<Page, Frame?> FrameProperty =
        AvaloniaProperty.RegisterDirect<Page, Frame?>(nameof(Frame), p => p.Frame);
    public static readonly StyledProperty<NavigationCacheMode> NavigationCacheModeProperty =
        AvaloniaProperty.Register<Page, NavigationCacheMode>(nameof(NavigationCacheMode));
    public static readonly StyledProperty<AppBar?> TopAppBarProperty =
        AvaloniaProperty.Register<Page, AppBar?>(nameof(TopAppBar));
    public static readonly StyledProperty<AppBar?> BottomAppBarProperty =
        AvaloniaProperty.Register<Page, AppBar?>(nameof(BottomAppBar));

    protected override Type StyleKeyOverride => typeof(Page);

    private Frame? _frame;
    public Frame? Frame
    {
        get => _frame;
        internal set => SetAndRaise(FrameProperty, ref _frame, value);
    }

    public NavigationCacheMode NavigationCacheMode
    {
        get => GetValue(NavigationCacheModeProperty);
        set => SetValue(NavigationCacheModeProperty, value);
    }

    public AppBar? TopAppBar
    {
        get => GetValue(TopAppBarProperty);
        set => SetValue(TopAppBarProperty, value);
    }

    public AppBar? BottomAppBar
    {
        get => GetValue(BottomAppBarProperty);
        set => SetValue(BottomAppBarProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == NavigationCacheModeProperty)
            Frame?.UpdateCacheMode(this);
    }

    internal void RaiseNavigatingFrom(NavigatingCancelEventArgs e) => OnNavigatingFrom(e);
    internal void RaiseNavigatedTo(NavigationEventArgs e) => OnNavigatedTo(e);
    internal void RaiseNavigatedFrom(NavigationEventArgs e) => OnNavigatedFrom(e);

    protected virtual void OnNavigatingFrom(NavigatingCancelEventArgs e) { }
    protected virtual void OnNavigatedTo(NavigationEventArgs e) => OnNavigatedTo(e.Parameter);
    protected virtual void OnNavigatedFrom(NavigationEventArgs e) => OnNavigatedFrom();

    // Pages written against the original API can keep their parameter-only callbacks.
    protected virtual void OnNavigatedTo(object? parameter) { }
    protected virtual void OnNavigatedFrom() { }
}
