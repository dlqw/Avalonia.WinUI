using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using WinUI.Avalonia.Controls;
using WinAutoSuggestBox = WinUI.Avalonia.Controls.AutoSuggestBox;
using WinNumberBox = WinUI.Avalonia.Controls.NumberBox;
using WinPasswordBox = WinUI.Avalonia.Controls.PasswordBox;
using WinRadioButtons = WinUI.Avalonia.Controls.RadioButtons;
using WinRichEditBox = WinUI.Avalonia.Controls.RichEditBox;
using WinRichTextBlock = WinUI.Avalonia.Controls.RichTextBlock;
using WinRichTextBlockOverflow = WinUI.Avalonia.Controls.RichTextBlockOverflow;
using WinTextBlock = WinUI.Avalonia.Controls.TextBlock;
using WinTextBox = WinUI.Avalonia.Controls.TextBox;

namespace WinUI.Avalonia.Gallery;

internal static partial class GalleryReferenceSamples
{
    private static IReadOnlyList<GalleryExampleSpec>? Text(string id) => id switch
    {
        "autosuggestbox" => AutoSuggestBoxPage(),
        "numberbox" => NumberBoxPage(),
        "passwordbox" => PasswordBoxPage(),
        "richeditbox" => RichEditBoxPage(),
        "richtextblock" => RichTextBlockPage(),
        "textblock" => TextBlockPage(),
        "textbox" => TextBoxPage(),
        _ => null,
    };

    private static IReadOnlyList<GalleryExampleSpec> TextBoxPage()
    {
        var simple = new WinTextBox { Width = 312 };
        var header = new WinTextBox
        {
            Width = 312, Header = "Project name", PlaceholderText = "Enter a project name",
            Description = "The name appears in the title bar."
        };
        var readOnly = new WinTextBox
        {
            Width = 480,
            Height = 48,
            FontSize = 24,
            FontStyle = FontStyle.Italic,
            Foreground = new SolidColorBrush(Color.Parse("#4CC2FF")),
            Text = "This is read only.",
            IsReadOnly = true,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        var multiline = new WinTextBox
        {
            Width = 480,
            Height = 110,
            TextWrapping = TextWrapping.Wrap,
            AcceptsReturn = true,
            ProofreadingLanguage = "en-US",
            IsSpellCheckEnabled = true,
            Text = "This field supports multiple lines.\nRight-click the word speling to see suggestions.",
            SelectionHighlightColor = new SolidColorBrush(Color.Parse("#0078D4")),
            HorizontalAlignment = HorizontalAlignment.Left,
        };

        return new[]
        {
            new GalleryExampleSpec("A simple TextBox", simple, Source: "<TextBox Width=\"312\" />"),
            new GalleryExampleSpec("A TextBox with a header and placeholder text", header, Source: "<TextBox Width=\"312\" Header=\"Project name\" PlaceholderText=\"Enter a project name\" Description=\"The name appears in the title bar.\" />"),
            new GalleryExampleSpec("A read-only TextBox with various properties set", readOnly, Source: "<TextBox IsReadOnly=\"True\" FontSize=\"24\" FontStyle=\"Italic\" />"),
            new GalleryExampleSpec("A multi-line TextBox with spell checking and custom selection highlight color", multiline, Source: "<winui:TextBox AcceptsReturn=\"True\" TextWrapping=\"Wrap\" ProofreadingLanguage=\"en-US\" IsSpellCheckEnabled=\"True\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> PasswordBoxPage()
    {
        var simple = new WinPasswordBox { Width = 312, PlaceholderText = "Type a sample password" };
        var custom = new WinPasswordBox
        {
            Width = 312, Header = "Access code", MaxLength = 8,
            PlaceholderText = "Enter up to 8 characters", PasswordChar = '*',
            PasswordRevealMode = PasswordRevealMode.Hidden
        };
        var preview = new WinPasswordBox
        {
            Width = 312, Header = "Sample password", Password = "Avalonia",
            Description = "Visible shows the sample immediately."
        };
        var mode = new Controls.ComboBox
        {
            Header = "PasswordRevealMode", Width = 196, HorizontalAlignment = HorizontalAlignment.Left,
            ItemsSource = Enum.GetValues<PasswordRevealMode>(), SelectedIndex = 0
        };
        mode.SelectionChanged += (_, _) =>
        {
            if (mode.SelectedItem is PasswordRevealMode value) preview.PasswordRevealMode = value;
        };
        return new[]
        {
            new GalleryExampleSpec("Type a password, then hold the reveal button or Alt + F8.", simple,
                Source: "<winui:PasswordBox Width=\"312\" PlaceholderText=\"Type a sample password\" />"),
            new GalleryExampleSpec("Use a custom mask and hide the reveal button.", custom,
                Source: "<winui:PasswordBox Header=\"Access code\" MaxLength=\"8\" PasswordChar=\"*\" PasswordRevealMode=\"Hidden\" />"),
            new GalleryExampleSpec("Change how a prefilled password is displayed.", preview, Options: mode,
                Source: "<winui:ComboBox x:Name=\"Mode\" ItemsSource=\"{Binding RevealModes}\" SelectedIndex=\"0\" />\n<winui:PasswordBox Header=\"Sample password\" Password=\"Avalonia\" PasswordRevealMode=\"{Binding SelectedItem, ElementName=Mode}\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> NumberBoxPage()
    {
        var expression = new WinNumberBox
        {
            Name = "ExpressionBox", Width = 232,
            Header = "Enter an expression",
            PlaceholderText = "Try 1 + 2^2",
            AcceptsExpression = true,
            Value = 5,
        };
        var result = OutputText("Current value  5");
        expression.ValueChanged += (_, e) =>
        {
            static string Show(double value) => double.IsNaN(value) ? "Empty" : value.ToString("G");
            result.Text = $"Previous value  {Show(e.OldValue)}\nCurrent value  {Show(e.NewValue)}";
        };
        var integer = new WinNumberBox
        {
            Width = 180,
            Name = "IntegerBox",
            Header = "Enter an integer",
            Value = 10,
            Minimum = 0,
            Maximum = 100,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
        };
        var placement = new WinRadioButtons { Header = "SpinButton placement", SelectedIndex = 0 };
        placement.Items.Add("Inline");
        placement.Items.Add("Compact");
        placement.SelectionChanged += (_, _) => integer.SpinButtonPlacementMode = placement.SelectedIndex == 1
            ? NumberBoxSpinButtonPlacementMode.Compact
            : NumberBoxSpinButtonPlacementMode.Inline;
        var money = new WinNumberBox
        {
            Width = 180,
            Name = "MoneyBox",
            Header = "Enter an amount",
            TextAlignment = TextAlignment.Right,
            PlaceholderText = "0.00",
            Value = 0,
            SmallChange = 0.25,
            LargeChange = 1,
            NumberFormatter = new CurrencyFormatter(),
        };
        return new[]
        {
            new GalleryExampleSpec("Enter an expression and press Enter to calculate the result.", expression, Output: result, Source: "<winui:NumberBox Header=\"Enter an expression\" Value=\"5\" AcceptsExpression=\"True\" />"),
            new GalleryExampleSpec("A NumberBox with a spin button", integer, Options: new StackPanel { Children = { placement } }, Source: "<winui:NumberBox Header=\"Enter an integer\" Value=\"10\" SpinButtonPlacementMode=\"Inline\" />"),
            new GalleryExampleSpec("A formatted NumberBox that rounds to the nearest 0.25", money, Source: "<winui:NumberBox Header=\"Enter an amount\" TextAlignment=\"Right\" PlaceholderText=\"0.00\" />"),
        };
    }

    private sealed class CurrencyFormatter : INumberFormatter
    {
        private readonly IncrementNumberRounder _rounder = new() { Increment = 0.25 };
        public string Format(double value) => _rounder.RoundDouble(value).ToString("C2");
        public bool ParseDouble(string text, out double value) => double.TryParse(text,
            System.Globalization.NumberStyles.Currency, System.Globalization.CultureInfo.CurrentCulture, out value);
    }

    private static IReadOnlyList<GalleryExampleSpec> AutoSuggestBoxPage()
    {
        var basic = new WinAutoSuggestBox { Width = 300, PlaceholderText = string.Empty };
        var suggestions = new WinAutoSuggestBox
        {
            Width = 300,
            PlaceholderText = "Type a control name",
            QueryIcon = new SymbolIconSource { Symbol = Symbol.Find, FontSize = 16 },
            ItemsSource = new[] { "Button", "CheckBox", "ComboBox", "ContentDialog", "GridView", "ListView", "NavigationView", "TextBox" },
            FilterMode = AutoCompleteFilterMode.StartsWith,
            MinimumPrefixLength = 1,
        };
        var output = OutputText("No query submitted");
        suggestions.QuerySubmitted += (_, e) => output.Text = e.ChosenSuggestion is string chosen
            ? $"Selected {chosen}"
            : string.IsNullOrWhiteSpace(e.QueryText) ? "No query submitted" : $"Search for {e.QueryText}";
        var update = new CheckBox { Content = "Update text on selection", IsChecked = true };
        update.IsCheckedChanged += (_, _) => suggestions.UpdateTextOnSelect = update.IsChecked == true;
        return new[]
        {
            new GalleryExampleSpec("A basic AutoSuggestBox", basic, Source: "<AutoSuggestBox Width=\"300\" />"),
            new GalleryExampleSpec("Choose a suggestion or submit a search", suggestions, Output: output,
                OutputBelow: true, Options: update, Source: """
                <winui:AutoSuggestBox Width="300" QueryIcon="Find"
                    PlaceholderText="Type a control name"
                    ItemsSource="{Binding ControlNames}"
                    FilterMode="StartsWith" MinimumPrefixLength="1"
                    UpdateTextOnSelect="{Binding IsChecked, ElementName=UpdateText}"
                    QuerySubmitted="OnQuerySubmitted" />
                <CheckBox x:Name="UpdateText" IsChecked="True" Content="Update text on selection" />
                """),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> RichEditBoxPage()
    {
        var simple = new WinRichEditBox { MaxWidth = 764, MinHeight = 32, MaxHeight = 144 };
        var share = new global::WinUI.Avalonia.Controls.CommandBarFlyout
        {
            Placement = WinUI.Avalonia.Controls.Primitives.FlyoutPlacementMode.Top,
            AlwaysExpanded = true
        };
        var custom = new WinRichEditBox
        {
            MaxWidth = 764, Height = 160,
            PlaceholderText = "Enter rich text here",
            Text = "Select some text to copy it or open an email draft.",
            SelectionFlyout = share
        };
        var copy = new global::WinUI.Avalonia.Controls.AppBarButton
        {
            Label = "Copy", Icon = new FontIcon { Glyph = "\uE8C8" }
        };
        var mail = new global::WinUI.Avalonia.Controls.AppBarButton
        {
            Label = "Share", Icon = new FontIcon { Glyph = "\uE72D" }
        };
        var shareStatus = OutputText("Share opens a draft in your email app.");
        copy.Click += (_, _) => custom.CopySelectionToClipboard();
        mail.Click += async (_, _) =>
        {
            if (TopLevel.GetTopLevel(custom) is not { } top || custom.Document.Selection.IsEmpty) return;
            var text = custom.Document.Selection.Text;
            if (text.Length > 1800)
            {
                shareStatus.Text = "Select less text or use Copy for a long passage.";
                return;
            }
            var uri = new Uri("mailto:?body=" + Uri.EscapeDataString(text));
            shareStatus.Text = await top.Launcher.LaunchUriAsync(uri)
                ? "Email draft requested." : "No email app was found. Use Copy instead.";
        };
        share.PrimaryCommands.Add(copy);
        share.PrimaryCommands.Add(mail);

        var document = new WinRichEditBox
        {
            MinHeight = 180, MaxHeight = 320, PlaceholderText = "Start typing…",
            Text = "Avalonia and WinUI\nSelect a word to change its format, or start typing on a new line."
        };
        document.TextDocument.GetRange(0, 18).CharacterFormat.Bold = FormatEffect.On;
        document.TextDocument.GetRange(0, 18).CharacterFormat.FontSize = 18;
        var toolbar = new WrapPanel { ItemSpacing = 6, LineSpacing = 6 };
        void Tool(string label, object icon, Action action)
        {
            var button = new Button { Width = 36, Height = 34, Padding = new Thickness(0), Content = icon };
            global::Avalonia.Automation.AutomationProperties.SetName(button, label);
            global::Avalonia.Controls.ToolTip.SetTip(button, label);
            button.Click += (_, _) => { action(); document.Focus(); };
            toolbar.Children.Add(button);
        }
        var selection = document.Document.Selection;
        Tool("Undo", new FontIcon { Glyph = "\uE7A7", FontSize = 16 }, document.Undo);
        Tool("Redo", new FontIcon { Glyph = "\uE7A6", FontSize = 16 }, document.Redo);
        Tool("Bold", new TextBlock { Text = "B", FontWeight = FontWeight.Bold }, () => selection.CharacterFormat.Bold = FormatEffect.Toggle);
        Tool("Italic", new TextBlock { Text = "I", FontStyle = FontStyle.Italic }, () => selection.CharacterFormat.Italic = FormatEffect.Toggle);
        Tool("Underline", new TextBlock { Text = "U", TextDecorations = TextDecorations.Underline }, () => selection.CharacterFormat.Underline = FormatEffect.Toggle);
        Tool("Align left", new FontIcon { Glyph = "\uE8E4", FontSize = 16 }, () => document.TextAlignment = TextAlignment.Left);
        Tool("Center", new FontIcon { Glyph = "\uE8E3", FontSize = 16 }, () => document.TextAlignment = TextAlignment.Center);
        Tool("Align right", new FontIcon { Glyph = "\uE8E2", FontSize = 16 }, () => document.TextAlignment = TextAlignment.Right);
        var editor = new StackPanel { MaxWidth = 764, Spacing = 10, Children = { toolbar, document } };

        var mathNote = new WinRichTextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 764,
            Text = "Math mode enables users to have input automatically recognized and converted to math expressions while being received. For example, \"4^2\" is converted to \"4²\", and \"\\pi\" is converted to \"π\".",
        };
        var mathEditor = new WinRichEditBox
        {
            MaxWidth = 764,
            Height = 120,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsMathModeEnabled = true,
            PlaceholderText = "Enter math expressions like: 4^2, \\pi, \\alpha, \\beta",
            Text = "4² + π",
        };
        var mathPanel = new StackPanel { MaxWidth = 764, Spacing = 8, Children = { mathNote, mathEditor } };

        var mathMlNote = new WinRichTextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 764,
            Text = "The SetMathML method takes a MathML string and displays the equation in the RichEditBox. The GetMathML method retrieves the MathML string of the equation from the RichEditBox.",
        };
        var mathMlEditor = new WinRichEditBox
        {
            MaxWidth = 764,
            Height = 120,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsMathModeEnabled = true,
            PlaceholderText = "No MathML content",
        };
        var mathMlOutput = OutputText("No MathML content");
        var setMathMlButton = new Button { Content = "Set sample formula" };
        setMathMlButton.Click += (_, _) =>
        {
            mathMlEditor.SetMathML("<math><msup><mi>x</mi><mn>2</mn></msup><mo>+</mo><mi>y</mi><mo>=</mo><mn>10</mn></math>");
            mathMlOutput.Text = mathMlEditor.GetMathML();
        };
        var mathMlPanel = new StackPanel
        {
            MaxWidth = 764,
            Spacing = 8,
            Children = { mathMlNote, mathMlEditor, setMathMlButton, mathMlOutput },
        };

        return new[]
        {
            new GalleryExampleSpec("A simple text editor with RichEditBox.", simple, Source: "<RichEditBox />"),
            new GalleryExampleSpec("Customizing RichEditBox's CommandBarFlyout - Adding 'Share'", custom, Output: shareStatus, Source: "<RichEditBox SelectionFlyout=\"{StaticResource CommandBarFlyout}\" />"),
            new GalleryExampleSpec("A custom editor with RichEditBox.", editor, Source: "<RichEditBox />"),
            new GalleryExampleSpec("RichEditBox in math mode", mathPanel, Source: "<RichEditBox IsMathModeEnabled=\"True\" PlaceholderText=\"Enter math expressions\" />"),
            new GalleryExampleSpec("Working with MathML in RichEditBox", mathMlPanel, Source: "<RichEditBox IsMathModeEnabled=\"True\" />\n<Button Content=\"Set sample formula\" Click=\"SetMathML_Click\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> RichTextBlockPage()
    {
        var simple = new WinRichTextBlock { Text = "I am a RichTextBlock." };
        var runs = new WinRichTextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 760,
            SelectionHighlightColor = new SolidColorBrush(Color.Parse("#0078D4")),
        };
        runs.Inlines!.Add(new Run("RichTextBlock provides a rich text display container that supports "));
        runs.Inlines.Add(new Run("formatted text") { FontWeight = FontWeight.Bold, FontStyle = FontStyle.Italic });
        runs.Inlines.Add(new Run(", "));
        runs.Inlines.Add(new Run("hyperlinks") { Foreground = new SolidColorBrush(Color.Parse("#4CC2FF")), TextDecorations = TextDecorations.Underline });
        runs.Inlines.Add(new Run(", inline images, and other rich content."));
        runs.Inlines.Add(new LineBreak());
        runs.Inlines.Add(new Run("RichTextBlock also supports a built-in overflow model."));
        var overflow2 = new WinRichTextBlockOverflow();
        var overflow1 = new WinRichTextBlockOverflow { OverflowContentTarget = overflow2 };
        var first = new WinRichTextBlock
        {
            OverflowContentTarget = overflow1,
            LineHeight = 21,
            MaxLines = 5
        };
        var paragraph = new Paragraph();
        paragraph.Inlines.Add(new Run("Linked text containers ") { FontWeight = FontWeight.SemiBold });
        paragraph.Inlines.Add(new Run("let a document continue in another part of the page. "
            + "Resize the window and follow the same sentence as it moves from one column to the next. "));
        paragraph.Inlines.Add(new Run("Drag across columns ") { FontWeight = FontWeight.Bold });
        paragraph.Inlines.Add(new Run("to select a passage. Press Ctrl+C to copy the selection, or Ctrl+A to select the entire document. "
            + "The text keeps its formatting even when a line moves to a different column. "));
        paragraph.Inlines.Add(new Run("On smaller screens, ") { FontStyle = FontStyle.Italic });
        paragraph.Inlines.Add(new Run("the layout uses fewer columns so each line stays readable. The last column grows to fit the final sentence."));
        first.Blocks.Add(paragraph);
        var columns = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*,*"),
            Children = { first, overflow1, overflow2 }
        };
        Grid.SetColumn(overflow1, 1);
        Grid.SetColumn(overflow2, 2);
        overflow1.MaxLines = 5;
        overflow1.Margin = overflow2.Margin = new Thickness(24, 0, 0, 0);
        int visibleColumns = 3;
        columns.SizeChanged += (_, args) =>
        {
            int count = args.NewSize.Width >= 630 ? 3 : args.NewSize.Width >= 398 ? 2 : 1;
            if (count == visibleColumns) return;
            visibleColumns = count;
            columns.ColumnDefinitions[1].Width = count >= 2 ? GridLength.Star : new GridLength(0);
            columns.ColumnDefinitions[2].Width = count == 3 ? GridLength.Star : new GridLength(0);
            first.MaxLines = count == 1 ? 0 : count == 2 ? 7 : 5;
            overflow1.MaxLines = count == 3 ? 5 : 0;
            overflow1.IsVisible = count >= 2;
            overflow2.IsVisible = count == 3;
        };

        var highlightText = "Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua";
        var highlighted = new WinRichTextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 760,
        };
        var highlightParagraph = new Paragraph();
        highlightParagraph.Inlines.Add(new Run(highlightText));
        highlighted.Blocks.Add(highlightParagraph);
        var highlightColor = new WinUI.Avalonia.Controls.ComboBox
        {
            Width = 200,
            SelectedIndex = 0,
            ItemsSource = new[] { "Yellow", "Green", "Blue" },
        };
        var highlighters = new[]
        {
            new TextHighlighter
            {
                Background = new SolidColorBrush(Color.Parse("#FFF100")),
                Foreground = Brushes.Black,
            },
        };
        var wordStart = highlightText.IndexOf("consectetur", StringComparison.Ordinal);
        highlighters[0].Ranges.Add(new TextRange(wordStart, "consectetur".Length));
        highlighted.TextHighlighters.Add(highlighters[0]);
        highlightColor.SelectionChanged += (_, _) =>
        {
            highlighters[0].Background = new SolidColorBrush(highlightColor.SelectedIndex switch
            {
                1 => Color.Parse("#9BF00B"),
                2 => Color.Parse("#60CDFF"),
                _ => Color.Parse("#FFF100"),
            });
        };
        var highlightOptions = new StackPanel
        {
            Width = 220,
            Spacing = 8,
            Children =
            {
                new TextBlock { Text = "Text highlighting color", TextWrapping = TextWrapping.Wrap },
                highlightColor,
            },
        };

        return new[]
        {
            new GalleryExampleSpec("Simple RichTextBlock", simple, Source: "<RichTextBlock Text=\"I am a RichTextBlock.\" />"),
            new GalleryExampleSpec("RichTextBlock with custom selection highlight", runs, Source: "<RichTextBlock><Paragraph>...</Paragraph></RichTextBlock>"),
            new GalleryExampleSpec("RichTextBlock overflow", columns, Source: "<winui:RichTextBlock MaxLines=\"5\" OverflowContentTarget=\"{Binding #Next}\" />\n<winui:RichTextBlockOverflow x:Name=\"Next\" />", StretchSample: true),
            new GalleryExampleSpec("Custom text highlighting", highlighted, Options: highlightOptions, Source: "<TextHighlighter Background=\"Yellow\" Foreground=\"Black\" Ranges=\"3,11\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> TextBlockPage()
    {
        var simple = new WinTextBlock { Text = "I am a TextBlock." };
        var styled = new WinTextBlock
        {
            Text = "I am a styled TextBlock.",
            FontStyle = FontStyle.Italic,
            FontWeight = FontWeight.SemiBold,
        };
        var properties = new WinTextBlock
        {
            Text = "I am super excited to be here!",
            FontSize = 28,
            FontStyle = FontStyle.Italic,
            Foreground = new SolidColorBrush(Color.Parse("#4CC2FF")),
            FontWeight = FontWeight.SemiBold,
            CharacterSpacing = 71,
            TextWrapping = TextWrapping.Wrap,
        };
        var inline = new WinTextBlock
        {
            TextWrapping = TextWrapping.Wrap,
        };
        inline.Inlines!.Add(new Run("Text in a TextBlock doesn't have to be a simple string."));
        inline.Inlines.Add(new LineBreak());
        inline.Inlines.Add(new Run("Text can be "));
        inline.Inlines.Add(new Run("bold") { FontWeight = FontWeight.Bold });
        inline.Inlines.Add(new Run(", "));
        inline.Inlines.Add(new Run("italic") { FontStyle = FontStyle.Italic });
        inline.Inlines.Add(new Run(", or "));
        inline.Inlines.Add(new Run("underlined") { TextDecorations = TextDecorations.Underline });
        inline.Inlines.Add(new Run("."));
        var selectable = new WinTextBlock
        {
            Text = "I am a selectable TextBlock with custom SelectionHighlightColor.",
            IsTextSelectionEnabled = true,
            TextWrapping = TextWrapping.Wrap,
            SelectionHighlightColor = Brushes.DarkOrange,
        };
        var article = new WinTextBlock
        {
            Text = "A line limit keeps a preview compact. Expand the preview to read the remaining text, "
                + "then reduce the window width to see where the last visible word falls. "
                + "The original document remains available for selection and copying.",
            MaxWidth = 472, TextWrapping = TextWrapping.Wrap, MaxLines = 2, LineHeight = 22,
            TextTrimming = TextTrimming.WordEllipsis, IsTextSelectionEnabled = true,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        var expand = new Button { Content = "Show more", HorizontalAlignment = HorizontalAlignment.Left };
        expand.Click += (_, _) =>
        {
            article.MaxLines = article.MaxLines == 0 ? 2 : 0;
            expand.Content = article.MaxLines == 0 ? "Show less" : "Show more";
        };
        var preview = new StackPanel { Spacing = 12, Children = { article, expand } };
        return new[]
        {
            new GalleryExampleSpec("A simple TextBlock.", simple, Source: "<winui:TextBlock Text=\"I am a TextBlock.\" />"),
            new GalleryExampleSpec("A TextBlock with a style applied.", styled, Source: "<winui:TextBlock Text=\"I am a styled TextBlock.\" FontStyle=\"Italic\" />"),
            new GalleryExampleSpec("A TextBlock with various properties set.", properties, Source: "<winui:TextBlock FontSize=\"28\" FontStyle=\"Italic\" Foreground=\"#4CC2FF\" />"),
            new GalleryExampleSpec("A TextBlock with inline text elements.", inline, Source: "<winui:TextBlock><Run Text=\"Text in a TextBlock doesn't have to be a simple string.\" /></winui:TextBlock>"),
            new GalleryExampleSpec("A selectable TextBlock", selectable, Source: "<winui:TextBlock IsTextSelectionEnabled=\"True\" SelectionHighlightColor=\"DarkOrange\" />"),
            new GalleryExampleSpec("A preview with a two-line limit", preview,
                Source: "<winui:TextBlock TextWrapping=\"Wrap\" MaxLines=\"2\" TextTrimming=\"WordEllipsis\" />", StretchSample: true),
        };
    }
}
