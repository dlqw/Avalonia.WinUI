using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace Avalonia.WinUI;

public class WinUITheme : Styles
{
    public WinUITheme()
    {
        Add(new FluentTheme());
        Add(new StyleInclude(new Uri("avares://Avalonia.WinUI/"))
        {
            Source = new Uri("avares://Avalonia.WinUI/Themes/WinUITheme.axaml"),
        });
    }
}
