using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class PickerFlyoutTests
{
    private sealed class DateFlyout : DatePickerFlyout
    {
        public DatePickerFlyoutPresenter Editor => Popup.Child!.GetVisualDescendants().OfType<DatePickerFlyoutPresenter>().Single();
    }

    private sealed class TimeFlyout : TimePickerFlyout
    {
        public TimePickerFlyoutPresenter Editor => Popup.Child!.GetVisualDescendants().OfType<TimePickerFlyoutPresenter>().Single();
    }

    private sealed class ListFlyout : ListPickerFlyout
    {
        public ListBox Editor => Popup.Child!.GetVisualDescendants().OfType<ListBox>().Single();
    }

    private sealed class Host : IDisposable
    {
        public readonly Button Anchor = new() { Content = "Pick" };
        public readonly Button Other = new() { Content = "Other" };
        public readonly Window Window;

        public Host()
        {
            Window = new Window { Width = 600, Height = 600, Content = new StackPanel { Children = { Anchor, Other } } };
            Window.Show();
            Window.UpdateLayout();
        }

        public void Dispose() => Window.Close();
    }

    [AvaloniaFact]
    public async Task DateCancelAndVetoKeepOriginalDateAndAllowReopen()
    {
        using var host = new Host();
        var original = new DateTimeOffset(2028, 2, 29, 0, 0, 0, TimeSpan.Zero);
        var flyout = new DateFlyout { Date = original, YearVisible = false };
        var dates = new List<DatePickedEventArgs>();
        flyout.DatePicked += (_, e) => dates.Add(e);
        var task = flyout.ShowAtAsync(host.Anchor);
        Assert.False(flyout.Editor.YearVisible);
        flyout.Editor.Date = original.AddDays(1);
        flyout.Hide();
        Assert.Null(await task);
        Assert.Equal(original, flyout.Date);
        Assert.Empty(dates);
        task = flyout.ShowAtAsync(host.Anchor);
        Assert.Equal(original, flyout.Editor.Date);
        flyout.Editor.Date = original.AddDays(3);
        bool block = true;
        flyout.Closing += (_, e) => e.Cancel = block;
        flyout.Confirm();
        Assert.True(flyout.IsOpen);
        Assert.Equal(original, flyout.Date);
        Assert.False(task.IsCompleted);
        block = false;
        flyout.Confirm();
        Assert.False(flyout.IsOpen);
        Assert.Equal(original.AddDays(3), await task);
        Assert.Equal(original, Assert.Single(dates).OldDate);
        Assert.Equal(flyout.Date, dates[0].NewDate);
    }

    [AvaloniaFact]
    public async Task TimePickerRetargetCancelsPreviousAndAcceptsWithTemplateButton()
    {
        using var host = new Host();
        var time = new TimeSpan(17, 45, 0);
        var flyout = new TimeFlyout { Time = time, ClockIdentifier = "24HourClock", MinuteIncrement = 15 };
        var first = flyout.ShowAtAsync(host.Anchor);
        var second = flyout.ShowAtAsync(host.Other);
        Assert.Null(await first);
        var editor = flyout.Editor;
        Assert.Equal(15, editor.MinuteIncrement);
        Assert.Equal("24HourClock", editor.ClockIdentifier);
        editor.ApplyTemplate();
        var accept = editor.GetVisualDescendants().OfType<Button>().Single(x => x.Name == "PART_AcceptButton");
        accept.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.False(flyout.IsOpen);
        Assert.Equal(time, await second);
        Assert.Throws<ArgumentException>(() => flyout.MinuteIncrement = 0);
    }

    [AvaloniaFact]
    public async Task CustomPickerReusesContentAndSettlesAllWaitersOnDetach()
    {
        using var host = new Host();
        var field = new global::Avalonia.Controls.TextBox { Text = "ABC" };
        var picker = new PickerFlyout { Content = field };
        PickerFlyoutBase.SetTitle(picker, "Label");
        int calls = 0;
        picker.Confirmed += (_, _) => calls++;
        bool cancel = true;
        picker.Opening += (_, e) => ((System.ComponentModel.CancelEventArgs)e).Cancel = cancel;
        Assert.False(await picker.ShowAtAsync(host.Anchor));
        cancel = false;
        var task = picker.ShowAtAsync(host.Anchor);
        picker.Confirm();
        Assert.True(await task);
        Assert.Null(field.Parent);
        task = picker.ShowAtAsync(host.Anchor);
        var next = picker.ShowAtAsync(host.Anchor);
        host.Window.Content = null;
        Assert.False(picker.IsOpen);
        Assert.False(await task);
        Assert.False(await next);
        Assert.Equal(1, calls);
    }

    private sealed record Choice(int Id, string Name);

    [AvaloniaFact]
    public async Task ListPickerCommitsDifferencesOnlyOnAcceptAndResolvesBoundValues()
    {
        using var host = new Host();
        Choice[] source = [new(17, "One"), new(24, "Two"), new(48, "Three")];
        var picker = new ListFlyout
        {
            ItemsSource = source, DisplayMemberPath = "Name", SelectedValuePath = "Id",
            SelectionMode = ListPickerFlyoutSelectionMode.Multiple, SelectedValue = 24
        };
        Assert.Equal(1, picker.SelectedIndex);
        Assert.Same(source[1], picker.SelectedItem);
        var changes = new List<ItemsPickedEventArgs>();
        picker.ItemsPicked += (_, e) => changes.Add(e);
        var task = picker.ShowAtAsync(host.Anchor);
        picker.Editor.SelectedItems!.Add(source[2]);
        picker.Hide();
        Assert.Null(await task);
        Assert.Single(picker.SelectedItems);
        Assert.Empty(changes);
        task = picker.ShowAtAsync(host.Anchor);
        var selected = picker.Editor.SelectedItems!;
        Assert.Single(selected);
        selected.Remove(source[1]);
        selected.Add(source[0]);
        selected.Add(source[2]);
        picker.Confirm();
        Assert.Equal(new object[] { source[0], source[2] }, await task);
        Assert.Equal(17, picker.SelectedValue);
        Assert.Equal(0, picker.SelectedIndex);
        Assert.Equal(new object[] { source[0], source[2] }, Assert.Single(changes).AddedItems);
        Assert.Same(source[1], Assert.Single(changes[0].RemovedItems));
    }
}
