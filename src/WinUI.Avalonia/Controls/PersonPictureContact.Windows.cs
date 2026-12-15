#if WINDOWS
using NativeContact = Windows.ApplicationModel.Contacts.Contact;

namespace WinUI.Avalonia.Controls;

public partial class PersonPictureContact
{
    public static implicit operator PersonPictureContact?(NativeContact? contact)
        => contact is null ? null : new WindowsContact(contact)
        {
            Id = contact.Id,
            DisplayName = contact.DisplayName,
            FirstName = contact.FirstName,
            LastName = contact.LastName
        };

    private sealed class WindowsContact(NativeContact contact) : PersonPictureContact
    {
        public override async ValueTask<Stream?> OpenPictureAsync(bool preferSmallImage, CancellationToken cancellationToken)
        {
            var source = (preferSmallImage ? contact.SmallDisplayPicture : null)
                ?? contact.LargeDisplayPicture ?? contact.SmallDisplayPicture
                ?? contact.SourceDisplayPicture ?? contact.Thumbnail;
            if (source == null) return null;
            var stream = await source.OpenReadAsync().AsTask(cancellationToken);
            return stream.AsStreamForRead();
        }
    }
}
#endif
