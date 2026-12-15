using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace WinUI.Avalonia.Gallery;

public sealed record GalleryItemInfo(string Id, string Title, string Subtitle, string Icon, string Image, bool IsNew, bool IsUpdated);
public sealed record GalleryGroupInfo(string Id, string Title, string Icon, IReadOnlyList<GalleryItemInfo> Items);

public static class GalleryCatalog
{
    public static IReadOnlyList<GalleryGroupInfo> Groups { get; } = new GalleryGroupInfo[]
    {
        new("buttons", "Basic input", "\uE73A", new GalleryItemInfo[]
        {
            new("button", "Button", "A control that responds to user input and raises a Click event.", "\uE71A", "Button.png", false, false),
            new("checkbox", "CheckBox", "A control that a user can select or clear.", "\uE73D", "Checkbox.png", false, false),
            new("colorpicker", "ColorPicker", "A control that displays a selectable color spectrum.", "\uEF3C", "ColorPicker.png", false, false),
            new("combobox", "ComboBox", "A drop-down list of items a user can select from.", "\uE7FB", "ComboBox.png", false, false),
            new("dropdownbutton", "DropDownButton", "A button that displays a flyout of choices when clicked.", "\uE70D", "DropDownButton.png", false, false),
            new("hyperlinkbutton", "HyperlinkButton", "A button that appears as hyperlink text, and can navigate to a URI or handle a Click event.", "\uE71B", "HyperlinkButton.png", false, false),
            new("radiobutton", "RadioButton", "A control that allows a user to select a single option from a group of options.", "\uECCB", "RadioButton.png", false, false),
            new("radiobuttons", "RadioButtons", "Manage a group of related choices with one selection.", "\uE8A5", "RadioButton.png", true, false),
            new("rating", "RatingControl", "Rate something 1 to 5 stars.", "\uE734", "RatingControl.png", false, false),
            new("repeatbutton", "RepeatButton", "A button that raises its Click event repeatedly from the time it's pressed until it's released.", "\uE8AB", "RepeatButton.png", false, false),
            new("slider", "Slider", "A control that lets the user select from a range of values by moving a Thumb control along a track.", "\uE9E9", "Slider.png", false, false),
            new("splitbutton", "SplitButton", "A two-part button that displays a flyout when its secondary part is clicked.", "\uE90D", "SplitButton.png", false, false),
            new("togglebutton", "ToggleButton", "A button that can be switched between two states like a CheckBox.", "\uEF1F", "ToggleButton.png", false, false),
            new("togglesplitbutton", "ToggleSplitButton", "A version of the SplitButton where the activation target toggles on/off.", "\uE90D", "ToggleSplitButton.png", false, false),
            new("toggleswitch", "ToggleSwitch", "A switch that can be toggled between 2 states.", "\uF19F", "ToggleSwitch.png", false, false),
        }),
        new("collections", "Collections", "\uE80A", new GalleryItemInfo[]
        {
            new("flipview", "FlipView", "Presents a collection of items that the user can flip through, one item at a time.", "\uF1CB", "FlipView.png", false, false),
            new("gridview", "GridView", "A control that presents a collection of items in rows and columns.", "\uF0E2", "GridView.png", false, false),
            new("itemsrepeater", "ItemsRepeater", "A flexible, primitive control for data-driven layouts.", "\uE8FD", "ListView.png", false, false),
            new("itemsview", "ItemsView", "A control that presents a collection of items using various layouts.", "\uF0E2", "ItemsView.png", false, false),
            new("listview", "ListView", "A control that presents a collection of items in a vertical list.", "\uE8FD", "ListView.png", false, false),
            new("pulltorefresh", "PullToRefresh", "Provides the ability to pull on a collection of items in a list/grid to refresh the contents of the collection.", "\uE72C", "PullToRefresh.png", false, false),
            new("tableview", "TableView", "Display and edit rows of data with sorting, grouping and filtering.", "\uE80A", "GridView.png", true, false),
            new("chart", "Chart", "Compare data across a series of categories.", "\uE9D9", "Line.png", true, false),
            new("treeview", "TreeView", "The TreeView control is a hierarchical list pattern with expanding and collapsing nodes that contain nested items.", "\uED41", "TreeView.png", false, false),
        }),
        new("dateandtime", "Date & time", "\uEC92", new GalleryItemInfo[]
        {
            new("calendardatepicker", "CalendarDatePicker", "A control that lets users pick a date value using a calendar.", "\uE787", "CalendarDatePicker.png", false, false),
            new("calendarview", "CalendarView", "A control that presents a calendar for a user to choose a date from.", "\uF763", "CalendarView.png", false, false),
            new("datepicker", "DatePicker", "A control that lets a user pick a date value.", "\uE8BF", "DatePicker.png", false, false),
            new("timepicker", "TimePicker", "A configurable control that lets a user pick a time value.", "\uE823", "TimePicker.png", false, false),
        }),
        new("dialogsandflyouts", "Dialogs & flyouts", "\uE15F", new GalleryItemInfo[]
        {
            new("contentdialog", "ContentDialog", "A dialog box that can be customized to contain any XAML content.", "\uE8F2", "ContentDialog.png", false, false),
            new("pickerflyout", "PickerFlyout", "Choose a date, time, list of items or a custom value in a flyout.", "\uE8FD", "Flyout.png", false, false),
            new("flyout", "Flyout", "Shows contextual information and enables user interaction.", "\uE8A8", "Flyout.png", false, false),
            new("popup", "Popup", "A UI element displaying temporary content over existing interface.", "\uE7C4", "Popup.png", true, false),
            new("teachingtip", "TeachingTip", "A content-rich flyout for guiding users and enabling teaching moments.", "\uEC42", "TeachingTip.png", false, false),
        }),
        new("layout", "Layout", "\uE8A1", new GalleryItemInfo[]
        {
            new("border", "Border", "A container control that draws a boundary line, background, or both, around another object.", "\uE8A1", "Border.png", false, false),
            new("canvas", "Canvas", "A layout panel that supports absolute positioning of child elements relative to the top left corner of the canvas.", "\uE7C3", "Canvas.png", false, false),
            new("expander", "Expander", "A container with a header that can be expanded to show a body with more content.", "\uE8C4", "Expander.png", false, false),
            new("grid", "Grid", "A layout panel that supports arranging child elements in rows and columns.", "\uECA5", "Grid.png", false, false),
            new("layoutpanel", "LayoutPanel", "Switch the layout of child elements without recreating them.", "\uE8A1", "Grid.png", true, false),
            new("wrapgrid", "WrapGrid", "Arrange equal-size tiles in rows or columns.", "\uE8A1", "GridView.png", true, false),
            new("relativepanel", "RelativePanel", "A panel that uses relationships between elements to define layout.", "\uE8A1", "RelativePanel.png", false, false),
            new("twopaneview", "TwoPaneView", "Adapt a pair of views to the space available.", "\uE8A5", "Grid.png", true, false),
            new("splitview", "SplitView", "A container that has 2 content areas, with multiple display options for the pane.", "\uE8BC", "SplitView.png", false, false),
            new("settingscard", "SettingsCard", "Combine a setting with an icon, description and action.", "\uE8A5", "Expander.png", true, false),
            new("settingsexpander", "SettingsExpander", "Expand a section to show related settings.", "\uE8A5", "Expander.png", true, false),
            new("stackpanel", "StackPanel", "A layout panel that arranges child elements into a single line that can be oriented horizontally or vertically.", "\uE8FD", "StackPanel.png", false, false),
            new("variablesizedwrapgrid", "VariableSizedWrapGrid", "A layout panel that supports arranging child elements in rows and columns. Each child element can span multiple rows and columns.", "\uE8A9", "VariableSizedWrapGrid.png", false, false),
            new("viewbox", "Viewbox", "A container control that scales its content to a specified size.", "\uE8A7", "Viewbox.png", false, false),
        }),
        new("media", "Media", "\uE173", new GalleryItemInfo[]
        {
            new("swapchainpanel", "SwapChainPanel", "Render a graphics surface behind interactive controls.", "\uE7F4", "Canvas.png", true, false),
            new("mapcontrol", "MapControl", "Explore a map, display locations and respond to marker clicks.", "\uE707", "MapControl", true, false),
            new("webview2", "WebView2", "Host web content and exchange messages with a Windows browser.", "\uE774", "WebView2", true, false),
            new("captureelement", "Capture Element / Camera Preview", "A sample for doing a camera preview.", "\uE722", "CaptureElement.png", true, false),
            new("inkcanvas", "InkCanvas", "Draw with a mouse, touch or pen.", "\uE8A5", "Canvas.png", true, false),
            new("image", "Image", "A control to display image content.", "\uE8B9", "Image.png", false, false),
            new("mediaplayerelement", "MediaPlayerElement", "A control to display video and image content.", "\uE714", "MediaPlayerElement.png", false, false),
            new("personpicture", "PersonPicture", "Displays the picture of a person/contact.", "\uE77B", "PersonPicture.png", false, false),
        }),
        new("menusandtoolbars", "Menus & toolbars", "\uE74E", new GalleryItemInfo[]
        {
            new("appbar", "AppBar", "Show a compact or minimal bar of actions.", "\uE76F", "CommandBar.png", true, false),
            new("appbarbutton", "AppBarButton", "A button that's styled for use in a CommandBar.", "\uE76F", "AppBarButton.png", false, false),
            new("appbarseparator", "AppBarSeparator", "A vertical line that's used to visually separate groups of commands in an app bar.", "\uF464", "AppBarSeparator.png", false, false),
            new("toggleappbarbutton", "AppBarToggleButton", "A button that can be on, off, or indeterminate like a CheckBox, and is styled for use in an app bar or other specialized UI.", "\uE76F", "AppBarToggleButton.png", false, false),
            new("commandbar", "CommandBar", "A toolbar for displaying application-specific commands that handles layout and resizing of its contents.", "\uE76F", "CommandBar.png", false, false),
            new("commandbarflyout", "CommandBarFlyout", "A mini-toolbar displaying proactive commands, and an optional menu of commands.", "\uF0E2", "CommandBarFlyout.png", false, false),
            new("inktoolbar", "InkToolbar", "Choose stroke color and line width for an InkCanvas.", "\uE8A5", "CommandBar.png", true, false),
            new("menubar", "MenuBar", "A classic menu, allowing the display of MenuItems containing MenuFlyoutItems.", "\uE76F", "MenuBar.png", false, false),
            new("menuflyout", "MenuFlyout", "Shows a contextual list of simple commands or options.", "\uF0E2", "MenuFlyout.png", false, false),
            new("standarduicommand", "StandardUICommand", "A StandardUICommand is a built-in 'XamlUICommand' which represents a commonly used command, e.g. 'Save'.", "\uE756", "AppBarSeparator.png", false, false),
            new("swipecontrol", "SwipeControl", "Touch gesture for quick menu actions on items.", "\uE927", "SwipeControl.png", false, false),
            new("xamluicommand", "XamlUICommand", "An object which is used to define the look and feel of a given command.", "\uE756", "AppBarSeparator.png", false, false),
        }),
        new("motion", "Motion", "\uE945", new GalleryItemInfo[]
        {
            new("pagetransition", "Page Transitions", "Page transitions provide visual feedback about the relationship between pages.", "\uE8AB", "PageTransition.png", false, false),
            new("parallaxview", "ParallaxView", "A container control that provides the parallax effect when scrolling.", "\uE7F4", "ParallaxView.png", false, false),
        }),
        new("navigation", "Navigation", "\uE700", new GalleryItemInfo[]
        {
            new("breadcrumbbar", "BreadcrumbBar", "Shows the trail of navigation taken to the current location.", "\uE76C", "BreadcrumbBar.png", false, false),
            new("hub", "Hub", "Browse sections and navigate with interactive headers.", "\uE80F", "Pivot.png", true, false),
            new("navigationview", "NavigationView", "Common vertical layout for top-level areas of your app via a collapsible navigation menu.", "\uE700", "NavigationView.png", false, false),
            new("pagercontrol", "PagerControl", "Navigate between pages by number.", "\uE8A5", "PipsPager.png", true, false),
            new("pivot", "Pivot", "Presents information from different sources in a tabbed view.", "\uE8F9", "Pivot.png", false, false),
            new("selectorbar", "SelectorBar", "The SelectorBar control lets users select between different views, pages, or collections.", "\uE8AB", "Pivot.png", true, false),
            new("tabview", "TabView", "A control that displays a collection of tabs that can be used to display several documents.", "\uE7EA", "TabView.png", false, true),
        }),
        new("scrolling", "Scrolling", "\uE174", new GalleryItemInfo[]
        {
            new("annotatedscrollbar", "AnnotatedScrollBar", "Jump to labeled sections in a scrollable document.", "\uE8A5", "ScrollViewer.png", true, false),
            new("pipspager", "PipsPager", "A PipsPager allows the user to navigate through a paginated collection and is independent of the content shown.", "\uE712", "PipsPager.png", false, false),
            new("scrollview", "ScrollView", "A ScrollView lets a user scroll, pan, and zoom to see content that's larger than the viewable area.", "\uECE7", "ScrollView.png", false, false),
            new("scrollviewer", "ScrollViewer", "A container control that lets the user pan and zoom its content.", "\uEC8F", "ScrollViewer.png", false, false),
            new("semanticzoom", "SemanticZoom", "Lets the user zoom between two different views of a collection, making it easier to navigate through large collections of items.", "\uE773", "SemanticZoom.png", false, false),
        }),
        new("statusandinfo", "Status & info", "\uE8F2", new GalleryItemInfo[]
        {
            new("infobadge", "InfoBadge", "A non-intrusive UI to display notifications or bring focus to an area.", "\uEDAF", "InfoBadge.png", false, false),
            new("infobar", "InfoBar", "An inline message to display app-wide status change information.", "\uF167", "InfoBar.png", false, false),
            new("progressbar", "ProgressBar", "Shows the apps progress on a task, or that the app is performing ongoing work that doesn't block user interaction.", "\uE76F", "ProgressBar.png", false, false),
            new("progressring", "ProgressRing", "Shows the apps progress on a task, or that the app is performing ongoing work that does block user interaction.", "\uF16A", "ProgressRing.png", false, false),
            new("tooltip", "ToolTip", "Displays information for an element in a pop-up window.", "\uE946", "ToolTip.png", false, false),
        }),
        new("styles", "Styles", "\uE2B1", new GalleryItemInfo[]
        {
            new("acrylic", "AcrylicBrush", "A translucent material recommended for panel backgrounds.", "\uE790", "Acrylic.png", false, true),
            new("animatedicon", "AnimatedIcon", "An element that displays and controls an icon that animates when the user interacts with the control.", "\uE768", "AnimatedIcon.png", false, false),
            new("compactsizing", "Compact Sizing", "How to use a Resource Dictionary to enable compact sizing.", "\uE740", "CompactSizing.png", false, true),
            new("iconelement", "IconElement", "Represents icon controls that use different image types as its content.", "\uE8B9", "Image.png", false, false),
            new("line", "Line", "Draws a straight line between two points.", "\uE921", "Line.png", false, false),
            new("radialgradientbrush", "RadialGradientBrush", "A brush to show radial gradients.", "\uE790", "Canvas.png", false, false),
            new("systembackdrops", "System Backdrops (Mica/Acrylic)", "System backdrops, like Mica and Acrylic, for app windows.", "\uE790", "Acrylic.png", false, false),
            new("systembackdropelement", "SystemBackdropElement", "An element to host system backdrop materials.", "\uE790", "Acrylic.png", true, false),
            new("themeshadow", "ThemeShadow", "Adds a depth-aware shadow to UI elements using system lighting.", "\uE790", "ThemeShadow.png", true, false),
        }),
        new("text", "Text", "\uE8D2", new GalleryItemInfo[]
        {
            new("autosuggestbox", "AutoSuggestBox", "A control to provide suggestions as a user is typing.", "\uE721", "AutoSuggestBox.png", false, false),
            new("numberbox", "NumberBox", "A text control used for numeric input and evaluation of algebraic equations.", "\uF261", "NumberBox.png", false, false),
            new("passwordbox", "PasswordBox", "A control for entering passwords.", "\uE7B3", "PasswordBox.png", false, false),
            new("richeditbox", "RichEditBox", "A rich text editing control that supports formatted text, hyperlinks, and other rich content.", "\uE8D3", "RichEditBox.png", false, true),
            new("richtextblock", "RichTextBlock", "A control that displays formatted text, hyperlinks, inline images, and other rich content.", "\uE8D2", "RichTextBlock.png", false, false),
            new("textblock", "TextBlock", "A lightweight control for displaying small amounts of text.", "\uE8E4", "TextBlock.png", false, false),
            new("textbox", "TextBox", "A single-line or multi-line plain text field.", "\uE8AC", "TextBox.png", false, false),
        }),
        new("windowing", "Windowing", "\uE7C4", new GalleryItemInfo[]
        {
            new("createmultiplewindows", "Multiple windows", "Open and manage additional application windows.", "\uE8A7", "CreateMultipleWindows", false, false),
            new("titlebar", "TitleBar", "Customize the window title and caption buttons.", "\uE7C4", "TitleBar.png", false, true),
        }),
    };

    public static IReadOnlyList<GalleryItemInfo> Items { get; } = Groups.SelectMany(group => group.Items).ToArray();
    public static GalleryItemInfo? Find(string id) => Items.FirstOrDefault(item => item.Id == id);
    public static GalleryGroupInfo? FindGroup(string id) => Groups.FirstOrDefault(group => group.Id == id);
    public static string Version { get; } = typeof(GalleryCatalog).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
        ?? typeof(GalleryCatalog).Assembly.GetName().Version?.ToString() ?? string.Empty;
    public static string Title => "Avalonia WinUI Gallery";
    public static string Recent => "Recent";
    public static string Favorites => "Favorites";
    public static string RecentlyVisited => "Recently visited";
    public static string RecentlyUpdated => "Recently added or updated";
    public static string NoFavorites => "No favorites yet";
    public static string FavoritesDescription => "Favorite samples by clicking the star icon on the sample page.";
    public static GalleryItemInfo? FindSample(string id) =>
        Find(id) ?? (GallerySupplementalCatalog.Find(id) is { } item ? ToItem(item) : null);

    public static GalleryItemInfo ToItem(GallerySupplementalItem item) =>
        new(item.Id, item.Title, item.Subtitle, "\uE8A5", item.Id switch
        {
            "listbox" => "ListView.png",
            "colors" => "ColorPicker.png",
            "typography" => "TextBlock.png",
            "animatedvisualplayer" => "AnimatedIcon.png",
            _ => "Image.png"
        }, false, false);
    public static IReadOnlyList<string> RecentlyAddedIds { get; } = new[] { "mapcontrol", "webview2", "hub", "appbar", "commandbar", "annotatedscrollbar", "semanticzoom", "tableview", "chart", "captureelement" };
}