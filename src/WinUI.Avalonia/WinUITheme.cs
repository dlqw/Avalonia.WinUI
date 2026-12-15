using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace WinUI.Avalonia;

public class WinUITheme : Styles
{
    public WinUITheme()
    {
        Add(new FluentTheme());
        Add(new StyleInclude(new Uri("avares://WinUI.Avalonia/"))
        {
            Source = new Uri("avares://WinUI.Avalonia/Themes/WinUITheme.axaml"),
        });
    }
}
