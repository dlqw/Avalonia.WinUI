using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.Gallery;

internal static partial class ExtendedSamples
{
    private const string LocalPage = """
        <!doctype html>
        <html lang="en">
        <meta charset="utf-8">
        <meta http-equiv="Content-Security-Policy" content="default-src 'none';style-src 'unsafe-inline';script-src 'unsafe-inline'">
        <title>WebView2</title>
        <style>
          body { margin: 0; padding: 36px; font: 14px/1.45 'Segoe UI', sans-serif;
                 color: #eef5ff; background: linear-gradient(128deg,#112746,#214896 70%,#426fc4); }
          header { letter-spacing: .15em; font: 12px monospace; color: #bde7ff }
          h1 { font-weight: 600; font-size: 30px; margin: 20px 0 4px; }
          p { margin-top: 6px; }
          button { background: #b5eaff; padding: 9px 15px; color: #032855; font: inherit;
                   border:0; border-radius:4px; margin: 12px 10px 0 0; }
          button:hover { background: white } button:active { background:#8ad2ff }
        </style>
        <header>WEBVIEW2 &nbsp; / &nbsp; LOCAL DOCUMENT</header>
        <h1 id="title">Hello from the web</h1>
        <p id="response" aria-live="polite">This document runs inside the Windows browser runtime.</p>
        <button onclick="chrome.webview.postMessage('Message ' + ++count)">Send to Avalonia</button>
        <button onclick="location.hash = location.hash ? '' : '#details'">Change page</button>
        <script>
          let count = 0;
          onhashchange = () => document.querySelector('#title').textContent =
            location.hash ? 'History and navigation' : 'Hello from the web';
          chrome.webview.addEventListener('message', e => document.querySelector('#response').textContent = e.data);
        </script></html>
        """;

    private static GalleryExampleSpec Browser()
    {
        var browser = new WebView2 { Height = 300, IsVisible = false };
        var load = new Button { Content = "Open local page", Classes = { "accent" } };
        var back = new Button { Content = "Back", IsEnabled = false };
        var next = new Button { Content = "Forward", IsEnabled = false };
        var reload = new Button { Content = "Reload", IsEnabled = false };
        var send = new Button { Content = "Send to web", IsEnabled = false };
        var status = new TextBlock
        {
            Text = "Open the sample to initialize WebView2. The page works offline.",
            TextWrapping = TextWrapping.Wrap, MinHeight = 20
        };
        var intro = new Border
        {
            Height = 300, Background = Brush.Parse("#142C56"), CornerRadius = new CornerRadius(6),
            Child = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Spacing = 12, Children =
                {
                    new SymbolIcon { Symbol = Symbol.World, Foreground = Brush.Parse("#92DFFF"), FontSize = 48 },
                    new TextBlock { Text = "WebView2", FontSize = 26, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White },
                }
            }
        };
        var actions = new WrapPanel { Children = { load, back, next, reload, send } };
        foreach (var item in actions.Children) item.Margin = new Thickness(0, 0, 8, 8);
        if (!OperatingSystem.IsWindows())
        {
            load.IsEnabled = false;
            status.Text = "WebView2 is available on Windows with the Edge WebView2 Runtime.";
        }
        browser.PropertyChanged += (_, e) =>
        {
            if (e.Property == WebView2.CanGoBackProperty) back.IsEnabled = browser.CanGoBack;
            if (e.Property == WebView2.CanGoForwardProperty) next.IsEnabled = browser.CanGoForward;
        };
        browser.NavigationCompleted += (_, e) =>
        {
            reload.IsEnabled = send.IsEnabled = e.IsSuccess;
            status.Text = e.IsSuccess ? "The local document is ready." : $"Navigation failed ({e.WebErrorStatus}).";
        };
        browser.WebMessageReceived += (_, e) => status.Text = $"Received from web: {e.TryGetWebMessageAsString()}";
        browser.CoreProcessFailed += (_, e) => status.Text = $"Browser process failed ({e.ProcessFailedKind}).";
        load.Click += async (_, _) =>
        {
            load.IsEnabled = false;
            status.Text = "Starting the browser…";
            try
            {
                await browser.EnsureCoreWebView2Async();
                intro.IsVisible = false;
                browser.IsVisible = true;
                browser.NavigateToString(LocalPage);
            }
            catch (OperationCanceledException) { status.Text = "Initialization canceled."; }
            catch (Exception ex) { status.Text = $"WebView2 is unavailable. {ex.Message}"; }
            finally { load.IsEnabled = true; }
        };
        back.Click += (_, _) => browser.GoBack();
        next.Click += (_, _) => browser.GoForward();
        reload.Click += (_, _) => browser.Reload();
        var count = 0;
        send.Click += (_, _) => browser.CoreWebView2?.PostWebMessageAsString($"Avalonia sent message {++count}.");
        var sample = new StackPanel
        {
            Spacing = 8, Children = { actions, new Panel { Children = { intro, browser } }, status }
        };
        return new("Exchange messages with an embedded browser", sample, StretchSample: true,
            Source: """
                <winui:WebView2 x:Name="Browser" Height="300" />
                """);
    }
}
