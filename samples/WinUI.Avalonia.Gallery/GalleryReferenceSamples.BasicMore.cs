using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Controls.Shapes;
using WinUI.Avalonia.Controls;
using WinAppBarButton = WinUI.Avalonia.Controls.AppBarButton;
using WinAppBarToggleButton = WinUI.Avalonia.Controls.AppBarToggleButton;
using WinBreadcrumbBar = WinUI.Avalonia.Controls.BreadcrumbBar;
using WinColorPicker = WinUI.Avalonia.Controls.ColorPicker;
using WinColorSpectrumShape = WinUI.Avalonia.Controls.ColorSpectrumShape;
using WinMenuFlyout = WinUI.Avalonia.Controls.MenuFlyout;
using WinMenuFlyoutItem = WinUI.Avalonia.Controls.MenuFlyoutItem;
using WinMenuFlyoutSubItem = WinUI.Avalonia.Controls.MenuFlyoutSubItem;
using WinMenuFlyoutSeparator = WinUI.Avalonia.Controls.MenuFlyoutSeparator;
using WinPivot = WinUI.Avalonia.Controls.Pivot;
using WinPivotItem = WinUI.Avalonia.Controls.PivotItem;
using WinRadioButtons = WinUI.Avalonia.Controls.RadioButtons;
using WinRepeatButton = global::Avalonia.Controls.RepeatButton;
using WinRichEditBox = WinUI.Avalonia.Controls.RichEditBox;
using WinSplitButton = WinUI.Avalonia.Controls.SplitButton;
using WinTabView = WinUI.Avalonia.Controls.TabView;
using WinTabViewItem = WinUI.Avalonia.Controls.TabViewItem;
using WinToggleButton = global::Avalonia.Controls.Primitives.ToggleButton;
using WinToggleSplitButton = WinUI.Avalonia.Controls.ToggleSplitButton;
using WinIconElement = WinUI.Avalonia.Controls.IconElement;
using WinPathIcon = WinUI.Avalonia.Controls.PathIcon;

namespace WinUI.Avalonia.Gallery;

internal static partial class GalleryReferenceSamples
{
    private static IReadOnlyList<GalleryExampleSpec>? BasicMore(string id) => id switch
    {
        "colorpicker" => ColorPickerPage(),
        "repeatbutton" => RepeatButtonPage(),
        "togglebutton" => ToggleButtonPage(),
        "togglesplitbutton" => ToggleSplitButtonPage(),
        "toggleappbarbutton" => AppBarToggleButtonPage(),
        "menuflyout" => MenuFlyoutPage(),
        "breadcrumbbar" => BreadcrumbBarPage(),
        "pivot" => PivotPage(),
        "tabview" => TabViewPage(),
        "swipecontrol" => SwipeControlPage(),
        "standarduicommand" => CommandPages("standarduicommand"),
        "xamluicommand" => CommandPages("xamluicommand"),
        _ => null,
    };

    private static IReadOnlyList<GalleryExampleSpec> ColorPickerPage()
    {
        var picker = new WinColorPicker
        {
            Width = 312,
            Margin = new Thickness(8),
            Color = Color.FromRgb(0, 103, 192),
            IsAlphaEnabled = false,
            IsColorSpectrumVisible = true,
            IsColorSliderVisible = true,
            IsColorChannelTextInputVisible = true,
            IsHexInputVisible = true,
            IsColorPreviewVisible = true,
            IsMoreButtonVisible = false,
        };
        var more = new CheckBox { Content = "More button visible", IsChecked = false, Width = 252 };
        more.IsCheckedChanged += (_, _) => picker.IsMoreButtonVisible = more.IsChecked == true;
        var slider = new CheckBox { Content = "Color slider visible", IsChecked = true, Width = 252 };
        slider.IsCheckedChanged += (_, _) => picker.IsColorSliderVisible = slider.IsChecked == true;
        var channels = new CheckBox { Content = "Color channel text input visible", IsChecked = true, Width = 252 };
        channels.IsCheckedChanged += (_, _) => picker.IsColorChannelTextInputVisible = channels.IsChecked == true;
        var hex = new CheckBox { Content = "Hex input visible", IsChecked = true, Width = 252 };
        hex.IsCheckedChanged += (_, _) => picker.IsHexInputVisible = hex.IsChecked == true;
        var alpha = new CheckBox { Content = "Alpha Enabled", IsChecked = false, Width = 252 };
        alpha.IsCheckedChanged += (_, _) => picker.IsAlphaEnabled = alpha.IsChecked == true;
        var alphaSlider = new CheckBox { Content = "Alpha slider visible", IsChecked = true, IsEnabled = false, Width = 252 };
        alphaSlider.IsCheckedChanged += (_, _) => picker.IsAlphaSliderVisible = alphaSlider.IsChecked == true;
        var alphaText = new CheckBox { Content = "Alpha text input visible", IsChecked = true, IsEnabled = false, Width = 252 };
        alphaText.IsCheckedChanged += (_, _) => picker.IsAlphaTextInputVisible = alphaText.IsChecked == true;
        alpha.IsCheckedChanged += (_, _) =>
        {
            var enabled = alpha.IsChecked == true;
            alphaSlider.IsEnabled = enabled;
            alphaText.IsEnabled = enabled;
        };
        var spectrumShape = new WinRadioButtons { Header = "Colorspectrum shape", SelectedIndex = 0, Width = 252 };
        spectrumShape.Items.Add("Box");
        spectrumShape.Items.Add("Ring");
        spectrumShape.SelectionChanged += (_, _) => picker.ColorSpectrumShape = spectrumShape.SelectedIndex == 1 ? WinColorSpectrumShape.Ring : WinColorSpectrumShape.Box;
        picker.ColorSpectrumShape = WinColorSpectrumShape.Box;

        var preview = new Rectangle
        {
            Width = 252,
            Height = 140,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        preview.Bind(Rectangle.FillProperty, new global::Avalonia.Data.Binding(nameof(WinColorPicker.Color))
        {
            Source = picker,
            Converter = new ColorToBrushConverter(),
        });
        var options = new StackPanel
        {
            Spacing = 10,
            Children =
            {
                more, slider, channels, hex, alpha, alphaSlider, alphaText, spectrumShape,
                new TextBlock { Text = "ColorPicker applied on a Rectangle", FontSize = 14, Margin = new Thickness(0, 10, 0, 0) },
                preview,
            },
        };
        var compare = new WinColorPicker
        {
            IsAlphaEnabled = true,
            PreviousColor = Color.FromRgb(0, 103, 192),
            Color = Color.FromArgb(210, 25, 166, 151),
            Margin = new Thickness(8),
            ColorSpectrumComponents = WinUI.Avalonia.Controls.ColorSpectrumComponents.SaturationValue
        };
        var axes = new WinUI.Avalonia.Controls.ComboBox
        {
            Width = 208,
            ItemsSource = Enum.GetValues<WinUI.Avalonia.Controls.ColorSpectrumComponents>(),
            SelectedItem = compare.ColorSpectrumComponents
        };
        axes.SelectionChanged += (_, _) =>
        {
            if (axes.SelectedItem is WinUI.Avalonia.Controls.ColorSpectrumComponents components)
                compare.ColorSpectrumComponents = components;
        };
        var useCurrent = new Button { Content = "Set comparison color" };
        useCurrent.Click += (_, _) => compare.PreviousColor = compare.Color;
        var controls = new WrapPanel { Orientation = Orientation.Horizontal };
        axes.Margin = new Thickness(8, 0, 4, 8);
        useCurrent.Margin = new Thickness(4, 0, 0, 8);
        controls.Children.Add(axes);
        controls.Children.Add(useCurrent);
        var comparison = new StackPanel { Spacing = 8, Children = { controls, compare } };
        comparison.SizeChanged += (_, args) => compare.Orientation =
            args.NewSize.Width >= 684 ? Orientation.Horizontal : Orientation.Vertical;

        return new[]
        {
            new GalleryExampleSpec("ColorPicker Properties.", picker, Options: options, OptionsWidth: 283, Source: "<ColorPicker IsAlphaEnabled=\"False\" IsMoreButtonVisible=\"False\" />"),
            new GalleryExampleSpec("Change the spectrum axes and compare colors", comparison, StretchSample: true,
                Source: "<winui:ColorPicker Orientation=\"Horizontal\" ColorSpectrumComponents=\"SaturationValue\" PreviousColor=\"#0067C0\" Color=\"#D219A697\" IsAlphaEnabled=\"True\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> RepeatButtonPage()
    {
        var repeat = new WinRepeatButton { Content = "Click and hold", Width = 140 };
        var disable = new CheckBox { Content = "Disable button" };
        disable.IsCheckedChanged += (_, _) => repeat.IsEnabled = disable.IsChecked != true;
        return new[]
        {
            new GalleryExampleSpec("A simple RepeatButton with text content.", repeat, Options: new StackPanel { Children = { disable } }, Source: "<RepeatButton Content=\"Click and hold\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> ToggleButtonPage()
    {
        var toggle = new WinToggleButton { Content = "ToggleButton" };
        var output = OutputText("Off");
        toggle.IsCheckedChanged += (_, _) => output.Text = toggle.IsChecked == true ? "On" : "Off";
        var disable = new CheckBox { Content = "Disable ToggleButton" };
        disable.IsCheckedChanged += (_, _) => toggle.IsEnabled = disable.IsChecked != true;
        return new[]
        {
            new GalleryExampleSpec("A simple ToggleButton with text content.", toggle, Output: output, Options: new StackPanel { Children = { disable } }, Source: "<ToggleButton Content=\"ToggleButton\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> ToggleSplitButtonPage()
    {
        var toggle = new WinToggleSplitButton
        {
            MinWidth = 0,
            Content = new FontIcon { Glyph = "\uE8B8", FontSize = 16 },
        };
        var menu = new WinMenuFlyout { Placement = WinUI.Avalonia.Controls.Primitives.FlyoutPlacementMode.BottomEdgeAlignedRight };
        menu.Items.Add(new WinMenuFlyoutItem { Text = "Bold", Icon = new FontIcon { Glyph = "\uE8DD" } });
        menu.Items.Add(new WinMenuFlyoutItem { Text = "Italic", Icon = new FontIcon { Glyph = "\uE8DB" } });
        menu.Items.Add(new WinMenuFlyoutItem { Text = "Underline", Icon = new FontIcon { Glyph = "\uE8DC" } });
        toggle.Flyout = menu;
        var editor = new WinRichEditBox
        {
            Width = 240,
            MinHeight = 120,
            PlaceholderText = "Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua.",
        };
        return new[]
        {
            new GalleryExampleSpec("Using ToggleSplitButton to control bulleted list functionality in RichEditBox", toggle, Options: editor, Source: "<ToggleSplitButton Content=\"&#xE8B8;\"><ToggleSplitButton.Flyout><MenuFlyout>...</MenuFlyout></ToggleSplitButton.Flyout></ToggleSplitButton>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> AppBarToggleButtonPage()
    {
        WinAppBarToggleButton Button(string label, WinIconElement icon)
        {
            var button = new WinAppBarToggleButton { Label = label, Icon = icon };
            if (icon is FontIcon font)
                font.Bind(WinIconElement.ForegroundProperty, new global::Avalonia.Data.Binding(nameof(WinAppBarToggleButton.Foreground)) { Source = button });
            return button;
        }
        var symbol = Button("SymbolIcon", new SymbolIcon { Symbol = Symbol.Camera });
        var bitmap = Button("BitmapIcon", new BitmapIcon { ShowAsMonochrome = false, UriSource = new Uri(AssetRoot + "Home/AppIcon.png") });
        var font = Button("FontIcon", new FontIcon { Glyph = "\uE8B8" });
        var path = Button("PathIcon", new WinPathIcon { Data = Geometry.Parse("M 2,2 L 14,8 L 2,14 Z") });
        path.IsThreeState = true;
        static TextBlock State(WinAppBarToggleButton button)
        {
            var output = new TextBlock { Text = "IsChecked = False" };
            button.IsCheckedChanged += (_, _) => output.Text = $"IsChecked = {button.IsChecked?.ToString() ?? "Indeterminate"}";
            return output;
        }
        return new[]
        {
            new GalleryExampleSpec("An AppBarToggleButton with a symbol icon.", symbol, Output: State(symbol), Source: "<AppBarToggleButton Label=\"SymbolIcon\" Icon=\"Camera\" />"),
            new GalleryExampleSpec("An AppBarToggleButton with a bitmap icon.", bitmap, Output: State(bitmap), Source: "<AppBarToggleButton Label=\"BitmapIcon\">...</AppBarToggleButton>"),
            new GalleryExampleSpec("An AppBarToggleButton with a font icon.", font, Output: State(font), Source: "<AppBarToggleButton Label=\"FontIcon\">...</AppBarToggleButton>"),
            new GalleryExampleSpec("A three-state AppBarToggleButton with a path icon.", path, Output: State(path), Source: "<AppBarToggleButton IsThreeState=\"True\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> MenuFlyoutPage()
    {
        static WinMenuFlyout Menu() => new()
        {
            Placement = WinUI.Avalonia.Controls.Primitives.FlyoutPlacementMode.Bottom,
            ShouldConstrainToRootBounds = true
        };

        static TextBlock Monitor(WinMenuFlyout menu)
        {
            var status = OutputText("Select a command");
            void Observe(ItemsControl parent)
            {
                foreach (var child in parent.Items)
                    if (child is WinMenuFlyoutItem nested) Attach(nested);
            }
            void Attach(WinMenuFlyoutItem item)
            {
                item.Click += (_, args) =>
                {
                    if (!ReferenceEquals(args.Source, item)) return;
                    status.Text = item is ToggleMenuFlyoutItem ? $"{item.Text}: {(item.IsChecked ? "On" : "Off")}" : item.Text;
                };
                Observe(item);
            }
            foreach (var value in menu.Items)
                if (value is WinMenuFlyoutItem item) Attach(item);
            return status;
        }

        var appBar = new WinAppBarButton { Label = "Sort", Icon = new SymbolIcon { Symbol = Symbol.Sort } };
        var menu = Menu();
        menu.Items.Add(new WinMenuFlyoutItem { Text = "Sort by name" });
        menu.Items.Add(new WinMenuFlyoutItem { Text = "Sort by date" });
        appBar.Flyout = menu;

        var optionsButton = new Button { Content = "Options" };
        var optionsMenu = Menu();
        optionsMenu.Items.Add(new ToggleMenuFlyoutItem { Text = "Show line numbers" });
        optionsMenu.Items.Add(new ToggleMenuFlyoutItem { Text = "Word wrap", IsChecked = true });
        optionsMenu.Items.Add(new WinMenuFlyoutSeparator());
        optionsMenu.Items.Add(new WinUI.Avalonia.Controls.ToggleMenuFlyoutItem { Text = "Highlight current line", IsChecked = true });
        optionsButton.Flyout = optionsMenu;

        var fileButton = new Button { Content = "File Options" };
        var fileMenu = Menu();
        var sub = new WinMenuFlyoutSubItem { Text = "Open with" };
        sub.Items.Add(new WinMenuFlyoutItem { Text = "Notepad" });
        sub.Items.Add(new WinMenuFlyoutItem { Text = "Visual Studio" });
        fileMenu.Items.Add(sub);
        fileMenu.Items.Add(new WinMenuFlyoutSeparator());
        fileMenu.Items.Add(new WinMenuFlyoutItem { Text = "Save" });
        fileButton.Flyout = fileMenu;

        var splitButton = new Button { Content = "Split Menu" };
        var splitMenu = Menu();
        splitMenu.Items.Add(new SplitMenuFlyoutItem
        {
            Text = "Paste", Icon = new SymbolIcon { Symbol = Symbol.Paste },
            Items =
            {
                new WinMenuFlyoutItem { Text = "Paste as plain text" },
                new WinMenuFlyoutItem { Text = "Paste with formatting" }
            }
        });
        splitMenu.Items.Add(new WinMenuFlyoutItem { Text = "Copy", Icon = new SymbolIcon { Symbol = Symbol.Copy } });
        splitButton.Flyout = splitMenu;

        var iconsButton = new Button { Content = "Icons" };
        var iconsMenu = Menu();
        iconsMenu.Items.Add(new WinMenuFlyoutItem { Text = "Cut", Icon = new FontIcon { Glyph = "\uE8C6", FontSize = 16 } });
        iconsMenu.Items.Add(new WinMenuFlyoutItem { Text = "Copy", Icon = new FontIcon { Glyph = "\uE8C8", FontSize = 16 } });
        iconsMenu.Items.Add(new WinMenuFlyoutItem { Text = "Paste", Icon = new FontIcon { Glyph = "\uE77F", FontSize = 16 } });
        iconsButton.Flyout = iconsMenu;

        var keyboardButton = new Button { Content = "Keyboard accelerators" };
        var keyboardMenu = Menu();
        var saveItem = new WinMenuFlyoutItem { Text = "Save", Icon = new SymbolIcon { Symbol = Symbol.Save } };
        saveItem.KeyboardAccelerators.Add(new WinUI.Avalonia.Controls.KeyboardAccelerator
        {
            Key = global::Avalonia.Input.Key.S,
            Modifiers = global::Avalonia.Input.KeyModifiers.Control,
        });
        var copyItem = new WinMenuFlyoutItem { Text = "Copy", Icon = new SymbolIcon { Symbol = Symbol.Copy } };
        copyItem.KeyboardAccelerators.Add(new WinUI.Avalonia.Controls.KeyboardAccelerator
        {
            Key = global::Avalonia.Input.Key.C,
            Modifiers = global::Avalonia.Input.KeyModifiers.Control,
        });
        var deleteItem = new WinMenuFlyoutItem { Text = "Delete", Icon = new SymbolIcon { Symbol = Symbol.Delete } };
        deleteItem.KeyboardAccelerators.Add(new WinUI.Avalonia.Controls.KeyboardAccelerator
        {
            Key = global::Avalonia.Input.Key.Delete,
        });
        keyboardMenu.Items.Add(saveItem);
        keyboardMenu.Items.Add(copyItem);
        keyboardMenu.Items.Add(deleteItem);
        keyboardButton.Flyout = keyboardMenu;

        var radioButton = new Button { Content = "Radio items" };
        var radioMenu = Menu();
        radioMenu.Items.Add(new RadioMenuFlyoutItem { Text = "Landscape", GroupName = "OrientationGroup" });
        radioMenu.Items.Add(new RadioMenuFlyoutItem { Text = "Portrait", GroupName = "OrientationGroup", IsChecked = true });
        radioMenu.Items.Add(new WinMenuFlyoutSeparator());
        radioMenu.Items.Add(new RadioMenuFlyoutItem { Text = "Small icons", GroupName = "SizeGroup" });
        radioMenu.Items.Add(new RadioMenuFlyoutItem { Text = "Medium icons", GroupName = "SizeGroup", IsChecked = true });
        radioMenu.Items.Add(new RadioMenuFlyoutItem { Text = "Large icons", GroupName = "SizeGroup" });
        radioButton.Flyout = radioMenu;

        return new[]
        {
            new GalleryExampleSpec("An AppBarButton with a MenuFlyout.", appBar, Output: Monitor(menu), Source: "<AppBarButton Label=\"Sort\"><AppBarButton.Flyout><MenuFlyout>...</MenuFlyout></AppBarButton.Flyout></AppBarButton>"),
            new GalleryExampleSpec("A MenuFlyout with ToggleMenuFlyoutItems and MenuFlyoutSeparator.", optionsButton, Output: Monitor(optionsMenu), Source: "<Button Content=\"Options\"><Button.Flyout><MenuFlyout>...</MenuFlyout></Button.Flyout></Button>"),
            new GalleryExampleSpec("A MenuFlyout with cascading menus.", fileButton, Output: Monitor(fileMenu), Source: "<MenuFlyoutSubItem Text=\"Open with\">...</MenuFlyoutSubItem>"),
            new GalleryExampleSpec("A MenuFlyout with SplitMenuFlyoutItems.", splitButton, Output: Monitor(splitMenu), Source: "<SplitMenuFlyoutItem Text=\"Paste\"><MenuFlyoutItem Text=\"Paste as plain text\" /></SplitMenuFlyoutItem>"),
            new GalleryExampleSpec("A MenuFlyout with icons.", iconsButton, Output: Monitor(iconsMenu), Source: "<MenuFlyoutItem Text=\"Cut\"><MenuFlyoutItem.Icon><FontIcon Glyph=\"&#xE8C6;\" /></MenuFlyoutItem.Icon></MenuFlyoutItem>"),
            new GalleryExampleSpec("A MenuFlyout with icons and Keyboard Accelerators.", keyboardButton, Output: Monitor(keyboardMenu), Source: "<MenuFlyoutItem Text=\"Save\"><MenuFlyoutItem.KeyboardAccelerators><KeyboardAccelerator Key=\"S\" Modifiers=\"Control\" /></MenuFlyoutItem.KeyboardAccelerators></MenuFlyoutItem>"),
            new GalleryExampleSpec("A MenuFlyout with RadioMenuFlyoutItems", radioButton, Output: Monitor(radioMenu), Source: "<RadioMenuFlyoutItem GroupName=\"OrientationGroup\" Text=\"Portrait\" IsChecked=\"True\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> BreadcrumbBarPage()
    {
        var first = new WinBreadcrumbBar { HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var item in new[] { "Home", "Documents", "Design", "Northwind", "Images", "Folder1", "Folder2", "Folder3" })
            first.Items.Add(item);
        var second = new WinBreadcrumbBar { HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var item in new[] { "Home", "Folder1", "Folder2", "Folder3" })
            second.Items.Add(item);
        var reset = new Button { Content = "Reset sample" };
        return new[]
        {
            new GalleryExampleSpec("A BreadcrumbBar control", first, Source: "<BreadcrumbBar><BreadcrumbBar.Items>...</BreadcrumbBar.Items></BreadcrumbBar>"),
            new GalleryExampleSpec("BreadCrumbBar Control with Custom DataTemplate", second, Options: reset, Source: "<BreadcrumbBar.ItemTemplate><DataTemplate>...</DataTemplate></BreadcrumbBar.ItemTemplate>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> PivotPage()
    {
        var mail = new WinPivot { Title = "MAIL", HorizontalAlignment = HorizontalAlignment.Stretch };
        var messages = new[]
        {
            ("Lena Wu", "New photos for the travel journal", "10:26", true, false),
            ("Noah Silva", "Review the September layouts", "09:48", true, true),
            ("Sara Park", "Updated color profiles", "08:15", false, true)
        };
        foreach (var name in new[] { "All", "Unread", "Flagged" })
        {
            var list = new StackPanel { Spacing = 16, Margin = new Thickness(0, 18, 0, 14), MinHeight = 178 };
            foreach (var (sender, subject, time, unread, flagged) in messages)
            {
                if (name == "Unread" && !unread || name == "Flagged" && !flagged) continue;
                var avatar = new PersonPicture { DisplayName = sender, Width = 36, Height = 36 };
                var text = new StackPanel
                {
                    Spacing = 3,
                    Children =
                    {
                        new TextBlock { Text = sender, FontSize = 14, FontWeight = unread ? FontWeight.SemiBold : FontWeight.Normal },
                        new TextBlock { Text = subject, FontSize = 14, FontWeight = FontWeight.Normal,
                            TextTrimming = TextTrimming.CharacterEllipsis, Opacity = .76 }
                    }
                };
                var sent = new TextBlock { Text = time, FontSize = 12, FontWeight = FontWeight.Normal, Opacity = .72 };
                var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
                    ColumnSpacing = 14, Children = { avatar, text, sent } };
                Grid.SetColumn(text, 1);
                Grid.SetColumn(sent, 2);
                WinPivot.SetSlideInAnimationGroup(row, (PivotSlideInAnimationGroup)(list.Children.Count + 1));
                list.Children.Add(row);
            }
            mail.Items.Add(new WinPivotItem { Header = name, Content = list });
        }

        var locked = new CheckBox { Content = "Lock the selected view" };
        locked.IsCheckedChanged += (_, _) => mail.IsLocked = locked.IsChecked == true;
        var year = new WinPivot
        {
            Title = "YEAR IN REVIEW", MaxWidth = 560, HorizontalAlignment = HorizontalAlignment.Left,
            RightHeader = new TextBlock { Text = "2026", Margin = new Thickness(12, 0), VerticalAlignment = VerticalAlignment.Center }
        };
        var months = System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat.MonthNames;
        for (int i = 0; i < 12; i++)
        {
            var text = new TextBlock { Text = $"{months[i]}   /   {DateTime.DaysInMonth(2026, i + 1)} days",
                FontSize = 14, Margin = new Thickness(0, 16, 0, 12) };
            year.Items.Add(new WinPivotItem { Header = months[i], Content = text });
        }
        var loop = new CheckBox { Content = "Loop through the headers", IsChecked = true };
        loop.IsCheckedChanged += (_, _) => year.IsHeaderItemsCarouselEnabled = loop.IsChecked == true;
        return new[]
        {
            new GalleryExampleSpec("A basic pivot.", mail, Options: locked, OptionsBelow: true, StretchSample: true,
                Source: """<winui:Pivot Title="MAIL"><winui:PivotItem Header="All"><TextBlock Text="Inbox" /></winui:PivotItem></winui:Pivot>"""),
            new GalleryExampleSpec("Use the arrow keys or the header buttons to change months.", year,
                Options: loop, OptionsBelow: true, StretchSample: true,
                Source: """<winui:Pivot IsHeaderItemsCarouselEnabled="True" RightHeader="2026" ItemsSource="{Binding Months}" />""")
        };
    }

    internal static void ConfigureTabActions(WinTabView tabs)
    {
        var number = tabs.ItemCount;
        tabs.TabCloseRequested += (_, e) => tabs.RemoveTab(e.Tab);
        tabs.AddTabButtonClick += (_, _) =>
        {
            var name = $"Document {number++}";
            var tab = new WinTabViewItem
            {
                Header = name,
                IconSource = new SymbolIconSource { Symbol = Symbol.Document },
                Content = new TextBlock { Text = name, FontSize = 20, Margin = new Thickness(24) }
            };
            tabs.Items.Add(tab);
            tabs.SelectedItem = tab;
        };
    }

    private static Window CreateTabWindow()
    {
        var tabs = new WinTabView { CanReorderTabs = true, CanDragTabs = true, CanTearOutTabs = true };
        var window = new Window { Title = "TabView", Width = 900, Height = 600, Content = tabs };
        ConfigureTabActions(tabs);
        tabs.TabTearOutWindowRequested += (_, e) =>
        {
            var next = CreateTabWindow();
            next.Position = e.Position;
            e.NewWindowId = next;
        };
        tabs.TabTearOutRequested += (_, e) =>
        {
            if (e.NewWindowId.Content is not WinTabView destination) return;
            foreach (var tab in e.Tabs)
            {
                tabs.RemoveTab(tab);
                destination.Items.Add(tab);
            }
            destination.SelectedIndex = 0;
            e.NewWindowId.Show();
        };
        tabs.TabDragCompleted += (_, _) =>
        {
            if (tabs.ItemCount == 0) window.Close();
        };
        return window;
    }

    private sealed record TabDocument(string Name, string Text);

    private static IReadOnlyList<GalleryExampleSpec> TabViewPage()
    {
        var tabView = new WinTabView
        {
            MinHeight = 482,
            Margin = new Thickness(-12),
            TabWidthMode = TabViewWidthMode.SizeToContent,
            IsAddTabButtonVisible = true,
            CanReorderTabs = true,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        for (var i = 0; i < 3; i++)
        {
            var content = new Grid
            {
                Margin = new Thickness(12, 8, 12, 12),
                RowDefinitions = new RowDefinitions("*,Auto"),
            };
            var tiles = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("250,*,*"),
                RowDefinitions = new RowDefinitions("Auto,Auto"),
                ColumnSpacing = 8,
                RowSpacing = 8,
            };
            var accentTile = new Border { MinHeight = 308 };
            accentTile.Bind(Border.BackgroundProperty,
                new DynamicResourceExtension("AccentFillColorDefaultBrush"));
            Grid.SetRowSpan(accentTile, 2);
            tiles.Children.Add(accentTile);
            for (var j = 0; j < 4; j++)
            {
                var tile = new Border
                {
                    MinHeight = 150,
                    Background = new SolidColorBrush(Color.Parse((j == 0 || j == 3) ? "#A9A9A9" : "#D3D3D3")),
                };
                Grid.SetRow(tile, j / 2);
                Grid.SetColumn(tile, 1 + j % 2);
                tiles.Children.Add(tile);
            }
            var body = new TextBlock
            {
                Text = "Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua. Ut enim ad minim veniam, quis nostrud exercitation ullamco laboris nisi ut aliquip ex ea commodo consequat. Duis aute irure dolor in reprehenderit in voluptate velit esse cillum dolore eu fugiat nulla pariatur. Excepteur sint occaecat cupidatat non proident, sunt in culpa qui officia deserunt mollit anim id est laborum.",
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 20,
                Margin = new Thickness(0, 22, 0, 0),
            };
            Grid.SetRow(body, 1);
            content.Children.Add(tiles);
            content.Children.Add(body);
            tabView.Items.Add(new WinTabViewItem
            {
                Header = $"Document {i}",
                Content = content,
                IconSource = new SymbolIconSource { Symbol = Symbol.Document },
                IsClosable = true,
            });
        }
        tabView.SelectedIndex = 0;
        var output = OutputText("");
        ConfigureTabActions(tabView);
        void Report() => output.Text = $"Tabs: {tabView.ItemCount}\nSelectedIndex: {tabView.SelectedIndex}\nSelectedItem: {(tabView.SelectedItem as WinTabViewItem)?.Header ?? "None"}";
        tabView.TabItemsChanged += (_, _) => Report();
        tabView.SelectionChanged += (_, _) => Report();
        Report();

        static WinTabView SimpleTabs(params string[] headers)
        {
            var view = new WinTabView
            {
                MinHeight = 320,
                Width = 640,
                IsAddTabButtonVisible = false,
            };
            foreach (var header in headers)
            {
                view.Items.Add(new WinTabViewItem
                {
                    Header = header,
                    Content = new TextBlock { Text = $"{header} content", Margin = new Thickness(16), FontSize = 16 },
                    IsClosable = true,
                });
            }
            view.SelectedIndex = 0;
            ConfigureTabActions(view);
            return view;
        }

        var markup = SimpleTabs("Home", "Document 1", "Document 2");

        var bindingView = new WinTabView
        {
            MinHeight = 320,
            Width = 640,
            IsAddTabButtonVisible = false,
        };
        var documents = new System.Collections.ObjectModel.ObservableCollection<TabDocument>
        {
            new("MyData Doc 0", "Bound content 0"),
            new("MyData Doc 1", "Bound content 1"),
            new("MyData Doc 2", "Bound content 2")
        };
        bindingView.TabItemTemplate = new global::Avalonia.Controls.Templates.FuncDataTemplate<TabDocument>(
            (doc, _) => new WinTabViewItem
            {
                Header = doc.Name,
                Content = new TextBlock { Text = doc.Text, Margin = new Thickness(16), FontSize = 16 }
            });
        bindingView.TabItemsSource = documents;
        bindingView.TabCloseRequested += (_, e) =>
        {
            if (e.Item is TabDocument doc) documents.Remove(doc);
        };
        bindingView.SelectedIndex = 0;

        var keyboardView = SimpleTabs("Home", "Document 1", "Document 2");
        keyboardView.IsAddTabButtonVisible = true;
        keyboardView.TabStripHeader = new TextBlock
        {
            Text = "Ctrl+T opens a new tab\nCtrl+W closes the selected tab\nCtrl+1 to Ctrl+8 selects that tab\nCtrl+9 selects the last tab",
            Margin = new Thickness(8),
            FontSize = 12,
            Opacity = 0.8,
        };

        var customView = SimpleTabs("Home", "Tab 2 Has Longer Text", "Third Tab");
        customView.TabWidthMode = TabViewWidthMode.SizeToContent;
        customView.TabStripHeader = new TextBlock { Text = "TabStripHeader Content", Margin = new Thickness(12, 6, 12, 6), VerticalAlignment = VerticalAlignment.Center };
        customView.TabStripFooter = new TextBlock { Text = "TabStripFooter Content", Margin = new Thickness(12, 6, 12, 6), VerticalAlignment = VerticalAlignment.Center, Opacity = 0.7 };

        var widthView = SimpleTabs("Home", "Tab 2 Has Longer Text", "Third Tab");
        widthView.Width = 440;
        widthView.TabWidthMode = TabViewWidthMode.SizeToContent;
        widthView.Items[0] = new WinTabViewItem { Header = "Home", IconSource = new SymbolIconSource { Symbol = Symbol.Home }, Content = new TextBlock { Text = "Home content", Margin = new Thickness(16) }, IsClosable = true };
        widthView.Items[1] = new WinTabViewItem { Header = "Tab 2 Has Longer Text", IconSource = new SymbolIconSource { Symbol = Symbol.Document }, Content = new TextBlock { Text = "Document content", Margin = new Thickness(16) }, IsClosable = true };
        widthView.Items[2] = new WinTabViewItem { Header = "Third Tab", IconSource = new SymbolIconSource { Symbol = Symbol.Setting }, Content = new TextBlock { Text = "Settings content", Margin = new Thickness(16) }, IsClosable = true };
        widthView.SelectedIndex = 0;
        var widthModeCombo = new WinUI.Avalonia.Controls.ComboBox
        {
            SelectedIndex = 0,
            Width = 160,
            ItemsSource = new[] { "SizeToContent", "Equal", "Compact" },
        };
        widthModeCombo.SelectionChanged += (_, _) =>
        {
            widthView.TabWidthMode = widthModeCombo.SelectedIndex switch
            {
                1 => TabViewWidthMode.Equal,
                2 => TabViewWidthMode.Compact,
                _ => TabViewWidthMode.SizeToContent,
            };
        };
        var widthOptions = new StackPanel { Width = 220, Spacing = 8, Children = { new TextBlock { Text = "TabWidthBehavior", TextWrapping = TextWrapping.Wrap }, widthModeCombo } };

        var closeView = SimpleTabs("Home", "Document 1", "Document 2");
        closeView.Width = 440;
        closeView.CloseButtonOverlayMode = TabCloseButtonOverlayMode.Always;
        var closeModeCombo = new WinUI.Avalonia.Controls.ComboBox
        {
            SelectedIndex = 0,
            Width = 160,
            ItemsSource = new[] { "Always", "OnPointerOver", "Auto" },
        };
        closeModeCombo.SelectionChanged += (_, _) =>
        {
            closeView.CloseButtonOverlayMode = closeModeCombo.SelectedIndex switch
            {
                1 => TabCloseButtonOverlayMode.OnPointerOver,
                2 => TabCloseButtonOverlayMode.Auto,
                _ => TabCloseButtonOverlayMode.Always,
            };
        };
        var closeOptions = new StackPanel { Width = 220, Spacing = 8, Children = { new TextBlock { Text = "TabViewItem CloseButtonOverlayMode", TextWrapping = TextWrapping.Wrap }, closeModeCombo } };

        var colorView = new WinTabView { MinHeight = 320, Width = 640, IsAddTabButtonVisible = false, TabWidthMode = TabViewWidthMode.SizeToContent };
        colorView.Items.Add(new WinTabViewItem { Header = "Red", IconSource = new FontIconSource { Glyph = "\uE8B8", Foreground = new SolidColorBrush(Color.Parse("#C42B1C")) }, Content = new TextBlock { Text = "Red icon", Margin = new Thickness(16) } });
        colorView.Items.Add(new WinTabViewItem { Header = "Green", IconSource = new FontIconSource { Glyph = "\uE8B8", Foreground = new SolidColorBrush(Color.Parse("#0F7B0F")) }, Content = new TextBlock { Text = "Green icon", Margin = new Thickness(16) } });
        colorView.Items.Add(new WinTabViewItem { Header = "Blue", IconSource = new FontIconSource { Glyph = "\uE8B8", Foreground = new SolidColorBrush(Color.Parse("#0067C0")) }, Content = new TextBlock { Text = "Blue icon", Margin = new Thickness(16) } });
        colorView.SelectedIndex = 0;
        ConfigureTabActions(colorView);

        var accentView = SimpleTabs("Home", "Document 1", "Document 2");
        accentView.Width = 640;
        accentView.Resources["TabViewBackground"] = new SolidColorBrush(Color.Parse("#0F548C"));
        accentView.SelectedIndex = 0;

        var launchButton = new Button { Content = "Launch TabView window" };
        launchButton.Click += (_, _) =>
        {
            var window = CreateTabWindow();
            var windowTabs = (WinTabView)window.Content!;
            for (var index = 0; index < 2; index++)
                windowTabs.Items.Add(new WinTabViewItem
                {
                    Header = $"Welcome {index + 1}",
                    Content = new TextBlock { Text = "Drag a tab to another window, or drop it outside to open a new window.", Margin = new Thickness(24), TextWrapping = TextWrapping.Wrap }
                });
            windowTabs.SelectedIndex = 0;
            window.Show();
        };

        return new[]
        {
            new GalleryExampleSpec("A TabView with support for adding, closing, and rearranging tabs", tabView, Output: output, StretchSample: true, Source: "<TabView IsAddTabButtonVisible=\"True\" CanReorderTabs=\"True\"><TabViewItem Header=\"Document 0\" /></TabView>"),
            new GalleryExampleSpec("A TabView with TabViewItems defined in markup", markup, Source: "<TabView><TabViewItem Header=\"Home\" /><TabViewItem Header=\"Document 1\" /></TabView>"),
            new GalleryExampleSpec("A TabView bound to a collection of MyData objects", bindingView, Source: "<TabView TabItemsSource=\"{x:Bind Data}\"><TabView.TabItemTemplate><DataTemplate x:DataType=\"local:MyData\">...</DataTemplate></TabView.TabItemTemplate></TabView>"),
            new GalleryExampleSpec("A TabView with keyboarding support", keyboardView, Source: "<TabView><TabView.KeyboardAccelerators><KeyboardAccelerator Key=\"T\" Modifiers=\"Control\" /></TabView.KeyboardAccelerators></TabView>"),
            new GalleryExampleSpec("You can put custom content in TabStripHeader and TabStripFooter", customView, Source: "<TabView><TabView.TabStripHeader><TextBlock Text=\"TabStripHeader Content\" /></TabView.TabStripHeader></TabView>"),
            new GalleryExampleSpec("Tab widths can either be equally sized, sized to the content of the tab, or sized to only show the icon when unselected", widthView, Options: widthOptions, Source: "<TabView TabWidthMode=\"SizeToContent\" />"),
            new GalleryExampleSpec("The close button can be persistent or only visible on hover", closeView, Options: closeOptions, Source: "<TabView CloseButtonOverlayMode=\"Always\" />"),
            new GalleryExampleSpec("TabView with color tab icons", colorView, Source: "<TabViewItem.IconSource><FontIconSource Glyph=\"&#xE8B8;\" Foreground=\"Red\" /></TabViewItem.IconSource>"),
            new GalleryExampleSpec("A TabView with accent colored TabStrip background", accentView, Source: "<TabView.Resources><SolidColorBrush x:Key=\"TabViewBackground\" Color=\"{ThemeResource SystemAccentColorDark2}\" /></TabView.Resources>"),
            new GalleryExampleSpec("Complete TabView windowing sample", launchButton, Source: "<Button Content=\"Launch TabView window\" Click=\"Launch_Click\" />"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> SwipeControlPage()
    {
        Border Card(string text)
        {
            var card = new Border
            {
                MaxWidth = 620,
                Height = 80,
                BorderThickness = new Thickness(1),
                Child = new TextBlock
                {
                    Text = text,
                    FontSize = 16,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            };
            card.Bind(Border.BackgroundProperty, new DynamicResourceExtension("CardBackgroundFillColorDefaultBrush"));
            card.Bind(Border.BorderBrushProperty, new DynamicResourceExtension("CardStrokeColorDefaultBrush"));
            card.Child.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("TextFillColorPrimaryBrush"));
            return card;
        }
        SwipeItem Action(string text, string glyph, Color background) => new()
        {
            Text = text,
            IconSource = new FontIconSource { Glyph = glyph, FontSize = 16 },
            Background = new SolidColorBrush(background),
            Foreground = Brushes.White,
        };

        var rightItems = new SwipeItems { Mode = SwipeMode.Reveal };
        rightItems.Add(Action("Flag", "\uE7C1", Color.Parse("#C42B1C")));
        rightItems.Add(Action("Unmark", "\uE8D3", Color.Parse("#4CC2FF")));
        var reveal = new SwipeControl
        {
            Width = 620,
            Height = 80,
            Content = Card("Swipe left to reveal actions"),
            RightItems = rightItems,
        };

        var leftItems = new SwipeItems { Mode = SwipeMode.Execute };
        leftItems.Add(Action("Archive", "\uE7B8", Color.Parse("#0067C0")));
        var execute = new SwipeControl
        {
            Width = 620,
            Height = 80,
            Content = Card("Swipe right to archive"),
            LeftItems = leftItems,
        };

        var list = new WinUI.Avalonia.Controls.ListView { Height = 360, Width = 620 };
        var remaining = OutputText("Items remaining: 5");
        for (var i = 0; i < 5; i++)
        {
            var itemRight = new SwipeItems { Mode = SwipeMode.Reveal };
            itemRight.Add(Action("Delete", "\uE74D", Color.Parse("#C42B1C")));
            itemRight.Add(Action("Archive", "\uE7B8", Color.Parse("#0067C0")));
            foreach (var item in itemRight)
                item.Invoked += (_, args) =>
                {
                    list.Items.Remove(args.SwipeControl);
                    remaining.Text = $"{item.Text}: {list.Items.Count} items remaining";
                };
            list.Items.Add(new SwipeControl
            {
                MinHeight = 56,
                Content = new TextBlock { Text = $"Swipe Item {i + 1}", FontSize = 16, Margin = new Thickness(16, 0) },
                RightItems = itemRight,
            });
        }

        var gradient = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.Parse("#0067C0"), 0),
                new GradientStop(Color.Parse("#8764B8"), 0.5),
                new GradientStop(Color.Parse("#C42B1C"), 1),
            },
        };
        var gradientItems = new SwipeItems { Mode = SwipeMode.Reveal };
        gradientItems.Add(Action("Flag", "\uE7C1", Color.Parse("#C42B1C")));
        var gradientContent = Card("Gradient Background");
        gradientContent.Background = gradient;
        var gradientSwipe = new SwipeControl
        {
            Width = 620,
            Height = 80,
            Content = gradientContent,
            RightItems = gradientItems,
        };

        var iconItems = new SwipeItems { Mode = SwipeMode.Reveal };
        iconItems.Add(Action("Lock", "\uE72E", Color.Parse("#0067C0")));
        iconItems.Add(Action("Coffee", "\uE7F4", Color.Parse("#8764B8")));
        var customIcons = new SwipeControl
        {
            Width = 620,
            Height = 80,
            Content = Card("Custom icons"),
            RightItems = iconItems,
        };

        var vertical = new SwipeControl
        {
            Width = 620,
            Height = 128,
            Content = Card("Swipe down to pin or up to archive"),
            TopItems = new SwipeItems { Action("Pin", "\uE718", Color.Parse("#0067C0")) },
            BottomItems = new SwipeItems { Mode = SwipeMode.Execute }
        };
        vertical.BottomItems.Add(Action("Archive", "\uE7B8", Color.Parse("#8764B8")));

        static TextBlock Feedback(params SwipeItems[] groups)
        {
            var result = OutputText("No action selected");
            var count = 0;
            foreach (var group in groups)
                foreach (var action in group)
                    action.Invoked += (_, _) => result.Text = $"Last action: {action.Text} ({++count})";
            return result;
        }

        return new[]
        {
            new GalleryExampleSpec("Swipe left to reveal actions", reveal, Output: Feedback(rightItems), Source: "<SwipeControl><SwipeControl.RightItems><SwipeItems><SwipeItem Text=\"Flag\" /><SwipeItem Text=\"Unmark\" /></SwipeItems></SwipeControl.RightItems></SwipeControl>"),
            new GalleryExampleSpec("Swipe right to archive", execute, Output: Feedback(leftItems), Source: "<SwipeControl><SwipeControl.LeftItems><SwipeItems Mode=\"Execute\"><SwipeItem Text=\"Archive\" /></SwipeItems></SwipeControl.LeftItems></SwipeControl>"),
            new GalleryExampleSpec("Swipe down to reveal an action or up to execute it", vertical, Output: Feedback(vertical.TopItems, vertical.BottomItems), Source: "<SwipeControl>\n  <SwipeControl.TopItems><SwipeItems><SwipeItem Text=\"Pin\" /></SwipeItems></SwipeControl.TopItems>\n  <SwipeControl.BottomItems><SwipeItems Mode=\"Execute\"><SwipeItem Text=\"Archive\" /></SwipeItems></SwipeControl.BottomItems>\n</SwipeControl>"),
            new GalleryExampleSpec("Custom Swipe in a ListView", list, Output: remaining, Source: "<ListViewItem><SwipeControl>...</SwipeControl></ListViewItem>"),
            new GalleryExampleSpec("Gradient background", gradientSwipe, Output: Feedback(gradientItems), Source: "<SwipeControl Background=\"LinearGradientBrush\">...</SwipeControl>"),
            new GalleryExampleSpec("Custom icons", customIcons, Output: Feedback(iconItems), Source: "<SwipeItem Text=\"Lock\"><SwipeItem.IconSource><FontIconSource Glyph=\"&#xE72E;\" /></SwipeItem.IconSource></SwipeItem>"),
        };
    }

    private static IReadOnlyList<GalleryExampleSpec> CommandPages(string id)
    {
        if (id == "standarduicommand")
        {
            var command = new StandardUICommand(StandardUICommandKind.Delete);
            var menuBar = new WinUI.Avalonia.Controls.MenuBar();
            foreach (var title in new[] { "File", "Edit", "Help" })
            {
                var menu = new WinUI.Avalonia.Controls.MenuBarItem { Title = title };
                menu.Items.Add(new WinMenuFlyoutItem { Text = "Delete", Command = command, CommandParameter = title });
                menuBar.Items.Add(menu);
            }
            var list = new WinUI.Avalonia.Controls.ListView
            {
                Height = 560,
                FontSize = 20,
                ItemsSource = System.Linq.Enumerable.Range(0, 14).Select(i => $"List item {i}").ToArray(),
            };
            var listMenu = new WinMenuFlyout();
            listMenu.Items.Add(new WinMenuFlyoutItem { Text = "Delete", Command = command });
            list.ContextFlyout = listMenu;
            var notes = T("StandardUICommand allows the sharing of the UX associated with a command. In this instance we are using a StandardUICommand to quickly place the delete command in multiple controls. The StandardUICommand contains the icon, label, keyboard shortcut, and a description.", secondary: true);
            notes.Width = 740;
            var sample = new StackPanel
            {
                Spacing = 12,
                Children = { notes, menuBar, list },
            };
            return new[]
            {
                new GalleryExampleSpec("Exposing a command in multiple controls using StandardUICommand", sample, Source: "<StandardUICommand x:Name=\"DeleteCommand\" Kind=\"Delete\" />\n<AppBarButton Command=\"{x:Bind DeleteCommand}\" />"),
            };
        }

        var custom = new XamlUICommand
        {
            Label = "Custom XamlUICommand",
            Description = "A reusable command.",
            IconSource = new SymbolIconSource { Symbol = Symbol.Favorite },
        };
        var button = new WinAppBarButton
        {
            Command = custom,
            Label = custom.Label,
            Icon = custom.IconSource?.CreateIconElement(),
            Width = 80,
            Height = 80,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        var explanation = T("XamlUICommand allows the sharing of the UX associated with a command. In this instance we create a simple Custom Command with a label, icon, shortcut, and description. It's defined as a resource and could be used in many controls, like this AppBarButton. The button (and other controls) automatically gets all these UI properties, without the need to define the properties again.", secondary: true);
        explanation.Width = 740;
        var customSample = new StackPanel
        {
            Spacing = 16,
            Children = { explanation, button },
        };
        return new[]
        {
            new GalleryExampleSpec("Creating a reusable command with XamlUICommand", customSample, Source: "<XamlUICommand x:Name=\"CustomCommand\" Label=\"Custom XamlUICommand\">\n  <XamlUICommand.IconSource><SymbolIconSource Symbol=\"Favorite\" /></XamlUICommand.IconSource>\n</XamlUICommand>"),
        };
    }
    private sealed class ColorToBrushConverter : global::Avalonia.Data.Converters.IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
            => value is Color color ? new SolidColorBrush(color) : null;

        public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
            => value is ISolidColorBrush brush ? brush.Color : null;
    }

}
