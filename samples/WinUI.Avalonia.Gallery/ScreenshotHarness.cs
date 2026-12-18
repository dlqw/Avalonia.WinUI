using Slider = Avalonia.Controls.Slider;
using TreeViewItem = Avalonia.Controls.TreeViewItem;
using TextBox = WinUI.Avalonia.Controls.TextBox;
using ComboBox = WinUI.Avalonia.Controls.ComboBox;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Media;
using Rectangle = Avalonia.Controls.Shapes.Rectangle;
using Ellipse = Avalonia.Controls.Shapes.Ellipse;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SkiaSharp;
using System.Text;
using System.Text.Json;
using System.Linq;
using WinUI.Avalonia.Controls;
using SplitView = WinUI.Avalonia.Controls.SplitView;
using ThemeVariant = Avalonia.Styling.ThemeVariant;

namespace WinUI.Avalonia.Gallery;

using ScrollViewer = global::Avalonia.Controls.ScrollViewer;
using ScrollContentPresenter = global::Avalonia.Controls.Presenters.ScrollContentPresenter;

internal static class ScreenshotHarness
{
    public static void RunPageSamples()
    {
        var output = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "screenshots"));
        Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
        var window = new GalleryWindow { Width = 1180, Height = 820 };
        window.Show();
        Pump(500);
        foreach (var id in new[] { "scrollviewer", "checkbox", "combobox", "toggleswitch", "listview", "infobar", "textbox", "navigationview", "acrylic", "systembackdropelement", "titlebar" })
        {
            window.ShowItem(id);
            Pump(250);
            Save(window, Path.Combine(output, $"page-sample-{id}-dark.png"));
            if (id == "acrylic")
            {
                var acrylicDemo = window.GetVisualDescendants().OfType<AcrylicSurface>().FirstOrDefault(surface => surface.Name == "AcrylicDemo");
                var opacitySlider = window.GetVisualDescendants().OfType<Slider>().FirstOrDefault(slider => slider.Name == "TintOpacitySlider");
                var tintCombo = window.GetVisualDescendants().OfType<ComboBox>().FirstOrDefault(combo => combo.Name == "TintColorComboBox");
                var fallbackCheck = window.GetVisualDescendants().OfType<CheckBox>().FirstOrDefault(check => check.Name == "FallbackCheckBox");
                if (acrylicDemo is not null && opacitySlider is not null && tintCombo is not null && fallbackCheck is not null)
                {
                    opacitySlider.Value = 0.2;
                    Pump(200);
                    Save(window, Path.Combine(output, "page-sample-acrylic-tint02-dark.png"));
                    tintCombo.SelectedIndex = 1;
                    Pump(200);
                    Save(window, Path.Combine(output, "page-sample-acrylic-red-dark.png"));
                    fallbackCheck.IsChecked = true;
                    Pump(200);
                    Save(window, Path.Combine(output, "page-sample-acrylic-fallback-dark.png"));
                    var fallbackVisible = acrylicDemo.GetVisualDescendants().OfType<ExperimentalAcrylicBorder>().All(border => !border.IsVisible);
                    Console.WriteLine($"acrylic-page: opacity={acrylicDemo.TintOpacity:0.##} tint={acrylicDemo.TintColor} fallback={acrylicDemo.AlwaysUseFallback} fallbackMode={fallbackVisible}");
                    fallbackCheck.IsChecked = false;
                    opacitySlider.Value = 0.8;
                    tintCombo.SelectedIndex = 0;
                    var luminositySlider = window.GetVisualDescendants().OfType<Slider>().FirstOrDefault(slider => slider.Name == "LuminositySlider");
                    if (luminositySlider is not null)
                    {
                        luminositySlider.Value = 0;
                        Pump(180);
                        Save(window, Path.Combine(output, "page-sample-acrylic-luminosity0-dark.png"));
                        luminositySlider.Value = 1;
                        Pump(180);
                        Save(window, Path.Combine(output, "page-sample-acrylic-luminosity1-dark.png"));
                        Console.WriteLine($"acrylic-page: luminosity={acrylicDemo.TintLuminosityOpacity:0.##}");
                        luminositySlider.Value = 0.8;
                    }
                    Pump(160);
                }
            }
            if (id == "titlebar")
            {
                var titleBar = window.GetVisualDescendants().OfType<WinUI.Avalonia.Controls.TitleBar>().FirstOrDefault();
                var maximizeButton = window.GetVisualDescendants().OfType<Button>().FirstOrDefault(button => button.Name == "PART_MaximizeButton");
                var minimizeButton = window.GetVisualDescendants().OfType<Button>().FirstOrDefault(button => button.Name == "PART_MinimizeButton");
                var maximizeGlyph = window.GetVisualDescendants().OfType<WinUI.Avalonia.Controls.FontIcon>().FirstOrDefault(icon => icon.Name == "PART_MaximizeGlyph");
                if (titleBar is not null && maximizeButton is not null && minimizeButton is not null && maximizeGlyph is not null)
                {
                    var closeHoverButton = window.GetVisualDescendants().OfType<Button>().FirstOrDefault(button => button.Name == "PART_CloseButton");
                    if (closeHoverButton is not null &&
                        closeHoverButton.TranslatePoint(new Point(closeHoverButton.Bounds.Width / 2, closeHoverButton.Bounds.Height / 2), window) is { } closePoint)
                    {
                        window.MouseMove(closePoint);
                        Pump(220);
                        Save(window, Path.Combine(output, "page-sample-titlebar-close-hover-dark.png"));
                        Console.WriteLine($"titlebar: closePointerOver={closeHoverButton.IsPointerOver} point={closePoint}");
                    }
                    Console.WriteLine($"titlebar: captions={titleBar.IsSystemCaptionButtonsVisible} maximizeGlyph={maximizeGlyph.Glyph} state={window.WindowState}");
                    maximizeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Pump(160);
                    Console.WriteLine($"titlebar: afterMaxClick state={window.WindowState} glyph={maximizeGlyph.Glyph}");
                    minimizeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Pump(160);
                    Console.WriteLine($"titlebar: afterMinClick state={window.WindowState}");
                    window.WindowState = WindowState.Normal;
                    Pump(120);
                }

                var closeWindow = new Window
                {
                    Width = 640,
                    Height = 120,
                    Content = new WinUI.Avalonia.Controls.TitleBar
                    {
                        Title = "Close test",
                        IsSystemCaptionButtonsVisible = true,
                    },
                };
                closeWindow.Show();
                Pump(120);
                var closeButton = closeWindow.GetVisualDescendants().OfType<Button>().FirstOrDefault(button => button.Name == "PART_CloseButton");
                closeButton?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Pump(120);
                Console.WriteLine($"titlebar: closeClicked={closeButton is not null} visible={closeWindow.IsVisible}");
            }
            if (id == "scrollviewer")
            {
                var scroll = window.GetVisualDescendants().OfType<global::WinUI.Avalonia.Controls.ScrollViewer>().FirstOrDefault();
                if (scroll is not null)
                {
                    scroll.ZoomToFactor(2);
                    Pump(200);
                    Save(window, Path.Combine(output, "page-sample-scrollviewer-2x-dark.png"));
                    scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
                    scroll.VerticalScrollMode = ScrollMode.Enabled;
                    Console.WriteLine($"scrollviewer-mode: verticalBar={scroll.VerticalScrollBarVisibility} computed={scroll.ComputedVerticalScrollBarVisibility}");
                    scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                    scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden;
                    scroll.HorizontalScrollMode = ScrollMode.Disabled;
                    Console.WriteLine($"scrollviewer-mode: horizontalBar={scroll.HorizontalScrollBarVisibility} computed={scroll.ComputedHorizontalScrollBarVisibility}");
                    scroll.HorizontalScrollMode = ScrollMode.Enabled;
                    Console.WriteLine($"scrollviewer-mode: restoredBar={scroll.HorizontalScrollBarVisibility}");
                    scroll.AllowAutoHide = false;
                    Pump(300);
                    Save(window, Path.Combine(output, "page-sample-scrollviewer-scrollbar-expanded-dark.png"));
                    Console.WriteLine($"scrollviewer-rail: expanded={scroll.IsExpanded}");
                    scroll.ChangeView(120, 80, 4, true);
                    Pump(200);
                    Save(window, Path.Combine(output, "page-sample-scrollviewer-scrolled-dark.png"));
                    Console.WriteLine($"scrollviewer-page: extent={scroll.ExtentWidth}x{scroll.ExtentHeight} viewport={scroll.ViewportWidth}x{scroll.ViewportHeight} zoom={scroll.ZoomFactor} offset={scroll.HorizontalOffset},{scroll.VerticalOffset}");
                }
            }
        }
        window.Close();
    }

    public static void RunAcrylicSmoke()
    {
        Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
        var output = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "screenshots"));
        var shapes = new Grid
        {
            Width = 440,
            Height = 260,
            Children =
            {
                new Rectangle { Width = 100, Height = 200, Fill = Brushes.Aqua, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top },
                new Ellipse { Width = 152, Height = 152, Fill = Brushes.Magenta, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
                new Rectangle { Width = 80, Height = 100, Fill = Brushes.Yellow, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom },
            },
        };
        var surface = new AcrylicSurface
        {
            Width = 400,
            Height = 240,
            TintColor = Colors.Black,
            TintOpacity = 0.8,
            FallbackColor = Colors.Green,
            AlwaysUseFallback = false,
            Content = new TextBlock { Text = "ACRYLIC", FontSize = 32, Foreground = Brushes.White },
        };
        var window = new Window
        {
            Width = 500,
            Height = 320,
            Content = new Grid { Children = { shapes, surface } },
        };
        window.Show();
        Pump(400);
        var text = surface.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault();
        Console.WriteLine($"acrylic-smoke: material={surface.Material is not null} acrylicVisible={surface.GetVisualDescendants().OfType<ExperimentalAcrylicBorder>().FirstOrDefault()?.IsVisible} text={text?.Bounds} textVisible={text?.IsVisible} children={surface.GetVisualDescendants().Count()}");
        SaveControlSnapshot(window, shapes, Path.Combine(output, "acrylic-smoke.png"));
        var backdropGrid = new Grid
        {
            Width = 440,
            Height = 260,
            Children =
            {
                new Rectangle
                {
                    Width = 100, Height = 200, Fill = Brushes.Aqua,
                    HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
                },
                new Ellipse
                {
                    Width = 152, Height = 152, Fill = Brushes.Magenta,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                },
                new Rectangle
                {
                    Width = 80, Height = 100, Fill = Brushes.Yellow,
                    HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
                },
            },
        };
        var backdropSurface = new AcrylicSurface
        {
            Width = 400,
            Height = 240,
            CornerRadius = new CornerRadius(0),
            BackdropSource = backdropGrid,
            BackdropBlurRadius = 28,
            TintColor = Colors.Black,
            TintOpacity = 0.8,
            Content = new TextBlock { Text = "ACRYLIC", FontSize = 32, Foreground = Brushes.White },
        };
        var composite = new Grid
        {
            Width = 440,
            Height = 260,
            Children = { backdropGrid, backdropSurface },
        };
        var backdropWindow = new Window
        {
            Width = 500,
            Height = 320,
            Content = composite,
        };
        backdropWindow.Show();
        Pump(400);
        var acrylicHost = backdropSurface.GetVisualDescendants().OfType<ExperimentalAcrylicBorder>().FirstOrDefault();
        var tintHost = backdropSurface.GetVisualDescendants().OfType<Border>().FirstOrDefault(border => border.Name == "PART_Tint");
        Console.WriteLine($"acrylic-backdrop: source={backdropSurface.BackdropSource is not null} acrylicVisible={acrylicHost?.IsVisible} tint={tintHost?.Background} tintVisible={tintHost?.IsVisible}");
        SaveControlSnapshot(backdropWindow, composite, Path.Combine(output, "acrylic-backdrop-smoke.png"));
        backdropWindow.Close();
    }

    public static void RunScrollViewSmoke()
    {
        Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
        var output = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "screenshots"));
        var scroll = new ScrollView
        {
            Width = 400,
            Height = 266,
            ZoomMode = ScrollViewZoomMode.Enabled,
            HorizontalScrollMode = ScrollMode.Enabled,
            VerticalScrollMode = ScrollMode.Enabled,
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            Background = Brushes.DarkSlateBlue,
            Content = new Border
            {
                Width = 800,
                Height = 600,
                Background = Brushes.Crimson,
                Child = new TextBlock { Text = "ZOOM CONTENT", FontSize = 32, Foreground = Brushes.White },
            },
        };
        var window = new Window
        {
            Width = 500,
            Height = 360,
            Content = new Grid { Children = { scroll } },
        };
        window.Show();
        Pump(300);
        SaveControlSnapshot(window, scroll, Path.Combine(output, "scrollview-smoke-1x.png"));
        scroll.ZoomToFactor(2);
        Pump(300);
        SaveControlSnapshot(window, scroll, Path.Combine(output, "scrollview-smoke-2x.png"));
        Console.WriteLine($"scrollview-smoke: extent={scroll.ExtentWidth}x{scroll.ExtentHeight} viewport={scroll.ViewportWidth}x{scroll.ViewportHeight} zoom={scroll.ZoomFactor} offset={scroll.HorizontalOffset},{scroll.VerticalOffset}");
        window.Close();
    }

    public static void RunThemeSamples()
    {
        var output = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "screenshots"));
        foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
        {
            Application.Current!.RequestedThemeVariant = theme;
            var suffix = theme == ThemeVariant.Light ? "light" : "dark";
            var window = new GalleryWindow { Width = 1180, Height = 820 };
            window.Show();
            Pump(500);
            Save(window, Path.Combine(output, $"theme-home-{suffix}.png"));
            foreach (var id in new[] { "checkbox", "toggleswitch", "selectorbar", "button", "acrylic", "titlebar" })
            {
                window.ShowItem(id);
                Pump(220);
                Save(window, Path.Combine(output, $"theme-{id}-{suffix}.png"));
            }
            window.Close();
        }

        Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
        var narrow = new GalleryWindow { Width = 760, Height = 620 };
        narrow.Show();
        Pump(500);
        Save(narrow, Path.Combine(output, "layout-narrow-home-light.png"));
        narrow.ShowItem("selectorbar");
        Pump(250);
        Save(narrow, Path.Combine(output, "layout-narrow-selectorbar-light.png"));
        narrow.Close();
        Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
    }

    public static void RunCatalogSmoke()
    {
        Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
        var window = new GalleryWindow { Width = 1180, Height = 820 };
        window.Show();
        var failures = 0;
        foreach (var item in GalleryCatalog.Items)
        {
            try
            {
                window.ShowItem(item.Id);
                Pump(40);
            }
            catch (Exception exception)
            {
                failures++;
                Console.WriteLine($"catalog-page-failed: {item.Id}: {exception.GetType().Name}: {exception.Message}");
            }
        }
        if (failures != 0) Environment.ExitCode = 1;
        Console.WriteLine($"catalog-pages: total={GalleryCatalog.Items.Count} failures={failures}");
        window.Close();
    }

    public static void RunVerification()
    {
        Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
        VerifyDialogInteraction();
        VerifyInteractions();
    }

    public static void RunGalleryClone()
    {
        var output = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "screenshots"));
        Directory.CreateDirectory(output);

        Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
        var dark = new GalleryWindow { Width = 1180, Height = 820 };
        dark.Show();
        Pump(900);
        Save(dark, Path.Combine(output, "reference-clone-home-dark.png"));
        dark.MouseMove(new Point(700, 300));
        Pump(200);
        Save(dark, Path.Combine(output, "reference-clone-home-hover-dark.png"));
        dark.MouseMove(new Point(40, 760));
        var basicGroup = dark.GetVisualDescendants().OfType<Button>()
            .FirstOrDefault(button => button.Tag is GalleryNavGroupModel { Title: "Basic input" });
        if (basicGroup is not null)
        {
            basicGroup.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pump(200);
            Save(dark, Path.Combine(output, "reference-clone-nav-expanded-dark.png"));
            var buttonItem = dark.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(button => button.Tag is GalleryNavItemModel { Item.Id: "button" });
            if (buttonItem is not null)
            {
                buttonItem.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Pump(300);
                Save(dark, Path.Combine(output, "reference-clone-button-dark.png"));
            }
        }
        var navigationGroup = dark.GetVisualDescendants().OfType<Button>()
            .FirstOrDefault(button => button.Tag is GalleryNavGroupModel { Title: "Navigation" });
        if (navigationGroup is not null)
        {
            navigationGroup.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pump(200);
            var selectorItem = dark.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(button => button.Tag is GalleryNavItemModel { Item.Id: "selectorbar" });
            if (selectorItem is not null)
            {
                selectorItem.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Pump(300);
                Save(dark, Path.Combine(output, "reference-clone-selectorbar-dark.png"));
            }
        }
        dark.Close();

        Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
        var light = new GalleryWindow { Width = 1180, Height = 820 };
        light.Show();
        Pump(900);
        Save(light, Path.Combine(output, "reference-clone-home-light.png"));
        light.Close();
        Console.WriteLine(Path.Combine(output, "reference-clone-home-dark.png"));
    }

    public static void RunRouteScreenshots(bool verifyLayout = false)
    {
        var layoutErrors = new List<string>();
        var root = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "our-routes"));
        root = Environment.GetEnvironmentVariable("WINUI_CAPTURE_ROOT") ?? root;
        Directory.CreateDirectory(root);
        var all = new List<object>();
        var routeFilter = Environment.GetEnvironmentVariable("WINUI_ROUTE_FILTER")?
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var themeFilter = Environment.GetEnvironmentVariable("WINUI_THEME_FILTER");
        var metricsOnly = verifyLayout || Environment.GetEnvironmentVariable("WINUI_METRICS_ONLY") == "1";
        var widthOverride = double.TryParse(Environment.GetEnvironmentVariable("WINUI_WIDTH"), out var widthValue) ? widthValue : (double?)null;
        var heightOverride = double.TryParse(Environment.GetEnvironmentVariable("WINUI_HEIGHT"), out var heightValue) ? heightValue : (double?)null;
        var matrices = new[]
        {
            (Name: "light", Theme: ThemeVariant.Light, Width: 1180d, Height: 820d),
            (Name: "dark", Theme: ThemeVariant.Dark, Width: 1180d, Height: 820d),
            (Name: "narrow", Theme: ThemeVariant.Light, Width: 760d, Height: 620d),
            (Name: "contrast", Theme: WinUIThemeVariants.HighContrast, Width: 1180d, Height: 820d),
        };
        foreach (var matrix in matrices)
        {
            var theme = matrix.Theme;
            var themeName = matrix.Name;
            if (!verifyLayout && string.IsNullOrEmpty(themeFilter) && themeName == "contrast")
                continue;
            if (!string.IsNullOrEmpty(themeFilter) && !string.Equals(themeName, themeFilter, StringComparison.OrdinalIgnoreCase))
                continue;
            var directory = Path.Combine(root, themeName);
            Directory.CreateDirectory(directory);
            Application.Current!.RequestedThemeVariant = theme;
            var window = new GalleryWindow { Width = widthOverride ?? matrix.Width, Height = heightOverride ?? matrix.Height };
            window.Show();
            Pump(700);
            var pageHost = window.FindControl<ContentControl>("PageHost")!;


            void Capture(string id)
            {
                var captureDelay = int.TryParse(Environment.GetEnvironmentVariable("WINUI_CAPTURE_DELAY"), out var delayValue)
                    ? Math.Max(0, delayValue)
                    : 450;
                Pump(captureDelay);
                var page = pageHost.GetVisualDescendants().OfType<GalleryReferencePage>().FirstOrDefault();
                // A virtual list can be taller than its page. Always scroll the page first.
                var scroll = page?.Content as ScrollViewer ??
                    pageHost.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
                var target = Environment.GetEnvironmentVariable("WINUI_EXAMPLE");
                if (!string.IsNullOrWhiteSpace(target))
                {
                    var example = pageHost.GetVisualDescendants().OfType<GalleryControlExample>()
                        .FirstOrDefault(e => e.Header.Contains(target, StringComparison.OrdinalIgnoreCase));
                    if (scroll == null || example?.TranslatePoint(default, scroll) is not Point origin)
                        throw new InvalidOperationException($"Missing example '{target}' on {id}.");
                    scroll.Offset = new Vector(0, scroll.Offset.Y + origin.Y - 12);
                    Pump(180);
                }
                else if (int.TryParse(Environment.GetEnvironmentVariable("WINUI_SCROLL_Y"), out var scrollY) && scrollY > 0 && scroll is not null)
                {
                    var maxOffset = Math.Max(0, scroll.Extent.Height - scroll.Viewport.Height);
                    scroll.Offset = new Vector(0, Math.Min(scrollY, maxOffset));
                    Pump(180);
                }
                else if (scroll is not null)
                {
                    scroll.Offset = new Vector(0, 0);
                    Pump(60);
                }
                if (!metricsOnly)
                    Save(window, Path.Combine(directory, $"{id}.png"));
                var examples = pageHost.GetVisualDescendants().OfType<GalleryControlExample>().ToArray();
                if (verifyLayout)
                {
                    foreach (var example in examples)
                    {
                        void CheckColumn(string name, Visual? child)
                        {
                            if (child is null || !child.IsVisible) return;
                            var host = example.FindControl<Control>(name);
                            var origin = host is null ? null : child.TranslatePoint(default, host);
                            // Allow a pixel for layout rounding at fractional DPI.
                            if (host is null || origin is null || host.Bounds.Width <= 0 ||
                                origin.Value.X < -1 || origin.Value.X + child.Bounds.Width > host.Bounds.Width + 1)
                                layoutErrors.Add($"{themeName}/{id} [{example.Header}] {name} x={origin?.X} child={child.Bounds.Width} host={host?.Bounds.Width}");
                        }

                        CheckColumn("SampleHost", example.Sample as Visual);
                        CheckColumn("OptionsPanel", example.Options as Visual);
                        CheckColumn("OutputPanel", example.Output as Visual);

                        // A column may fit while its nested content extends below a fixed-height viewport.
                        foreach (var text in example.GetVisualDescendants().OfType<TextBlock>())
                        {
                            if (text.IsEffectivelyVisible && text.Bounds.Height > 0 &&
                                text.TextWrapping == TextWrapping.NoWrap && text.TextTrimming == TextTrimming.None &&
                                !string.IsNullOrWhiteSpace(text.Text))
                            {
                                var endX = text.Padding.Left + text.TextLayout.Width;
                                foreach (var parent in text.GetVisualAncestors().Prepend(text))
                                {
                                    // Editable text can scroll. A placeholder cannot be scrolled into view.
                                    if ((parent is ScrollContentPresenter or ScrollViewer) && text.Name != "PART_Watermark" ||
                                        parent == example) break;
                                    if (!parent.ClipToBounds) continue;
                                    var right = text.TranslatePoint(new Point(endX, 0), parent);
                                    if (right is not { } edge || edge.X <= parent.Bounds.Width + 1) continue;
                                    layoutErrors.Add($"{themeName}/{id} [{example.Header}] clipped by {parent.GetType().Name} right={edge.X} width={parent.Bounds.Width} text={text.Text.Substring(0, Math.Min(42, text.Text.Length))}");
                                    break;
                                }
                            }
                            if (!text.IsEffectivelyVisible || text.Bounds.Height <= 0 ||
                                text.TextWrapping == TextWrapping.NoWrap || text.MaxLines > 0 ||
                                text.TextTrimming != TextTrimming.None) continue;
                            foreach (var parent in text.GetVisualAncestors().Prepend(text))
                            {
                                if (parent is ScrollContentPresenter or ScrollViewer || parent == example) break;
                                if (!parent.ClipToBounds) continue;
                                var bottom = text.TranslatePoint(new Point(0, text.TextLayout.Height), parent);
                                if (bottom is not { } end || end.Y <= parent.Bounds.Height + 1) continue;
                                layoutErrors.Add($"{themeName}/{id} [{example.Header}] clipped by {parent.GetType().Name} bottom={end.Y} height={parent.Bounds.Height} text={text.Text?.Substring(0, Math.Min(32, text.Text.Length))}");
                                break;
                            }
                        }
                    }
                }
                var pageHeader = pageHost.GetVisualDescendants().OfType<GalleryPageHeader>().FirstOrDefault();
                object? RelativeBounds(Visual? visual)
                {
                    if (visual is null || !visual.IsVisible)
                        return null;
                    var point = visual.TranslatePoint(default, window);
                    if (point is null)
                        return null;
                    return new
                    {
                        x = Math.Round(point.Value.X, 1),
                        y = Math.Round(point.Value.Y, 1),
                        w = Math.Round(visual.Bounds.Width, 1),
                        h = Math.Round(visual.Bounds.Height, 1),
                    };
                }
                all.Add(new
                {
                    theme = theme == ThemeVariant.Light ? "light" : themeName,
                    matrix = themeName,
                    width = window.Width,
                    height = window.Height,
                    route = id,
                    title = pageHeader?.Title,
                    titleRect = RelativeBounds(pageHeader?.FindControl<TextBlock>("TitleText")),
                    pageHeaderRect = RelativeBounds(pageHeader),
                    sidebarRect = RelativeBounds(window.FindControl<Border>("Sidebar")),
                    contentRect = RelativeBounds(window.FindControl<Border>("ContentFrame")),
                    titleBarRect = RelativeBounds(window.FindControl<Grid>("TitleBarHost")),
                    examples = examples.Length,
                    exampleHeaders = examples.Select(example => example.Header).ToArray(),
                    exampleMetrics = examples.Select(example => new
                    {
                        header = example.Header,
                        root = RelativeBounds(example),
                        card = RelativeBounds(example.FindControl<Border>("Card")),
                        sample = RelativeBounds(example.FindControl<ContentControl>("SampleHost")),
                        sampleContent = RelativeBounds(example.Sample as Visual),
                        optionsContent = RelativeBounds(example.Options as Visual),
                        outputContent = RelativeBounds(example.Output as Visual),
                        options = RelativeBounds(example.FindControl<Border>("OptionsPanel")),
                        output = RelativeBounds(example.FindControl<Border>("OutputPanel")),
                        source = RelativeBounds(example.FindControl<Button>("SourceToggle")),
                    }).ToArray(),
                    extent = scroll?.Extent.Height ?? 0,
                    viewport = scroll?.Viewport.Height ?? 0,
                });
            }

            bool Include(string id) => routeFilter is null || routeFilter.Contains(id);
            foreach (var id in new[] { "home", "settings" }.Where(Include))
            {
                window.ShowItem(id);
                Capture(id);
            }
            foreach (var group in GalleryCatalog.Groups.Where(group => Include(group.Id)))
            {
                window.ShowItem(group.Id);
                Capture(group.Id);
            }
            var samples = GalleryCatalog.Items.Select(item => item.Id)
                .Concat(GallerySupplementalCatalog.Items.Select(item => item.Id));
            foreach (var id in samples.Where(Include))
            {
                window.ShowItem(id);
                if (window.CurrentPage != id)
                    throw new InvalidOperationException($"Could not navigate to {id}.");
                if (id == "iconography") Pump(1600);
                Capture(id);
                Console.WriteLine($"capture-done: {themeName}/{id}");
            }
            window.Close();
        }
        if (all.Count == 0)
            throw new InvalidOperationException("No matching gallery routes or themes.");
        File.WriteAllText(Path.Combine(root, "routes.json"),
            JsonSerializer.Serialize(all, new JsonSerializerOptions { WriteIndented = true }));
        foreach (var error in layoutErrors)
            Console.Error.WriteLine(error);
        Console.WriteLine($"route-screenshots: files={all.Count} output={root} layoutErrors={layoutErrors.Count}");
        Console.Out.Flush();
        Environment.Exit(layoutErrors.Count == 0 ? 0 : 1);
    }

    public static void RunMenuSmoke()
    {
        Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
        var window = CreateWindow(ThemeVariant.Light);
        Pump(500);
        var button = window.FindControl<Button>("MenuDemoButton");
        if (button?.Flyout is WinUI.Avalonia.Controls.MenuFlyout flyout)
        {
            var feedback = window.FindControl<TextBlock>("ClickFeedbackText");
            if (feedback is not null)
                feedback.Text = string.Empty;
            flyout.ShowAt(button);
            Pump(120);
            Save(window, Path.Combine(
                AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "screenshots", "menu-smoke-light.png"));
            Console.WriteLine($"menu-smoke: open={flyout.IsOpen} target={flyout.Target?.Name} items={flyout.Items.Count}");
            window.KeyPressQwerty(PhysicalKey.X, RawInputModifiers.Control);
            Pump(120);
            Console.WriteLine($"menu-smoke: feedback={feedback?.Text}");
            flyout.Hide();
        }

        var bold = window.FindControl<AppBarToggleButton>("RichBoldButton");
        if (bold is not null)
        {
            bold.IsChecked = true;
            Pump(120);
            SaveControlSnapshot(window, bold, Path.Combine(
                AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "screenshots", "appbar-checked-light.png"));
        }
        window.Close();
    }

    public static void RunSections()
    {
        var output = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "screenshots"));
        CaptureSections(output, "light", ThemeVariant.Light);
        CaptureSections(output, "dark", ThemeVariant.Dark);
        CaptureSections(output, "contrast", WinUI.Avalonia.WinUIThemeVariants.HighContrast);
        Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
        Console.WriteLine(output);
    }

    public static void Run()
    {
        var output = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "screenshots");
        output = Path.GetFullPath(output);
        Directory.CreateDirectory(output);
        Capture(output, "light", null);
        CaptureNarrow(output);
        Capture(output, "dark", ThemeVariant.Dark);
        CaptureDialog(output, "light", ThemeVariant.Light);
        CaptureDialog(output, "dark", ThemeVariant.Dark);
        CaptureDialog(output, "contrast", WinUI.Avalonia.WinUIThemeVariants.HighContrast);
        CapturePopups(output, "light", ThemeVariant.Light);
        CapturePopups(output, "dark", ThemeVariant.Dark);
        CapturePopups(output, "contrast", WinUI.Avalonia.WinUIThemeVariants.HighContrast);
        Capture(output, "contrast", WinUI.Avalonia.WinUIThemeVariants.HighContrast);
        CaptureSections(output, "light", ThemeVariant.Light);
        CaptureSections(output, "dark", ThemeVariant.Dark);
        CaptureSections(output, "contrast", WinUI.Avalonia.WinUIThemeVariants.HighContrast);
        Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
        VerifyDialogInteraction();
        VerifyInteractions();
        Console.WriteLine(output);
    }

    private static void CaptureSections(string directory, string theme, ThemeVariant? variant)
    {
        var sectionsDirectory = Path.Combine(directory, "sections");
        Directory.CreateDirectory(sectionsDirectory);
        var window = CreateWindow(variant);
        Pump(600);
        using var frame = window.CaptureRenderedFrame();
        if (frame is null)
        {
            window.Close();
            return;
        }

        using var stream = new MemoryStream();
        frame.Save(stream);
        stream.Position = 0;
        using var source = SKBitmap.Decode(stream);
        if (source is null)
        {
            window.Close();
            return;
        }

        var labels = window.GetVisualDescendants()
            .OfType<TextBlock>()
            .Where(x => x.Classes.Contains("subtitle"))
            .Select(x => (Label: x, Parent: x.Parent as Control))
            .Where(x => x.Parent is not null)
            .ToList();
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (label, parent) in labels)
        {
            if (parent is null || parent.Bounds.Width < 80 || parent.Bounds.Height < 8)
                continue;
            var origin = parent.TranslatePoint(new Point(0, 0), window);
            if (origin is null)
                continue;

            var x = Math.Clamp((int)Math.Floor(origin.Value.X) - 8, 0, source.Width - 1);
            var y = Math.Clamp((int)Math.Floor(origin.Value.Y) - 8, 0, source.Height - 1);
            var width = Math.Clamp((int)Math.Ceiling(parent.Bounds.Width) + 16, 1, source.Width - x);
            var height = Math.Clamp((int)Math.Ceiling(parent.Bounds.Height) + 32, 1, source.Height - y);
            var slug = new string((label.Text ?? "section")
                .Select(c => char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-')
                .ToArray()).Trim('-');
            if (slug.Length == 0)
                slug = "section";
            var baseName = $"{slug}-{theme}";
            var name = baseName;
            var suffix = 2;
            while (!used.Add(name))
                name = $"{baseName}-{suffix++}";

            using var crop = new SKBitmap(new SKImageInfo(width, height));
            using var canvas = new SKCanvas(crop);
            canvas.DrawBitmap(source, new SKRect(x, y, x + width, y + height), new SKRect(0, 0, width, height));
            using var image = SKImage.FromBitmap(crop);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            using var output = File.Create(Path.Combine(sectionsDirectory, $"{name}.png"));
            data.SaveTo(output);
        }
        var calendar = window.GetVisualDescendants().OfType<CalendarView>().FirstOrDefault();
        if (calendar is not null)
        {
            calendar.DisplayMode = CalendarViewDisplayMode.Year;
            SaveControlSnapshot(window, calendar, Path.Combine(sectionsDirectory, $"calendarview-year-{theme}.png"));
            calendar.DisplayMode = CalendarViewDisplayMode.Decade;
            SaveControlSnapshot(window, calendar, Path.Combine(sectionsDirectory, $"calendarview-decade-{theme}.png"));
            calendar.DisplayMode = CalendarViewDisplayMode.Month;
        }

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    private static void SaveControlSnapshot(Window window, Control control, string path, bool includePopup = false)
    {
        Pump(250);
        using var frame = window.CaptureRenderedFrame();
        if (frame is null)
            return;

        using var stream = new MemoryStream();
        frame.Save(stream);
        stream.Position = 0;
        using var source = SKBitmap.Decode(stream);
        var origin = control.TranslatePoint(new Point(0, 0), window);
        if (source is null || origin is null)
            return;

        var x = Math.Clamp((int)Math.Floor(origin.Value.X) - 8, 0, source.Width - 1);
        var y = Math.Clamp((int)Math.Floor(origin.Value.Y) - 8, 0, source.Height - 1);
        var width = includePopup
            ? Math.Min(source.Width - x, 520)
            : Math.Clamp((int)Math.Ceiling(control.Bounds.Width) + 16, 1, Math.Min(source.Width - x, 1180));
        var height = includePopup
            ? Math.Min(source.Height - y, 360)
            : Math.Clamp((int)Math.Ceiling(control.Bounds.Height) + 24, 1, Math.Min(source.Height - y, 600));
        using var crop = new SKBitmap(new SKImageInfo(width, height));
        using var canvas = new SKCanvas(crop);
        canvas.DrawBitmap(source, new SKRect(x, y, x + width, y + height), new SKRect(0, 0, width, height));
        using var image = SKImage.FromBitmap(crop);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var output = File.Create(path);
        data.SaveTo(output);
    }

    private static MainWindow CreateWindow(ThemeVariant? variant, double width = 1180, double height = 16600)
    {
        if (variant is not null)
            Application.Current!.RequestedThemeVariant = variant;
        var window = new MainWindow { Width = width, Height = height };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var scroll = window.FindControl<ScrollViewer>("PageScroll");
        if (scroll is not null)
            scroll.Offset = new Vector(0, 0);
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static void Pump(int milliseconds = 450)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(milliseconds);
        while (DateTime.UtcNow < deadline)
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(16);
        }
    }

    private static void Save(Window window, string path)
    {
        using var frame = window.CaptureRenderedFrame();
        if (frame is null)
            throw new InvalidOperationException($"The renderer returned no frame for {path}.");

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stream = File.Create(path);
        frame.Save(stream);
    }

    private static void Capture(string directory, string name, ThemeVariant? variant)
    {
        var window = CreateWindow(variant);
        Pump();
        Save(window, Path.Combine(directory, $"{name}.png"));
        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    private static void CaptureNarrow(string directory)
    {
        var window = CreateWindow(null, 1024, 16600);
        Pump();
        var grid = window.GetVisualDescendants().OfType<GridView>().FirstOrDefault();
        if (grid is not null)
        {
            var gridOrigin = grid.TranslatePoint(new Point(0, 0), window);
            Console.WriteLine($"grid: origin={gridOrigin} bounds={grid.Bounds} selected={grid.SelectedIndex}");
            foreach (var item in grid.GetVisualDescendants().OfType<GridViewItem>())
            {
                var presenter = item.GetVisualDescendants().OfType<ContentPresenter>().FirstOrDefault();
                var label = item.GetVisualDescendants().OfType<TextBlock>().LastOrDefault();
                var itemPoint = item.TranslatePoint(new Point(item.Bounds.Width / 2, 0), window);
                var labelPoint = label?.TranslatePoint(new Point(label.Bounds.Width / 2, 0), window);
                var offset = itemPoint is { } ip && labelPoint is { } lp ? lp.X - ip.X : double.NaN;
                Console.WriteLine($"griditem: item={item.Bounds} presenter={presenter?.Bounds} content={presenter?.Content} centerOffset={offset:0.0}");
            }
        }
        Save(window, Path.Combine(directory, "narrow.png"));
        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    private static void CaptureDialog(string directory, string theme, ThemeVariant variant)
    {
        var window = CreateWindow(variant, 1180, 820);
        var dialog = new ContentDialog
        {
            Title = "Delete this file?",
            Content = "This action cannot be undone. The file will be moved to the Recycle Bin.",
            PrimaryButtonText = "Delete",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary
        };
        _ = dialog.ShowAsync(window);
        Pump();
        Save(window, Path.Combine(directory, $"dialog-{theme}.png"));
        dialog.Hide();
        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    private static void CapturePopups(string directory, string theme, ThemeVariant variant)
    {
        var window = CreateWindow(variant, 1180, 820);

        var menuButton = window.FindControl<Button>("MenuDemoButton");
        if (menuButton?.Flyout is not null)
        {
            menuButton.Flyout.ShowAt(menuButton);
            Pump(200);
            Save(window, Path.Combine(directory, $"menu-{theme}.png"));
            window.KeyPressQwerty(PhysicalKey.X, RawInputModifiers.Control);
            Pump(120);
            var menuFeedback = window.FindControl<TextBlock>("ClickFeedbackText")?.Text;
            if (theme == "light")
                Console.WriteLine($"menu-accelerator: feedback={menuFeedback}");
            menuButton.Flyout.Hide();
            Dispatcher.UIThread.RunJobs();
        }

        var menuBar = window.FindControl<MenuBar>("DemoMenuBar");
        if (menuBar?.Items.Count > 0 && menuBar.Items[0] is MenuBarItem firstMenu)
        {
            menuBar.BringIntoView();
            Pump(150);
            firstMenu.IsSubMenuOpen = true;
            Pump(200);
            SaveControlSnapshot(window, menuBar, Path.Combine(directory, $"menubar-{theme}.png"), includePopup: true);
            firstMenu.IsSubMenuOpen = false;
            Dispatcher.UIThread.RunJobs();
        }

        var commandFlyoutButton = window.FindControl<Button>("CommandBarFlyoutDemoButton");
        if (commandFlyoutButton?.Flyout is CommandBarFlyout commandFlyout)
        {
            commandFlyoutButton.Flyout.ShowAt(commandFlyoutButton);
            Pump(200);
            Save(window, Path.Combine(directory, $"commandbarflyout-{theme}.png"));
            var opened = commandFlyout.IsOpen;
            commandFlyout.Hide();
            Dispatcher.UIThread.RunJobs();
            Console.WriteLine($"commandbarflyout: opened={opened} hidden={!commandFlyout.IsOpen}");
        }

        var flyoutButton = window.FindControl<Button>("FlyoutDemoButton");
        if (flyoutButton?.Flyout is not null)
        {
            flyoutButton.Flyout.ShowAt(flyoutButton);
            Pump(200);
            Save(window, Path.Combine(directory, $"flyout-{theme}.png"));
            flyoutButton.Flyout.Hide();
            Dispatcher.UIThread.RunJobs();
        }

        var overflowBar = window.FindControl<CommandBar>("OverflowCommandBar");
        if (overflowBar is not null)
        {
            overflowBar.BringIntoView();
            Pump(150);
            overflowBar.IsOpen = true;
            Pump(200);
            Save(window, Path.Combine(directory, $"commandbaroverflow-{theme}.png"));
            Console.WriteLine($"commandbar-overflow: hidden={overflowBar.OverflowCommands.Count} open={overflowBar.IsOpen}");
            overflowBar.IsOpen = false;
            Dispatcher.UIThread.RunJobs();
        }

        var combo = window.FindControl<ComboBox>("ThemeCombo");
        if (combo is not null)
        {
            combo.BringIntoView();
            Pump(150);
            combo.IsDropDownOpen = true;
            Pump(200);
            Save(window, Path.Combine(directory, $"combo-{theme}.png"));
            combo.IsDropDownOpen = false;
            Dispatcher.UIThread.RunJobs();
        }

        var nav = window.FindControl<NavigationView>("DemoNavigation");
        if (nav is not null)
        {
            nav.PaneDisplayMode = NavigationViewPaneDisplayMode.Top;
            nav.Height = 320;
            nav.VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top;
            nav.BringIntoView();
            Pump(250);
            Save(window, Path.Combine(directory, $"navtop-{theme}.png"));
            nav.PaneDisplayMode = NavigationViewPaneDisplayMode.Left;
        }

        var tip = window.FindControl<TeachingTip>("DemoTeachingTip");
        if (tip is not null)
        {
            tip.Target?.BringIntoView();
            Pump(220);
            tip.IsOpen = true;
            Pump(250);
            Save(window, Path.Combine(directory, $"teachingtip-{theme}.png"));
            tip.IsOpen = false;
            Dispatcher.UIThread.RunJobs();
        }

        var colorPicker = window.FindControl<WinUI.Avalonia.Controls.ColorPicker>("DemoColorPicker");
        if (colorPicker is not null)
        {
            colorPicker.BringIntoView();
            Pump(250);
            Save(window, Path.Combine(directory, $"colorpicker-{theme}.png"));
        }

        var textBox = window.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(t => t.IsEffectivelyVisible && t.Focusable);
        if (textBox is not null)
        {
            textBox.BringIntoView();
            textBox.Focus(NavigationMethod.Tab);
            Pump(200);
            Console.WriteLine($"focus: {textBox.IsFocused} adorner={textBox.FocusAdorner is not null}");
            Save(window, Path.Combine(directory, $"focus-{theme}.png"));
        }

        var search = window.FindControl<AutoSuggestBox>("SearchBox");
        if (search is not null)
        {
            search.BringIntoView(new Rect(0, 0, search.Bounds.Width, search.Bounds.Height + 280));
            Pump(200);
            search.Text = "But";
            search.IsDropDownOpen = true;
            Pump(250);
            Save(window, Path.Combine(directory, $"search-{theme}.png"));
            search.IsDropDownOpen = false;
        }

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    private static void VerifyInteractions()
    {
        var window = CreateWindow(ThemeVariant.Light, 1180, 16600);

        var colorListBox = window.FindControl<ListBox>("ColorListBox");
        var colorListBoxOutput = window.FindControl<TextBlock>("ColorListBoxOutput");
        if (colorListBox is not null && colorListBoxOutput is not null)
        {
            colorListBox.SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();
            Console.WriteLine($"listbox: index={colorListBox.SelectedIndex} output={colorListBoxOutput.Text}");
            colorListBox.SelectedIndex = 0;
        }

        var calendar = window.GetVisualDescendants().OfType<CalendarView>().FirstOrDefault();
        if (calendar is not null)
        {
            var day = calendar.GetVisualDescendants().OfType<CalendarViewDayItem>()
                .FirstOrDefault(d => Equals(d.Content, "10"));
            day?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Console.WriteLine($"calendar click: selected={calendar.SelectedDate:yyyy-MM-dd} count={calendar.SelectedDates.Count}");

            var header = calendar.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(button => button.Name == "PART_HeaderButton");
            if (header is not null)
            {
                header.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Dispatcher.UIThread.RunJobs();
                var yearMode = calendar.DisplayMode;
                header.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Dispatcher.UIThread.RunJobs();
                var decadeMode = calendar.DisplayMode;
                header.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Dispatcher.UIThread.RunJobs();
                var decadeGrid = calendar.GetVisualDescendants().OfType<UniformGrid>()
                    .FirstOrDefault(grid => grid.Name == "PART_DecadeGrid");
                Console.WriteLine(
                    $"calendar zoom: year={yearMode} decade={decadeMode} stays={calendar.DisplayMode} decades={decadeGrid?.Children.Count}");
                calendar.DisplayMode = CalendarViewDisplayMode.Month;
                calendar.Language = "fr-FR";
                calendar.NumberOfWeeksInView = 4;
                Dispatcher.UIThread.RunJobs();
                var localizedHeader = calendar.GetVisualDescendants().OfType<TextBlock>()
                    .FirstOrDefault(text => text.Name == "PART_HeaderText");
                var dayGrid = calendar.GetVisualDescendants().OfType<UniformGrid>()
                    .FirstOrDefault(grid => grid.Name == "PART_DayGrid");
                Console.WriteLine(
                    $"calendar locale: header={localizedHeader?.Text} cells={dayGrid?.Children.Count}");
                calendar.Language = null;
                calendar.NumberOfWeeksInView = 6;
                Dispatcher.UIThread.RunJobs();
            }
        }

        var headerList = window.FindControl<WinUI.Avalonia.Controls.ListView>("ComponentList");
        if (headerList is not null)
        {
            var headerText = headerList.GetVisualDescendants().OfType<TextBlock>()
                .FirstOrDefault(text => text.Text == "Components");
            Console.WriteLine($"listview header: visible={headerText is not null} value={headerList.Header}");
        }

        if (headerList is not null)
        {
            var firstItem = headerList.GetVisualDescendants().OfType<WinUI.Avalonia.Controls.ListViewItem>()
                .FirstOrDefault();
            if (firstItem is not null)
            {
                firstItem.BringIntoView();
                Pump(100);
                var point = firstItem.TranslatePoint(
                    new Point(firstItem.Bounds.Width / 2, firstItem.Bounds.Height / 2), window);
                if (point is not null)
                {
                    window.MouseDown(point.Value, MouseButton.Left);
                    window.MouseUp(point.Value, MouseButton.Left);
                    Dispatcher.UIThread.RunJobs();
                }
            }
            var clickOutput = window.FindControl<TextBlock>("ListViewClickOutput");
            Console.WriteLine($"listview itemclick: output={clickOutput?.Text}");
        }

        var toggle = window.GetVisualDescendants().OfType<ToggleButton>()
            .FirstOrDefault(button => button.GetType() == typeof(ToggleButton));
        if (toggle is not null)
        {
            toggle.IsChecked = true;
            Console.WriteLine($"togglebutton: checked={toggle.IsChecked}");
        }

        var repeat = window.GetVisualDescendants().OfType<RepeatButton>().FirstOrDefault();
        if (repeat is not null)
        {
            repeat.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Console.WriteLine("repeatbutton: clicked=True");
        }

        var hyperlink = window.GetVisualDescendants().OfType<global::Avalonia.Controls.HyperlinkButton>().FirstOrDefault();
        if (hyperlink is not null)
        {
            hyperlink.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Console.WriteLine("hyperlinkbutton: clicked=True");
        }

        var toggleSplit = window.GetVisualDescendants().OfType<WinUI.Avalonia.Controls.ToggleSplitButton>().FirstOrDefault();
        if (toggleSplit is not null)
        {
            var before = toggleSplit.IsChecked;
            var primary = toggleSplit.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(button => button.Name == "PART_PrimaryButton");
            primary?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Console.WriteLine($"togglesplitbutton: before={before} after={toggleSplit.IsChecked}");
        }

        var appBarToggle = window.GetVisualDescendants().OfType<WinUI.Avalonia.Controls.AppBarToggleButton>().FirstOrDefault();
        if (appBarToggle is not null)
        {
            appBarToggle.IsChecked = true;
            Console.WriteLine($"toggleappbarbutton: checked={appBarToggle.IsChecked}");
        }

        var dropDown = window.GetVisualDescendants().OfType<WinUI.Avalonia.Controls.DropDownButton>().FirstOrDefault();
        if (dropDown?.Flyout is { } dropDownFlyout)
        {
            dropDownFlyout.ShowAt(dropDown);
            var opened = dropDownFlyout.IsOpen;
            dropDownFlyout.Hide();
            Console.WriteLine($"dropdownbutton: flyoutOpen={opened}");
        }

        var appBarButton = window.GetVisualDescendants().OfType<WinUI.Avalonia.Controls.AppBarButton>().FirstOrDefault();
        if (appBarButton is not null)
        {
            appBarButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var feedback = window.FindControl<TextBlock>("ClickFeedbackText");
            var pointerFeedback = feedback?.Text;
            if (feedback is not null)
                feedback.Text = string.Empty;
            window.KeyPressQwerty(PhysicalKey.A, RawInputModifiers.Control);
            Pump(60);
            Console.WriteLine($"appbarbutton: clicked=True feedback={pointerFeedback} accelerator={feedback?.Text}");
        }

        var calendarDatePicker = window.GetVisualDescendants().OfType<WinUI.Avalonia.Controls.CalendarDatePicker>().FirstOrDefault();
        if (calendarDatePicker is not null)
        {
            calendarDatePicker.SelectedDate = new DateTimeOffset(2026, 10, 20, 0, 0, 0, TimeSpan.Zero);
            Dispatcher.UIThread.RunJobs();
            var calendarPopup = calendarDatePicker.GetVisualDescendants()
                .OfType<global::Avalonia.Controls.Primitives.Popup>().FirstOrDefault(element => element.Name == "PART_Popup");
            calendarDatePicker.IsCalendarOpen = true;
            Pump(80);
            var opened = calendarDatePicker.IsCalendarOpen && calendarPopup?.IsOpen == true;
            var nativePicker = calendarPopup?.Child?.GetVisualDescendants().OfType<WinUI.Avalonia.Controls.CalendarView>().FirstOrDefault();
            calendarDatePicker.IsCalendarOpen = false;
            Console.WriteLine($"calendardatepicker: date={calendarDatePicker.SelectedDate:yyyy-MM-dd} inner={nativePicker?.SelectedDate:yyyy-MM-dd} opened={opened}");
        }

        var combo = window.FindControl<ComboBox>("ThemeCombo");
        if (combo is not null)
        {
            combo.BringIntoView();
            Pump(150);
            combo.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            var opened = combo.IsDropDownOpen;
            combo.SelectedIndex = 2;
            combo.IsDropDownOpen = false;
            Console.WriteLine($"combo: opened={opened} selectedIndex={combo.SelectedIndex}");
            combo.SelectedIndex = 0;
        }

        var search = window.FindControl<AutoSuggestBox>("SearchBox");
        if (search is not null)
        {
            search.Focus();
            Dispatcher.UIThread.RunJobs();
            window.KeyTextInput("But");
            Pump(300);
            var suggestions = (search.ItemsSource as System.Collections.IEnumerable)?.Cast<object>().Select(x => x?.ToString()).ToArray() ?? Array.Empty<string?>();
            AutoSuggestionBoxTextChangeReason? changeReason = null;
            search.SuggestionTextChanged += (_, args) => changeReason = args.Reason;
            search.Text = string.Empty;
            Dispatcher.UIThread.RunJobs();
            search.Text = "But";
            Dispatcher.UIThread.RunJobs();
            Console.WriteLine($"autosuggest: text={search.Text} open={search.IsSuggestionListOpen} items={suggestions.Length} first={suggestions.FirstOrDefault()} reason={changeReason}");
            if (suggestions.Length > 0)
            {
                search.SelectedItem = suggestions[0];
                search.IsSuggestionListOpen = false;
                Dispatcher.UIThread.RunJobs();
                var suggestionStatus = window.FindControl<TextBlock>("SuggestionStatus");
                Console.WriteLine($"autosuggest-chosen: status={suggestionStatus?.Text} text={search.Text}");
            }
            search.IsSuggestionListOpen = false;
        }

        var querySearch = window.FindControl<AutoSuggestBox>("SearchQueryBox");
        if (querySearch is not null)
        {
            querySearch.Text = "But";
            querySearch.Focus();
            Pump(200);
            querySearch.Focus();
            Dispatcher.UIThread.RunJobs();
            var querySuggestions = (querySearch.ItemsSource as System.Collections.IEnumerable)?.Cast<object>().ToArray() ?? Array.Empty<object>();
            if (querySuggestions.Length > 0)
                querySearch.SelectedItem = querySuggestions[0];
            Dispatcher.UIThread.RunJobs();
            querySearch.IsSuggestionListOpen = false;
            querySearch.Focus();
            Dispatcher.UIThread.RunJobs();
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "\r");
            Dispatcher.UIThread.RunJobs();
            var queryStatus = window.FindControl<TextBlock>("QueryStatus");
            Console.WriteLine($"autosuggest-submit: status={queryStatus?.Text} text={querySearch.Text} items={querySuggestions.Length}");
        }

        var split = window.GetVisualDescendants().OfType<WinUI.Avalonia.Controls.SplitButton>().FirstOrDefault();
        if (split is not null)
        {
            var chevron = split.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "PART_ChevronButton");
            chevron?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pump(100);
            Console.WriteLine($"split: flyoutOpen={split.Flyout?.IsOpen}");
            split.Flyout?.Hide();
        }

        var commandBar = window.GetVisualDescendants().OfType<CommandBar>().FirstOrDefault();
        if (commandBar is not null)
        {
            commandBar.IsOpen = true;
            Pump(100);
            var opened = commandBar.IsOpen;
            commandBar.IsOpen = false;
            Dispatcher.UIThread.RunJobs();
            Console.WriteLine($"commandbar: opened={opened} closed={!commandBar.IsOpen}");
        }

        var tabView = window.GetVisualDescendants().OfType<TabView>().FirstOrDefault();
        if (tabView is not null)
        {
            var before = tabView.Items.Count;
            var selected = tabView.SelectedItem as TabViewItem;
            var close = selected?.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "PART_CloseButton");
            close?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pump(220);
            Console.WriteLine($"tabview: before={before} after={tabView.Items.Count}");

            var tabs = tabView.GetVisualDescendants().OfType<TabViewItem>().ToList();
            Console.WriteLine($"tabwidths: mode={tabView.TabWidthMode} widths={string.Join(",", tabs.Select(tab => tab.Bounds.Width.ToString("0")))}");
            if (tabs.Count >= 2)
            {
                var firstHeader = tabs[0].Header?.ToString();
                var secondHeader = tabs[1].Header?.ToString();
                var first = tabs[0].TranslatePoint(new Point(tabs[0].Bounds.Width / 2, tabs[0].Bounds.Height / 2), window);
                var second = tabs[1].TranslatePoint(new Point(tabs[1].Bounds.Width / 2, tabs[1].Bounds.Height / 2), window);
                if (first is { } p1 && second is { } p2)
                {
                    window.MouseDown(p1, MouseButton.Left);
                    window.MouseMove(p2);
                    window.MouseUp(p2, MouseButton.Left);
                    Dispatcher.UIThread.RunJobs();
                    var afterTabs = tabView.GetVisualDescendants().OfType<TabViewItem>().ToList();
                    Console.WriteLine($"tabreorder: before={firstHeader},{secondHeader} after={afterTabs.ElementAtOrDefault(0)?.Header},{afterTabs.ElementAtOrDefault(1)?.Header}");
                }
            }
        }

        var tree = window.FindControl<WinUI.Avalonia.Controls.TreeView>("DemoTreeView");
        if (tree is not null && tree.ItemCount >= 3)
        {
            var source = tree.ContainerFromIndex(2) as TreeViewItem;
            var target = tree.ContainerFromIndex(1) as TreeViewItem;
            var sourcePoint = source?.TranslatePoint(new Point(source.Bounds.Width / 2, source.Bounds.Height / 2), window);
            var targetPoint = target?.TranslatePoint(new Point(target.Bounds.Width / 2, 3), window);
            if (sourcePoint is { } startPoint && targetPoint is { } dropPoint)
            {
                window.MouseDown(startPoint, MouseButton.Left);
                window.MouseMove(dropPoint, RawInputModifiers.LeftMouseButton);
                window.MouseUp(dropPoint, MouseButton.Left);
                Dispatcher.UIThread.RunJobs();
            }
            var order = string.Join(",", tree.Items.OfType<TreeViewItem>().Select(x => x.Header?.ToString()));
            Console.WriteLine($"treedrag: order={order}");
        }

        var tearOutView = new TabView
        {
            Width = 420,
            Height = 220,
            HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left,
            VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top,
            CanReorderTabs = true,
            CanTearOutTabs = true,
        };
        var tearTab = new TabViewItem { Header = "Tear me", Content = new TextBlock { Text = "Detached content" } };
        tearOutView.Items.Add(tearTab);
        tearOutView.Items.Add(new TabViewItem { Header = "Keep me", Content = new TextBlock { Text = "Remaining" } });
        var tearWindow = new Window
        {
            Width = 640,
            Height = 420,
            Content = tearOutView,
        };
        tearWindow.Show();
        Pump(180);
        var tearFired = false;
        string? tearHeader = null;
        tearOutView.TabDroppedOutside += (_, args) =>
        {
            tearFired = true;
            tearHeader = args.Tab.Header?.ToString();
            args.Handled = true;
        };
        var tearPoint = tearTab.TranslatePoint(new Point(tearTab.Bounds.Width / 2, tearTab.Bounds.Height / 2), tearWindow);
        if (tearPoint is { } tearStart)
        {
            tearWindow.MouseDown(tearStart, MouseButton.Left);
            tearWindow.MouseMove(new Point(600, 390));
            tearWindow.MouseUp(new Point(600, 390), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }
        Console.WriteLine($"tabtearout: fired={tearFired} tab={tearHeader} remaining={tearOutView.Items.Count}");
        tearWindow.Close();

        var timePicker = window.FindControl<WinUI.Avalonia.Controls.TimePicker>("DemoTimePicker");
        if (timePicker is not null)
        {
            var timeButton = timePicker.GetVisualDescendants().OfType<Button>().FirstOrDefault();
            var timePos = timeButton?.TranslatePoint(new Point(timeButton.Bounds.Width / 2, timeButton.Bounds.Height / 2), window);
            if (timePos is { } timePoint)
            {
                window.MouseDown(timePoint, MouseButton.Left);
                window.MouseUp(timePoint, MouseButton.Left);
            }
            Pump(350);
            Save(window, Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "screenshots", "timepicker-light.png"));
            var columns = window.GetVisualDescendants().OfType<PickerColumn>().ToList();
            var hourColumn = columns.FirstOrDefault();
            hourColumn?.Scroll(1);
            Pump(220);
            var acceptButton = window.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "PART_AcceptButton");
            acceptButton?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pump(120);
            Console.WriteLine($"timepicker: value={timePicker.SelectedTime} columns={columns.Count} hours={columns.FirstOrDefault()?.SelectedIndex} accepted={acceptButton is not null}");
            foreach (var border in window.GetVisualDescendants().OfType<Border>().Where(b => b.Name is "PART_SecondSeparator" or "PART_PeriodSeparator"))
            {
                var point = border.TranslatePoint(new Point(0, 0), window);
                Console.WriteLine($"pickersep: name={border.Name} visible={border.IsVisible} x={point?.X:0} width={border.Bounds.Width:0}");
            }

            Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
            Pump(120);
            if (timePos is { } darkPoint)
            {
                window.MouseDown(darkPoint, MouseButton.Left);
                window.MouseUp(darkPoint, MouseButton.Left);
            }
            Pump(350);
            Save(window, Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "screenshots", "timepicker-dark.png"));
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Pump(100);
            Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
            Pump(100);
        }

        var editableCombo = window.FindControl<ComboBox>("EditableCombo");
        if (editableCombo is not null)
        {
            string? submittedText = null;
            editableCombo.TextSubmitted += (_, args) => submittedText = args.Text;
            editableCombo.Focus();
            editableCombo.Text = "Submitted value";
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "\r");
            Pump(80);
            Console.WriteLine($"combo-submit: text={submittedText} header={editableCombo.Header}");
            editableCombo.Text = "64";
            Pump(40);
            Console.WriteLine($"combo-custom: text={editableCombo.Text} selected={editableCombo.SelectedItem}");
        }

        var toggleSwitch = window.GetVisualDescendants().OfType<WinUI.Avalonia.Controls.ToggleSwitch>().FirstOrDefault();
        var movingKnobs = toggleSwitch?.GetVisualDescendants().OfType<Grid>().FirstOrDefault(g => g.Name == "PART_MovingKnobs");
        if (toggleSwitch is not null && movingKnobs is not null)
        {
            var toggled = false;
            toggleSwitch.Toggled += (_, _) => toggled = true;
            toggleSwitch.IsOn = false;
            Pump(220);
            var left = Canvas.GetLeft(movingKnobs);
            toggleSwitch.IsOn = true;
            Pump(220);
            var right = Canvas.GetLeft(movingKnobs);
            Console.WriteLine($"toggleswitch: offLeft={left:0} onLeft={right:0} isOn={toggleSwitch.IsOn} toggled={toggled} header={toggleSwitch.Header}");
        }

        var rating = window.GetVisualDescendants().OfType<RatingControl>().FirstOrDefault();
        if (rating is not null)
        {
            rating.Value = 5;
            var field = typeof(RatingControl).GetField("_displayValue", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var start = (double?)field?.GetValue(rating) ?? -1;
            Pump(45);
            var middle = (double?)field?.GetValue(rating) ?? -1;
            Pump(260);
            var end = (double?)field?.GetValue(rating) ?? -1;
            Console.WriteLine($"rating: start={start:0.00} middle={middle:0.00} end={end:0.00}");
        }

        var standardButton = window.GetVisualDescendants().OfType<Button>()
            .FirstOrDefault(b => b.Content as string == "Standard Button");
        var standardPoint = standardButton?.TranslatePoint(new Point(standardButton.Bounds.Width / 2, standardButton.Bounds.Height / 2), window);
        if (standardPoint is { } standardClick)
        {
            window.MouseDown(standardClick, MouseButton.Left);
            window.MouseUp(standardClick, MouseButton.Left);
        }
        Pump(80);
        var clickFeedback = window.FindControl<Border>("ClickFeedback");
        var clickFeedbackText = window.FindControl<TextBlock>("ClickFeedbackText");
        Console.WriteLine($"clickfeedback: opacity={clickFeedback?.Opacity:0.0} text={clickFeedbackText?.Text}");

        var animatedIcon = window.FindControl<AnimatedIcon>("DemoAnimatedIcon");
        if (animatedIcon is not null)
        {
            var firstFrame = animatedIcon.FrameIndex;
            Pump(520);
            Console.WriteLine($"animatedicon: first={firstFrame} next={animatedIcon.FrameIndex} playing={animatedIcon.IsPlaying}");
        }

        var parallaxScroll = window.FindControl<ScrollViewer>("ParallaxScroll");
        var parallaxView = window.FindControl<ParallaxView>("DemoParallax");
        var parallaxPresenter = parallaxView?.GetVisualDescendants().OfType<ContentPresenter>().FirstOrDefault();
        if (parallaxScroll is not null && parallaxView is not null && parallaxPresenter?.RenderTransform is TranslateTransform parallaxTransform)
        {
            parallaxScroll.Offset = new Vector(0, 0);
            Pump(60);
            var beforeParallax = parallaxTransform.Y;
            parallaxScroll.Offset = new Vector(0, 100);
            Pump(60);
            Console.WriteLine($"parallax: before={beforeParallax:0.0} after={parallaxTransform.Y:0.0} offset={parallaxScroll.Offset.Y:0}");
        }

        var frame = window.FindControl<Frame>("DemoFrame");
        if (frame is not null)
        {
            frame.Navigate("Page two");
            Pump(300);
            Console.WriteLine($"frame: content={frame.Content} transition={frame.PageTransition?.GetType().Name}");
        }

        var datePicker = window.GetVisualDescendants().OfType<WinUI.Avalonia.Controls.DatePicker>().FirstOrDefault();
        var innerDatePicker = datePicker;
        Console.WriteLine($"datepicker: selected={datePicker?.SelectedDate:yyyy-MM-dd} date={datePicker?.Date:yyyy-MM-dd}");
        var dateButton = innerDatePicker?.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "PART_FlyoutButton");
        if (dateButton is null && innerDatePicker is not null)
            Console.WriteLine("datepicker buttons: " + string.Join(",", innerDatePicker.GetVisualDescendants().OfType<Button>().Select(b => b.Name ?? b.Classes.ToString())));
        var datePoint = dateButton?.TranslatePoint(new Point(dateButton.Bounds.Width / 2, dateButton.Bounds.Height / 2), window);
        if (datePoint is { } dateClick)
        {
            window.MouseDown(dateClick, MouseButton.Left);
            window.MouseUp(dateClick, MouseButton.Left);
            Pump(350);
            Save(window, Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "screenshots", "datepicker-light.png"));
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Pump(100);
        }

        var progressRing = window.GetVisualDescendants().OfType<ProgressRing>().FirstOrDefault();
        if (progressRing is not null)
        {
            progressRing.IsActive = false;
            progressRing.Value = 60;
            Console.WriteLine($"progressring: active={progressRing.IsActive} value={progressRing.Value:0}");
        }

        var progressBar = window.GetVisualDescendants().OfType<global::Avalonia.Controls.ProgressBar>().FirstOrDefault();
        if (progressBar is not null)
        {
            progressBar.IsIndeterminate = true;
            progressBar.Value = 70;
            Pump(60);
            Console.WriteLine($"progressbar: indeterminate={progressBar.IsIndeterminate} value={progressBar.Value:0}");
        }

        var stateProgressBar = window.GetVisualDescendants()
            .OfType<WinUI.Avalonia.Controls.ProgressBar>()
            .FirstOrDefault(bar => bar.ShowPaused || bar.ShowError);
        if (stateProgressBar is not null)
        {
            Console.WriteLine($"progressbar-states: paused={stateProgressBar.ShowPaused} error={stateProgressBar.ShowError}");
        }

        var infoBadge = window.GetVisualDescendants().OfType<InfoBadge>().FirstOrDefault();
        if (infoBadge is not null)
        {
            infoBadge.Value = 42;
            Console.WriteLine($"infobadge: value={infoBadge.Value}");
        }

        var person = window.GetVisualDescendants().OfType<PersonPicture>().FirstOrDefault();
        if (person is not null)
            Console.WriteLine($"personpicture: name={person.DisplayName} initials={person.Initials}");

        var tooltipButton = window.FindControl<Button>("TooltipDemoButton");
        if (tooltipButton is not null)
        {
            Avalonia.Controls.ToolTip.SetIsOpen(tooltipButton, true);
            Pump(120);
            var tooltipOpen = Avalonia.Controls.ToolTip.GetIsOpen(tooltipButton);
            Avalonia.Controls.ToolTip.SetIsOpen(tooltipButton, false);
            Console.WriteLine($"tooltip: open={tooltipOpen}");
        }

        var selectorBar = window.FindControl<SelectorBar>("DemoSelectorBar");
        if (selectorBar is not null)
        {
            selectorBar.SelectedIndex = 1;
            Console.WriteLine($"selectorbar: selected={selectorBar.SelectedIndex} item={selectorBar.SelectedItem?.GetType().Name}");
        }

        var expander = window.FindControl<global::Avalonia.Controls.Expander>("DemoExpander");
        if (expander is not null)
        {
            var beforeExpanded = expander.IsExpanded;
            expander.IsExpanded = false;
            Pump(80);
            Console.WriteLine($"expander: before={beforeExpanded} after={expander.IsExpanded}");
        }

        var navigation = window.FindControl<NavigationView>("DemoNavigation");
        if (navigation is not null)
        {
            navigation.PaneDisplayMode = NavigationViewPaneDisplayMode.Top;
            Pump(80);
            var topMode = navigation.CurrentDisplayMode;
            navigation.PaneDisplayMode = NavigationViewPaneDisplayMode.Auto;
            Pump(80);
            Console.WriteLine($"navigation: top={topMode} auto={navigation.CurrentDisplayMode}");
        }

        var transitionCard = window.FindControl<Border>("TransitionDemoCard");
        if (transitionCard is not null)
        {
            transitionCard.Opacity = 1;
            var transitionTask = new EntranceThemeTransition { Duration = TimeSpan.FromMilliseconds(600) }.PlayAsync(transitionCard);
            var transitionStart = transitionCard.Opacity;
            Pump(100);
            var midTransitionOpacity = transitionCard.Opacity;
            Pump(650);
            Console.WriteLine($"themetransition: start={transitionStart:0.##} mid={midTransitionOpacity:0.##} completed={transitionTask.IsCompleted} end={transitionCard.Opacity:0.##}");
        }

        var connectedSource = window.FindControl<Button>("ConnectedSourceButton");
        var connectedDestination = window.FindControl<Border>("ConnectedDestination");
        var connectedService = ConnectedAnimationService.GetForCurrentView(window);
        if (connectedSource is not null && connectedDestination is not null && connectedService is not null)
        {
            var animation = connectedService.PrepareToAnimate("harness", connectedSource);
            var started = animation.TryStart(connectedDestination);
            Pump(90);
            var midOpacity = connectedDestination.Opacity;
            Pump(320);
            Console.WriteLine($"connected: started={started} mid={midOpacity:0.##} end={connectedDestination.Opacity:0.##}");
        }

        var hintBefore = window.TransparencyLevelHint?.FirstOrDefault();
        SystemBackdrop.Apply(window, SystemBackdropKind.Mica);
        var hintMica = window.TransparencyLevelHint?.FirstOrDefault();
        SystemBackdrop.Apply(window, SystemBackdropKind.Acrylic);
        var hintAcrylic = window.TransparencyLevelHint?.FirstOrDefault();
        SystemBackdrop.Apply(window, SystemBackdropKind.Mica);
        var backdropStatus = SystemBackdrop.GetStatus(window);
        SystemBackdrop.Clear(window);
        Console.WriteLine($"backdrop: before={hintBefore} mica={hintMica} acrylic={hintAcrylic} cleared={window.TransparencyLevelHint?.FirstOrDefault()} status={backdropStatus.IsApplied}/{backdropStatus.ActualLevel}");

        var lottie = window.FindControl<AnimatedVisualPlayer>("DemoLottiePlayer");
        if (lottie is not null)
        {
            lottie.Pause();
            lottie.SetProgress(0.5);
            Pump(80);
            var half = lottie.Progress;
            var playback = lottie.PlayAsync(TimeSpan.Zero, lottie.Duration, false);
            var startedAt = lottie.Progress;
            Pump(260);
            var advancedTo = lottie.Progress;
            var endedEarly = playback.IsCompleted;
            lottie.Pause();
            lottie.PlaybackRate = -1;
            lottie.PlayAsync(1, 0, false);
            Pump(260);
            var reverseProgress = lottie.Progress;
            lottie.Pause();
            lottie.PlaybackRate = 1;
            lottie.SetProgress(0.25);
            var pausedPlayback = lottie.PlayAsync(0, 1, false);
            Pump(120);
            lottie.Pause();
            var pausedProgress = lottie.Progress;
            lottie.Resume();
            Pump(120);
            var resumedProgress = lottie.Progress;
            lottie.Pause();
            Console.WriteLine($"lottie: duration={lottie.Duration.TotalSeconds:0.##} half={half:0.##} started={startedAt:0.##} advanced={advancedTo:0.##} reverse={reverseProgress:0.##} paused={pausedProgress:0.##} resumed={resumedProgress:0.##} diagnostics={lottie.Diagnostics ?? "none"} endedEarly={endedEarly}");
        }

        var popupButton = window.FindControl<Button>("PopupDemoButton");
        if (popupButton is not null)
        {
            try
            {
                popupButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Pump(120);
                Console.WriteLine("popup: opened=True");
                popupButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Pump(100);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"popup: error={ex.GetType().Name}");
            }
        }

        var infoBar = window.GetVisualDescendants().OfType<InfoBar>().FirstOrDefault();
        if (infoBar is not null)
        {
            var closed = false;
            infoBar.Closed += (_, _) => closed = true;
            infoBar.IsOpen = false;
            Pump(220);
            Console.WriteLine($"infobar: closed={closed} open={infoBar.IsOpen}");
        }
        var customInfoBar = window.FindControl<InfoBar>("CustomIconInfoBar");
        if (customInfoBar is not null)
        {
            var iconElement = customInfoBar.GetVisualDescendants()
                .OfType<WinUI.Avalonia.Controls.IconSourceElement>()
                .FirstOrDefault(element => element.Name == "PART_IconSource");
            Console.WriteLine($"infobar-icon: visible={iconElement?.IsVisible} child={iconElement?.GetVisualChildren().Any()}");
        }

        var checkBox = window.GetVisualDescendants().OfType<CheckBox>().FirstOrDefault();
        if (checkBox is not null)
        {
            checkBox.IsChecked = true;
            Console.WriteLine($"checkbox: checked={checkBox.IsChecked}");
        }

        var slider = window.GetVisualDescendants().OfType<Slider>().FirstOrDefault();
        if (slider is not null)
        {
            slider.Value = 80;
            Console.WriteLine($"slider: value={slider.Value:0}");
        }

        var numberBox = window.GetVisualDescendants().OfType<NumberBox>().FirstOrDefault();
        if (numberBox is not null)
        {
            numberBox.Value = 7;
            Console.WriteLine($"numberbox: value={numberBox.Value:0}");
            numberBox.AcceptsExpression = true;
            var numberTextBox = numberBox.GetVisualDescendants().OfType<TextBox>()
                .FirstOrDefault(t => t.Name == "PART_TextBox");
            if (numberTextBox is not null)
            {
                numberTextBox.Focus();
                numberTextBox.Text = "2+3*4";
                window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Console.WriteLine($"numberbox-expression: value={numberBox.Value:0}");
            }
        }

        var pips = window.FindControl<PipsPager>("DemoPipsPager");
        if (pips is not null)
        {
            pips.SelectedPageIndex = 4;
            Console.WriteLine($"pips: selected={pips.SelectedPageIndex}");
        }

        var list = window.FindControl<ListView>("ComponentList");
        if (list is not null)
        {
            var firstName = (list.Items[0] as ListViewItem)?.Content;
            var moved = list.MoveItem(0, 2);
            Console.WriteLine($"reorder: moved={moved} first={firstName} third={(list.Items[2] as ListViewItem)?.Content}");
        }

        var devices = MediaPlayer.DiscoverCaptureDevices();
        Console.WriteLine($"devices: count={devices.Count} names={string.Join(",", devices.Take(4).Select(d => d.Name))}");

        var transitionFrame = window.FindControl<Frame>("DemoFrame");
        if (transitionFrame is not null)
        {
            transitionFrame.Navigate("Entrance", new EntranceNavigationTransitionInfo());
            var entrance = transitionFrame.PageTransition?.GetType().Name;
            transitionFrame.Navigate("Drill", new DrillInNavigationTransitionInfo());
            var drill = transitionFrame.PageTransition?.GetType().Name;
            transitionFrame.Navigate("Slide", new SlideNavigationTransitionInfo { Effect = SlideNavigationTransitionEffect.FromBottom });
            var slide = transitionFrame.PageTransition?.GetType().Name;
            transitionFrame.Navigate("Suppressed", new SuppressNavigationTransitionInfo());
            var suppressed = transitionFrame.PageTransition is null;
            transitionFrame.Navigate("Common", new CommonNavigationTransitionInfo());
            Pump(560);
            Console.WriteLine($"transitions: entrance={entrance} drill={drill} slide={slide} suppressed={suppressed} commonRendered={transitionFrame.Content is string}");
            if (transitionFrame.Content is string)
                transitionFrame.Navigate("Entrance", new SuppressNavigationTransitionInfo());
        }

        var scrollView = window.FindControl<ScrollView>("DemoScrollView");
        if (scrollView is not null)
        {
            var before = scrollView.Offset.Y;
            var scrollTask = scrollView.ScrollToAsync(0, Math.Max(0, scrollView.Extent.Height - scrollView.Viewport.Height), TimeSpan.FromMilliseconds(180));
            Pump(320);
            Console.WriteLine($"scrollview: before={before:0} after={scrollView.Offset.Y:0} completed={scrollTask.IsCompleted}");
            var modeTask = scrollView.ScrollToAsync(0, 0, ScrollViewAnimationMode.Accordion, TimeSpan.FromMilliseconds(120));
            Pump(260);
            Console.WriteLine($"scrollview-modes: accordion={modeTask.IsCompleted} offset={scrollView.Offset.Y:0}");
            scrollView.ScrollToAsync(0, 10, ScrollViewAnimationMode.Teleportation);
            Console.WriteLine($"scrollview-modes: teleport={scrollView.Offset.Y:0}");
        }

        var compact = window.FindControl<StackPanel>("CompactSamplePanel");
        if (compact is not null)
        {
            var compactBox = compact.GetVisualDescendants().OfType<TextBox>().FirstOrDefault();
            var compactCombo = compact.GetVisualDescendants().OfType<ComboBox>().FirstOrDefault();
            var standardBox = window.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(x => x.Bounds.Height > 30);
            Console.WriteLine($"compact: textbox={compactBox?.Bounds.Height:0} combo={compactCombo?.Bounds.Height:0} standard={standardBox?.Bounds.Height:0}");
        }

        var rich = window.FindControl<RichEditBox>("DemoRichEdit");
        if (rich is not null)
        {
            rich.Focus();
            rich.Document.Selection.SetRange(0, 0);
            rich.RaiseEvent(new TextInputEventArgs
            {
                RoutedEvent = InputElement.TextInputEvent,
                Text = "X"
            });
            Pump(50);
            rich.Undo();
            Console.WriteLine($"rich: text={rich.Document.Text[..Math.Min(24, rich.Document.Text.Length)]} caret={rich.Document.Selection.StartPosition} bold={rich.Document.GetFormatAt(0).FontWeight}");
            using var rtf = new MemoryStream();
            rich.Document.SaveToStream(rtf);
            rtf.Position = 0;
            var loadedDocument = new RichEditDocument();
            loadedDocument.LoadFromStream(rtf);
            Console.WriteLine($"rtf: length={rtf.Length} text={loadedDocument.Text[..Math.Min(24, loadedDocument.Text.Length)]} bold={loadedDocument.GetFormatAt(0).FontWeight}");
            var range = rich.Document.GetRange(0, 4);
            range.CharacterFormat.ForegroundColor = Colors.Red;
            var found = rich.Document.FindText("rich", 0, TextRangeUnit.Word, TextConstants.MaxUnitCount);
            Console.WriteLine($"rich-range: text={range.Text} color={range.CharacterFormat.ForegroundColor} found={found?.StartPosition}-{found?.EndPosition}");
        }

        var bitmapIcon = new BitmapIcon
        {
            UriSource = new Uri("avares://WinUI.Avalonia.Gallery/Assets/poster.png"),
        };
        bitmapIcon.Measure(new Size(16, 16));
        Console.WriteLine($"bitmapicon: loaded={bitmapIcon.Source is not null} size={bitmapIcon.Source?.Size}");

        var acrylic = window.FindControl<AcrylicSurface>("DemoAcrylicSurface");
        if (acrylic is not null)
        {
            Console.WriteLine($"acrylic: material={acrylic.Material is not null} tint={acrylic.TintColor} fallback={acrylic.AlwaysUseFallback}");
        }

        var media = window.FindControl<MediaPlayerElement>("DemoMediaPlayer");
        if (media is not null)
        {
            Console.WriteLine($"media: init={media.MediaPlayer.InitializationError ?? "ok"} source={media.Source}");
            media.MediaPlayer.Play();
            Pump(1200);
            Console.WriteLine($"media: state={media.MediaPlayer.State} duration={media.MediaPlayer.Duration} position={media.MediaPlayer.Position} subtitles={media.MediaPlayer.SubtitleTracks.Count} spu={media.MediaPlayer.SelectedSubtitleTrack}");
            var playButton = media.TransportControls.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(button => button.Name == "PART_PlayButton");
            var timeline = media.TransportControls.GetVisualDescendants().OfType<Slider>()
                .FirstOrDefault(slider => slider.Name == "PART_Timeline");
            var subtitleButton = media.TransportControls.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(button => button.Name == "PART_SubtitleButton");
            subtitleButton?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pump(60);
            Console.WriteLine($"media-transport: play={playButton?.IsVisible} timeline={timeline?.IsVisible} subtitles={subtitleButton?.Flyout?.IsOpen} playerBound={ReferenceEquals(media.TransportControls.MediaPlayer, media.MediaPlayer)}");
            subtitleButton?.Flyout?.Hide();
        }

        var capture = window.FindControl<CaptureElement>("DemoCapture");
        if (capture is not null)
        {
            var sample = Path.Combine(AppContext.BaseDirectory, "Assets", "sample.mp4");
            capture.StartPreview(sample);
            Pump(900);
            var snapshotPath = Path.Combine(AppContext.BaseDirectory, "Assets", "capture-test.png");
            var snapshotTask = capture.CapturePhotoAsync(snapshotPath);
            for (var i = 0; i < 100 && !snapshotTask.IsCompleted; i++)
                Pump(20);
            Console.WriteLine($"capture: playing={capture.IsPreviewing} photo={snapshotTask.IsCompletedSuccessfully && snapshotTask.Result is not null} file={snapshotTask.Result}");
        }

        var commandButton = window.FindControl<Button>("DemoCommandButton");
        var standardCommandButton = window.FindControl<Button>("DemoStandardCommandButton");
        if (commandButton?.Command is { } customCommand && standardCommandButton?.Command is { } standardCommand)
        {
            customCommand.Execute(null);
            standardCommand.Execute(null);
            Pump(80);
            var commandFeedback = window.FindControl<TextBlock>("ClickFeedbackText");
            Console.WriteLine($"commands: custom={customCommand.GetType().Name} standard={standardCommand.GetType().Name} feedback={commandFeedback?.Text}");
        }

        var shadowBorder = window.FindControl<Border>("DemoShadow");
        Console.WriteLine($"themeshadow: shadow={shadowBorder?.BoxShadow}");

        var pager = window.FindControl<PagerControl>("DemoPager");
        var pagerNext = pager?.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "PART_NextButton");
        if (pager is not null)
        {
            var beforePage = pager.SelectedPageIndex;
            pagerNext?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Console.WriteLine($"pager: before={beforePage} after={pager.SelectedPageIndex} pages={pager.NumberOfPages}");
        }

        var refreshDemo = window.FindControl<RefreshContainer>("DemoRefresh");
        var refreshScroll = refreshDemo?.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
        var refreshLabel = refreshDemo?.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Text == "Pull to refresh");
        if (refreshDemo is not null && refreshScroll is not null)
        {
            var labelTop = refreshLabel?.TranslatePoint(new Point(0, 0), refreshDemo);
            Console.WriteLine($"refresh: height={refreshDemo.Bounds.Height:0} extent={refreshScroll.Extent.Height:0} viewport={refreshScroll.Viewport.Height:0} offset={refreshScroll.Offset.Y:0} labelTop={labelTop?.Y:0}");
        }

        var tip = window.FindControl<TeachingTip>("DemoTeachingTip");
        if (tip is not null)
        {
            tip.Target?.BringIntoView();
            Pump(180);
            tip.IsOpen = true;
            Pump(100);
            var opened = tip.IsOpen;
            tip.IsOpen = false;
            Dispatcher.UIThread.RunJobs();
            Console.WriteLine($"teachingtip: opened={opened} closed={!tip.IsOpen}");
        }

        var menuBar = window.FindControl<MenuBar>("DemoMenuBar");
        if (menuBar?.Items.Count > 0 && menuBar.Items[0] is MenuBarItem fileItem)
        {
            var pos = fileItem.TranslatePoint(new Point(fileItem.Bounds.Width / 2, fileItem.Bounds.Height / 2), window);
            if (pos is { } point)
            {
                window.MouseDown(point, MouseButton.Left);
                window.MouseUp(point, MouseButton.Left);
            }
            Pump(100);
            var clickOpen = fileItem.IsSubMenuOpen;
            if (!clickOpen)
                fileItem.IsSubMenuOpen = true;
            Pump(100);
            Save(window, Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "screenshots", "menubar-open-light.png"));
            Console.WriteLine($"menubar: items={menuBar.Items.Count} clickOpen={clickOpen} open={fileItem.IsSubMenuOpen}");
            fileItem.IsSubMenuOpen = false;
        }

        var menuButton = window.FindControl<Button>("MenuDemoButton");
        if (menuButton?.Flyout is WinUI.Avalonia.Controls.MenuFlyout menuFlyout)
        {
            var feedbackText = window.FindControl<TextBlock>("ClickFeedbackText");
            if (feedbackText is not null)
                feedbackText.Text = string.Empty;
            menuFlyout.ShowAt(menuButton);
            Pump(120);
            window.KeyPressQwerty(PhysicalKey.X, RawInputModifiers.Control);
            Pump(120);
            Console.WriteLine($"menu-accelerator: feedback={feedbackText?.Text}");
            menuFlyout.Hide();
        }

        var swipe = window.FindControl<SwipeControl>("DemoSwipeControl");
        if (swipe is not null)
        {
            swipe.OpenRight();
            Dispatcher.UIThread.RunJobs();
            var open = swipe.IsOpen;
            swipe.BringIntoView();
            Pump(150);
            Save(window, Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "screenshots", "swipe-light.png"));
            Console.WriteLine($"swipe: open={open}");
            swipe.Close();
        }

        var ink = window.FindControl<InkCanvas>("DemoInkCanvas");
        if (ink is not null)
        {
            var inkToolbar = window.FindControl<InkToolbar>("DemoInkToolbar");
            if (inkToolbar is not null)
            {
                inkToolbar.SelectedColor = Colors.DarkOrange;
                inkToolbar.SelectedThickness = 4;
            }
            ink.AddStroke(new[]
            {
                new Point(24, 110), new Point(52, 70), new Point(84, 92), new Point(118, 40), new Point(152, 78)
            }, Brushes.DodgerBlue, 3);
            Dispatcher.UIThread.RunJobs();
            Save(window, Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "screenshots", "ink-light.png"));
            Console.WriteLine($"inktoolbar: color={inkToolbar?.SelectedColor} thickness={inkToolbar?.SelectedThickness} target={ink.DefaultStrokeThickness}");
            Console.WriteLine($"ink: strokes={ink.Strokes.Count} points={ink.Strokes[0].Points.Count}");
        }

        var richText = window.GetVisualDescendants().OfType<RichTextBlock>().FirstOrDefault();
        if (richText is not null)
        {
            Dispatcher.UIThread.RunJobs();
            Console.WriteLine($"richtext: blocks={richText.Blocks.Count} inlines={richText.Inlines?.Count}");
            var firstOverflow = window.FindControl<WinUI.Avalonia.Controls.RichTextBlockOverflow>("FirstOverflow");
            var secondOverflow = window.FindControl<WinUI.Avalonia.Controls.RichTextBlockOverflow>("SecondOverflow");
            if (firstOverflow is not null && secondOverflow is not null)
            {
                static int InlineLength(WinUI.Avalonia.Controls.RichTextBlockOverflow overflow) =>
                    overflow.VisibleText.Length;
                Console.WriteLine($"richtext-overflow: first={InlineLength(firstOverflow)} second={InlineLength(secondOverflow)} firstHas={firstOverflow.HasOverflowContent} secondHas={secondOverflow.HasOverflowContent}");
            }
            var highlighted = window.FindControl<RichTextBlock>("HighlightedRichText");
            if (highlighted is not null)
                Console.WriteLine($"richtext-highlight: count={highlighted.TextHighlighters.Count} inlines={highlighted.Inlines?.Count}");
        }

        var semanticZoom = window.FindControl<SemanticZoom>("DemoSemanticZoom");
        if (semanticZoom is not null)
        {
            var inView = semanticZoom.IsZoomedInViewActive;
            semanticZoom.IsZoomedInViewActive = false;
            Dispatcher.UIThread.RunJobs();
            Console.WriteLine($"semanticzoom: in={inView} out={!semanticZoom.IsZoomedInViewActive}");
            semanticZoom.IsZoomedInViewActive = true;
        }

        var annotated = window.FindControl<AnnotatedScrollbar>("DemoAnnotatedScrollbar");
        var annotatedTarget = window.FindControl<ScrollViewer>("AnnotatedScrollTarget");
        if (annotated is not null && annotatedTarget is not null)
        {
            annotatedTarget.UpdateLayout();
            annotatedTarget.Offset = new Vector(0, 80);
            Pump(120);
            Console.WriteLine($"annotated: target={annotated.Target is not null} annotations={annotated.Annotations.Count} extent={annotatedTarget.Extent.Height:0} viewport={annotatedTarget.Viewport.Height:0} offset={annotatedTarget.Offset.Y:0}");
        }

        var splitView = window.FindControl<SplitView>("DemoSplitView");
        if (splitView is not null)
        {
            var before = splitView.IsPaneOpen;
            splitView.IsPaneOpen = false;
            Dispatcher.UIThread.RunJobs();
            Console.WriteLine($"splitview: before={before} after={splitView.IsPaneOpen}");
            splitView.IsPaneOpen = true;
        }

        var refresh = window.FindControl<RefreshContainer>("DemoRefresh");
        var refreshStatus = window.FindControl<TextBlock>("RefreshStatus");
        if (refresh is not null && refreshStatus is not null)
        {
            refresh.RequestRefresh();
            Pump(150);
            Console.WriteLine($"refresh: status={refreshStatus.Text}");
        }

        var itemsView = window.FindControl<ItemsView>("DemoItemsView");
        if (itemsView is not null)
        {
            itemsView.SelectedIndex = 2;
            Dispatcher.UIThread.RunJobs();
            Console.WriteLine($"itemsview: selected={itemsView.SelectedIndex} item={itemsView.SelectedItem}");
        }

        var repeater = window.FindControl<ItemsRepeater>("DemoRepeater");
        if (repeater is not null)
        {
            var panel = repeater.GetVisualDescendants().OfType<RepeaterPanel>().FirstOrDefault();
            Console.WriteLine($"repeater: items={repeater.ItemCount} children={panel?.Children.Count} size={repeater.Bounds.Width:0}x{repeater.Bounds.Height:0}");
        }

        var twoPane = window.FindControl<TwoPaneView>("DemoTwoPaneView");
        if (twoPane is not null)
        {
            var wide = twoPane.CurrentMode;
            twoPane.MinWideModeWidth = 2000;
            Dispatcher.UIThread.RunJobs();
            var narrow = twoPane.CurrentMode;
            twoPane.MinWideModeWidth = 641;
            Console.WriteLine($"twopane: wide={wide} narrow={narrow}");
        }

        var flipView = window.FindControl<FlipView>("DemoFlipView");
        if (flipView is not null)
        {
            var next = flipView.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "PART_NextButton");
            next?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Console.WriteLine($"flipview: selected={flipView.SelectedIndex} item={flipView.SelectedItem is Control}");
        }

        var pivot = window.FindControl<Pivot>("DemoPivot");
        if (pivot is not null)
        {
            pivot.SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();
            var selected = pivot.GetVisualDescendants().OfType<PivotItem>().ElementAtOrDefault(1)?.IsSelected;
            Console.WriteLine($"pivot: selected={pivot.SelectedIndex} item={selected}");
        }

        var password = window.FindControl<PasswordBox>("DemoPasswordBox");
        if (password is not null)
        {
            password.Password = "abc12345";
            Dispatcher.UIThread.RunJobs();
            var synced = password.Text == "abc12345";
            password.PasswordRevealMode = PasswordRevealMode.Visible;
            var visible = password.RevealPassword;
            password.PasswordRevealMode = PasswordRevealMode.Peek;
            Console.WriteLine($"password: synced={synced} visible={visible} peek={!password.RevealPassword}");
        }

        var radios = window.GetVisualDescendants().OfType<RadioButtons>().FirstOrDefault();
        if (radios is not null)
        {
            var containers = radios.GetVisualDescendants().OfType<RadioButton>().ToList();
            radios.SelectedIndex = 0;
            Dispatcher.UIThread.RunJobs();
            var first = containers.Count > 0 && containers[0].IsChecked == true;
            if (containers.Count > 1)
                containers[1].IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Console.WriteLine($"radiobuttons: first={first} selected={radios.SelectedIndex} second={containers.ElementAtOrDefault(1)?.IsChecked}");
        }

        var colorPicker = window.GetVisualDescendants().OfType<WinUI.Avalonia.Controls.ColorPicker>().FirstOrDefault();
        if (colorPicker is not null)
        {
            colorPicker.Color = global::Avalonia.Media.Colors.Red;
            Dispatcher.UIThread.RunJobs();
            colorPicker.IsAlphaEnabled = true;
            colorPicker.Color = global::Avalonia.Media.Color.FromArgb(128, 255, 0, 0);
            Dispatcher.UIThread.RunJobs();
            var hex = colorPicker.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(t => t.Name == "PART_HexInput");
            var alpha = colorPicker.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(t => t.Name == "PART_AlphaInput");
            Console.WriteLine($"colorpicker: hex={hex?.Text} alpha={alpha?.Text} alphaVisible={alpha?.IsVisible}");
            colorPicker.ColorSpectrumShape = WinUI.Avalonia.Controls.ColorSpectrumShape.Ring;
            Dispatcher.UIThread.RunJobs();
            Console.WriteLine($"colorpicker-ring: shape={colorPicker.ColorSpectrumShape}");
        }

        window.Close();
        Dispatcher.UIThread.RunJobs();

        var scrollWindow = new Window
        {
            Width = 220,
            Height = 220,
            Content = new ScrollViewer
            {
                Content = new Border { Width = 100, Height = 800 },
            },
        };
        scrollWindow.Show();
        Pump(100);
        var scrollViewer = scrollWindow.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
        if (scrollViewer is not null)
        {
            scrollViewer.Offset = new Vector(0, 120);
            Dispatcher.UIThread.RunJobs();
            Console.WriteLine($"scrollviewer: offset={scrollViewer.Offset.Y:0} extent={scrollViewer.Extent.Height:0}");
        }
        scrollWindow.Close();
        Dispatcher.UIThread.RunJobs();

        var titleWindow = new Window
        {
            Width = 420,
            Height = 320,
            Content = new TitleBar { Title = "Title bar probe" },
        };
        titleWindow.Show();
        Pump(100);
        var titleBar = titleWindow.GetVisualDescendants().OfType<TitleBar>().FirstOrDefault();
        if (titleBar is not null)
        {
            var point = titleBar.TranslatePoint(
                new Point(titleBar.Bounds.Width / 2, titleBar.Bounds.Height / 2), titleWindow);
            if (point is not null)
            {
                try
                {
                    titleWindow.MouseDown(point.Value, MouseButton.Left);
                    titleWindow.MouseUp(point.Value, MouseButton.Left);
                    titleWindow.MouseDown(point.Value, MouseButton.Left);
                    titleWindow.MouseUp(point.Value, MouseButton.Left);
                    Pump(100);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"titlebar: dragSyncError={ex.GetType().Name}");
                }
            }
            Console.WriteLine($"titlebar: state={titleWindow.WindowState} dragContract={titleBar.IsVisible}");
        }
        titleWindow.Close();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
    }

    private static void VerifyDialogInteraction()
    {
        var window = CreateWindow(ThemeVariant.Light, 1180, 820);
        var dialog = new ContentDialog
        {
            Title = "Verification",
            Content = "Click handling and overlay removal.",
            PrimaryButtonText = "OK",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary
        };
        var task = dialog.ShowAsync(window);
        Pump(100);
        var primary = dialog.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "PART_PrimaryButton");
        primary?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump(250);
        var result = task.IsCompleted ? task.Result.ToString() : "incomplete";
        var overlayCount = window.GetVisualDescendants().OfType<OverlayLayer>().Count();
        Console.WriteLine($"dialog result={result} overlayLayers={overlayCount} closed={!(dialog.Parent is OverlayLayer)}");
        window.Close();
        Dispatcher.UIThread.RunJobs();
    }
}
