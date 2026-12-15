using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;
using P = WinUI.Avalonia.Controls.Primitives;
using Xunit;

namespace WinUI.Avalonia.Tests;

public class DropDownTests
{
    private static Window Show(Control control)
    {
        var window = new Window { Width = 520, Height = 480, Content = control };
        window.Show();
        control.Focus();
        Pump(window);
        return window;
    }

    private static void Pump(Window window)
    {
        for (var i = 0; i < 5; i++)
        {
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
        }
    }

    private static void Key(Window window, PhysicalKey key)
    {
        window.KeyPressQwerty(key, RawInputModifiers.None);
        window.KeyReleaseQwerty(key, RawInputModifiers.None);
        Pump(window);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void ArrowPreviewCommitsAtTheConfiguredTime(bool live)
    {
        var combo = new W.ComboBox
        {
            Width = 248, ItemsSource = new[] { "Canada", "China", "Japan" },
            SelectionChangedTrigger = live ? W.ComboBoxSelectionChangedTrigger.Always : W.ComboBoxSelectionChangedTrigger.Committed
        };
        combo.SelectedIndex = 0;
        var window = Show(combo);
        try
        {
            var changes = 0;
            combo.SelectionChanged += (_, _) => changes++;
            combo.IsDropDownOpen = true;
            Pump(window);
            Assert.True(combo.IsSelectionBoxHighlighted);
            Key(window, PhysicalKey.ArrowDown);
            Assert.Equal(live ? 1 : 0, changes);
            Assert.Equal(live ? 1 : 0, combo.SelectedIndex);
            Key(window, PhysicalKey.Escape);
            Assert.False(combo.IsDropDownOpen);
            Assert.False(combo.IsSelectionBoxHighlighted);
            Assert.Equal(live ? 1 : 0, combo.SelectedIndex);
            combo.IsDropDownOpen = true;
            Pump(window);
            Key(window, PhysicalKey.End);
            Key(window, PhysicalKey.Enter);
            Assert.Equal(2, combo.SelectedIndex);
            Assert.False(combo.IsDropDownOpen);
            Assert.Equal(live ? 2 : 1, changes);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void CommittedPreviewSkipsDisabledEntriesAndSurvivesVirtualization()
    {
        var combo = new W.ComboBox { Width = 248, MaxDropDownHeight = 180 };
        for (var i = 0; i < 120; i++) combo.Items.Add(new ComboBoxItem { Content = i, IsEnabled = i != 1 });
        var window = Show(combo);
        try
        {
            combo.IsDropDownOpen = true;
            Pump(window);
            Assert.Equal(-1, combo.SelectedIndex);
            Key(window, PhysicalKey.ArrowDown);
            Key(window, PhysicalKey.Enter);
            Assert.Equal(2, combo.SelectedIndex);
            combo.IsDropDownOpen = true;
            Pump(window);
            Key(window, PhysicalKey.End);
            Assert.Equal(2, combo.SelectedIndex);
            Key(window, PhysicalKey.Enter);
            Assert.Equal(119, combo.SelectedIndex);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void DropDownMeasuresOnlyTheInputAndRestoresEdgesAfterClosing()
    {
        var combo = new W.ComboBox { Width = 248, Header = "Region", Description = "Current area",
            ItemsSource = new[] { "Canada", "China", "Japan", "Singapore", "USA" },
            LightDismissOverlayMode = W.LightDismissOverlayMode.On };
        var window = Show(combo);
        try
        {
            var input = combo.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PART_Background");
            var radius = input.CornerRadius;
            Assert.True(P.ComboBoxHelper.GetKeepInteriorCornersSquare(combo));
            Assert.Equal(0, combo.TemplateSettings.DropDownOpenedHeight);
            combo.IsDropDownOpen = true;
            Pump(window);
            var popup = combo.GetVisualDescendants().OfType<Popup>().Single();
            var surface = Assert.IsType<Border>(popup.Child);
            Assert.Equal(input.Bounds.Height, combo.TemplateSettings.DropDownClosedHeight);
            Assert.Equal(surface.Bounds.Height, combo.TemplateSettings.DropDownOpenedHeight);
            Assert.Equal(80, combo.TemplateSettings.DropDownContentMinWidth);
            Assert.NotEqual(radius, input.CornerRadius);
            P.ComboBoxHelper.SetKeepInteriorCornersSquare(combo, false);
            Assert.Equal(radius, input.CornerRadius);
            P.ComboBoxHelper.SetKeepInteriorCornersSquare(combo, true);
            combo.IsDropDownOpen = false;
            Pump(window);
            Assert.Equal(radius, input.CornerRadius);
            Assert.True(combo.TemplateSettings.DropDownOpenedHeight > 0);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void EditableComboHandlesFreeTextAndCancelDoesNotReplaceIt()
    {
        var combo = new W.ComboBox { Width = 248, IsEditable = true,
            ItemsSource = new[] { "Canada", "China", "Japan" } };
        var window = Show(combo);
        try
        {
            var editor = combo.GetVisualDescendants().OfType<global::Avalonia.Controls.TextBox>().Single();
            editor.Focus();
            window.KeyTextInput("Custom");
            Pump(window);
            string? submitted = null;
            combo.TextSubmitted += (_, e) => { submitted = e.Text; e.Handled = true; };
            Key(window, PhysicalKey.Enter);
            Assert.Equal("Custom", submitted);
            combo.IsDropDownOpen = true;
            Pump(window);
            Key(window, PhysicalKey.ArrowDown);
            Key(window, PhysicalKey.Escape);
            Assert.Equal("Custom", combo.Text);
            Assert.Equal(-1, combo.SelectedIndex);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task TextNotificationsAreCoalescedAndCheckCurrentRejectsAnOldQueryWithTheSameText()
    {
        var box = new W.AutoSuggestBox();
        var notifications = new List<W.AutoSuggestBoxTextChangedEventArgs>();
        box.TextChanged += (_, e) => notifications.Add(e);
        var window = Show(box);
        try
        {
            box.Text = "a";
            box.Text = "ab";
            Assert.Empty(notifications);
            await Task.Delay(250);
            var old = Assert.Single(notifications);
            Assert.Equal(W.AutoSuggestionBoxTextChangeReason.ProgrammaticChange, old.Reason);
            Assert.True(old.CheckCurrent());
            box.Text = "cd";
            box.Text = "ab";
            Assert.False(old.CheckCurrent());
            await Task.Delay(250);
            Assert.Equal(2, notifications.Count);
            Assert.True(notifications[1].CheckCurrent());
        }
        finally { window.Close(); }
        Assert.False(notifications[^1].CheckCurrent());
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void KeyboardSelectionKeepsRequestedTextAndSubmitsTheOriginalObject(bool update)
    {
        var item = new Place("Canada");
        var box = new W.AutoSuggestBox { Width = 248, ItemsSource = new[] { item, new Place("China") },
            TextMemberPath = "Name", UpdateTextOnSelect = update };
        var window = Show(box);
        try
        {
            var changes = new List<W.AutoSuggestionBoxTextChangeReason>();
            var events = new List<string>();
            box.SuggestionTextChanged += (_, e) => changes.Add(e.Reason);
            box.SuggestionChosen += (_, e) => events.Add("pick " + ((Place)e.SelectedItem!).Name);
            box.QuerySubmitted += (_, e) => events.Add("query " + e.QueryText + " " + ((Place)e.ChosenSuggestion!).Name);
            var editor = box.GetVisualDescendants().OfType<global::Avalonia.Controls.TextBox>().Single();
            editor.Focus();
            window.KeyTextInput("Ca");
            Pump(window);
            Assert.Equal(W.AutoSuggestionBoxTextChangeReason.UserInput, Assert.Single(changes));
            Assert.True(box.IsSuggestionListOpen);
            Key(window, PhysicalKey.ArrowDown);
            Assert.Same(item, box.SelectedItem);
            Assert.Equal(update ? "Canada" : "Ca", box.Text);
            if (update) Assert.Equal(W.AutoSuggestionBoxTextChangeReason.SuggestionChosen, changes.Last());
            else Assert.Single(changes);
            Key(window, PhysicalKey.Enter);
            Assert.Equal(new[] { "pick Canada", update ? "query Canada Canada" : "query Ca Canada" }, events);
            Assert.False(box.IsSuggestionListOpen);
        }
        finally { window.Close(); }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void ChoosingAnExactTextMatchRaisesOneChoiceAndOneQuery(bool mouse)
    {
        var item = new Place("Canada");
        var box = new W.AutoSuggestBox { Width = 248, ItemsSource = new[] { item }, TextMemberPath = "Name" };
        var window = Show(box);
        try
        {
            var choices = new List<object?>();
            var queries = new List<object?>();
            box.SuggestionChosen += (_, e) => choices.Add(e.SelectedItem);
            box.QuerySubmitted += (_, e) => queries.Add(e.ChosenSuggestion);
            var popup = box.GetVisualDescendants().OfType<Popup>().Single();
            popup.ShouldUseOverlayLayer = true;
            box.GetVisualDescendants().OfType<global::Avalonia.Controls.TextBox>().Single().Focus();
            window.KeyTextInput("Canada");
            Pump(window);
            Assert.Empty(choices);
            Assert.Empty(queries);
            if (mouse)
            {
                var row = popup.Child!.GetVisualDescendants().OfType<ListBoxItem>().Single();
                var p = row.TranslatePoint(new Point(14, 12), window)!.Value;
                window.MouseMove(p);
                window.MouseDown(p, MouseButton.Left);
                window.MouseUp(p, MouseButton.Left);
                Pump(window);
            }
            else
            {
                Key(window, PhysicalKey.ArrowDown);
                Key(window, PhysicalKey.Enter);
            }
            Assert.Same(item, Assert.Single(choices));
            Assert.Same(item, Assert.Single(queries));
            Assert.False(popup.IsOpen);
        }
        finally { window.Close(); }
    }

    public sealed record Place(string Name);

    [AvaloniaFact]
    public void EscapingAPreviewRestoresTheQueryAndDoesNotSubmitAnOldItem()
    {
        var box = new W.AutoSuggestBox { ItemsSource = new[] { "Canada", "China" } };
        var window = Show(box);
        try
        {
            W.AutoSuggestBoxQuerySubmittedEventArgs? submitted = null;
            box.QuerySubmitted += (_, e) => submitted = e;
            box.GetVisualDescendants().OfType<global::Avalonia.Controls.TextBox>().Single().Focus();
            window.KeyTextInput("C");
            Pump(window);
            Key(window, PhysicalKey.ArrowDown);
            Assert.Equal("Canada", box.Text);
            Key(window, PhysicalKey.Escape);
            Assert.Null(submitted);
            Assert.False(box.IsSuggestionListOpen);
            Assert.Equal("C", box.Text);
            Key(window, PhysicalKey.Enter);
            Assert.Equal("C", submitted?.QueryText);
            Assert.Null(submitted?.ChosenSuggestion);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void EmptySuggestionsAndPopulatedSuggestionsShareOneDismissiblePopup()
    {
        var box = new W.AutoSuggestBox { Header = "Header", Description = "Description", Width = 248,
            ItemsSource = Array.Empty<string>(), MaxSuggestionListHeight = 156 };
        var window = Show(box);
        try
        {
            var popup = box.GetVisualDescendants().OfType<Popup>().Single();
            var editor = box.GetVisualDescendants().OfType<global::Avalonia.Controls.TextBox>().Single();
            Assert.Same(editor, popup.PlacementTarget);
            box.IsSuggestionListOpen = true;
            Pump(window);
            Assert.True(box.IsEmptyPopupOpen && popup.IsOpen);
            box.ItemsSource = new[] { "Canada", "China" };
            Pump(window);
            Assert.True(box.IsSuggestionListOpen && box.HasSuggestions && popup.IsOpen && !box.IsEmptyPopupOpen,
                $"requested={box.IsSuggestionListOpen} items={box.HasSuggestions} popup={popup.IsOpen} empty={box.IsEmptyPopupOpen}");
            P.AutoSuggestBoxHelper.SetKeepInteriorCornersSquare(box, true);
            Assert.True(box.KeepInteriorCornersSquare);
            Assert.Equal(156, popup.MaxHeight);
            popup.Close();
            Pump(window);
            Assert.False(box.IsSuggestionListOpen);
            box.IsSuggestionListOpen = true;
            Pump(window);
            Assert.True(box.IsDropDownOpen && popup.IsOpen);
            window.Content = null;
            Assert.False(popup.IsOpen);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void GalleryInitializesEveryComboBeforeUpdatingTheEditableFontSize()
    {
        var page = new Gallery.GalleryComboBoxPage();
        var window = Show(page);
        try
        {
            var font = page.FindControl<W.ComboBox>("FontComboBox")!;
            var size = page.FindControl<W.ComboBox>("FontSizeComboBox")!;
            var result = page.FindControl<TextBlock>("FontSizeOutput")!;
            Assert.Equal(W.ComboBoxSelectionChangedTrigger.Always, font.SelectionChangedTrigger);
            font.SelectedIndex = 0;
            size.SelectedItem = "24";
            Pump(window);
            Assert.Equal(24, result.FontSize);
            Assert.Equal("Arial", page.FindControl<TextBlock>("FontOutput")!.FontFamily.Name);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void SuggestionFilteringHonorsTheConfiguredPredicateAndDisplayPath()
    {
        var box = new W.AutoSuggestBox
        {
            ItemsSource = new[] { new Place("Japan") }, DisplayMemberPath = "Name",
            FilterMode = AutoCompleteFilterMode.StartsWith, Text = "pan"
        };
        Assert.False(box.HasSuggestions);
        box.FilterMode = AutoCompleteFilterMode.Contains;
        Assert.True(box.HasSuggestions);
        box.ItemFilter = (query, item) => item is Place { Name: "Canada" };
        Assert.False(box.HasSuggestions);
        box.ItemsSource = new[] { new Place("Canada") };
        Assert.True(box.HasSuggestions);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void SettingTextBoxStyleDoesNotReplaceTheTemplateOrBreakTyping(bool combo)
    {
        var choices = new W.ComboBox { IsEditable = true, Width = 248 };
        var suggestions = new W.AutoSuggestBox { Width = 248 };
        Control box = combo ? choices : suggestions;
        void SetTheme(global::Avalonia.Styling.ControlTheme? theme)
        {
            if (combo) choices.TextBoxStyle = theme;
            else suggestions.TextBoxStyle = theme;
        }
        var window = Show(box);
        try
        {
            var editor = box.GetVisualDescendants().OfType<global::Avalonia.Controls.TextBox>().Single();
            var theme = new global::Avalonia.Styling.ControlTheme(typeof(global::Avalonia.Controls.TextBox))
            {
                Setters = { new global::Avalonia.Styling.Setter(TemplatedControl.FontSizeProperty, 22d) }
            };
            theme.BasedOn = (global::Avalonia.Styling.ControlTheme)editor.FindResource(typeof(global::Avalonia.Controls.TextBox))!;
            SetTheme(theme);
            Pump(window);
            Assert.Same(theme, editor.Theme);
            Assert.Equal(22, editor.FontSize);
            Assert.NotNull(editor.Template);
            editor.Focus();
            window.KeyTextInput("X");
            Pump(window);
            Assert.Equal("X", combo ? choices.Text : suggestions.Text);
            SetTheme(null);
            Pump(window);
            Assert.Equal(14, editor.FontSize);
            editor.Focus();
            editor.SelectAll();
            window.KeyTextInput("C");
            Pump(window);
            Assert.Equal("C", combo ? choices.Text : suggestions.Text);
        }
        finally { window.Close(); }
    }
}
