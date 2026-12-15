using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Styling;

namespace WinUI.Avalonia.Gallery;

public partial class GalleryPageHeader : UserControl
{
    public static readonly StyledProperty<string> TitleProperty =
        AvaloniaProperty.Register<GalleryPageHeader, string>(nameof(Title), string.Empty);

    public static readonly StyledProperty<string> DescriptionProperty =
        AvaloniaProperty.Register<GalleryPageHeader, string>(nameof(Description), string.Empty);

    public static readonly StyledProperty<bool> IsFavoriteProperty =
        AvaloniaProperty.Register<GalleryPageHeader, bool>(nameof(IsFavorite));

    public static readonly StyledProperty<Thickness> DescriptionMarginProperty =
        AvaloniaProperty.Register<GalleryPageHeader, Thickness>(nameof(DescriptionMargin));

    public static readonly StyledProperty<double> TitleFontSizeProperty =
        AvaloniaProperty.Register<GalleryPageHeader, double>(nameof(TitleFontSize), 28d);

    public static readonly StyledProperty<double> TitleLineHeightProperty =
        AvaloniaProperty.Register<GalleryPageHeader, double>(nameof(TitleLineHeight), 36d);

    private bool _compactHeader;

    public GalleryPageHeader()
    {
        InitializeComponent();
        ActualThemeVariantChanged += (_, _) => UpdateThemeGlyph();
        SizeChanged += (_, _) => UpdateHeaderLayout();
    }

    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public bool IsFavorite
    {
        get => GetValue(IsFavoriteProperty);
        set => SetValue(IsFavoriteProperty, value);
    }

    public Thickness DescriptionMargin
    {
        get => GetValue(DescriptionMarginProperty);
        set => SetValue(DescriptionMarginProperty, value);
    }

    public double TitleFontSize
    {
        get => GetValue(TitleFontSizeProperty);
        set => SetValue(TitleFontSizeProperty, value);
    }

    public double TitleLineHeight
    {
        get => GetValue(TitleLineHeightProperty);
        set => SetValue(TitleLineHeightProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsFavoriteProperty)
            FavoriteIcon.Glyph = IsFavorite ? "\uE735" : "\uE734";
        else if (change.Property == DescriptionProperty)
            DescriptionText.IsVisible = !string.IsNullOrEmpty(Description);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (TopLevel.GetTopLevel(this) is GalleryWindow window)
        {
            IsFavorite = window.Preferences.Favorites.Contains(window.CurrentPage);
            ToolTip.SetTip(FavoriteButton, IsFavorite ? "Remove favorite" : "Add favorite");
        }
        UpdateThemeGlyph();
        UpdateHeaderLayout();
        DescriptionText.IsVisible = !string.IsNullOrEmpty(Description);
    }

    private void UpdateHeaderLayout()
    {
        var compact = Bounds.Width is > 0 and < 520;
        if (compact == _compactHeader)
            return;
        _compactHeader = compact;
        if (compact)
        {
            CommandRow.RowDefinitions = new RowDefinitions("Auto,Auto");
            Grid.SetRow(HeaderActions, 1);
            Grid.SetColumn(HeaderActions, 0);
            Grid.SetColumnSpan(HeaderActions, 4);
            HeaderActions.HorizontalAlignment = HorizontalAlignment.Right;
            HeaderActions.Margin = new Thickness(0, 8, 0, 0);
        }
        else
        {
            CommandRow.RowDefinitions = new RowDefinitions("Auto");
            Grid.SetRow(HeaderActions, 0);
            Grid.SetColumn(HeaderActions, 3);
            Grid.SetColumnSpan(HeaderActions, 1);
            HeaderActions.HorizontalAlignment = HorizontalAlignment.Stretch;
            HeaderActions.Margin = new Thickness(0);
        }
    }

    private void UpdateThemeGlyph()
    {
        if (ThemeIcon is not null)
            ThemeIcon.Glyph = ActualThemeVariant == ThemeVariant.Light ? "\uE706" : "\uE708";
    }

    private void OnThemeClick(object? sender, RoutedEventArgs e)
    {
        if (Application.Current is not { } app)
            return;
        app.RequestedThemeVariant = app.ActualThemeVariant == ThemeVariant.Dark
            ? ThemeVariant.Light
            : ThemeVariant.Dark;
        if (TopLevel.GetTopLevel(this) is GalleryWindow window)
        {
            window.Preferences.Theme = app.RequestedThemeVariant == ThemeVariant.Dark ? "Dark" : "Light";
            window.Preferences.Save();
        }
        UpdateThemeGlyph();
    }

    private async void OnCopyLinkClick(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not GalleryWindow { Clipboard: { } clipboard } window)
            return;
        try
        {
            await clipboard.SetTextAsync($"winui-avalonia://gallery/{window.CurrentPage}");
        }
        catch (Exception error) when (error is InvalidOperationException or System.Runtime.InteropServices.ExternalException)
        {
            if (sender is Button button) ToolTip.SetTip(button, "Clipboard unavailable. Try again.");
        }
    }

    private void OnFavoriteClick(object? sender, RoutedEventArgs e)
    {
        IsFavorite = !IsFavorite;
        ToolTip.SetTip(FavoriteButton, IsFavorite ? "Remove favorite" : "Add favorite");
        if (TopLevel.GetTopLevel(this) is GalleryWindow window)
        {
            var preferences = window.Preferences;
            if (IsFavorite) preferences.Favorites.Add(window.CurrentPage);
            else preferences.Favorites.Remove(window.CurrentPage);
            preferences.Save();
        }
    }

    private void OnDocumentationClick(object? sender, RoutedEventArgs e) =>
        Open("https://learn.microsoft.com/windows/apps/winui/");

    private void OnSourceClick(object? sender, RoutedEventArgs e) =>
        Open("https://github.com/microsoft/WinUI-Gallery");

    private void OnFeedbackClick(object? sender, RoutedEventArgs e) =>
        Open("https://github.com/microsoft/WinUI-Gallery/issues");

    private static void Open(string uri)
    {
        try
        {
            Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
        }
        catch
        {
            // Opening external links is best effort.
        }
    }
}
