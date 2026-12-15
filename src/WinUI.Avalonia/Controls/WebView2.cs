using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Microsoft.Web.WebView2.Core;
using DrawingColor = System.Drawing.Color;

namespace WinUI.Avalonia.Controls;

public sealed class CoreWebView2InitializedEventArgs(Exception? exception) : EventArgs
{
    public Exception? Exception { get; } = exception;
}

/// <summary>
/// Hosts the Windows WebView2 controller in a clipped native child window.
/// Initialization waits for a window and runs on the Avalonia UI thread.
/// </summary>
public sealed class WebView2 : Control
{
    public static readonly StyledProperty<Uri?> SourceProperty =
        AvaloniaProperty.Register<WebView2, Uri?>(nameof(Source), defaultBindingMode: BindingMode.TwoWay,
            validate: uri => uri is null || uri.IsAbsoluteUri);

    public static readonly StyledProperty<Color> DefaultBackgroundColorProperty =
        AvaloniaProperty.Register<WebView2, Color>(nameof(DefaultBackgroundColor), Colors.White,
            validate: color => color.A is 0 or 255);

    public static readonly DirectProperty<WebView2, bool> CanGoBackProperty =
        AvaloniaProperty.RegisterDirect<WebView2, bool>(nameof(CanGoBack), x => x.CanGoBack);
    public static readonly DirectProperty<WebView2, bool> CanGoForwardProperty =
        AvaloniaProperty.RegisterDirect<WebView2, bool>(nameof(CanGoForward), x => x.CanGoForward);

    private sealed class Surface(WebView2 owner) : NativeControlHost
    {
        protected override IPlatformHandle CreateNativeControlCore(IPlatformHandle parent)
        {
            var child = base.CreateNativeControlCore(parent);
            owner.OnSurfaceCreated(child);
            return child;
        }

        protected override void DestroyNativeControlCore(IPlatformHandle control)
        {
            owner.ReleaseController();
            base.DestroyNativeControlCore(control);
        }
    }

    private readonly Surface _surface;
    private TopLevel? _root;
    private IntPtr _handle;
    private CoreWebView2Controller? _controller;
    private CoreWebView2Environment? _environment;
    private CoreWebView2ControllerOptions? _options;
    private TaskCompletionSource? _initialization;
    private bool _closed, _initializing, _updatingSource, _canGoBack, _canGoForward;
    private Rect? _viewport;
    private string? _html;

    public WebView2()
    {
        Focusable = true;
        _surface = new Surface(this) { Focusable = false };
        SizeChanged += (_, _) => UpdateBounds();
        EffectiveViewportChanged += OnViewportChanged;
    }

    public Uri? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public Color DefaultBackgroundColor
    {
        get => GetValue(DefaultBackgroundColorProperty);
        set => SetValue(DefaultBackgroundColorProperty, value);
    }

    public CoreWebView2? CoreWebView2 { get; private set; }
    public bool CanGoBack => _canGoBack;
    public bool CanGoForward => _canGoForward;

    public event EventHandler<CoreWebView2InitializedEventArgs>? CoreWebView2Initialized;
    public event EventHandler<CoreWebView2NavigationStartingEventArgs>? NavigationStarting;
    public event EventHandler<CoreWebView2NavigationCompletedEventArgs>? NavigationCompleted;
    public event EventHandler<CoreWebView2WebMessageReceivedEventArgs>? WebMessageReceived;
    public event EventHandler<CoreWebView2ProcessFailedEventArgs>? CoreProcessFailed;

    public Task EnsureCoreWebView2Async() => EnsureCoreWebView2Async(null, null);
    public Task EnsureCoreWebView2Async(CoreWebView2Environment? environment) =>
        EnsureCoreWebView2Async(environment, null);

    public Task EnsureCoreWebView2Async(CoreWebView2Environment? environment, CoreWebView2ControllerOptions? controllerOptions)
    {
        Dispatcher.UIThread.VerifyAccess();
        ObjectDisposedException.ThrowIf(_closed, this);
        if (_initialization is not null)
        {
            if (environment is not null && !ReferenceEquals(environment, _environment) ||
                controllerOptions is not null && !ReferenceEquals(controllerOptions, _options))
                throw new ArgumentException("The browser is already using a different environment or controller options.");
            return _initialization.Task;
        }

        _environment = environment;
        _options = controllerOptions;
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _initialization = pending;
        RequestSurface();
        return pending.Task;
    }

    private void RequestSurface()
    {
        if (_root is null || _closed || _initialization is null) return;
        if (!OperatingSystem.IsWindows() || _root.TryGetPlatformHandle()?.HandleDescriptor != "HWND")
        {
            FailInitialization(new PlatformNotSupportedException("WebView2 requires an Avalonia Win32 window."));
            return;
        }
        if (!VisualChildren.Contains(_surface))
        {
            LogicalChildren.Add(_surface);
            try { VisualChildren.Add(_surface); }
            catch (InvalidOperationException ex)
            {
                VisualChildren.Remove(_surface);
                LogicalChildren.Remove(_surface);
                FailInitialization(ex);
                return;
            }
            InvalidateMeasure();
        }
        if (_handle != IntPtr.Zero) StartInitialization();
    }

    private void OnSurfaceCreated(IPlatformHandle handle)
    {
        _handle = handle.Handle;
        Dispatcher.UIThread.Post(StartInitialization, DispatcherPriority.Loaded);
    }

    private void StartInitialization()
    {
        if (_initializing || _closed || _handle == IntPtr.Zero || _initialization is not { Task.IsCompleted: false } pending)
            return;
        _initializing = true;
        _ = InitializeAsync(pending, _handle);
    }

    private async Task InitializeAsync(TaskCompletionSource pending, IntPtr handle)
    {
        CoreWebView2Controller? controller = null;
        try
        {
            var environment = _environment;
            if (environment is null)
            {
                var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "WinUI.Avalonia", AppDomain.CurrentDomain.FriendlyName, "WebView2");
                environment = await CoreWebView2Environment.CreateAsync(userDataFolder: folder);
            }
            if (_initialization != pending) return;
            _environment = environment;
            controller = _options is null
                ? await environment.CreateCoreWebView2ControllerAsync(handle)
                : await environment.CreateCoreWebView2ControllerAsync(handle, _options);
            if (_initialization != pending)
            {
                controller.Close();
                return;
            }
            _controller = controller;
            CoreWebView2 = controller.CoreWebView2;
            controller.ShouldDetectMonitorScaleChanges = false;
            controller.IsVisible = false;
            controller.MoveFocusRequested += OnMoveFocusRequested;
            controller.GotFocus += OnBrowserFocus;
            CoreWebView2.SourceChanged += OnSourceChanged;
            CoreWebView2.HistoryChanged += OnHistoryChanged;
            CoreWebView2.NavigationStarting += OnNavigationStarting;
            CoreWebView2.NavigationCompleted += OnNavigationCompleted;
            CoreWebView2.WebMessageReceived += OnWebMessageReceived;
            CoreWebView2.ProcessFailed += OnProcessFailed;
            ApplyBackground();
            UpdateBounds();
        }
        catch (Exception ex)
        {
            if (_initialization != pending) return;
            if (controller is not null) DisconnectController();
            FailInitialization(ex);
            return;
        }

        _initializing = false;
        pending.TrySetResult();
        var original = Source;
        var html = _html;
        CoreWebView2Initialized?.Invoke(this, new(null));
        if (CoreWebView2 is null || original != Source || html != _html) return;
        if (html is not null) CoreWebView2.NavigateToString(html);
        else if (original is not null) CoreWebView2.Navigate(original.AbsoluteUri);
    }

    private void FailInitialization(Exception exception)
    {
        _initializing = false;
        var pending = _initialization;
        _initialization = null;
        pending?.TrySetException(exception);
        CoreWebView2Initialized?.Invoke(this, new(exception));
    }

    private async Task InitializeFromPropertyAsync()
    {
        try { await EnsureCoreWebView2Async(_environment, _options); }
        catch (Exception) when (_initialization is null) { /* Reported through CoreWebView2Initialized or detached. */ }
    }

    public void NavigateToString(string htmlContent)
    {
        Dispatcher.UIThread.VerifyAccess();
        ObjectDisposedException.ThrowIf(_closed, this);
        ArgumentNullException.ThrowIfNull(htmlContent);
        if (System.Text.Encoding.UTF8.GetByteCount(htmlContent) > 2 * 1024 * 1024)
            throw new ArgumentException("WebView2 HTML content exceeds 2 MiB.", nameof(htmlContent));
        _html = htmlContent;
        if (CoreWebView2 is { } browser) browser.NavigateToString(htmlContent);
        else _ = InitializeFromPropertyAsync();
    }

    public async Task<string> ExecuteScriptAsync(string javascriptCode)
    {
        ArgumentNullException.ThrowIfNull(javascriptCode);
        await EnsureCoreWebView2Async();
        return await RequireBrowser().ExecuteScriptAsync(javascriptCode);
    }

    public void Reload() => RequireBrowser().Reload();
    public void GoBack() => RequireBrowser().GoBack();
    public void GoForward() => RequireBrowser().GoForward();

    private CoreWebView2 RequireBrowser()
    {
        Dispatcher.UIThread.VerifyAccess();
        ObjectDisposedException.ThrowIf(_closed, this);
        return CoreWebView2 ?? throw new InvalidOperationException("Await EnsureCoreWebView2Async before using this operation.");
    }

    public void Close()
    {
        Dispatcher.UIThread.VerifyAccess();
        if (_closed) return;
        _closed = true;
        ReleaseController();
        VisualChildren.Remove(_surface);
        LogicalChildren.Remove(_surface);
        _environment = null;
        _options = null;
        _html = null;
    }

    private void ReleaseController()
    {
        _handle = IntPtr.Zero;
        _initializing = false;
        var pending = _initialization;
        _initialization = null;
        pending?.TrySetCanceled();
        DisconnectController();
    }

    private void DisconnectController()
    {
        if (CoreWebView2 is { } browser)
        {
            browser.SourceChanged -= OnSourceChanged;
            browser.HistoryChanged -= OnHistoryChanged;
            browser.NavigationStarting -= OnNavigationStarting;
            browser.NavigationCompleted -= OnNavigationCompleted;
            browser.WebMessageReceived -= OnWebMessageReceived;
            browser.ProcessFailed -= OnProcessFailed;
        }
        CoreWebView2 = null;
        if (_controller is { } controller)
        {
            controller.MoveFocusRequested -= OnMoveFocusRequested;
            controller.GotFocus -= OnBrowserFocus;
            controller.Close();
            _controller = null;
        }
        UpdateHistory();
    }

    private void OnNavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e) => NavigationStarting?.Invoke(this, e);
    private void OnNavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (!e.IsSuccess) SyncSource();
        UpdateHistory();
        NavigationCompleted?.Invoke(this, e);
    }
    private void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e) => WebMessageReceived?.Invoke(this, e);
    private void OnProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e) => CoreProcessFailed?.Invoke(this, e);
    private void OnHistoryChanged(object? sender, object e) => UpdateHistory();

    private void UpdateHistory()
    {
        SetAndRaise(CanGoBackProperty, ref _canGoBack, CoreWebView2?.CanGoBack == true);
        SetAndRaise(CanGoForwardProperty, ref _canGoForward, CoreWebView2?.CanGoForward == true);
    }

    private void OnSourceChanged(object? sender, CoreWebView2SourceChangedEventArgs e) => SyncSource();

    private void SyncSource()
    {
        if (!Uri.TryCreate(CoreWebView2?.Source, UriKind.Absolute, out var uri)) return;
        if (uri.AbsoluteUri != "about:blank") _html = null;
        _updatingSource = true;
        try { SetCurrentValue(SourceProperty, uri); }
        finally { _updatingSource = false; }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == DefaultBackgroundColorProperty) ApplyBackground();
        else if (change.Property == IsVisibleProperty)
        {
            if (_controller is not null) Dispatcher.UIThread.Post(UpdateBounds, DispatcherPriority.Loaded);
        }
        else if (change.Property == SourceProperty && !_updatingSource && !_closed)
        {
            _html = null;
            if (CoreWebView2 is { } browser) browser.Navigate(Source?.AbsoluteUri ?? "about:blank");
            else if (Source is not null) _ = InitializeFromPropertyAsync();
        }
    }

    private void ApplyBackground()
    {
        if (_controller is null) return;
        var c = DefaultBackgroundColor;
        _controller.DefaultBackgroundColor = DrawingColor.FromArgb(c.A, c.R, c.G, c.B);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _root = TopLevel.GetTopLevel(this);
        if (_root is not null) _root.ScalingChanged += OnScalingChanged;
        if (_root is Window window) window.PositionChanged += OnPositionChanged;
        if (_closed) return;
        if (_initialization is null && (_html is not null || Source is not null))
            _ = InitializeFromPropertyAsync();
        else RequestSurface();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_root is not null) _root.ScalingChanged -= OnScalingChanged;
        if (_root is Window window) window.PositionChanged -= OnPositionChanged;
        _root = null;
        _viewport = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnViewportChanged(object? sender, EffectiveViewportChangedEventArgs e)
    {
        _viewport = e.EffectiveViewport;
        InvalidateArrange();
    }

    private void OnPositionChanged(object? sender, PixelPointEventArgs e) => _controller?.NotifyParentWindowPositionChanged();
    private void OnScalingChanged(object? sender, EventArgs e) => UpdateBounds();

    protected override Size MeasureOverride(Size availableSize)
    {
        if (VisualChildren.Count > 0) _surface.Measure(availableSize);
        return default;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (VisualChildren.Count == 0) return finalSize;
        var bounds = new Rect(finalSize);
        var visible = bounds.Intersect(_viewport ?? bounds);
        _surface.IsVisible = visible.Width > 0 && visible.Height > 0;
        _surface.Arrange(visible);
        UpdateBounds();
        return finalSize;
    }

    private void UpdateBounds()
    {
        if (_controller is not { } controller || _root is null) return;
        var scale = _root.RenderScaling;
        controller.RasterizationScale = scale;
        // The native parent clips the browser. Offset the full document to keep
        // its layout viewport unchanged while a parent ScrollViewer scrolls.
        int Px(double dip) => (int)Math.Round(dip * scale);
        controller.Bounds = new System.Drawing.Rectangle(-Px(_surface.Bounds.X), -Px(_surface.Bounds.Y),
            Math.Max(1, Px(Bounds.Width)), Math.Max(1, Px(Bounds.Height)));
        controller.IsVisible = _surface.IsVisible && Bounds.Width > 0 && Bounds.Height > 0;
        controller.NotifyParentWindowPositionChanged();
    }

    private bool _focusFromBrowser;
    private void OnBrowserFocus(object? sender, object e)
    {
        _focusFromBrowser = true;
        try { Focus(); }
        finally { _focusFromBrowser = false; }
    }

    protected override void OnGotFocus(GotFocusEventArgs e)
    {
        base.OnGotFocus(e);
        if (!_focusFromBrowser && _controller is not null)
            _controller.MoveFocus(e.NavigationMethod == NavigationMethod.Tab
                ? e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? CoreWebView2MoveFocusReason.Previous : CoreWebView2MoveFocusReason.Next
                : CoreWebView2MoveFocusReason.Programmatic);
    }

    private void OnMoveFocusRequested(object? sender, CoreWebView2MoveFocusRequestedEventArgs e)
    {
        if (e.Reason == CoreWebView2MoveFocusReason.Programmatic) return;
        var direction = e.Reason == CoreWebView2MoveFocusReason.Next ? NavigationDirection.Next : NavigationDirection.Previous;
        if (KeyboardNavigationHandler.GetNext(this, direction) is { } next && next != this)
            e.Handled = next.Focus(NavigationMethod.Tab);
    }
}
