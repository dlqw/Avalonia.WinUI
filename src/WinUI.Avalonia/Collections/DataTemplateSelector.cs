using Avalonia.Controls;
using Avalonia.Controls.Templates;

namespace WinUI.Avalonia.Controls;

/// <summary>
/// Selects a data template for an item. Implementations may inspect the item,
/// its type or the container that will host it.
/// </summary>
public interface IDataTemplateSelector
{
    IDataTemplate? SelectTemplate(object? item, Control? container);
}

/// <summary>
/// Base class for state free WinUI style template selectors.
/// </summary>
public abstract class DataTemplateSelector : IDataTemplateSelector, IDataTemplate
{
    public abstract IDataTemplate? SelectTemplate(object? item, Control? container);

    public Control? Build(object? param)
        => SelectTemplate(param, null)?.Build(param);

    public bool Match(object? data) => SelectTemplate(data, null) is not null;
}
