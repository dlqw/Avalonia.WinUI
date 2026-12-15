using System.Collections.Generic;

namespace WinUI.Avalonia.Gallery;

public static class GalleryPageDescriptions
{
    private static readonly Dictionary<string, string> Descriptions = new()
    {
        ["flipview"] = "The FlipView lets you flip through a collection of items, one item at a time. It's great for displaying images from a gallery or items in a product details page.",
        ["gridview"] = "The GridView lets people browse and select from a collection of items arranged in a grid layout.",
        ["itemsrepeater"] = "The ItemsRepeater is a light-weight control for displaying repeating data. It's highly customizable through flexible layout options and supports virtualizing layout. Use ItemsRepeater when you need more control over layout than what you get from a ListView or GridView.",
        ["itemsview"] = "The ItemsView control displays a collection of data items. It gives you a flexible way to lay out, select, and invoke items.",
        ["listview"] = "A ListView displays data in a vertical list with selection support.",
        ["treeview"] = "The TreeView control is a hierarchical list pattern with expanding and collapsing nodes that contain nested items.",
        ["dropdownbutton"] = "A DropDownButton is a button that displays a chevron as a visual indicator that it has an attached flyout that contains more options. It has the same behavior as a standard Button with a flyout; only the appearance is different.",
        ["splitbutton"] = "The SplitButton is a dropdown button, but with an addition execution hit target. It's used for scenarios where you want a user to be able to invoke a command or make a choice.",
        ["hyperlinkbutton"] = "A button that appears as a hyperlink.",
        ["radiobutton"] = "RadioButton controls let the user select one option from a set of mutually exclusive options. In contrast, CheckBox controls allow the user to select multiple options. Use RadioButton controls when there are 2-7 options, and ensure that only one option can be selected at a time.",
        ["rating"] = "The RatingControl allows users to view and set ratings that reflect degrees of satisfaction with content and services.",
        ["slider"] = "Use a Slider to let users set a value by moving a thumb along a track. A Slider is a good choice when you know that users think of the value as a relative quantity, not a numeric value.",
        ["timepicker"] = "Use a TimePicker to let users set a time in your app, for example to set a reminder. The TimePicker displays three controls for hour, minute, and AM/PM. These controls are easy to use with touch or mouse, and they can be styled and configured in several different ways.",
        ["datepicker"] = "Use a DatePicker to let users set a date in your app, for example to schedule an appointment. The DatePicker displays three controls for month, date, and year. These controls are easy to use with touch or mouse, and they can be styled and configured in several different ways.",
        ["toggleswitch"] = "Use ToggleSwitch controls to present users with exactly two mutually exclusive options (like on/off), where choosing an option results in an immediate commit. A toggle switch should have a single label.",
        ["listbox"] = "Use a ListBox when you want to present a list of items that users can select from.",
        ["expander"] = "The Expander control lets you show or hide less important content that's related to a piece of primary content that's always visible. Items contained in the Header are always visible. The user can expand and collapse the Content area to display the body content.",
        ["infobar"] = "Use an InfoBar control when a user should be informed of, acknowledge, or take action on a changed application state. By default the notification will remain in the content area until closed by the user but will not necessarily break user flow.",
        ["infobadge"] = "Badging is a non-intrusive and intuitive way to display notifications or bring focus to an area within an app - whether that be for notifications, indicating new content, or showing an alert. An InfoBadge is a small piece of UI that can be added into an app and customized to display a number, icon, or a simple dot.",
        ["progressbar"] = "The ProgressBar has two different visual representations: Indeterminate shows that a task is ongoing, while Determinate shows how much progress has been made on a known amount of work.",
        ["progressring"] = "The ProgressRing has two different visual representations: Indeterminate shows that a task is ongoing, but blocks user interaction. Determinate shows how much progress has been made on a known amount of work.",
        ["tooltip"] = "A ToolTip shows more information about a UI element. You might show information about what the element does, or what the user should do. The ToolTip is shown when a user hovers over or presses and holds the UI element.",
        ["contentdialog"] = "Use a ContentDialog to show relevant information or to provide a modal dialog experience that requires action from the user.",
        ["teachingtip"] = "A teaching tip is a notification flyout used to provide contextually relevant information. It supports rich content (including titles, subtitles, icons, images, and text) and can be configured for either explicit or light-dismiss.",
        ["popup"] = "Displays content on top of existing content, within the bounds of the application window.",
        ["flyout"] = "A Flyout displays lightweight UI that is either information, or requires user interaction. Unlike a dialog, a Flyout can be light dismissed by clicking or tapping outside of it, pressing the device's back button, or pressing the 'Esc' key.",
        ["menubar"] = "The Menubar simplifies the creation of basic applications by providing a set of menus at the top of the app or window.",
        ["commandbarflyout"] = "The CommandBarFlyout lets you provide users with easy access to common tasks by showing commands in a floating toolbar related to an element on your UI canvas.",
        ["commandbar"] = "A toolbar for displaying application-specific commands that handles layout and resizing of its contents.",
        ["appbarbutton"] = "A button that's styled for use in a CommandBar.",
        ["appbarseparator"] = "A vertical line that's used to visually separate groups of commands in an app bar.",
        ["navigationview"] = "The NavigationView control provides a common vertical layout for top-level areas of your app via a collapsible navigation menu.",
        ["image"] = "You can use an Image control to show and scale images.",
        ["personpicture"] = "Displays the picture of a person/contact.",
        ["mediaplayerelement"] = "You can use a MediaPlayerElement control to playback videos and show images. You can show transport controls or make the video autoplay.",
        ["animatedvisualplayer"] = "An element to render and control playback of motion graphics.",
        ["colorpicker"] = "A control that lets users pick a color from a spectrum, sliders, and text input.",
        ["richtextblock"] = "RichTextBlock provides a rich text display container that supports formatted text, hyperlinks, inline images, and other rich content.",
        ["border"] = "A Border is a container control that draws a border, background, or both, around another object.",
        ["grid"] = "Grid is a layout panel that supports arranging child elements in rows and columns.",
        ["canvas"] = "Defines an area within which you can explicitly position child elements by using coordinates that are relative to the Canvas area.",
        ["pivot"] = "Pivot is not recommended for Windows 11 design patterns. Please use the SelectorBar and SelectorBarItem. A Pivot allows you to show a collection of items from different sources in a tabbed view.",
        ["selectorbar"] = "The SelectorBar control lets users select between different views, pages, or collections by choosing from an inline list of items.",
        ["pipspager"] = "A PipsPager allows the user to navigate through a paginated collection and is independent of the content shown. Use this control when the content in the layout is not explicitly ordered by relevancy or you desire a glyph-based representation of numbered pages. PipsPagers are commonly used in photo viewers, app lists, carousels, and when display space is limited.",
        ["scrollview"] = "A ScrollView lets a user scroll, pan, and zoom to see content that's larger than the viewable area. The ItemsView has a ScrollView built into its control template to provide automatic scrolling.",
        ["semanticzoom"] = "The SemanticZoom lets you show grouped data in two different ways, and is useful for quickly navigating through large sets of data.",
        ["animatedicon"] = "AnimatedIcon selects a sequence of icon frames based on the current interaction state.",
        ["line"] = "The Line shape draws a straight line between two points.",
        ["radialgradientbrush"] = "Paints an area with a radial gradient. A center point defines the origin of the gradient, and an ellipse defines the outer bounds of the gradient.",
        ["themeshadow"] = "Adds a realistic shadow effect to UI elements using the system's lighting and depth to enhance visual hierarchy.",
        ["systembackdropelement"] = "A SystemBackdropElement hosts system backdrop material behind arbitrary content.",
        ["systembackdrops"] = "System backdrops, like Mica and Acrylic, for app windows.",
        ["createmultiplewindows"] = "Create multiple windows in a single application.",
        ["titlebar"] = "For full title bar customization without using the TitleBar control, see the AppWindowTitleBar sample.",
        ["compactsizing"] = "How to use a Resource Dictionary to enable compact sizing.",
        ["acrylic"] = "A translucent material recommended for panel backgrounds.",
        ["captureelement"] = "Start a camera preview, switch between available devices, mirror the image or save a photo.",
        ["button"] = "The Button control provides a Click event to respond to user input from a touch, mouse, keyboard, stylus, or other input device. You can put different kinds of content in a button, such as text or an image, or you can restyle a button to give it a new look.",
        ["checkbox"] = "CheckBox controls let the user select a combination of binary options. In contrast, RadioButton controls allow the user to select from mutually exclusive options. The indeterminate state is used to indicate that an option is set for some, but not all, child options. Don't allow users to set an indeterminate state directly to indicate a third option.",
        ["combobox"] = "Use a ComboBox (also known as a drop-down list) to present a list of items a user can select from. A ComboBox starts in a compact state and expands to show a list of selectable items.",
        ["repeatbutton"] = "A button that raises its Click event repeatedly from the time it's pressed until it's released.",
        ["togglebutton"] = "A ToggleButton looks like a Button, but works like a CheckBox. It typically has two states, checked (on) or unchecked (off), but can be indeterminate if the IsThreeState property is true. You can determine it's state by checking the IsChecked property.",
        ["togglesplitbutton"] = "A button that can be toggled on/off with additional dropdown options.",
        ["toggleappbarbutton"] = "A button that can be toggled on and off, styled for use in a CommandBar.",
        ["menuflyout"] = "A MenuFlyout displays lightweight UI that is light dismissed by clicking or tapping off of it. Use it to let the user choose from a contextual list of simple commands or options.",
        ["numberbox"] = "The NumberBox control allows users to enter numbers. It supports validation, stepping, and calculating inline expressions such as basic equations.",
        ["passwordbox"] = "PasswordBox masks the characters you enter. Try the examples with sample text. A prefilled password stays masked in Peek mode.",
        ["richeditbox"] = "The RichEditBox control lets a user enter formatted text such as bold, italic, and underlined. RichEditBox can also display and edit Rich Text Format (.rtf) files.",
        ["textbox"] = "Use a TextBox to let a user enter simple text input in your app. You can customize the TextBox in a number of ways to fit your needs.",
        ["textblock"] = "The TextBlock control provides flexible text display options for scenarios that don't require interactivity. It supports rich text formatting, inline elements like Bold and Italic, and text selection.",
        ["breadcrumbbar"] = "The BreadcrumbBar control provides a common horizontal layout to display the trail of navigation taken to the current location. Resize to see the nodes crumble, starting at the root.",
        ["relativepanel"] = "A panel that allows you to position and align child elements in relation to each other or the parent panel.",
        ["splitview"] = "A container with two views; one view for the main content and another view that is typically used for navigation commands.",
        ["stackpanel"] = "The StackPanel control is a layout panel that arranges child elements into a single line that can be oriented horizontally or vertically.",
        ["variablesizedwrapgrid"] = "Positions child elements in sequential position from left to right, breaking content to the next line at the edge of the containing box.",
        ["viewbox"] = "A container control that scales its content to fill the available space.",
        ["autosuggestbox"] = "Use an AutoSuggestBox to provide a list of suggestions for a user to select from as they type.",
        ["pulltorefresh"] = "A container that allows users to refresh content by pulling down from the top on touch devices.",
        ["swipecontrol"] = "Touch gesture for quick menu actions on items.",
        ["standarduicommand"] = "A StandardUICommand is a built-in XamlUICommand which represents a commonly used command, e.g. Save.",
        ["xamluicommand"] = "An object which is used to define the look and feel of a given command.",
        ["parallaxview"] = "The ParallaxView control lets you create a visual effect where an item closer to the viewer moves faster than an item in the background.",
        ["tabview"] = "A control that displays a collection of tabs that can be used to display several documents.",
        ["pagetransition"] = "Page transitions provide visual feedback about the relationship between pages.",
        ["scrollviewer"] = "A ScrollViewer lets a user scroll, pan, and zoom to see content that's larger than the viewable area. Many content controls, like ListView, have ScrollViewers built into their control templates to provide automatic scrolling.",
        ["calendarview"] = "The CalendarView gives a standardized way to let users view and interact with a calendar. If you just need to let a user select a date, consider using a CalendarDatePicker. If you need to let users select multiple dates, you must use a CalendarView.",
        ["calendardatepicker"] = "The CalendarDatePicker is a drop down control that's optimized for picking a single date from a calendar view where contextual information like the day of the week or fullness of the calendar is important. You can modify the calendar to provide additional context or to limit available dates.",
    };

    private static readonly HashSet<string> PagesWithoutDescription = new(StringComparer.Ordinal)
    {
        "iconelement",
    };

    public static string Get(GalleryItemInfo item) =>
        PagesWithoutDescription.Contains(item.Id)
            ? string.Empty
            : Descriptions.TryGetValue(item.Id, out var description) && !string.IsNullOrWhiteSpace(description)
                ? description
                : item.Subtitle;
}
