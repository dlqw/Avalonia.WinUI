using System.Threading.Tasks;

namespace Avalonia.WinUI.Controls;

/// <summary>
/// Data source contract for collections that append items while a list is
/// scrolled. The source owns its observable collection and appends new items in
/// LoadMoreItemsAsync.
/// </summary>
public interface ISupportIncrementalLoading
{
    bool HasMoreItems { get; }

    Task<int> LoadMoreItemsAsync(int count);
}
