using Flyout = WinUI.Avalonia.Controls.Flyout;
using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using Slider = Avalonia.Controls.Slider;
using WinSlider = WinUI.Avalonia.Controls.Slider;
using TickPlacement = WinUI.Avalonia.Controls.TickPlacement;
using WinButton = global::Avalonia.Controls.Button;
using WinCheckBox = global::Avalonia.Controls.CheckBox;
using WinComboBox = global::Avalonia.Controls.ComboBox;
using WinDatePicker = WinUI.Avalonia.Controls.DatePicker;
using WinDropDownButton = WinUI.Avalonia.Controls.DropDownButton;
using WinHyperlink = global::Avalonia.Controls.HyperlinkButton;
using WinListBox = global::Avalonia.Controls.ListBox;
using WinMenuFlyout = WinUI.Avalonia.Controls.MenuFlyout;
using WinMenuFlyoutItem = WinUI.Avalonia.Controls.MenuFlyoutItem;
using WinNumberBox = WinUI.Avalonia.Controls.NumberBox;
using WinRadioButtons = WinUI.Avalonia.Controls.RadioButtons;
using WinRating = WinUI.Avalonia.Controls.RatingControl;
using WinSplitButton = WinUI.Avalonia.Controls.SplitButton;
using WinTimePicker = WinUI.Avalonia.Controls.TimePicker;
using WinToggleSwitch = WinUI.Avalonia.Controls.ToggleSwitch;

namespace WinUI.Avalonia.Gallery;

internal static partial class GalleryReferenceSamples
{
    private static IReadOnlyList<GalleryExampleSpec>? BasicInput(string id) => id switch
    {
        "dropdownbutton" => DropDownButtonPage(),
        "hyperlinkbutton" => HyperlinkButtonPage(),
        "splitbutton" => SplitButtonPage(),
        "radiobutton" => RadioButtonPage(),
        "rating" => RatingPage(),
        "slider" => SliderPage(),
        "timepicker" => TimePickerPage(),
        "datepicker" => DatePickerPage(),
        "toggleswitch" => ToggleSwitchPage(),
        "listbox" => ListBoxPage(),
        _ => null,
    };

    private static TextBlock T(string text, bool secondary = false, double size = 14)
    {
        var block = new TextBlock { Text = text, FontSize = size, LineHeight = 20, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 15) };
        block.Bind(
            TextBlock.ForegroundProperty,
            new DynamicResourceExtension(secondary ? "TextFillColorSecondaryBrush" : "TextFillColorPrimaryBrush"));
        return block;
    }

    private static TextBlock OutputText(string text = "") => new()
    {
        Text = text,
        FontSize = 14,
        LineHeight = 20,
        HorizontalAlignment = HorizontalAlignment.Left,
        TextWrapping = TextWrapping.Wrap,
    };

    private static MenuFlyoutItem MenuItem(string text, string? glyph = null)
    {
        var item = new MenuFlyoutItem { Text = text };
        if (glyph is not null)
            item.Icon = new FontIcon { Glyph = glyph, FontSize = 16 };
        return item;
    }

    private static IReadOnlyList<GalleryExampleSpec> DropDownButtonPage()
    {
        var simple = new WinDropDownButton { Content = "Email" };
        simple.Flyout = new WinMenuFlyout
        {
            Placement = WinUI.Avalonia.Controls.Primitives.FlyoutPlacementMode.BottomEdgeAlignedLeft,
            Items =
            {
                MenuItem("Send"),
                MenuItem("Reply"),
                MenuItem("Reply all"),
            },
        };

        var icon = new WinDropDownButton
        {
            Content = new FontIcon { Glyph = "\uE715", FontSize = 16 },
        };
        icon.Flyout = new WinMenuFlyout
        {
            Placement = WinUI.Avalonia.Controls.Primitives.FlyoutPlacementMode.BottomEdgeAlignedLeft,
            Items =
            {
                MenuItem("Send", "\uE725"),
                MenuItem("Reply", "\uE8CA"),
                MenuItem("Reply all", "\uE8C2"),
            },
        };

        return new[]
        {
            new GalleryExampleSpec(
                "Simple DropDownButton",
                new StackPanel { Orientation = Orientation.Horizontal, Children = { simple } },
                Source: "<DropDownButton Content=\"Email\">\n  <DropDownButton.Flyout>\n    <MenuFlyout Placement=\"BottomEdgeAlignedLeft\">\n      <MenuFlyoutItem Text=\"Send\" />\n      <MenuFlyoutItem Text=\"Reply\" />\n      <MenuFlyoutItem Text=\"Reply all\" />\n    </MenuFlyout>\n  </DropDownButton.Flyout>\n</DropDownButton>"),
            new GalleryExampleSpec(
                "DropDownButton with Icons",
                new StackPanel { Orientation = Orientation.Horizontal, Children = { icon } },
                Source: "<DropDownButton>\n  <FontIcon Glyph=\"&#xE715;\" />\n  <DropDownButton.Flyout>\n    <MenuFlyout>...</MenuFlyout>\n  </DropDownButton.Flyout>\n</DropDownButton>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> HyperlinkButtonPage()
    {
        var navigate = new WinHyperlink
        {
            Content = "Microsoft home page",
            NavigateUri = new Uri("https://www.microsoft.com"),
        };
        var disable = new WinCheckBox { Content = "Disable hyperlink button" };
        disable.IsCheckedChanged += (_, _) => navigate.IsEnabled = disable.IsChecked != true;

        var click = new WinHyperlink { Content = "Go to ToggleButton" };
        click.Click += (_, _) =>
        {
            if (click.Parent is Visual parent)
            {
                var page = parent.FindAncestorOfType<GalleryReferencePage>(includeSelf: true);
                page?.NavigateTo("togglebutton");
            }
        };

        return new[]
        {
            new GalleryExampleSpec(
                "A hyperlink button that navigates to a URI.",
                navigate,
                Options: new StackPanel { Children = { disable } },
                Source: "<HyperlinkButton Content=\"Microsoft home page\" NavigateUri=\"https://www.microsoft.com\" />"),
            new GalleryExampleSpec(
                "A hyperlink button that handles a Click event.",
                click,
                Source: "<HyperlinkButton x:Name=\"Control2\" Click=\"GoToHyperlinkButton_Click\" Content=\"Go to ToggleButton\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> SplitButtonPage()
    {
        var currentColor = new Border
        {
            Width = 32,
            Height = 32,
            Background = Brushes.Green,
            CornerRadius = new CornerRadius(4, 0, 0, 4),
        };
        var split = new WinSplitButton
        {
            MinWidth = 0,
            MinHeight = 0,
            Padding = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Top,
            Content = currentColor,
        };
        var colors = new WrapPanel { Orientation = Orientation.Horizontal, Width = 120 };
        foreach (var color in new[] { Colors.Red, Colors.Orange, Colors.Yellow, Colors.Green, Colors.Blue, Colors.Indigo, Colors.Violet, Colors.Gray })
        {
            var swatch = new Border
            {
                Width = 32,
                Height = 32,
                Margin = new Thickness(4),
                Background = new SolidColorBrush(color),
                CornerRadius = new CornerRadius(4),
            };
            swatch.PointerPressed += (_, _) => currentColor.Background = swatch.Background;
            colors.Children.Add(swatch);
        }
        split.Flyout = new Flyout { Placement = WinUI.Avalonia.Controls.Primitives.FlyoutPlacementMode.Bottom, Content = colors };

        var editor = new RichEditBox
        {
            Width = 240,
            MinHeight = 96,
            PlaceholderText = "Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua. Tempor commodo ullamcorper a lacus.",
        };

        var textSplit = new WinSplitButton
        {
            MinWidth = 0,
            MinHeight = 0,
            Padding = new Thickness(5),
            VerticalAlignment = VerticalAlignment.Top,
            Content = "Choose color",
        };
        var textColors = new VariableSizedWrapGrid
        {
            MaximumRowsOrColumns = 3,
            Orientation = Orientation.Horizontal,
        };
        foreach (var color in new[] { Colors.Red, Colors.Orange, Colors.Yellow, Colors.Green, Colors.Blue, Colors.Indigo, Colors.Violet, Colors.Gray, Colors.Black })
        {
            var swatch = new Border
            {
                Width = 32,
                Height = 32,
                Margin = new Thickness(6),
                Background = new SolidColorBrush(color),
                CornerRadius = new CornerRadius(4),
            };
            var button = new WinButton
            {
                Padding = new Thickness(0),
                MinWidth = 0,
                MinHeight = 0,
                Margin = new Thickness(6),
                CornerRadius = new CornerRadius(4),
                Content = swatch,
            };
            button.Click += (_, _) =>
            {
                if (editor.Document is { } document)
                {
                    var range = document.GetRange(0, document.TextLength);
                    range.CharacterFormat.ForegroundColor = color;
                }
            };
            textColors.Children.Add(button);
        }
        textSplit.Flyout = new Flyout { Placement = WinUI.Avalonia.Controls.Primitives.FlyoutPlacementMode.Bottom, Content = textColors };

        return new[]
        {
            new GalleryExampleSpec(
                "A SplitButton controlling text color in a RichEditBox",
                split,
                Options: editor,
                Source: "<SplitButton x:Name=\"myColorButton\">\n  <Border Width=\"32\" Height=\"32\" Background=\"Green\" />\n  <SplitButton.Flyout>\n    <Flyout><GridView>...</GridView></Flyout>\n  </SplitButton.Flyout>\n</SplitButton>"),
            new GalleryExampleSpec(
                "A SplitButton with text",
                textSplit,
                Source: "<SplitButton Content=\"Choose color\">\n  <SplitButton.Flyout>\n    <Flyout><VariableSizedWrapGrid>...</VariableSizedWrapGrid></Flyout>\n  </SplitButton.Flyout>\n</SplitButton>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> RadioButtonPage()
    {
        var options = new WinRadioButtons { Header = "Options:", MaxColumns = 1 };
        var output = OutputText("Select an option.");
        foreach (var label in new[] { "Option 1", "Option 2", "Option 3" })
            options.Items.Add(label);
        options.SelectionChanged += (_, args) =>
            output.Text = args.AddedItem is string value ? value : "Select an option.";

        WinRadioButtons Group(string header)
        {
            var group = new WinRadioButtons { Header = header, MaxColumns = 3 };
            foreach (var label in new[] { "Green", "Yellow", "White" })
                group.Items.Add(label);
            group.SelectedIndex = 0;
            return group;
        }

        var background = Group("Background");
        var border = Group("Border");
        border.SelectedIndex = 1;
        var preview = new Border
        {
            Height = 30,
            BorderThickness = new Thickness(3),
            Background = new SolidColorBrush(Colors.Green),
            BorderBrush = new SolidColorBrush(Colors.Yellow),
        };
        background.SelectionChanged += (_, _) => preview.Background = new SolidColorBrush(background.SelectedIndex switch
        {
            1 => Colors.Yellow,
            2 => Colors.White,
            _ => Colors.Green,
        });
        border.SelectionChanged += (_, _) => preview.BorderBrush = new SolidColorBrush(border.SelectedIndex switch
        {
            1 => Colors.Yellow,
            2 => Colors.White,
            _ => Colors.Green,
        });
        var groups = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 12,
            Children = { background, border, preview },
        };

        return new[]
        {
            new GalleryExampleSpec(
                "A group of RadioButton controls in a RadioButtons group.",
                options,
                Output: output,
                Source: "<RadioButtons Header=\"Options:\">\n  <x:String>Option 1</x:String>\n  <x:String>Option 2</x:String>\n  <x:String>Option 3</x:String>\n</RadioButtons>"),
            new GalleryExampleSpec(
                "Two RadioButtons controls with strings as options.",
                groups,
                Source: "<RadioButtons Header=\"Background\">\n  <x:String>Green</x:String>\n  ...\n</RadioButtons>\n<RadioButtons Header=\"Border\">...</RadioButtons>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> RatingPage()
    {
        var rating = new WinRating
        {
            Caption = "312 ratings",
            IsClearEnabled = true,
        };
        var output = OutputText(rating.Value.ToString("0"));
        rating.ValueChanged += (_, _) => output.Text = rating.Value.ToString("0");
        var clear = new WinCheckBox { Content = "IsClearEnabled", IsChecked = true };
        clear.IsCheckedChanged += (_, _) => rating.IsClearEnabled = clear.IsChecked == true;
        var readOnly = new WinCheckBox { Content = "IsReadOnly" };
        readOnly.IsCheckedChanged += (_, _) => rating.IsReadOnly = readOnly.IsChecked == true;
        var note = T("Swipe left or click again to clear your rating.", secondary: true, size: 12);

        var placeholder = new WinRating
        {
            PlaceholderValue = 1,
            Caption = "PlaceholderValue",
        };
        var placeholderSlider = new Slider
        {
            Width = 220,
            Minimum = 0,
            Maximum = 5,
            SmallChange = 0.5,
            TickFrequency = 0.5,
            Value = 1,
        };
        FluentHeader.SetHeader(placeholderSlider, "PlaceholderValue");
        placeholderSlider.PropertyChanged += (_, args) =>
        {
            if (args.Property == RangeBase.ValueProperty)
                placeholder.PlaceholderValue = placeholderSlider.Value;
        };
        var placeholderOptions = new StackPanel { Width = 220, Children = { placeholderSlider } };

        var hearts = new WinRating
        {
            Caption = "Favorites", InitialSetValue = 3, PlaceholderValue = 3.5,
            ItemInfo = new RatingItemFontInfo
            {
                Glyph = "\uEB52", UnsetGlyph = "\uEB51", PlaceholderGlyph = "\uEB52",
                PointerOverGlyph = "\uEB52", PointerOverPlaceholderGlyph = "\uEB52"
            }
        };
        var heartValue = OutputText("No selection");
        hearts.ValueChanged += (_, _) => heartValue.Text = hearts.Value < 0 ? "No selection" : $"{hearts.Value:0} of 5";
        return new[]
        {
            new GalleryExampleSpec(
                "A simple RatingControl",
                rating,
                Output: output,
                Options: new StackPanel { Spacing = 8, Children = { clear, note, readOnly } },
                Source: "<winui:RatingControl x:Name=\"RatingControl1\" Caption=\"312 ratings\" />"),
            new GalleryExampleSpec(
                "PlaceholderValue of RatingControl",
                placeholder,
                Options: placeholderOptions,
                Source: "<winui:RatingControl PlaceholderValue=\"1\" Caption=\"PlaceholderValue\" />"),
            new GalleryExampleSpec(
                "Custom glyphs and keyboard selection",
                hearts,
                Options: T("Focus the hearts and press Space to start at three. Use the arrow keys to change your rating.", secondary: true, size: 12),
                Output: heartValue,
                Source: """
                    <winui:RatingControl Caption="Favorites" InitialSetValue="3" PlaceholderValue="3.5">
                      <winui:RatingControl.ItemInfo>
                        <winui:RatingItemFontInfo Glyph="&#xEB52;" UnsetGlyph="&#xEB51;" />
                      </winui:RatingControl.ItemInfo>
                    </winui:RatingControl>
                    """),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> SliderPage()
    {
        var simple = new WinSlider { Width = 200 };
        var simpleOutput = OutputText(simple.Value.ToString("0"));
        simple.PropertyChanged += (_, args) =>
        {
            if (args.Property == RangeBase.ValueProperty)
                simpleOutput.Text = simple.Value.ToString("0");
        };

        var range = new WinSlider { Width = 200, Minimum = 500, Maximum = 1000, Value = 800, SmallChange = 10, StepFrequency = 10 };
        var rangeOutput = OutputText(range.Value.ToString("0"));
        range.PropertyChanged += (_, args) =>
        {
            if (args.Property == RangeBase.ValueProperty)
                rangeOutput.Text = range.Value.ToString("0");
        };
        var minBox = new WinNumberBox { Minimum = 0, Value = 500, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact };
        var maxBox = new WinNumberBox { Minimum = 0, Value = 1000, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact };
        var stepBox = new WinNumberBox { Minimum = 1, Value = 10, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact };
        var smallBox = new WinNumberBox { Minimum = 0, Value = 10, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact };
        minBox.ValueChanged += (_, _) =>
        {
            if (double.IsFinite(minBox.Value)) range.Minimum = minBox.Value;
        };
        maxBox.ValueChanged += (_, _) =>
        {
            if (double.IsFinite(maxBox.Value)) range.Maximum = maxBox.Value;
        };
        stepBox.ValueChanged += (_, _) =>
        {
            if (double.IsFinite(stepBox.Value)) range.StepFrequency = stepBox.Value;
        };
        smallBox.ValueChanged += (_, _) =>
        {
            if (double.IsFinite(smallBox.Value)) range.SmallChange = smallBox.Value;
        };
        minBox.Header = "Minimum";
        maxBox.Header = "Maximum";
        stepBox.Header = "StepFrequency";
        smallBox.Header = "SmallChange";
        var rangeOptions = new StackPanel
        {
            Width = 150,
            Spacing = 8,
            Children = { minBox, maxBox, stepBox, smallBox },
        };

        var ticks = new WinSlider { Width = 290, TickFrequency = 20, TickPlacement = TickPlacement.Outside };
        var ticksOutput = OutputText(ticks.Value.ToString("0"));
        ticks.PropertyChanged += (_, args) =>
        {
            if (args.Property == RangeBase.ValueProperty)
                ticksOutput.Text = ticks.Value.ToString("0");
        };
        var snaps = new WinRadioButtons { Header = "Snaps to:", SelectedIndex = 0 };
        snaps.Items.Add("StepValues");
        snaps.Items.Add("Ticks");
        snaps.SelectionChanged += (_, _) => ticks.SnapsTo = snaps.SelectedIndex == 1 ? SliderSnapsTo.Ticks : SliderSnapsTo.StepValues;

        var vertical = new WinSlider
        {
            Width = 100,
            Height = 100,
            Orientation = Orientation.Vertical,
            Minimum = -50,
            Maximum = 50,
            TickFrequency = 10,
            TickPlacement = TickPlacement.Outside,
        };
        var verticalOutput = OutputText(vertical.Value.ToString("0"));
        vertical.PropertyChanged += (_, args) =>
        {
            if (args.Property == RangeBase.ValueProperty)
                verticalOutput.Text = vertical.Value.ToString("0");
        };

        return new[]
        {
            new GalleryExampleSpec("A simple Slider.", new StackPanel { Orientation = Orientation.Horizontal, Children = { simple } }, Output: simpleOutput, Source: "<winui:Slider Width=\"200\" />"),
            new GalleryExampleSpec("A Slider with range and steps specified.", new StackPanel { Orientation = Orientation.Horizontal, Children = { range } }, Output: rangeOutput, Options: rangeOptions, Source: "<winui:Slider Minimum=\"500\" Maximum=\"1000\" StepFrequency=\"10\" SmallChange=\"10\" Value=\"800\" />"),
            new GalleryExampleSpec("A Slider with tick marks.", new StackPanel { Orientation = Orientation.Horizontal, Children = { ticks } }, Output: ticksOutput, Options: new StackPanel { Children = { snaps } }, Source: "<winui:Slider TickFrequency=\"20\" TickPlacement=\"Outside\" />"),
            new GalleryExampleSpec("A vertical slider with range and tick marks specified.", new StackPanel { Orientation = Orientation.Horizontal, Children = { vertical } }, Output: verticalOutput, Source: "<winui:Slider Orientation=\"Vertical\" Minimum=\"-50\" Maximum=\"50\" TickFrequency=\"10\" TickPlacement=\"Outside\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> TimePickerPage()
    {
        var simple = new WinTimePicker();
        var withHeader = new WinTimePicker { Header = "Arrival time", MinuteIncrement = 15 };
        var current = new WinTimePicker
        {
            ClockIdentifier = "24HourClock",
            Header = "24 hour clock",
            SelectedTime = DateTime.Now.TimeOfDay,
        };
        return new[]
        {
            new GalleryExampleSpec("A simple TimePicker.", simple, Source: "<TimePicker />"),
            new GalleryExampleSpec("A TimePicker with a header and minute increments specified.", withHeader, Source: "<TimePicker Header=\"Arrival time\" MinuteIncrement=\"15\" />"),
            new GalleryExampleSpec("A TimePicker using a 24-hour clock, initialized to current time.", current, Source: "<TimePicker ClockIdentifier=\"24HourClock\" Header=\"24 hour clock\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> DatePickerPage()
    {
        var simple = new WinDatePicker { Header = "Pick a date" };
        var now = DateTimeOffset.Now;
        var formatted = new WinDatePicker
        {
            SelectedDate = now.AddMonths(2),
            DayFormat = "dd (ddd)",
            YearVisible = false,
            MinYear = now,
            MaxYear = now.AddYears(5),
        };
        return new[]
        {
            new GalleryExampleSpec("A simple DatePicker with a header.", simple, Source: "<DatePicker Header=\"Pick a date\" />"),
            new GalleryExampleSpec("A DatePicker with day formatted and year hidden.", new StackPanel { Orientation = Orientation.Horizontal, Children = { formatted } }, Source: "<DatePicker DayFormat=\"{}{day.integer} ({dayofweek.abbreviated})\" YearVisible=\"False\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> ToggleSwitchPage()
    {
        var simple = new WinToggleSwitch();
        var work = new WinToggleSwitch
        {
            Header = "Toggle work",
            OffContent = "Do work",
            OnContent = "Working",
            IsOn = true,
        };
        var ring = new ProgressRing { Width = 32, Height = 32, IsActive = true, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 4) };
        work.PropertyChanged += (_, args) =>
        {
            if (args.Property == WinToggleSwitch.IsOnProperty)
                ring.IsActive = work.IsOn;
        };
        return new[]
        {
            new GalleryExampleSpec("A simple ToggleSwitch.", simple, Source: "<ToggleSwitch />"),
            new GalleryExampleSpec("A ToggleSwitch with custom header and content.", new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Children = { work, ring } }, Source: "<ToggleSwitch Header=\"Toggle work\" OffContent=\"Do work\" OnContent=\"Working\" IsOn=\"True\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> ListBoxPage()
    {
        var colors = new[] { "Blue", "Green", "Red", "Yellow" };
        var list = new WinListBox { Width = 200, SelectedIndex = 0 };
        foreach (var color in colors)
            list.Items.Add(color);
        var output = OutputText($"Selected color: {colors[0]}");
        list.SelectionChanged += (_, _) =>
            output.Text = list.SelectedItem is string value ? $"Selected color: {value}" : "Selected color: None";
        return new[]
        {
            new GalleryExampleSpec(
                "A simple ListBox",
                list,
                Output: output,
                Source: "<ListBox x:Name=\"ColorsListBox\" Width=\"200\">\n  <x:String>Blue</x:String>\n  ...\n</ListBox>"),
        };
    }
}
