using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.Gallery;

internal static partial class GalleryReferenceSamples
{
    private static GalleryExampleSpec NestedRepeaterSample()
    {
        string[] categories = ["Fruits", "Vegetables", "Grains", "Proteins"];
        string[][] foods =
        [
            ["Apple", "Pear", "Orange", "Plum"],
            ["Carrot", "Peas", "Spinach", "Celery"],
            ["Rice", "Oats", "Wheat", "Corn"],
            ["Tofu", "Lentils", "Eggs", "Beans"]
        ];
        var model = new SelectionModel { Source = foods };
        var result = OutputText();
        var all = new CheckBox { Content = "Select all" };
        var groups = new ItemsRepeater
        {
            Layout = new StackLayout { Spacing = 16 },
            ItemsSource = Enumerable.Range(0, foods.Length).ToArray(),
            ItemTemplate = new FuncDataTemplate<int>((group, _) =>
            {
                var header = new CheckBox
                {
                    Content = categories[group], FontWeight = FontWeight.SemiBold,
                    Tag = IndexPath.CreateFrom(group), IsChecked = model.IsSelected(group)
                };
                header.Click += (_, _) =>
                {
                    var first = IndexPath.CreateFrom(group, 0);
                    var last = IndexPath.CreateFrom(group, foods[group].Length - 1);
                    if (model.IsSelected(group) == true) model.DeselectRange(first, last);
                    else model.SelectRange(first, last);
                    model.AnchorIndex = first;
                };
                var row = new ItemsRepeater
                {
                    Layout = new UniformGridLayout
                    {
                        MinItemWidth = 112, MinItemHeight = 36, VerticalSpacing = 4,
                        HorizontalSpacing = 8, ItemsStretch = UniformGridLayoutItemsStretch.Fill
                    },
                    Margin = new Thickness(28, 0, 0, 0),
                    ItemsSource = Enumerable.Range(0, foods[group].Length).ToArray(),
                    ItemTemplate = new FuncDataTemplate<int>((index, _) => Item(group, index))
                };
                return new StackPanel { Spacing = 4, Children = { header, row } };
            })
        };
        var sample = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                T("Select a group, or hold Shift and select another item to extend the range."),
                all, groups
            }
        };

        CheckBox Item(int group, int index)
        {
            var path = IndexPath.CreateFrom(group, index);
            var item = new CheckBox
            {
                Content = foods[group][index], Tag = path, IsChecked = model.IsSelectedAt(path)
            };
            bool extend = false;
            item.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
                extend = e.KeyModifiers.HasFlag(KeyModifiers.Shift), RoutingStrategies.Tunnel);
            item.AddHandler(InputElement.KeyDownEvent, (_, e) =>
                extend = e.KeyModifiers.HasFlag(KeyModifiers.Shift), RoutingStrategies.Tunnel);
            item.Click += (_, _) =>
            {
                if (extend && model.AnchorIndex != null)
                {
                    if (item.IsChecked == true) model.SelectRangeFromAnchorTo(path);
                    else model.DeselectRangeFromAnchorTo(path);
                }
                else if (item.IsChecked == true) model.SelectAt(path);
                else model.DeselectAt(path);
                extend = false;
            };
            return item;
        }

        void Refresh()
        {
            all.IsChecked = model.IsSelectedAt(IndexPath.CreateFromIndices(null));
            foreach (var box in groups.GetVisualDescendants().OfType<CheckBox>())
                if (box.Tag is IndexPath path) box.IsChecked = model.IsSelectedAt(path);
            result.Text = $"{model.SelectedIndices.Count} of {foods.Sum(group => group.Length)} selected";
        }

        all.Click += (_, _) =>
        {
            if (model.IsSelectedAt(IndexPath.CreateFromIndices(null)) == true) model.ClearSelection();
            else model.SelectAll();
        };
        model.SelectionChanged += (_, _) => Refresh();
        model.Select(0, 0);
        model.Select(0, 1);
        return new("Laying out nested ItemsRepeaters with a SelectionModel", sample,
            Output: result, OutputBelow: true, OutputBelowSpanAll: true, StretchSample: true,
            Source: """
                var model = new SelectionModel { Source = foods };
                model.SelectionChanged += (_, _) =>
                {
                    groupHeader.IsChecked = model.IsSelected(group);
                    item.IsChecked = model.IsSelected(group, index);
                };
                model.Select(group, index);
                model.SelectRangeFromAnchorTo(IndexPath.CreateFrom(endGroup, endIndex));
                """);
    }
}
