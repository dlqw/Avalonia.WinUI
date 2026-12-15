using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using AvTextBlock = Avalonia.Controls.TextBlock;

namespace WinUI.Avalonia.Controls;

public class PersonPicture : TemplatedControl
{
    public static readonly StyledProperty<string?> InitialsProperty =
        AvaloniaProperty.Register<PersonPicture, string?>(nameof(Initials));

    public string? Initials
    {
        get => GetValue(InitialsProperty);
        set => SetValue(InitialsProperty, value);
    }

    public static readonly StyledProperty<string?> DisplayNameProperty =
        AvaloniaProperty.Register<PersonPicture, string?>(nameof(DisplayName));

    public string? DisplayName
    {
        get => GetValue(DisplayNameProperty);
        set => SetValue(DisplayNameProperty, value);
    }

    public static readonly StyledProperty<IImage?> ProfilePictureProperty =
        AvaloniaProperty.Register<PersonPicture, IImage?>(nameof(ProfilePicture));

    public IImage? ProfilePicture
    {
        get => GetValue(ProfilePictureProperty);
        set => SetValue(ProfilePictureProperty, value);
    }

    public static readonly StyledProperty<PersonPictureContact?> ContactProperty =
        AvaloniaProperty.Register<PersonPicture, PersonPictureContact?>(nameof(Contact));

    public PersonPictureContact? Contact
    {
        get => GetValue(ContactProperty);
        set => SetValue(ContactProperty, value);
    }

    public static readonly StyledProperty<bool> PreferSmallImageProperty =
        AvaloniaProperty.Register<PersonPicture, bool>(nameof(PreferSmallImage));

    public bool PreferSmallImage
    {
        get => GetValue(PreferSmallImageProperty);
        set => SetValue(PreferSmallImageProperty, value);
    }

    public static readonly StyledProperty<bool> IsGroupProperty =
        AvaloniaProperty.Register<PersonPicture, bool>(nameof(IsGroup));

    public bool IsGroup
    {
        get => GetValue(IsGroupProperty);
        set => SetValue(IsGroupProperty, value);
    }

    public static readonly StyledProperty<int> BadgeNumberProperty =
        AvaloniaProperty.Register<PersonPicture, int>(nameof(BadgeNumber));

    public int BadgeNumber
    {
        get => GetValue(BadgeNumberProperty);
        set => SetValue(BadgeNumberProperty, value);
    }

    public static readonly StyledProperty<string?> BadgeGlyphProperty =
        AvaloniaProperty.Register<PersonPicture, string?>(nameof(BadgeGlyph));

    public string? BadgeGlyph
    {
        get => GetValue(BadgeGlyphProperty);
        set => SetValue(BadgeGlyphProperty, value);
    }

    public static readonly StyledProperty<IImage?> BadgeImageSourceProperty =
        AvaloniaProperty.Register<PersonPicture, IImage?>(nameof(BadgeImageSource));

    public IImage? BadgeImageSource
    {
        get => GetValue(BadgeImageSourceProperty);
        set => SetValue(BadgeImageSourceProperty, value);
    }

    public static readonly StyledProperty<string?> BadgeTextProperty =
        AvaloniaProperty.Register<PersonPicture, string?>(nameof(BadgeText));

    public string? BadgeText
    {
        get => GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    public static readonly DirectProperty<PersonPicture, PersonPictureTemplateSettings> TemplateSettingsProperty =
        AvaloniaProperty.RegisterDirect<PersonPicture, PersonPictureTemplateSettings>(nameof(TemplateSettings), s => s.TemplateSettings);

    public PersonPictureTemplateSettings TemplateSettings { get; } = new();

    private AvTextBlock? _letters;
    private FontIcon? _placeholder;
    private Ellipse? _photo;
    private Grid? _badge;
    private AvTextBlock? _number;
    private FontIcon? _glyph;
    private Ellipse? _badgeImage;
    private CancellationTokenSource? _load;
    private Bitmap? _decodedPhoto;
    private IDisposable? _automaticName;

    public PersonPicture()
    {
        SizeChanged += Resize;
        UpdatePicture();
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _letters = e.NameScope.Find<AvTextBlock>("PART_Initials");
        _placeholder = e.NameScope.Find<FontIcon>("PART_Placeholder");
        _photo = e.NameScope.Find<Ellipse>("PART_Image");
        _badge = e.NameScope.Find<Grid>("PART_Badge");
        _number = e.NameScope.Find<AvTextBlock>("PART_BadgeText");
        _glyph = e.NameScope.Find<FontIcon>("PART_BadgeGlyph");
        _badgeImage = e.NameScope.Find<Ellipse>("PART_BadgeImage");
        UpdatePicture();
        UpdateBadge();
        UpdateSize(Math.Min(Bounds.Width, Bounds.Height));
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var property = change.Property;
        if (property == ContactProperty || property == PreferSmallImageProperty || property == ProfilePictureProperty)
            RefreshPhoto();
        else if (property == InitialsProperty || property == DisplayNameProperty || property == IsGroupProperty)
            UpdatePicture();
        else if (property == BadgeGlyphProperty || property == BadgeNumberProperty ||
                 property == BadgeImageSourceProperty || property == BadgeTextProperty)
            UpdateBadge();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        RefreshPhoto();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        CancelPhoto();
    }

    private void CancelPhoto()
    {
        var pending = _load;
        _load = null;
        pending?.Cancel();
        var photo = _decodedPhoto;
        _decodedPhoto = null;
        UpdatePicture();
        photo?.Dispose();
    }

    private void RefreshPhoto()
    {
        CancelPhoto();
        if (ProfilePicture != null || Contact is not { } contact ||
            contact.GetImage(PreferSmallImage) != null || !this.IsAttachedToVisualTree()) return;
        _load = new CancellationTokenSource();
        _ = LoadPhotoAsync(contact, PreferSmallImage, _load);
    }

    private async Task LoadPhotoAsync(PersonPictureContact contact, bool small, CancellationTokenSource request)
    {
        Bitmap? bitmap = null;
        try
        {
            using var stream = await contact.OpenPictureAsync(small, request.Token);
            if (stream == null || request.IsCancellationRequested) return;
            bitmap = await Task.Run(() => new Bitmap(stream), request.Token);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // A missing, unreadable or invalid contact photo leaves the name or the icon in place.
            if (!request.IsCancellationRequested)
                global::Avalonia.Logging.Logger.TryGet(global::Avalonia.Logging.LogEventLevel.Warning, "PersonPicture")
                    ?.Log(this, "Contact picture could not be decoded ({Error}).", ex.GetType().Name);
        }
        finally
        {
            if (_load == request) _load = null;
            request.Dispose();
        }
        if (bitmap == null) return;
        if (request.IsCancellationRequested || Contact != contact || !this.IsAttachedToVisualTree())
        {
            bitmap.Dispose();
            return;
        }
        _decodedPhoto = bitmap;
        UpdatePicture();
    }

    private void UpdatePicture()
    {
        var initials = string.IsNullOrEmpty(Initials) ? PersonPictureInitials.FromName(DisplayName) : Initials;
        if (initials.Length == 0) initials = PersonPictureInitials.ForContact(Contact);
        var photo = ProfilePicture ?? Contact?.GetImage(PreferSmallImage) ?? _decodedPhoto;
        TemplateSettings.Update(initials, photo);
        if (_letters != null) _letters.IsVisible = !IsGroup && photo == null && initials.Length > 0;
        if (_photo != null) _photo.IsVisible = !IsGroup && photo != null;
        if (_placeholder != null)
        {
            _placeholder.Glyph = IsGroup ? "\uE716" : "\uE77B";
            _placeholder.IsVisible = IsGroup || photo == null && initials.Length == 0;
        }
        UpdateName();
    }

    private void UpdateBadge()
    {
        bool image = BadgeImageSource != null;
        bool number = !image && BadgeNumber > 0;
        bool glyph = !image && BadgeNumber == 0 && !string.IsNullOrEmpty(BadgeGlyph);
        if (_badge != null) _badge.IsVisible = image || number || glyph;
        if (_badgeImage != null)
        {
            _badgeImage.IsVisible = image;
            _badgeImage.Fill = PersonPictureTemplateSettings.CreateBrush(BadgeImageSource);
        }
        if (_number != null)
        {
            _number.IsVisible = number;
            _number.Text = !number ? string.Empty : BadgeNumber > 99 ? "99+" : BadgeNumber.ToString(CultureInfo.InvariantCulture);
        }
        if (_glyph != null)
        {
            _glyph.IsVisible = glyph;
            _glyph.Glyph = glyph ? BadgeGlyph : null;
        }
        UpdateName();
    }

    private void UpdateName()
    {
        bool chinese = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
        string name = IsGroup ? (chinese ? "群组" : "Group")
            : Contact?.Name is { Length: > 0 } fullName ? fullName
            : !string.IsNullOrEmpty(DisplayName) ? DisplayName
            : !string.IsNullOrEmpty(Initials) ? Initials : chinese ? "用户" : "Person";
        if (BadgeNumber > 0)
        {
            var label = !string.IsNullOrEmpty(BadgeText) ? BadgeText : chinese ? "个项目" : BadgeNumber == 1 ? "item" : "items";
            name += $", {BadgeNumber} {label}";
        }
        else if (!string.IsNullOrEmpty(BadgeGlyph) || BadgeImageSource != null)
            name += ", " + (!string.IsNullOrEmpty(BadgeText) ? BadgeText : chinese ? "图标" : "icon");

        // Local accessibility names and application bindings take precedence.
        var previous = _automaticName;
        _automaticName = SetValue(AutomationProperties.NameProperty, name, BindingPriority.Style);
        previous?.Dispose();
    }

    private void Resize(object? sender, SizeChangedEventArgs e)
    {
        var size = e.NewSize;
        double side = size.Width == e.PreviousSize.Width ? size.Height :
            size.Height == e.PreviousSize.Height ? size.Width : Math.Min(size.Width, size.Height);
        if (side <= 0) return;
        if (size.Width != size.Height)
        {
            if (size.Width != side) SetCurrentValue(WidthProperty, side);
            if (size.Height != side) SetCurrentValue(HeightProperty, side);
        }
        UpdateSize(side);
    }

    private void UpdateSize(double side)
    {
        if (side <= 0) return;
        double size = Math.Max(1, side * .42);
        if (_letters != null) _letters.FontSize = size;
        if (_placeholder != null) _placeholder.FontSize = size;
        if (_badge != null) _badge.Width = _badge.Height = side / 2;
        if (_glyph != null) _glyph.FontSize = Math.Max(1, side * .3);
        if (_number != null) _number.FontSize = Math.Max(1, side * .3);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new PicturePeer(this);

    private sealed class PicturePeer(PersonPicture owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;
        protected override string GetClassNameCore() => nameof(PersonPicture);
        protected override IReadOnlyList<AutomationPeer> GetChildrenCore() => Array.Empty<AutomationPeer>();
    }
}
