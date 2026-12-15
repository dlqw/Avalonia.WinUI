using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public class NumberBoxTests
{
    private static Window Open(W.NumberBox control)
    {
        var window = new Window { Width = 520, Height = 380, Content = control };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        return window;
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void InitialTextWaitsForOtherPropertiesAndExplicitValuesWin(bool first)
    {
        var box = first ? new W.NumberBox { Text = "1+2^2", AcceptsExpression = true }
            : new W.NumberBox { AcceptsExpression = true, Text = "1+2^2" };
        Assert.True(double.IsNaN(box.Value));
        var window = Open(box);
        try
        {
            Assert.Equal(5, box.Value);
            Assert.Equal("5", box.Text);
            var item = first ? new W.NumberBox { Text = "28", Value = 13 } : new W.NumberBox { Value = 13, Text = "28" };
            window.Content = item;
            window.UpdateLayout();
            Assert.Equal(13, item.Value);
            Assert.Equal("13", item.Text);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ProgrammaticTextCommitsImmediatelyAndNotificationsExposeTheInputBeforeFormatting()
    {
        var box = new W.NumberBox { Value = 32, AcceptsExpression = true };
        var window = Open(box);
        try
        {
            var events = new List<(double, double, string?)>();
            box.ValueChanged += (_, e) => events.Add((e.OldValue, e.NewValue, box.Text));
            box.Text = "69";
            Assert.Equal(69, box.Value);
            box.Text = "bad";
            Assert.Equal("69", box.Text);
            box.Text = "37+4";
            Assert.Equal((69d, 41d, "37+4"), events[1]);
            Assert.Equal("41", box.Text);
            box.Maximum = 24;
            box.Maximum = 80;
            Assert.Equal(24, box.Value);
            Assert.Equal("24", box.Text);
            box.Text = "";
            Assert.True(double.IsNaN(box.Value));
            Assert.Equal(4, events.Count);
            box.ValidationMode = W.NumberBoxValidationMode.Disabled;
            box.Value = 87;
            box.Text = "pending";
            Assert.Equal("pending", box.Text);
            Assert.Equal(87, box.Value);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void EditorReceivesLiveInputOptionsAndDefersTheKeyboardOnlyForProgrammaticFocus()
    {
        var box = new W.NumberBox { Value = 32, PreventKeyboardDisplayOnProgrammaticFocus = true };
        var window = Open(box);
        try
        {
            var editor = box.GetVisualDescendants().OfType<W.TextBox>().Single();
            TextInputMethodClient? Request()
            {
                var e = new TextInputMethodClientRequestedEventArgs { RoutedEvent = InputElement.TextInputMethodClientRequestedEvent };
                editor.RaiseEvent(e);
                return e.Client;
            }
            Assert.Equal(TextInputContentType.Number, TextInputOptions.GetContentType(editor));
            Assert.Same(box.SelectionFlyout, editor.SelectionFlyout);
            Assert.IsType<W.TextCommandBarFlyout>(editor.SelectionFlyout);
            editor.Focus();
            Assert.Null(Request());
            Assert.Equal("32", editor.SelectedText);
            box.PreventKeyboardDisplayOnProgrammaticFocus = false;
            Assert.NotNull(Request());
            box.InputScope = TextInputContentType.Digits;
            box.TextReadingOrder = W.TextReadingOrder.DetectFromContent;
            box.SelectionFlyout = new W.Flyout();
            box.SelectionHighlightColor = Brushes.DarkOrange;
            box.TextAlignment = TextAlignment.Right;
            Assert.Equal(TextInputContentType.Digits, TextInputOptions.GetContentType(editor));
            Assert.Equal(W.TextReadingOrder.DetectFromContent, editor.TextReadingOrder);
            Assert.Same(box.SelectionFlyout, editor.SelectionFlyout);
            Assert.Equal(TextAlignment.Right, editor.TextAlignment);
            Assert.Same(Brushes.DarkOrange, editor.GetVisualDescendants().OfType<TextPresenter>().Single().SelectionBrush);
        }
        finally { window.Close(); }
    }

    [AvaloniaTheory]
    [InlineData("1/0", double.NaN)]
    [InlineData("-2^2", 4d)]
    [InlineData("2^3^2", 64d)]
    [InlineData("2^(3^2)", 512d)]
    [InlineData("4*-2", -8d)]
    [InlineData("(1+2)*3", 9d)]
    [InlineData("5 +", 7d)]
    [InlineData("1e3", 7d)]
    public void ExpressionsFollowWinUINumericTokensAndPrecedence(string expression, double expected)
    {
        var box = new W.NumberBox { Value = 7, AcceptsExpression = true };
        var window = Open(box);
        try
        {
            box.Text = expression;
            Assert.Equal(expected, box.Value);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void DisplayPrecisionDoesNotRoundTheUnderlyingValue()
    {
        var box = new W.NumberBox { Value = 7, AcceptsExpression = true };
        var window = Open(box);
        try
        {
            box.Text = "1/3";
            Assert.Equal(1d / 3, box.Value);
            Assert.Equal((.3333333333).ToString(), box.Text);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void SpinnerAutomationObeysRangeAndDisabledState()
    {
        var box = new W.NumberBox { Value = 17, Minimum = 5, Maximum = 75, Header = "Width", AcceptsExpression = true };
        var window = Open(box);
        try
        {
            var peer = ControlAutomationPeer.CreatePeerForElement(box)!;
            Assert.Equal(AutomationControlType.Spinner, peer.GetAutomationControlType());
            Assert.Equal("Width", peer.GetName());
            var range = Assert.IsAssignableFrom<IRangeValueProvider>(peer);
            var input = Assert.IsAssignableFrom<IValueProvider>(peer);
            Assert.Equal(5, range.Minimum);
            Assert.Equal(75, range.Maximum);
            input.SetValue("2^4");
            Assert.Equal(16, range.Value);
            range.SetValue(80);
            Assert.Equal("75", input.Value);
            box.IsEnabled = false;
            Assert.True(input.IsReadOnly);
            range.SetValue(15);
            Assert.Equal(75, box.Value);
        }
        finally { window.Close(); }
    }
}
