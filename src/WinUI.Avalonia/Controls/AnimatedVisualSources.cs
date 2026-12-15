using System.Collections.Generic;
using Avalonia;

namespace WinUI.Avalonia.Controls;

public class AnimatedVisualSource : IconSource
{
    public override IconElement CreateIconElement() => ApplyForeground(new AnimatedIcon { Source = this });

    public IList<AnimatedIconFrame>? Frames { get; set; } = new List<AnimatedIconFrame>();

    public IList<AnimatedIconState>? States { get; set; } = new List<AnimatedIconState>();

    public IconSource? FallbackIconSource { get; set; }
}

public class AnimatedIconSource : AnimatedVisualSource
{
    public static readonly StyledProperty<AnimatedVisualSource?> SourceProperty =
        AvaloniaProperty.Register<AnimatedIconSource, AnimatedVisualSource?>(nameof(Source));

    public static readonly StyledProperty<bool> MirroredWhenRightToLeftProperty =
        AnimatedIcon.MirroredWhenRightToLeftProperty.AddOwner<AnimatedIconSource>();

    public AnimatedVisualSource? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public bool MirroredWhenRightToLeft
    {
        get => GetValue(MirroredWhenRightToLeftProperty);
        set => SetValue(MirroredWhenRightToLeftProperty, value);
    }

    public override IconElement CreateIconElement() => ApplyForeground(new AnimatedIcon
    {
        Source = Source ?? this,
        FallbackIconSource = FallbackIconSource,
        MirroredWhenRightToLeft = MirroredWhenRightToLeft
    });
}

public class AnimatedBackVisualSource : AnimatedIconSource
{
    public AnimatedBackVisualSource() => AnimatedVisualSourceFactory.Initialize(this, Symbol.Back, 16);
}

public class AnimatedChevronDownSmallVisualSource : AnimatedIconSource
{
    public AnimatedChevronDownSmallVisualSource() => AnimatedVisualSourceFactory.Initialize(this, Symbol.ChevronDown, 12);
}

public class AnimatedChevronRightDownSmallVisualSource : AnimatedIconSource
{
    public AnimatedChevronRightDownSmallVisualSource() =>
        AnimatedVisualSourceFactory.InitializeDirectional(this, Symbol.ChevronRight, Symbol.ChevronDown, 12);
}

public class AnimatedChevronUpDownSmallVisualSource : AnimatedIconSource
{
    public AnimatedChevronUpDownSmallVisualSource() =>
        AnimatedVisualSourceFactory.InitializeDirectional(this, Symbol.ChevronUp, Symbol.ChevronDown, 12);
}

public class AnimatedFindVisualSource : AnimatedIconSource
{
    public AnimatedFindVisualSource() => AnimatedVisualSourceFactory.Initialize(this, Symbol.Find, 16);
}

public class AnimatedGlobalNavigationButtonVisualSource : AnimatedIconSource
{
    public AnimatedGlobalNavigationButtonVisualSource() => AnimatedVisualSourceFactory.Initialize(this, Symbol.GlobalNavButton, 16);
}

public class AnimatedSettingsVisualSource : AnimatedIconSource
{
    public AnimatedSettingsVisualSource() => AnimatedVisualSourceFactory.Initialize(this, Symbol.Settings, 16);
}

internal static class AnimatedVisualSourceFactory
{
    public static void Initialize(AnimatedIconSource source, Symbol symbol, double size)
    {
        var normal = new List<AnimatedIconFrame>
        {
            new() { Source = new SymbolIconSource { Symbol = symbol, FontSize = size }, Duration = System.TimeSpan.FromMilliseconds(167) }
        };
        var pointerOver = new List<AnimatedIconFrame>
        {
            new() { Source = new SymbolIconSource { Symbol = symbol, FontSize = size + 2 }, Duration = System.TimeSpan.FromMilliseconds(83) },
            new() { Source = new SymbolIconSource { Symbol = symbol, FontSize = size }, Duration = System.TimeSpan.FromMilliseconds(83) }
        };
        source.Frames = normal;
        var pressed = new List<AnimatedIconFrame>
        {
            new() { Source = new SymbolIconSource { Symbol = symbol, FontSize = size - 1 }, Duration = System.TimeSpan.FromMilliseconds(83) },
            new() { Source = new SymbolIconSource { Symbol = symbol, FontSize = size }, Duration = System.TimeSpan.FromMilliseconds(83) }
        };
        source.States = new List<AnimatedIconState>
        {
            new() { State = "Normal", Frames = normal },
            new() { State = "PointerOver", Frames = pointerOver },
            new() { State = "Pressed", Frames = pressed }
        };
        source.FallbackIconSource = normal[0].Source;
    }

    public static void InitializeDirectional(AnimatedIconSource source, Symbol offSymbol, Symbol onSymbol, double size)
    {
        var states = new List<AnimatedIconState>();
        foreach (var interaction in new[] { "Normal", "PointerOver", "Pressed" })
        {
            foreach (var on in new[] { false, true })
            {
                var symbol = on ? onSymbol : offSymbol;
                var frameSize = interaction == "PointerOver" ? size + 2 : interaction == "Pressed" ? size - 1 : size;
                states.Add(new AnimatedIconState
                {
                    State = interaction + (on ? "On" : "Off"),
                    Frames = new List<AnimatedIconFrame>
                    {
                        new() { Source = new SymbolIconSource { Symbol = symbol, FontSize = frameSize }, Duration = System.TimeSpan.FromMilliseconds(167) }
                    }
                });
            }
        }
        source.States = states;
        source.Frames = states[0].Frames;
        source.FallbackIconSource = new SymbolIconSource { Symbol = offSymbol, FontSize = size };
    }
}
