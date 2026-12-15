using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using WinUI.Avalonia.Gallery;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(WinUI.Avalonia.Tests.TestApp))]
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace WinUI.Avalonia.Tests;

public static class TestApp
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
        .UseSkia();
}

public sealed class ControlsTests
{
    [AvaloniaFact]
    public void LastAssignedBoundWins()
    {
        var box = new NumberBox { Minimum = 0, Maximum = 8, Value = 5 };
        box.Minimum = 9;
        Assert.Equal(9, box.Maximum);
        Assert.Equal(9, box.Value);
        box.Maximum = -2;
        Assert.Equal(-2, box.Minimum);
        Assert.Equal(-2, box.Value);
    }

    [AvaloniaFact]
    public void NumberBoxHandlesPendingEditsAndEscape()
    {
        var box = new NumberBox { AcceptsExpression = true, Value = 4, Maximum = 15, Minimum = 2, IsWrapEnabled = true };
        var window = new Window { Content = box };
        window.Show();
        try
        {
            var editor = box.GetVisualDescendants().OfType<Controls.TextBox>().Single();
            editor.Focus();
            editor.Text = "2*(3+4)";
            window.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.None);
            Assert.Equal(15, box.Value);
            window.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.None);
            Assert.Equal(2, box.Value);
            editor.Text = "1/0";
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Assert.Equal("2", editor.Text);
            editor.Text = "";
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Assert.True(double.IsNaN(box.Value));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void NegativeFormattingPreservesSign()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        var formatter = new DecimalFormatter { IntegerDigits = 3 };
        Assert.Equal("-007.50", formatter.Format(-7.5));
    }

    [AvaloniaFact]
    public void SuggestionsHonorMemberPath()
    {
        var box = new AutoSuggestBox
        {
            TextMemberPath = "Name", ItemsSource = new[] { new Place("Osaka") }, Text = "osa"
        };
        Assert.True(box.HasSuggestions);
        box.Text = "other";
        Assert.False(box.HasSuggestions);
    }

    public sealed class Place(string name)
    {
        public string Name { get; } = name;
    }

    [AvaloniaFact]
    public void RatingRespectsClearAndReadOnly()
    {
        var rating = new RatingControl { IsClearEnabled = false, Value = 1 };
        var window = new Window { Content = rating };
        window.Show();
        try
        {
            rating.Focus();
            window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.None);
            Assert.Equal(1, rating.Value);
            window.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.None);
            Assert.Equal(2, rating.Value);
            rating.IsReadOnly = true;
            window.KeyPressQwerty(PhysicalKey.End, RawInputModifiers.None);
            Assert.Equal(2, rating.Value);
        }
        finally { window.Close(); }
    }
}
