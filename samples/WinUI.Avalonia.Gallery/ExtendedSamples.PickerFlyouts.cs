using Slider = Avalonia.Controls.Slider;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.Gallery;

internal static partial class ExtendedSamples
{
    private static GalleryExampleSpec SchedulePicker()
    {
        var date = new DatePickerFlyout { Date = new DateTimeOffset(2028, 4, 18, 0, 0, 0, TimeSpan.Zero) };
        var time = new TimePickerFlyout { Time = new TimeSpan(14, 30, 0), MinuteIncrement = 15, ClockIdentifier = "24HourClock" };
        var day = new Button { Content = date.Date.ToString("D"), Flyout = date };
        var hour = new Button { Content = time.Time.ToString(@"hh\:mm"), Flyout = time };
        date.DatePicked += (_, args) => day.Content = args.NewDate.ToString("D");
        time.TimePicked += (_, args) => hour.Content = args.NewTime.ToString(@"hh\:mm");
        var panel = new WrapPanel { ItemSpacing = 12, LineSpacing = 12, Children = { day, hour } };
        return new("Schedule a meeting in 15-minute intervals", panel, Source: """
            <Button Content="Choose a date">
              <Button.Flyout><winui:DatePickerFlyout DatePicked="OnDatePicked" /></Button.Flyout>
            </Button>
            <Button Content="Choose a time">
              <Button.Flyout>
                <winui:TimePickerFlyout ClockIdentifier="24HourClock" MinuteIncrement="15" TimePicked="OnTimePicked" />
              </Button.Flyout>
            </Button>
            """);
    }

    private static GalleryExampleSpec ListPicker()
    {
        var picker = new ListPickerFlyout
        {
            SelectionMode = ListPickerFlyoutSelectionMode.Multiple,
            ItemsSource = new[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" },
            SelectedIndex = 1
        };
        PickerFlyoutBase.SetTitle(picker, "Repeat on");
        var label = new TextBlock { Text = "Tuesday", TextWrapping = TextWrapping.Wrap };
        var button = new Button { Content = "Select days", Flyout = picker };
        picker.ItemsPicked += (_, _) => label.Text = picker.SelectedItems.Count == 0
            ? "No repeat" : string.Join(", ", picker.SelectedItems.Cast<string>());
        return new("Choose multiple days, then confirm or cancel", button, label, Source: """
            <Button Content="Select days">
              <Button.Flyout>
                <winui:ListPickerFlyout winui:PickerFlyoutBase.Title="Repeat on" ItemsSource="{Binding Days}"
                                        SelectionMode="Multiple" SelectedIndex="1" ItemsPicked="OnDaysPicked" />
              </Button.Flyout>
            </Button>
            """);
    }

    private static GalleryExampleSpec CustomPicker()
    {
        var minutes = new Slider { Minimum = 15, Maximum = 120, TickFrequency = 15, IsSnapToTickEnabled = true, Width = 208 };
        var picker = new PickerFlyout { Content = minutes };
        PickerFlyoutBase.SetTitle(picker, "Duration");
        var button = new Button { Content = "45 minutes" };
        var duration = 45;
        button.Click += async (_, _) =>
        {
            minutes.Value = duration;
            if (await picker.ShowAtAsync(button))
            {
                duration = (int)minutes.Value;
                button.Content = $"{duration} minutes";
            }
        };
        return new("Set a custom duration", button, Source: """
            <winui:PickerFlyout winui:PickerFlyoutBase.Title="Duration">
              <Slider Minimum="15" Maximum="120" Value="45" TickFrequency="15"
                      IsSnapToTickEnabled="True" Width="208" />
            </winui:PickerFlyout>
            """);
    }
}
