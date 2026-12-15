using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public class CommandBarOverflowPresenter : StackPanel
{
    private readonly HashSet<KeyboardAccelerator> _keys = new();
    private readonly HashSet<Control> _items = new();

    public CommandBarOverflowPresenter()
    {
        Children.CollectionChanged += (_, _) => UpdateColumns();
    }

    private static global::Avalonia.Collections.AvaloniaList<KeyboardAccelerator>? Shortcuts(Control item) =>
        item switch
        {
            AppBarButton button => button.KeyboardAccelerators,
            AppBarToggleButton toggle => toggle.KeyboardAccelerators,
            _ => null
        };

    private static CommandButtonTemplateSettings? Settings(Control item) => item switch
    {
        AppBarButton button => button.TemplateSettings,
        AppBarToggleButton toggle => toggle.TemplateSettings,
        _ => null
    };

    private static string? ShortcutText(Control item)
    {
        var text = item switch
        {
            AppBarButton button => button.KeyboardAcceleratorTextOverride,
            AppBarToggleButton toggle => toggle.KeyboardAcceleratorTextOverride,
            _ => null
        };
        if (!string.IsNullOrEmpty(text)) return text;
        var key = Shortcuts(item)?.FirstOrDefault(a => a.IsEnabled && a.Key != Key.None);
        return key?.ToGesture().ToString();
    }

    private void OnPropertyChangedInRow(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (sender is KeyboardAccelerator || e.Property.Name is nameof(AppBarButton.Icon) or
            nameof(AppBarButton.KeyboardAcceleratorTextOverride) or nameof(IsVisible))
            UpdateColumns();
    }

    private void OnKeysChanged(object? sender, NotifyCollectionChangedEventArgs e) => UpdateColumns();

    internal static void ClearColumns(Control item)
    {
        item.Classes.Remove("menuIcon");
        item.Classes.Remove("menuCheck");
        Settings(item)?.SetWidth(0);
    }

    internal void UpdateColumns()
    {
        foreach (var item in _items.Except(Children).ToArray())
        {
            item.PropertyChanged -= OnPropertyChangedInRow;
            if (Shortcuts(item) is { } accelerators) accelerators.CollectionChanged -= OnKeysChanged;
            ClearColumns(item);
            _items.Remove(item);
        }
        var currentKeys = new HashSet<KeyboardAccelerator>();
        bool icons = false, checks = false;
        foreach (var item in Children)
        {
            var accelerators = Shortcuts(item);
            if (_items.Add(item))
            {
                item.PropertyChanged += OnPropertyChangedInRow;
                if (accelerators is not null) accelerators.CollectionChanged += OnKeysChanged;
            }
            if (accelerators is not null) currentKeys.UnionWith(accelerators);
            if (!item.IsVisible) continue;
            icons |= item is AppBarButton { Icon: not null } or AppBarToggleButton { Icon: not null };
            checks |= item is AppBarToggleButton;
        }
        foreach (var key in _keys.Except(currentKeys).ToArray())
        {
            key.PropertyChanged -= OnPropertyChangedInRow;
            _keys.Remove(key);
        }
        foreach (var key in currentKeys)
            if (_keys.Add(key)) key.PropertyChanged += OnPropertyChangedInRow;

        foreach (var item in Children)
        {
            item.Classes.Set("menuIcon", icons);
            item.Classes.Set("menuCheck", checks);
        }
        InvalidateMeasure();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        // Align shortcuts to the widest measured legend, including custom text.
        double width = 0;
        foreach (var item in Children)
        {
            if (item is not (AppBarButton or AppBarToggleButton) || !item.IsVisible) continue;
            item.ApplyTemplate();
            var text = item.GetVisualDescendants().OfType<global::Avalonia.Controls.TextBlock>()
                .FirstOrDefault(t => t.Name == "PART_Accelerator");
            if (text is null) continue;
            text.Text = ShortcutText(item);
            text.IsVisible = !string.IsNullOrEmpty(text.Text);
            if (text.IsVisible)
            {
                var size = new FormattedText(text.Text!, System.Globalization.CultureInfo.CurrentCulture,
                    text.FlowDirection, new Typeface(text.FontFamily, text.FontStyle, text.FontWeight),
                    text.FontSize, text.Foreground);
                width = Math.Max(width, Math.Ceiling(size.WidthIncludingTrailingWhitespace));
            }
        }
        foreach (var item in Children) Settings(item)?.SetWidth(width);
        return base.MeasureOverride(availableSize);
    }
}
