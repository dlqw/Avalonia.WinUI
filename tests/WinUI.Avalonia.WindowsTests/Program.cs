using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;
using Avalonia.Platform;
using Avalonia.Threading;
using Microsoft.Web.WebView2.Core;
using WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.WindowsTests;

internal static class Program
{
    [DllImport("user32.dll")]
    internal static extern bool ShowWindow(IntPtr window, int command);

    [STAThread]
    public static int Main(string[] args)
    {
        if (!OperatingSystem.IsWindows()) return 2;
        var builder = AppBuilder.Configure<Application>().UsePlatformDetect();
        Gallery.GalleryRendering.Configure(builder, !args.Contains("--low-latency"));
        builder.SetupWithoutStarting();
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        int result = 1;
        Dispatcher.UIThread.Post(async () =>
        {
            try
            {
                Application.Current!.Styles.Add(new WinUITheme());
                await ContentDialogChecks.RunAsync();
                await ScrollViewerChecks.RunAsync();
                ControlMetrics();
                CollectionMetrics();
                CalendarChecks.Run();
                await TeachingTipChecks.RunAsync();
                await AdaptiveLayoutChecks.RunAsync();
                await NavigationChecks.RunAsync();
                await CommandBarChecks.RunAsync();
                await FlyoutChecks.RunAsync();
                await InputChecks.RunAsync();
                await VirtualizationChecks.RunAsync();
                await SplitViewChecks.RunAsync();
                await SliderChecks.RunAsync();
                await FrameChecks.RunAsync();
                await DropDownChecks.RunAsync();
                await PersonPictureChecks.RunAsync();
                await ExpanderAndNumberChecks.RunAsync();
                BackdropChecks();
                await GraphicsTests.PresentAsync();
                await BrowserAsync();
                result = 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); }
            finally { stop.Cancel(); }
        });
        Dispatcher.UIThread.MainLoop(stop.Token);
        return result;
    }

    internal static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        Console.WriteLine("PASS " + message);
    }

    private static void ControlMetrics()
    {
        // WinUI 2.7.2, Windows desktop, 125% scaling, default density, no imposed control heights.
        var number = new NumberBox { Width = 240, Value = 120, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline };
        (Control Item, double Width, double Height)[] cases =
        [
            (new W.RatingControl(), 112, 32),
            (new W.RatingControl { Caption = "312 ratings", Value = 3.5 }, 183.2, 32),
            (new W.SymbolIcon(Symbol.MapPin), 20, 20),
            (new W.FontIcon { Glyph = Symbol.Account.ToGlyph(), FontSize = 16 }, 16, 16),
            (new W.FontIcon(), 0, 20),
            (new Button { Content = "Save changes" }, 107.2, 32),
            (new ToggleButton { Content = "Favorites", IsChecked = true }, 79.2, 32),
            (new CheckBox { Content = "Enable preview", IsChecked = true }, 121.6, 32),
            (new RadioButton { Content = "Light", IsChecked = true }, 120, 32),
            (new W.ToggleSwitch { IsOn = true, OnContent = "On", OffContent = "Off" }, 154.4, 40.8),
            (new global::Avalonia.Controls.Slider { Width = 240, Value = 65 }, 240, 32.8),
            (new WinUI.Avalonia.Controls.Slider { Width = 240, Value = 65 }, 240, 32.8),
            (new W.TextBox { Width = 240, PlaceholderText = "Search" }, 240, 32.8),
            (number, 240, 32.8),
            (new W.ComboBox { Width = 240, ItemsSource = new[] { "Preview" }, SelectedIndex = 0 }, 240, 32),
            (new W.ProgressBar { Width = 240, Value = 70 }, 240, 3.2),
            (new AppBarButton { Icon = new W.SymbolIcon { Symbol = Symbol.Save }, Label = "Save" }, 68, 64),
            (new HyperlinkButton { Content = "Documentation" }, 119.2, 32),
            (new W.DropDownButton { Content = "More" }, 76.8, 32)
        ];
        var panel = new StackPanel { Spacing = 8, Margin = new Thickness(20) };
        foreach (var (item, _, _) in cases)
        {
            item.HorizontalAlignment = HorizontalAlignment.Left;
            panel.Children.Add(item);
        }
        var window = new Window { Width = 720, Height = 660, Content = panel, ShowActivated = false,
            ShowInTaskbar = false, Opacity = 0 };
        window.Show();
        ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                window.UpdateLayout();
                var tolerance = Math.Abs(window.RenderScaling - 1.25) < 0.01 ? 0.81 : 2;
                foreach (var (item, width, height) in cases)
                {
                    var size = item.Bounds.Size;
                    Check(Math.Abs(size.Width - width) <= tolerance && Math.Abs(size.Height - height) <= tolerance,
                        $"{theme} {item.GetType().Name} at {window.RenderScaling:P0}: {size.Width:F1} x {size.Height:F1}");
                }
                var buttons = number.GetVisualDescendants().OfType<RepeatButton>().ToList();
                var up = buttons.Single(b => b.Name == "PART_UpButton");
                var down = buttons.Single(b => b.Name == "PART_DownButton");
                var editor = number.GetVisualDescendants().OfType<W.TextBox>().Single();
                Check(editor.IsVisualAncestorOf(up) && editor.IsVisualAncestorOf(down)
                    && up.Bounds.X < down.Bounds.X && up.Bounds.Height >= 24,
                    $"Inline step buttons share the editor and increment on the left ({up.Bounds}, {down.Bounds})");
            }
        }
        finally { window.Close(); }
    }

    private static void CollectionMetrics()
    {
        // Raw WinUI item bounds in DIPs, measured with the same content and 20-DIP panel inset.
        var panel = new StackPanel { Spacing = 8, Margin = new Thickness(20) };
        var cases = new List<(W.ListViewBase View, int Row, bool Grid)>();
        foreach (var mode in new[] { ListViewSelectionMode.Single, ListViewSelectionMode.Multiple, ListViewSelectionMode.Extended })
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 24 };
            foreach (var view in new W.ListViewBase[] { new W.ListView(), new W.GridView() })
            {
                bool grid = view is W.GridView;
                view.SelectionMode = mode;
                view.Width = 320;
                view.Height = 168;
                foreach (var name in new[] { "Avalonia", "Windows", "Linux", "macOS" })
                {
                    W.ListViewItem item = grid ? new W.GridViewItem { Width = 144, Height = 76 } : new W.ListViewItem();
                    item.Content = name;
                    item.IsEnabled = name != "Linux";
                    view.Items.Add(item);
                }
                view.SelectedIndex = 1;
                row.Children.Add(view);
                cases.Add((view, panel.Children.Count, grid));
            }
            panel.Children.Add(row);
        }
        var window = new Window { Content = panel, Width = 720, Height = 600, ShowActivated = false,
            ShowInTaskbar = false, Opacity = 0 };
        window.Show();
        ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                window.UpdateLayout();
                foreach (var (view, row, grid) in cases)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        var item = (W.ListViewItem)view.ContainerFromIndex(i)!;
                        var bounds = new Rect(item.TranslatePoint(default, panel)!.Value, item.Bounds.Size);
                        var expected = grid ? new Rect(344 + i % 2 * 148, row * 176 + i / 2 * 80, 144, 76)
                            : new Rect(0, row * 176 + i * 40, 320, 40);
                        double pixel = 1 / window.RenderScaling;
                        Check(Math.Abs(bounds.X - expected.X) <= pixel && Math.Abs(bounds.Y - expected.Y) <= pixel &&
                            Math.Abs(bounds.Width - expected.Width) <= pixel && Math.Abs(bounds.Height - expected.Height) <= pixel &&
                            item.IsSelected == (i == 1) && item.IsEffectivelyEnabled == (i != 2),
                            $"{theme} {view.GetType().Name} {view.SelectionMode} item {i} at {bounds}, expected {expected}");
                    }
                }
            }
        }
        finally { window.Close(); }
    }

    private static void BackdropChecks()
    {
        var original = global::Avalonia.Media.Brushes.CornflowerBlue;
        var window = new Window { Background = original, Width = 360, Height = 220,
            ShowInTaskbar = false, ShowActivated = false, Opacity = 0 };
        var initial = window.TransparencyLevelHint;
        window.Show();
        ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            void CheckStatus(string label)
            {
                var status = SystemBackdrop.GetStatus(window);
                Check(!status.IsApplied || status.ActualLevel != WindowTransparencyLevel.None,
                    $"{label} requires a transparent surface when applied");
                Check(status.IsApplied || !string.IsNullOrEmpty(status.FallbackReason),
                    $"{label} applied={status.IsApplied}, actual={status.ActualLevel}, fallback={status.FallbackReason}");
            }
            using (var mica = new MicaController())
            {
                mica.AddSystemBackdropTarget(window);
                CheckStatus("Mica");
                mica.Kind = MicaKind.Alt;
                CheckStatus("Mica Alt");
                mica.Configuration.IsHighContrast = true;
                Check(!SystemBackdrop.GetStatus(window).IsApplied && window.Background == original,
                    "High contrast restores the initial window background");
                mica.Configuration.IsHighContrast = false;
                CheckStatus("Mica resumed");
            }
            Check(window.Background == original && window.TransparencyLevelHint.SequenceEqual(initial),
                "Disposing Mica restores the initial material and brush");
            using var acrylic = new DesktopAcrylicController();
            acrylic.AddSystemBackdropTarget(window);
            CheckStatus("Acrylic");
            acrylic.Kind = DesktopAcrylicKind.Thin;
            CheckStatus("Acrylic Thin");
            acrylic.RemoveSystemBackdropTarget(window);
            Check(window.Background == original && window.TransparencyLevelHint.SequenceEqual(initial) &&
                !SystemBackdrop.GetStatus(window).IsApplied, "Removing acrylic restores the window");
        }
        finally { window.Close(); }
    }

    private static async Task BrowserAsync()
    {
        var browser = new WebView2 { Width = 480, Height = 240, IsVisible = false };
        var window = new Window
        {
            Content = browser, Width = 600, Height = 420, ShowActivated = false,
            ShowInTaskbar = false, Opacity = 0
        };
        var initialized = 0;
        browser.CoreWebView2Initialized += (_, e) =>
        {
            if (e.Exception is null) initialized++;
        };
        var pending = browser.EnsureCoreWebView2Async();
        try
        {
            window.Show();
            ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
            Check(pending == browser.EnsureCoreWebView2Async(), "Concurrent initialization shares a task");
            await pending.WaitAsync(TimeSpan.FromSeconds(25));
            browser.IsVisible = true;
            window.UpdateLayout();
            var core = browser.CoreWebView2!;
            Check(core is not null && initialized == 1, "One Win32 browser controller initialized");
            core!.SetVirtualHostNameToFolderMapping("sample.example", Path.Combine(AppContext.BaseDirectory, "Pages"),
                CoreWebView2HostResourceAccessKind.DenyCors);

            async Task Navigate(Action action, string expected)
            {
                var complete = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                void Finished(object? sender, CoreWebView2NavigationCompletedEventArgs args) => complete.TrySetResult(args.IsSuccess);
                browser.NavigationCompleted += Finished;
                try
                {
                    action();
                    var ok = await complete.Task.WaitAsync(TimeSpan.FromSeconds(6));
                    Check(ok && await browser.ExecuteScriptAsync("document.title") == $"\"{expected}\"", $"Navigated to {expected}");
                }
                finally { browser.NavigationCompleted -= Finished; }
            }

            var message = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            browser.WebMessageReceived += (_, e) => message.TrySetResult(e.TryGetWebMessageAsString());
            await Navigate(() => browser.NavigateToString("<title>inline</title><script>chrome.webview.postMessage('ready')</script>"), "inline");
            Check(await message.Task.WaitAsync(TimeSpan.FromSeconds(5)) == "ready", "Web message from an inline document");
            message = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            await browser.ExecuteScriptAsync("chrome.webview.addEventListener('message', e => chrome.webview.postMessage('reply:' + e.data))");
            core.PostWebMessageAsString("hello");
            Check(await message.Task.WaitAsync(TimeSpan.FromSeconds(5)) == "reply:hello", "Host and page exchanged messages");
            var first = new Uri("https://sample.example/first.html");
            var second = new Uri("https://sample.example/second.html");
            await Navigate(() => browser.Source = first, "first");
            await Navigate(() => browser.Source = second, "second");
            Check(browser.CanGoBack, "CanGoBack is synchronized");
            await Navigate(browser.GoBack, "first");
            Check(browser.Source == first && browser.CanGoForward, "History navigation updates Source and CanGoForward");
            await Navigate(browser.GoForward, "second");
            await Navigate(browser.Reload, "second");
            var before = int.Parse(await browser.ExecuteScriptAsync("innerWidth"));
            browser.Width = 320;
            for (var i = 0; i < 20; i++)
            {
                await Task.Delay(50);
                if (int.Parse(await browser.ExecuteScriptAsync("innerWidth")) == 320) break;
            }
            var after = int.Parse(await browser.ExecuteScriptAsync("innerWidth"));
            Check(Math.Abs(before - 480) <= 1 && Math.Abs(after - 320) <= 1,
                $"DPI-aware viewport resized from {before} to {after} CSS pixels");
            var canceled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            browser.NavigationStarting += (_, e) =>
            {
                if (e.Uri != first.AbsoluteUri) return;
                e.Cancel = true;
                canceled.TrySetResult();
            };
            browser.Source = first;
            await canceled.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Check(core.Source == second.AbsoluteUri, "NavigationStarting can cancel a request");
            for (var i = 0; i < 20 && browser.Source != second; i++) await Task.Delay(25);
            Check(browser.Source == second, "Cancelled navigation restored Source");
            await Navigate(() => browser.NavigateToString("<title>reattach</title>"), "reattach");
            window.Content = null;
            window.UpdateLayout();
            for (var i = 0; i < 20 && browser.CoreWebView2 is not null; i++) await Task.Delay(50);
            Check(browser.CoreWebView2 is null, "Detached surface released its controller");
            await Navigate(() => { window.Content = browser; window.UpdateLayout(); }, "reattach");
            Check(initialized == 2, "Reattached browser restored the inline document once");
        }
        finally
        {
            browser.Close();
            browser.Close();
            window.Close();
        }
        Check(browser.CoreWebView2 is null && !browser.CanGoBack && !browser.CanGoForward, "Closed browser released");
    }
}
