using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Styling;
using DocumentRun = global::Avalonia.Controls.Documents.Run;

namespace WinUI.Avalonia.Gallery;

internal static partial class GallerySupplementalPages
{
    internal static Control CreateResourcesPage()
    {
        var intro = ResourceStyleParagraph(
            Run("XAML Resources are defined using the ", secondary: true),
            ResourceStyleInlineCode("ResourceDictionary"),
            Run(" element. The important parts are ", secondary: true),
            Run("the resource's key", bold: true),
            Run(" (a unique identifier) and ", secondary: true),
            Run("the value", bold: true),
            Run(" (like a color or brush).", secondary: true));

        var levels = ResourceStyleBulletGroup(
            ResourceStyleBullet(Run("App-level:", bold: true), Run(" Resources are defined globally, accessible throughout the application.", secondary: true)),
            ResourceStyleBullet(Run("Page-level:", bold: true), Run(" Resources are defined specific to a particular page.", secondary: true)),
            ResourceStyleBullet(Run("Control-level:", bold: true), Run(" Resources are defined local to a specific control, such as a Button or Grid.", secondary: true)));

        var tips = new TextBlock
        {
            Text = "Tips",
            FontSize = 14,
            FontWeight = FontWeight.SemiBold,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8),
        };
        tips.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("GalleryTextPrimaryBrush"));

        var guidelines = ResourceStyleBulletGroup(
            ResourceStyleBullet(Run("Naming:", bold: true), Run(" descriptive keys should always be used for resources to make them easier to identify.", secondary: true)),
            ResourceStyleBullet(Run("Scope:", bold: true), Run(" Resources should be defined at the narrowest scope possible to improve maintainability.", secondary: true)),
            ResourceStyleBullet(
                Run("Access:", bold: true),
                Run(" ", secondary: true),
                ResourceStyleInlineCode("{StaticResource Key}"),
                Run(" is used in XAML for most cases, and ", secondary: true),
                ResourceStyleInlineCode("Resources[\"Key\"]"),
                Run(" is used in C# for runtime access.", secondary: true)));

        var themeIntro = ResourceStyleParagraph(
            Run("WinUI 3 includes built-in theme resources for commonly used colors. See all brushes on the ", secondary: true),
            ResourceStyleLink("Color page"),
            Run(".", secondary: true));

        var themeRules = ResourceStyleBulletGroup(
            ResourceStyleBullet(Run("ThemeResource", bold: true), Run(" is used for dynamic theme-based updates.", secondary: true)),
            ResourceStyleBullet(Run("ThemeDictionaries", bold: true), Run(" are defined to provide different values for light and dark themes.", secondary: true)),
            ResourceStyleBullet(Run("A fallback value should always be provided to ensure compatibility with undefined themes.", secondary: true)));

        return GuidePage(
            "Resources",
            string.Empty,
            ResourceStyleSectionTitle("Creating and using XAML resources"),
            intro,
            levels,
            tips,
            guidelines,
            CreateResourceHierarchyExample(),
            ResourceStyleSectionTitle("Theme resources"),
            themeIntro,
            themeRules,
            CreateResourceComparisonExample(),
            CreateCustomThemeExample());
    }

    internal static Control CreateStylesPage()
    {
        var introText = new TextBlock
        {
            Text = "The definition of styles is similar to other resources: app-level, page-level, control-level.",
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12),
        };
        introText.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("GalleryTextPrimaryBrush"));

        var introPanel = new StackPanel
        {
            Children =
            {
                introText,
                ResourceStyleBulletGroup(
                    ResourceStyleBullet(Run("Styles", bold: true), Run(" are reusable collections of property settings for a specific control type.")),
                    ResourceStyleBullet(
                        Run("A ", secondary: false),
                        Run("keyed style", bold: true),
                        Run(" is used for explicit application, while an "),
                        Run("implicit style", bold: true),
                        Run(" is used for automatic application to all controls of a type.")),
                    ResourceStyleBullet(Run("Styles improve maintainability, consistency, and reduce repetition in XAML code."))),
            },
        };

        var introCard = new Border
        {
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 4, 0, 0),
            Child = introPanel,
        };
        introCard.Bind(Border.BackgroundProperty, new DynamicResourceExtension("GalleryCardBackgroundBrush"));
        introCard.Bind(Border.BorderBrushProperty, new DynamicResourceExtension("GalleryCardBorderBrush"));

        var defaultButton = new global::Avalonia.Controls.Button
        {
            Content = "Default button",
            HorizontalAlignment = HorizontalAlignment.Left,
        };

        var styledButton = new global::Avalonia.Controls.Button
        {
            Content = "Styled button",
            MinWidth = 200,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        styledButton.Bind(global::Avalonia.Controls.Button.BackgroundProperty,
            new DynamicResourceExtension("AccentFillColorDefaultBrush"));
        styledButton.Bind(global::Avalonia.Controls.Button.ForegroundProperty,
            new DynamicResourceExtension("TextOnAccentFillColorPrimaryBrush"));

        var overriddenButton = new global::Avalonia.Controls.Button
        {
            Content = "Styled button (overridden)",
            MinWidth = 200,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        overriddenButton.Bind(global::Avalonia.Controls.Button.BackgroundProperty,
            new DynamicResourceExtension("SystemFillColorCriticalBackgroundBrush"));

        var buttonExample = new GalleryControlExample
        {
            Header = "Creating and applying a style",
            Sample = new StackPanel
            {
                Spacing = 8,
                HorizontalAlignment = HorizontalAlignment.Left,
                Children =
                {
                    defaultButton,
                    styledButton,
                    overriddenButton,
                },
            },
            Source = ResourceStyleExample1Source,
        };

        var implicitPanel = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        implicitPanel.Styles.Add(new Style(selector => selector.OfType<TextBlock>())
        {
            Setters =
            {
                new Setter(TextBlock.FontSizeProperty, 16d),
                new Setter(TextBlock.FontFamilyProperty, new FontFamily("Consolas, Courier New, monospace")),
                new Setter(TextBlock.FontWeightProperty, FontWeight.Bold),
            },
        });

        var automatic = new TextBlock { Text = "This style is applied automatically!" };
        automatic.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("GalleryTextPrimaryBrush"));
        var keyless = new TextBlock { Text = "No need to set a key." };
        keyless.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("GalleryTextPrimaryBrush"));
        implicitPanel.Children.Add(automatic);
        implicitPanel.Children.Add(keyless);

        var implicitExample = new GalleryControlExample
        {
            Header = "Style without a key (implicit style)",
            Sample = implicitPanel,
            Source = ResourceStyleExample2Source,
        };

        return GuidePage(
            "Style",
            string.Empty,
            introCard,
            buttonExample,
            implicitExample);
    }

    private static Control CreateResourceHierarchyExample()
    {
        var controlLevel = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#E2241A")),
            Padding = new Thickness(12),
            CornerRadius = new CornerRadius(8),
            Margin = new Thickness(0, 8, 0, 0),
            Child = new TextBlock
            {
                Text = "Using control-level resources",
                Foreground = Brushes.White,
                FontSize = 14,
                TextWrapping = TextWrapping.Wrap,
            },
        };

        var pageLevel = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#A94DC1")),
            Padding = new Thickness(12),
            CornerRadius = new CornerRadius(8),
            Margin = new Thickness(0, 8, 0, 0),
            Child = new StackPanel
            {
                Children =
                {
                    new TextBlock
                    {
                        Text = "Using page-level resources",
                        Foreground = Brushes.White,
                        FontSize = 18,
                        TextWrapping = TextWrapping.Wrap,
                    },
                    controlLevel,
                },
            },
        };

        var applicationLevel = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#0078D4")),
            Padding = new Thickness(12),
            CornerRadius = new CornerRadius(8),
            Child = new StackPanel
            {
                Children =
                {
                    new TextBlock
                    {
                        Text = "Using application-level resources",
                        Foreground = Brushes.White,
                        FontSize = 24,
                        TextWrapping = TextWrapping.Wrap,
                    },
                    pageLevel,
                },
            },
        };

        return new GalleryControlExample
        {
            Header = "Resource hierarchy example",
            Sample = applicationLevel,
            Source = ResourceStyleExample1HierarchySource,
        };
    }

    private static Control CreateResourceComparisonExample()
    {
        var instruction = new TextBlock
        {
            Text = "Toggle the theme using the theme switch button in the top right corner.",
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12),
        };
        instruction.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("GalleryTextSecondaryBrush"));

        var staticBackground = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#EEEEEE")),
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(4),
            Margin = new Thickness(0, 0, 0, 12),
            Child = new TextBlock
            {
                Text = "StaticResource uses the value defined when the app starts and does not update when the theme changes.",
                Foreground = new SolidColorBrush(Color.Parse("#333333")),
                FontSize = 16,
                TextWrapping = TextWrapping.Wrap,
            },
        };

        var themeText = new TextBlock
        {
            Text = "ThemeResource adapts automatically to the current theme. If the app switches from light to dark, the color defined by ThemeResource changes.",
            FontSize = 16,
            TextWrapping = TextWrapping.Wrap,
        };
        themeText.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("GalleryTextPrimaryBrush"));

        var themeBackground = new Border
        {
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(4),
            Child = themeText,
        };
        themeBackground.Bind(Border.BackgroundProperty, new DynamicResourceExtension("GalleryCardBackgroundBrush"));

        return new GalleryControlExample
        {
            Header = "StaticResource versus ThemeResource",
            Sample = new StackPanel
            {
                Children =
                {
                    instruction,
                    staticBackground,
                    themeBackground,
                },
            },
            Source = ResourceStyleExample2ComparisonSource,
        };
    }

    private static Control CreateCustomThemeExample()
    {
        var instruction = new TextBlock
        {
            Text = "Toggle the theme using the theme switch button in the top right corner.",
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12),
        };
        instruction.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("GalleryTextSecondaryBrush"));

        var themeLabel = new TextBlock
        {
            Text = "Light theme",
            FontSize = 18,
            FontWeight = FontWeight.SemiBold,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12),
        };
        themeLabel.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("GalleryTextPrimaryBrush"));

        var themeIcon = new global::WinUI.Avalonia.Controls.FontIcon
        {
            Glyph = "\uE706",
            FontSize = 28,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        themeIcon.Bind(global::WinUI.Avalonia.Controls.FontIcon.ForegroundProperty,
            new DynamicResourceExtension("GalleryAccentTextBrush"));

        var accentDisc = new Border
        {
            Width = 64,
            Height = 64,
            CornerRadius = new CornerRadius(32),
            Child = themeIcon,
        };
        accentDisc.Bind(Border.BackgroundProperty, new DynamicResourceExtension("AccentFillColorDefaultBrush"));

        var bars = new StackPanel
        {
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                CreateThemeBar(200, "GalleryTextPrimaryBrush", 0.85),
                CreateThemeBar(150, "GalleryTextSecondaryBrush", 0.7),
                CreateThemeBar(100, "GalleryTextTertiaryBrush", 0.6),
            },
        };

        var illustration = new Grid
        {
            Height = 140,
            Margin = new Thickness(0, 0, 0, 0),
        };

        var illustrationBackground = new Border { CornerRadius = new CornerRadius(8) };
        illustrationBackground.Bind(Border.BackgroundProperty, new DynamicResourceExtension("GalleryExampleBackgroundBrush"));
        illustration.Children.Add(illustrationBackground);
        illustration.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 20,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                accentDisc,
                bars,
            },
        });

        var themePanel = new StackPanel
        {
            Children =
            {
                themeLabel,
                illustration,
            },
        };

        var themedContainer = new Border
        {
            MaxWidth = 700,
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(8),
            Child = themePanel,
        };
        themedContainer.Bind(Border.BackgroundProperty, new DynamicResourceExtension("GalleryCardBackgroundBrush"));

        void UpdateTheme()
        {
            var isDark = themedContainer.ActualThemeVariant == ThemeVariant.Dark;
            themeLabel.Text = isDark ? "Dark theme" : "Light theme";
            themeIcon.Glyph = isDark ? "\uE708" : "\uE706";
        }

        void OnThemeChanged(object? sender, EventArgs e) => UpdateTheme();

        TopLevel? subscribedTopLevel = null;
        themedContainer.AttachedToVisualTree += (_, _) =>
        {
            subscribedTopLevel = TopLevel.GetTopLevel(themedContainer);
            if (subscribedTopLevel is not null)
            {
                subscribedTopLevel.ActualThemeVariantChanged -= OnThemeChanged;
                subscribedTopLevel.ActualThemeVariantChanged += OnThemeChanged;
                UpdateTheme();
            }
        };
        themedContainer.DetachedFromVisualTree += (_, _) =>
        {
            if (subscribedTopLevel is not null)
                subscribedTopLevel.ActualThemeVariantChanged -= OnThemeChanged;
            subscribedTopLevel = null;
        };

        return new GalleryControlExample
        {
            Header = "Define a new theme resource",
            Sample = new StackPanel
            {
                Children =
                {
                    instruction,
                    themedContainer,
                },
            },
            Source = ResourceStyleExample3Source,
        };
    }

    private static Border CreateThemeBar(double width, string brushKey, double opacity)
    {
        var bar = new Border
        {
            Width = width,
            Height = 12,
            CornerRadius = new CornerRadius(6),
            Opacity = opacity,
        };
        bar.Bind(Border.BackgroundProperty, new DynamicResourceExtension(brushKey));
        return bar;
    }

    private static TextBlock ResourceStyleSectionTitle(string title)
    {
        var block = SectionTitle(title);
        block.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("GalleryTextPrimaryBrush"));
        return block;
    }

    private static TextBlock ResourceStyleParagraph(params Inline[] inlines)
    {
        var block = RichText(inlines);
        block.Margin = new Thickness(0, 0, 0, 16);
        return block;
    }

    private static TextBlock ResourceStyleBullet(params Inline[] inlines)
    {
        var all = new List<Inline> { Run("\u2022  ", secondary: true) };
        all.AddRange(inlines);
        var block = RichText(all.ToArray());
        block.Margin = new Thickness(24, 0, 0, 0);
        return block;
    }

    private static StackPanel ResourceStyleBulletGroup(params Control[] bullets)
    {
        var panel = new StackPanel
        {
            Spacing = 6,
            Margin = new Thickness(0, 8, 0, 16),
        };
        foreach (var bullet in bullets)
            panel.Children.Add(bullet);
        return panel;
    }

    private static DocumentRun ResourceStyleInlineCode(string text)
    {
        var run = new DocumentRun(text)
        {
            FontFamily = new FontFamily("Cascadia Mono, Consolas, monospace"),
            FontSize = 13,
        };
        run.Bind(DocumentRun.ForegroundProperty, new DynamicResourceExtension("GalleryTextPrimaryBrush"));
        return run;
    }

    private static DocumentRun ResourceStyleLink(string text)
    {
        var run = new DocumentRun(text)
        {
            TextDecorations = TextDecorations.Underline,
        };
        run.Bind(DocumentRun.ForegroundProperty, new DynamicResourceExtension("GalleryAccentBrush"));
        return run;
    }

    private const string ResourceStyleExample1HierarchySource = """
        <!-- App.xaml -->
        <Application>
            <Application.Resources>
                <!-- Define an application-wide color resource -->
                <Color x:Key="PrimaryColor">#0078D4</Color>
            </Application.Resources>
        </Application>

        <!-- YourPage.xaml -->
        <Page>
            <Page.Resources>
                <!-- Define page-level solid color brushes -->
                <SolidColorBrush x:Key="HighlightBrush" Color="#A94DC1" />
                <SolidColorBrush x:Key="FontColor" Color="White" />
            </Page.Resources>

            <!-- StackPanel using the application-level resource 'PrimaryColor' -->
            <StackPanel Background="{StaticResource PrimaryColor}" Padding="8">
                <TextBlock Text="Using application-level resources" Foreground="White" FontSize="24" />

                <!-- StackPanel using the page-level resource 'HighlightBrush' -->
                <StackPanel Background="{StaticResource HighlightBrush}" Padding="8" Margin="8">
                    <TextBlock Text="Using page-level resources" Foreground="{StaticResource FontColor}" FontSize="18" />

                    <!-- StackPanel with control-level resources defined within its own Resources -->
                    <StackPanel Padding="8" Margin="8">
                        <StackPanel.Resources>
                            <!-- Define control-level resources -->
                            <Color x:Key="BackgroundColor">#E2241A</Color>
                            <x:String x:Key="Description">Using control-level resources</x:String>
                        </StackPanel.Resources>
                        <Grid Background="{StaticResource BackgroundColor}" Padding="8">
                            <TextBlock Text="{StaticResource Description}" Foreground="White"/>
                        </Grid>
                    </StackPanel>
                </StackPanel>
            </StackPanel>
        </Page>

        // Retrieve application-level resource
        var primaryColor = (Windows.UI.Color)Application.Current.Resources["PrimaryColor"];

        // Retrieve page-level resource
        var highlightBrush = (SolidColorBrush)this.Resources["HighlightBrush"];

        // Retrieve control-level resources
        var headerFontSize = (double)newGrid.Resources["HeaderFontSize"];
        var welcomeMessage = (string)newGrid.Resources["Description"];
        """;

    private const string ResourceStyleExample2ComparisonSource = """
        <StackPanel>
            <Grid Background="{StaticResource SolidBackgroundFillColorBaseBrush}">
                <TextBlock
                    Text="StaticResource uses the value defined when the app starts and does not update when the theme changes."
                    Foreground="{StaticResource TextFillColorPrimaryBrush}"
                    FontSize="16"
                    TextWrapping="Wrap"/>
            </Grid>

            <Grid Background="{ThemeResource SolidBackgroundFillColorBaseBrush}">
                <TextBlock
                    Text="ThemeResource adapts automatically to the current theme. If the app switches from Light to Dark, the color defined by ThemeResource changes."
                    Foreground="{ThemeResource TextFillColorPrimaryBrush}"
                    FontSize="16"
                    TextWrapping="Wrap"/>
            </Grid>
        </StackPanel>

        // In Vue, theme resources are handled via CSS variables
        // that automatically update when the theme changes

        // Static approach (doesn't update)
        const staticColor = '#EEEEEE'; // Fixed at initialization

        // Theme-aware approach (updates automatically)
        const themeColor = 'var(--card-bg-default)'; // Updates with theme
        """;

    private const string ResourceStyleExample3Source = """
        <Grid>
            <Grid.Resources>
                <ResourceDictionary>
                    <ResourceDictionary.ThemeDictionaries>
                        <ResourceDictionary x:Key="Default">
                            <SolidColorBrush x:Key="BackgroundBrush" Color="#EEE" />
                            <SolidColorBrush x:Key="TextBrush" Color="#333" />
                            <x:String x:Key="ThemeString">Light theme</x:String>
                            <ImageSource x:Key="ImageSource">ms-appx:///Assets/SampleMedia/Light_Image.png</ImageSource>
                        </ResourceDictionary>
                        <ResourceDictionary x:Key="Dark">
                            <SolidColorBrush x:Key="BackgroundBrush" Color="#333" />
                            <SolidColorBrush x:Key="TextBrush" Color="#EEE" />
                            <x:String x:Key="ThemeString">Dark theme</x:String>
                            <ImageSource x:Key="ImageSource">ms-appx:///Assets/SampleMedia/Dark_Image.png</ImageSource>
                        </ResourceDictionary>
                    </ResourceDictionary.ThemeDictionaries>
                </ResourceDictionary>
            </Grid.Resources>
            <StackPanel
                MaxWidth="700"
                Padding="8"
                HorizontalAlignment="Center"
                VerticalAlignment="Center"
                Background="{ThemeResource BackgroundBrush}">
                <TextBlock
                    Foreground="{ThemeResource TextBrush}"
                    Style="{StaticResource SubtitleTextBlockStyle}"
                    Text="{ThemeResource ThemeString}" />
                <Image Source="{ThemeResource ImageSource}" />
            </StackPanel>
        </Grid>

        // Define theme-specific resources in Vue
        const themeResources = computed(() => {
          return isDarkTheme.value ? {
            backgroundColor: '#333',
            textColor: '#EEE',
            themeLabel: 'Dark theme',
            imageUrl: '/assets/dark_image.png'
          } : {
            backgroundColor: '#EEE',
            textColor: '#333',
            themeLabel: 'Light theme',
            imageUrl: '/assets/light_image.png'
          };
        });

        // Use in template
        <div :style="{
          background: themeResources.backgroundColor,
          color: themeResources.textColor
        }">
          {{ themeResources.themeLabel }}
        </div>
        """;

    private const string ResourceStyleExample1Source = """
        <StackPanel Spacing="8">
            <StackPanel.Resources>
                <Style x:Key="CustomButtonStyle" TargetType="Button" BasedOn="{StaticResource ButtonRevealStyle}">
                    <Setter Property="Background" Value="{ThemeResource AccentAcrylicBackgroundFillColorDefaultBrush}" />
                    <Setter Property="MinWidth" Value="200" />
                </Style>
            </StackPanel.Resources>
            <Button Content="Default button" />
            <Button Content="Styled button" Style="{StaticResource CustomButtonStyle}" />
            <Button Content="Styled button (overridden)" Style="{StaticResource CustomButtonStyle}"
                    Background="{ThemeResource SystemFillColorCriticalBackgroundBrush}" />
        </StackPanel>
        """;

    private const string ResourceStyleExample2Source = """
        <StackPanel>
            <StackPanel.Resources>
                <Style TargetType="TextBlock">
                    <Setter Property="FontSize" Value="16" />
                    <Setter Property="FontFamily" Value="Consolas" />
                    <Setter Property="FontWeight" Value="Bold" />
                </Style>
            </StackPanel.Resources>

            <TextBlock Text="This style is applied automatically!" />
            <TextBlock Text="No need to set a key." />
        </StackPanel>

        <template>
          <div class="implicit-style-demo">
            <p class="styled-text">This style is applied automatically!</p>
            <p class="styled-text">No need to set a key.</p>
          </div>
        </template>

        <style scoped>
        .styled-text {
          font-size: 16px;
          font-family: 'Consolas', monospace;
          font-weight: bold;
        }
        </style>
        """;
}
