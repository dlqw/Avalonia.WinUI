using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public class TabCloseRequestedEventArgs : RoutedEventArgs
{
    public TabCloseRequestedEventArgs(TabViewItem tab)
    {
        Tab = tab;
        Item = tab.ParentTabView?.ItemFromContainer(tab) ?? tab;
    }

    public object Item { get; }
    public TabViewItem Tab { get; }
}

public sealed class TabViewTabCloseRequestedEventArgs(TabViewItem tab) : TabCloseRequestedEventArgs(tab);

public sealed class TabViewTabDroppedOutsideEventArgs : RoutedEventArgs
{
    public TabViewTabDroppedOutsideEventArgs(TabViewItem tab, Point position)
    {
        Tab = tab;
        Item = tab.ParentTabView?.ItemFromContainer(tab) ?? tab;
        Position = position;
    }

    public object Item { get; }
    public TabViewItem Tab { get; }
    public Point Position { get; }
}

public sealed class TabViewTabDragStartingEventArgs(object item, TabViewItem tab) : EventArgs
{
    public object Item { get; } = item;
    public TabViewItem Tab { get; } = tab;
    public bool Cancel { get; set; }
    public DataTransfer Data { get; } = new();
}

public sealed class TabViewTabDragCompletedEventArgs(object item, TabViewItem tab, DragDropEffects dropResult) : EventArgs
{
    public object Item { get; } = item;
    public TabViewItem Tab { get; } = tab;
    public DragDropEffects DropResult { get; } = dropResult;
}

public sealed class TabViewStripDragEventArgs(TabView source, TabViewTabDragStartingEventArgs drag, int index) : EventArgs
{
    public TabView Source { get; } = source;
    public object Item => drag.Item;
    public TabViewItem Tab => drag.Tab;
    public IDataTransfer Data => drag.Data;
    public int DropIndex { get; } = index;
    public DragDropEffects DragEffects { get; set; } = DragDropEffects.Move;
    public bool Handled { get; set; }
}

public abstract class TabViewTearOutEventArgs(object item, TabViewItem tab) : EventArgs
{
    public IReadOnlyList<object> Items { get; } = [item];
    public IReadOnlyList<TabViewItem> Tabs { get; } = [tab];
}

public sealed class TabViewTabTearOutWindowRequestedEventArgs(object item, TabViewItem tab, PixelPoint position)
    : TabViewTearOutEventArgs(item, tab)
{
    public PixelPoint Position { get; } = position;
    public Window? NewWindowId { get; set; }
}

public sealed class TabViewTabTearOutRequestedEventArgs(object item, TabViewItem tab, Window newWindow)
    : TabViewTearOutEventArgs(item, tab)
{
    public Window NewWindowId { get; } = newWindow;
}

public sealed class TabViewExternalTornOutTabsDroppingEventArgs(object item, TabViewItem tab, int dropIndex)
    : TabViewTearOutEventArgs(item, tab)
{
    public int DropIndex { get; } = dropIndex;
    public bool AllowDrop { get; set; }
}

public sealed class TabViewExternalTornOutTabsDroppedEventArgs(object item, TabViewItem tab, int dropIndex)
    : TabViewTearOutEventArgs(item, tab)
{
    public int DropIndex { get; } = dropIndex;
}

public sealed class TabViewItemTemplateSettings : AvaloniaObject
{
    public static readonly DirectProperty<TabViewItemTemplateSettings, IconElement?> IconElementProperty =
        AvaloniaProperty.RegisterDirect<TabViewItemTemplateSettings, IconElement?>(nameof(IconElement), s => s.IconElement);
    public static readonly DirectProperty<TabViewItemTemplateSettings, Geometry?> TabGeometryProperty =
        AvaloniaProperty.RegisterDirect<TabViewItemTemplateSettings, Geometry?>(nameof(TabGeometry), s => s.TabGeometry);

    private IconElement? _icon;
    private Geometry? _geometry;
    public IconElement? IconElement
    {
        get => _icon;
        internal set => SetAndRaise(IconElementProperty, ref _icon, value);
    }

    public Geometry? TabGeometry
    {
        get => _geometry;
        internal set => SetAndRaise(TabGeometryProperty, ref _geometry, value);
    }
}
