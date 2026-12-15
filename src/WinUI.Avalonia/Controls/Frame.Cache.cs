using Avalonia.Controls;

namespace WinUI.Avalonia.Controls;

public partial class Frame
{
    private readonly Dictionary<Type, Page> _cache = new();
    private readonly LinkedList<Type> _recent = new();

    private Control ResolvePage(Type type)
    {
        if (_cache.TryGetValue(type, out var page)) return page;
        if (!typeof(Control).IsAssignableFrom(type))
            throw new ArgumentException("The navigation target must be a control.", nameof(type));
        return (Control)(Activator.CreateInstance(type) ??
            throw new InvalidOperationException($"Cannot create page type {type}."));
    }

    internal void UpdateCacheMode(Page page)
    {
        var type = page.GetType();
        if (!ReferenceEquals(page, Content) && !ReferenceEquals(_cache.GetValueOrDefault(type), page)) return;

        _recent.Remove(type);
        if (page.NavigationCacheMode == NavigationCacheMode.Disabled)
        {
            _cache.Remove(type);
            return;
        }

        _cache[type] = page;
        if (page.NavigationCacheMode == NavigationCacheMode.Enabled)
        {
            _recent.AddLast(type);
            TrimCache();
        }
    }

    private void TrimCache()
    {
        while (_recent.Count > CacheSize)
        {
            _cache.Remove(_recent.First!.Value);
            _recent.RemoveFirst();
        }
    }
}
