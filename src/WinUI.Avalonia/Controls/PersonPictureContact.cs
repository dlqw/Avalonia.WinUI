using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

/// <summary>Immutable contact data. Images supplied by the caller remain owned by the caller.</summary>
public partial class PersonPictureContact
{
    public string? Id { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public string? DisplayName { get; init; }
    public IImage? LargeDisplayPicture { get; init; }
    public IImage? SmallDisplayPicture { get; init; }
    public IImage? SourceDisplayPicture { get; init; }
    public IImage? Thumbnail { get; init; }

    internal string Name => !string.IsNullOrWhiteSpace(DisplayName)
        ? DisplayName : $"{FirstName} {LastName}".Trim();

    internal IImage? GetImage(bool preferSmall) =>
        (preferSmall ? SmallDisplayPicture : null) ?? LargeDisplayPicture ?? SmallDisplayPicture ??
        SourceDisplayPicture ?? Thumbnail;

    /// <summary>
    /// Opens a new stream when the contact doesn't have an in-memory image.
    /// The control disposes the stream, including when the contact changes during loading.
    /// </summary>
    public virtual ValueTask<Stream?> OpenPictureAsync(bool preferSmallImage, CancellationToken cancellationToken)
        => ValueTask.FromResult<Stream?>(null);
}

