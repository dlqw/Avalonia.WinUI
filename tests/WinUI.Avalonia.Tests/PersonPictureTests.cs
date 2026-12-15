using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;
using Xunit;

namespace WinUI.Avalonia.Tests;

public class PersonPictureTests
{
    [AvaloniaFact]
    public void ChangingNamesNeverWritesGeneratedLettersIntoTheExplicitInitials()
    {
        var picture = new W.PersonPicture { DisplayName = "Amari Rivera" };
        picture.DisplayName = "Taylor Smith";
        Assert.True(string.IsNullOrEmpty(picture.Initials), $"Unexpected explicit initials '{picture.Initials}'");
        Assert.Equal("TS", picture.TemplateSettings.ActualInitials);
        picture.Initials = "AQ";
        picture.DisplayName = "Jo Chen";
        Assert.Equal("AQ", picture.TemplateSettings.ActualInitials);
        picture.Initials = "";
        Assert.Equal("JC", picture.TemplateSettings.ActualInitials);
    }

    [AvaloniaTheory]
    [InlineData(" Taylor  Ada  Swift ", "TS")]
    [InlineData("Jean-Paul Lee (Design)", "JL")]
    [InlineData("Alex [Contoso]", "A")]
    [InlineData("李明", "")]
    [InlineData("Jane.Doe", "J")]
    [InlineData("Αθήνα", "")]
    [InlineData("Фёдор Достоевский", "ФД")]
    [InlineData("e\u0301tienne -paul", "E\u0301P")]
    [InlineData("  ", "")]
    public void NameFallbackHandlesFullCharactersAndAnnotations(string name, string expected)
    {
        var picture = new W.PersonPicture { DisplayName = name };
        Assert.Equal(expected, picture.TemplateSettings.ActualInitials);
    }

    private static Window Open(W.PersonPicture picture)
    {
        var window = new Window { Width = 260, Height = 220, Content = picture };
        window.Show();
        Pump(window);
        return window;
    }

    private static void Pump(Window window)
    {
        for (int i = 0; i < 4; i++)
        {
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
        }
    }

    private static T Part<T>(Control parent, string name) where T : Control =>
        parent.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);

    [AvaloniaFact]
    public void TemplateRestoresThePhotoAfterGroupModeAndPreservesTheRequestedName()
    {
        var large = new DrawingImage();
        var small = new DrawingImage();
        var contact = new W.PersonPictureContact { FirstName = "Lee", LastName = "Frost",
            DisplayName = "Dr Lee Frost", LargeDisplayPicture = large, SmallDisplayPicture = small };
        var picture = new W.PersonPicture { Contact = contact, DisplayName = "Alex Smith" };
        var window = Open(picture);
        try
        {
            var settings = picture.TemplateSettings;
            var image = Part<Ellipse>(picture, "PART_Image");
            var letters = Part<TextBlock>(picture, "PART_Initials");
            var placeholder = Part<W.FontIcon>(picture, "PART_Placeholder");
            IImage? Source() => ((settings.ActualImageBrush as DrawingBrush)?.Drawing as ImageDrawing)?.ImageSource;
            Assert.Same(large, Source());
            Assert.Equal("AS", settings.ActualInitials);
            Assert.Same(settings.ActualImageBrush, image.Fill);
            Assert.False(letters.IsVisible);
            picture.PreferSmallImage = true;
            Assert.Same(small, Source());
            picture.ProfilePicture = large;
            picture.IsGroup = true;
            Assert.Same(large, Source());
            Assert.True(placeholder.IsVisible);
            Assert.Equal("\uE716", placeholder.Glyph);
            Assert.False(image.IsVisible);
            picture.IsGroup = false;
            Assert.True(image.IsVisible);
            picture.DisplayName = null;
            picture.ProfilePicture = null;
            Assert.Same(small, Source());
            Assert.Equal("LF", settings.ActualInitials);
            picture.Contact = null;
            Assert.Null(settings.ActualImageBrush);
            Assert.Same(settings, picture.TemplateSettings);
            Assert.True(placeholder.IsVisible);
            Assert.Equal("\uE77B", placeholder.Glyph);
            picture.DisplayName = "Jo Chen";
            Assert.True(letters.IsVisible);
            Assert.Equal("JC", letters.Text);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void BadgeUsesExactlyOnePresenterAndExposesTheUntruncatedNumber()
    {
        var picture = new W.PersonPicture { DisplayName = "A Lee", BadgeNumber = 187, BadgeGlyph = "\uE73E",
            BadgeText = "mentions", BadgeImageSource = new DrawingImage() };
        var window = Open(picture);
        try
        {
            var image = Part<Ellipse>(picture, "PART_BadgeImage");
            var number = Part<TextBlock>(picture, "PART_BadgeText");
            var glyph = Part<W.FontIcon>(picture, "PART_BadgeGlyph");
            var badge = Part<Grid>(picture, "PART_Badge");
            var peer = ControlAutomationPeer.CreatePeerForElement(picture)!;
            Assert.Equal(AutomationControlType.Image, peer.GetAutomationControlType());
            Assert.True(image.IsVisible && !number.IsVisible && !glyph.IsVisible);
            picture.BadgeImageSource = null;
            Assert.True(!image.IsVisible && number.IsVisible && !glyph.IsVisible);
            Assert.Equal("99+", number.Text);
            Assert.Equal("A Lee, 187 mentions", peer.GetName());
            picture.BadgeNumber = 0;
            Assert.True(!image.IsVisible && !number.IsVisible && glyph.IsVisible);
            Assert.Equal("A Lee, mentions", peer.GetName());
            picture.BadgeNumber = -1;
            Assert.False(badge.IsVisible);
            AutomationProperties.SetName(picture, "Custom");
            picture.BadgeNumber = 9;
            Assert.Equal("Custom", peer.GetName());
            Assert.Equal("9", number.Text);
            Assert.True(badge.IsVisible);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ResizingOneDimensionKeepsAllLayersCircular()
    {
        var picture = new W.PersonPicture { BadgeNumber = 12, DisplayName = "Jane Smith" };
        var window = Open(picture);
        try
        {
            var badge = Part<Grid>(picture, "PART_Badge");
            Assert.Equal(new Size(96,96), picture.Bounds.Size);
            Assert.Equal(new Rect(52,-4,48,48), badge.Bounds);
            picture.Width = 48;
            Pump(window);
            Assert.Equal(new Size(48,48), picture.Bounds.Size);
            Assert.Equal(new Rect(28,-4,24,24), badge.Bounds);
            Assert.Equal(20.16, Part<TextBlock>(picture, "PART_Initials").FontSize, 3);
            picture.Height = 128;
            Pump(window);
            Assert.Equal(new Size(128,128), picture.Bounds.Size);
            picture.Width = 110;
            picture.Height = 64;
            Pump(window);
            Assert.Equal(new Size(64,64), picture.Bounds.Size);
        }
        finally { window.Close(); }
    }

    private sealed class SlowContact : W.PersonPictureContact
    {
        public readonly TaskCompletionSource<Stream?> Result = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public CancellationToken Token { get; private set; }
        public override ValueTask<Stream?> OpenPictureAsync(bool preferSmallImage, CancellationToken cancellationToken)
        {
            Token = cancellationToken;
            return new(Result.Task);
        }
    }

    [AvaloniaFact]
    public async Task DelayedContactCannotReplaceAnotherPersonOrAnUnloadedControl()
    {
        var first = new SlowContact { FirstName = "Old" };
        var picture = new W.PersonPicture { Contact = first };
        var window = Open(picture);
        try
        {
            var next = new SlowContact { FirstName = "New" };
            picture.Contact = next;
            Assert.True(first.Token.IsCancellationRequested);
            using var obsolete = new MemoryStream([1, 2, 3]);
            first.Result.SetResult(obsolete);
            for (int i = 0; i < 40 && obsolete.CanRead; i++) await Task.Delay(10);
            Assert.False(obsolete.CanRead);
            Assert.Equal("N", picture.TemplateSettings.ActualInitials);
            Assert.Null(picture.TemplateSettings.ActualImageBrush);
            window.Content = null;
            Assert.True(next.Token.IsCancellationRequested);
            next.Result.SetResult(null);
        }
        finally { window.Close(); }
    }
}