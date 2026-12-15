using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.VisualTree;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.ApplicationModel.Contacts;
using Windows.Storage.Streams;
using W = WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.WindowsTests;

internal static class PersonPictureChecks
{
    internal static async Task RunAsync()
    {
        var picture = new W.PersonPicture { DisplayName = "Amari Rivera", BadgeNumber = 103, BadgeText = "messages" };
        var window = new Window { Width = 280, Height = 240, Opacity = 0, Content = picture,
            ShowActivated = false, ShowInTaskbar = false };
        window.Show();
        Program.ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark, WinUIThemeVariants.HighContrast })
            {
                window.RequestedThemeVariant = theme;
                picture.Width = 96;
                window.UpdateLayout();
                var parts = picture.GetVisualDescendants().OfType<Control>().ToArray();
                var badge = parts.OfType<Grid>().Single(c => c.Name == "PART_Badge");
                var letters = parts.OfType<TextBlock>().Single(c => c.Name == "PART_Initials");
                var number = parts.OfType<TextBlock>().Single(c => c.Name == "PART_BadgeText");
                Program.Check(letters.Text == "AR" && Math.Abs(letters.FontSize - 40.32) < .01 &&
                    badge.Bounds.Size == new Size(48, 48) && number.Text == "99+" &&
                    AutomationProperties.GetName(picture) == "Amari Rivera, 103 messages",
                    $"{theme} PersonPicture initials={letters.Text} font={letters.FontSize} count={number.Text} badge={badge.Bounds}");
                picture.Width = 48;
                window.UpdateLayout();
                Program.Check(picture.Bounds.Size == new Size(48,48) && badge.Bounds.Size == new Size(24,24),
                    $"{theme} PersonPicture resized={picture.Bounds.Size} badge={badge.Bounds}");
            }
            using var large = await CreatePhoto(48);
            using var small = await CreatePhoto(12);
            picture.DisplayName = null;
            picture.Contact = new Contact
            {
                FirstName = "Jane", LastName = "Lee",
                SourceDisplayPicture = RandomAccessStreamReference.CreateFromStream(large)
            };
            await WaitForPhoto(picture, 48);
            picture.PreferSmallImage = true;
            picture.Contact = new Contact
            {
                FirstName = "Jane", LastName = "Lee",
                Thumbnail = RandomAccessStreamReference.CreateFromStream(small)
            };
            await WaitForPhoto(picture, 12);
            window.Content = null;
            window.UpdateLayout();
            Program.Check(picture.TemplateSettings.ActualImageBrush == null, "PersonPicture released contact bitmap on detach");
            window.Content = picture;
            window.UpdateLayout();
            await WaitForPhoto(picture, 12);
        }
        finally { window.Close(); }
    }

    private static async Task WaitForPhoto(W.PersonPicture picture, int width)
    {
        for (int i = 0; i < 200 && picture.TemplateSettings.ActualImageBrush == null; i++)
            await Task.Delay(15);
        var bitmap = (picture.TemplateSettings.ActualImageBrush as ImageBrush)?.Source as Bitmap;
        Program.Check(picture.TemplateSettings.ActualInitials == "JL" && bitmap?.PixelSize.Width == width,
            $"PersonPicture WinRT contact initials={picture.TemplateSettings.ActualInitials} width={bitmap?.PixelSize.Width} expected={width}");
    }

    private static async Task<InMemoryRandomAccessStream> CreatePhoto(int side)
    {
        using var bitmap = new RenderTargetBitmap(new PixelSize(side, side));
        using (var context = bitmap.CreateDrawingContext())
            context.FillRectangle(Brushes.OrangeRed, new Rect(0, 0, side, side));
        var stream = new InMemoryRandomAccessStream();
        using var data = new MemoryStream();
        bitmap.Save(data);
        await stream.WriteAsync(data.ToArray().AsBuffer());
        stream.Seek(0);
        return stream;
    }
}
