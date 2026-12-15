using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using WinUI.Avalonia.Controls;
using WinListView = WinUI.Avalonia.Controls.ListView;
using WinMenuFlyout = WinUI.Avalonia.Controls.MenuFlyout;
using WinTextBox = WinUI.Avalonia.Controls.TextBox;

namespace WinUI.Avalonia.Gallery;

internal static partial class GalleryReferenceSamples
{
    private static GalleryExampleSpec ReorderLists()
    {
        var status = OutputText("Drag one or more names within a list or to the other list.");
        var left = new ObservableCollection<string>(People.Take(5));
        var right = new ObservableCollection<string>(People.Skip(5));
        WinListView Column(ObservableCollection<string> people, string title)
        {
            var view = new WinListView
            {
                Header = title, ItemsSource = people, MinHeight = 240, Height = 282,
                CanReorderItems = true, AllowDrop = true, CanDragItems = true,
                SelectionMode = ListViewSelectionMode.Multiple, CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(1), Background = Brushes.Transparent
            };
            view.Bind(TemplatedControl.BorderBrushProperty, new DynamicResourceExtension("ControlStrokeColorDefaultBrush"));
            return view;
        }
        var available = Column(left, "Available");
        var attending = Column(right, "Attending");
        void Transfer(WinListView source, WinListView target, IReadOnlyList<object?> items, int index)
        {
            var from = (ObservableCollection<string>)source.ItemsSource!;
            var to = (ObservableCollection<string>)target.ItemsSource!;
            var moved = items.OfType<string>().Where(from.Contains).OrderBy(from.IndexOf).ToArray();
            if (moved.Length == 0) return;
            index = Math.Clamp(index, 0, to.Count);
            foreach (var name in moved)
            {
                from.Remove(name);
                to.Insert(index++, name);
            }
            target.UnselectAll();
            target.SelectRange(new ItemIndexRange(index - moved.Length, (uint)moved.Length));
            target.ScrollIntoView(moved[^1]);
            status.Text = $"Moved {moved.Length} to {target.Header}.  Available {left.Count}  ·  Attending {right.Count}";
        }
        void Dropped(object? sender, DragItemsCompletedEventArgs e)
        {
            if (e.Reordered) status.Text = "The new order has been saved in the list.";
            else if (e.DropTarget is WinListView target && sender is WinListView source && target != source &&
                (target == available || target == attending)) Transfer(source, target, e.Items, e.DropIndex);
            else status.Text = "The order is unchanged.";
        }
        available.DragItemsCompleted += Dropped;
        attending.DragItemsCompleted += Dropped;
        var add = new Button { Content = "Add selected", IsEnabled = false };
        var remove = new Button { Content = "Remove selected", IsEnabled = false };
        add.Click += (_, _) => Transfer(available, attending, available.SelectedItems!.Cast<object>().ToArray(), right.Count);
        remove.Click += (_, _) => Transfer(attending, available, attending.SelectedItems!.Cast<object>().ToArray(), left.Count);
        available.SelectionChanged += (_, _) => add.IsEnabled = available.SelectedItems?.Count > 0;
        attending.SelectionChanged += (_, _) => remove.IsEnabled = attending.SelectedItems?.Count > 0;
        var columns = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 16 };
        columns.Children.Add(new StackPanel { Spacing = 12, Children = { available, add } });
        var second = new StackPanel { Spacing = 12, Children = { attending, remove } };
        Grid.SetColumn(second, 1);
        columns.Children.Add(second);
        return new("ListViews with Drag, Drop, and Reordering Support", columns, status,
            OutputBelow: true, StretchSample: true, Source: """
                <winui:ListView ItemsSource="{Binding Available}" SelectionMode="Multiple"
                                CanDragItems="True" AllowDrop="True" CanReorderItems="True"
                                DragItemsCompleted="OnDrop" />
                <winui:ListView ItemsSource="{Binding Attending}" SelectionMode="Multiple"
                                CanDragItems="True" AllowDrop="True" CanReorderItems="True"
                                DragItemsCompleted="OnDrop" />
                """);
    }

    private static GalleryExampleSpec FilterPeople()
    {
        var names = People.Select((name, i) => $"{name}    ·    {new[] { "Contoso", "Fabrikam", "Adventure Works" }[i % 3]}").ToArray();
        var list = new WinListView { Height = 204, ItemsSource = names };
        var search = new WinTextBox { PlaceholderText = "Search by name or company" };
        var count = OutputText($"{names.Length} results");
        search.TextChanged += (_, _) =>
        {
            var value = search.Text?.Trim() ?? "";
            var filtered = names.Where(x => x.Contains(value, StringComparison.CurrentCultureIgnoreCase)).ToArray();
            list.ItemsSource = filtered;
            count.Text = filtered.Length == 1 ? "1 result" : $"{filtered.Length} results";
        };
        return new("ListView Filtering",
            new StackPanel { MaxWidth = 440, HorizontalAlignment = HorizontalAlignment.Left, Spacing = 12, Children = { search, list } },
            count, OutputBelow: true, Source: """
                <StackPanel Spacing="12">
                  <winui:TextBox PlaceholderText="Search by name or company" TextChanged="FilterChanged" />
                  <winui:ListView Height="204" ItemsSource="{Binding FilteredItems}" />
                </StackPanel>
                """);
    }

    private static GalleryExampleSpec LogMessages()
    {
        var messages = new ObservableCollection<string> { "01   Connection established", "02   Ready to send" };
        var list = new WinListView
        {
            Height = 168, ItemsSource = messages, SelectionMode = ListViewSelectionMode.None,
            ItemsPanel = new FuncTemplate<Panel?>(() =>
                new ItemsStackPanel { ItemsUpdatingScrollMode = ItemsUpdatingScrollMode.KeepLastItemInView }),
            ItemTemplate = new FuncDataTemplate<string>((value, _) =>
                new TextBlock { Text = value, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6) })
        };
        var field = new WinTextBox { PlaceholderText = "Enter a message", MaxLength = 160 };
        var send = new Button { Content = "Send", IsEnabled = false, Classes = { "accent" } };
        var receive = new Button { Content = "Receive" };
        var clear = new Button { Content = "Clear" };
        field.TextChanged += (_, _) => send.IsEnabled = !string.IsNullOrWhiteSpace(field.Text);
        void Send()
        {
            if (string.IsNullOrWhiteSpace(field.Text)) return;
            messages.Add($"{messages.Count + 1:00}   Sent   ·   {field.Text.Trim()}");
            field.Text = "";
            field.Focus();
        }
        field.KeyDown += (_, args) =>
        {
            if (args.Key != Key.Enter) return;
            Send();
            args.Handled = true;
        };
        send.Click += (_, _) => Send();
        receive.Click += (_, _) => messages.Add($"{messages.Count + 1:00}   Received   ·   {People[messages.Count % People.Length]} joined.");
        clear.Click += (_, _) => messages.Clear();
        var buttons = new WrapPanel { ItemSpacing = 8, LineSpacing = 8, Children = { send, receive, clear } };
        return new("ListView Messaging and Data Logging",
            new StackPanel { MaxWidth = 480, HorizontalAlignment = HorizontalAlignment.Left, Spacing = 12, Children = { list, field, buttons } },
            Source: """
                <winui:ListView ItemsSource="{Binding Messages}" SelectionMode="None" Height="168">
                  <winui:ListView.ItemsPanel>
                    <ItemsPanelTemplate>
                      <winui:ItemsStackPanel ItemsUpdatingScrollMode="KeepLastItemInView" />
                    </ItemsPanelTemplate>
                  </winui:ListView.ItemsPanel>
                </winui:ListView>
                """);
    }

    private static GalleryExampleSpec ContextList()
    {
        var names = new ObservableCollection<string>(People.Take(5));
        var list = new WinListView { Height = 208, Width = 320, ItemsSource = names };
        var reset = new Button { Content = "Reset list" };
        var help = OutputText("Right-click a name or press Shift+F10 to open its menu.");
        var menu = new WinMenuFlyout();
        var delete = MenuItem("Delete", "\uE74D");
        var promote = MenuItem("Move to top", "\uE74A");
        menu.Items.Add(promote);
        menu.Items.Add(delete);
        list.ContextFlyout = menu;
        menu.Opening += (_, _) =>
        {
            promote.IsEnabled = list.SelectedIndex > 0;
            delete.IsEnabled = list.SelectedIndex >= 0;
        };
        promote.Click += (_, _) =>
        {
            if (list.SelectedIndex > 0) list.MoveItem(list.SelectedIndex, 0);
        };
        delete.Click += (_, _) =>
        {
            if (list.SelectedItem is string name) names.Remove(name);
        };
        reset.Click += (_, _) =>
        {
            names.Clear();
            foreach (string name in People.Take(5)) names.Add(name);
        };
        return new("ListView Context Menus",
            new StackPanel { Spacing = 12, Children = { help, list, reset } }, Source: """
                <winui:ListView ItemsSource="{Binding People}">
                  <winui:ListView.ContextFlyout>
                    <winui:MenuFlyout>
                      <winui:MenuFlyoutItem Text="Move to top" Click="MoveToTop" />
                      <winui:MenuFlyoutItem Text="Delete" Click="DeleteSelected" />
                    </winui:MenuFlyout>
                  </winui:ListView.ContextFlyout>
                </winui:ListView>
                """);
    }
}
