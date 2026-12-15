using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace WinUI.Avalonia.Gallery;

public sealed record GalleryExampleSpec(
    string Header,
    Control Sample,
    Control? Output = null,
    Control? Options = null,
    string Source = "",
    bool OptionsBelow = false,
    double OptionsWidth = 320,
    bool OutputBelow = false,
    bool OutputBelowSpanAll = false,
    bool StretchSample = false);

public sealed class GalleryReferencePage : UserControl
{
    public event EventHandler<string>? NavigationRequested;

    public void NavigateTo(string id) => NavigationRequested?.Invoke(this, id);

    public GalleryReferencePage(GalleryItemInfo item, IReadOnlyList<GalleryExampleSpec> examples)
    {
        var content = new StackPanel
        {
            Margin = new Thickness(36, 24, 36, 36),
        };
        content.Children.Add(new GalleryPageHeader
        {
            Title = item.Id switch
            {
                "systembackdrops" => "System backdrops",
                "createmultiplewindows" => "Multiple windows",
                "titlebar" => "TitleBar",
                _ => item.Title,
            },
            Description = GalleryPageDescriptions.Get(item),
            DescriptionMargin = item.Id switch
            {
                "pipspager" or "animatedicon" => new Thickness(0, 0, 72, 16),
                _ => default,
            },
        });
        foreach (var example in examples)
        {
            content.Children.Add(new GalleryControlExample
            {
                Header = example.Header,
                Sample = example.Sample,
                Output = example.Output,
                Options = example.Options,
                OptionsBelow = example.OptionsBelow,
                OptionsWidth = example.OptionsWidth,
                OutputBelow = example.OutputBelow,
                OutputBelowSpanAll = example.OutputBelowSpanAll,
                StretchSample = example.StretchSample,
                Source = example.Source,
            });
        }

        Content = new ScrollViewer
        {
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            AllowAutoHide = true,
            Background = new global::Avalonia.Media.Immutable.ImmutableSolidColorBrush(global::Avalonia.Media.Colors.Transparent),
            Content = content,
        };
        ((ScrollViewer)Content).Bind(
            ScrollViewer.BackgroundProperty,
            new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("GalleryContentBackgroundBrush"));
    }
}

public static class GalleryReferencePageFactory
{
    public static bool TryCreate(GalleryItemInfo item, out Control page)
    {
        var examples = GalleryReferenceSamples.Create(item.Id);
        if (examples is null)
        {
            page = null!;
            return false;
        }
        page = new GalleryReferencePage(item, examples);
        return true;
    }
}
