using Avalonia;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public sealed class PersonPictureTemplateSettings : AvaloniaObject
{
    public static readonly DirectProperty<PersonPictureTemplateSettings, string> ActualInitialsProperty =
        AvaloniaProperty.RegisterDirect<PersonPictureTemplateSettings, string>(nameof(ActualInitials), s => s.ActualInitials);
    public static readonly DirectProperty<PersonPictureTemplateSettings, TileBrush?> ActualImageBrushProperty =
        AvaloniaProperty.RegisterDirect<PersonPictureTemplateSettings, TileBrush?>(nameof(ActualImageBrush), s => s.ActualImageBrush);

    private string _initials = string.Empty;
    private TileBrush? _brush;
    private IImage? _source;
    public string ActualInitials => _initials;
    public TileBrush? ActualImageBrush => _brush;

    internal void Update(string initials, IImage? image)
    {
        SetAndRaise(ActualInitialsProperty, ref _initials, initials);
        if (ReferenceEquals(_source, image)) return;
        _source = image;
        SetAndRaise(ActualImageBrushProperty, ref _brush, CreateBrush(image));
    }

    internal static TileBrush? CreateBrush(IImage? image) => image switch
    {
        null => null,
        IImageBrushSource source => new ImageBrush { Source = source, Stretch = Stretch.UniformToFill },
        _ => new DrawingBrush
        {
            Drawing = new ImageDrawing { ImageSource = image, Rect = new Rect(image.Size) },
            Stretch = Stretch.UniformToFill
        }
    };
}
