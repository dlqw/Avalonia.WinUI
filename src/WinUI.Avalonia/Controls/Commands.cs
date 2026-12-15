using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.Windows.Input;

namespace WinUI.Avalonia.Controls;

public class ExecuteRequestedEventArgs : EventArgs
{
    public ExecuteRequestedEventArgs(object? parameter) => Parameter = parameter;

    public object? Parameter { get; }
}

public class CanExecuteRequestedEventArgs : EventArgs
{
    public CanExecuteRequestedEventArgs(object? parameter) => Parameter = parameter;

    public object? Parameter { get; }

    public bool CanExecute { get; set; } = true;
}

/// <summary>
/// A reusable command that carries the WinUI command metadata used by buttons,
/// menu items and keyboard accelerators.
/// </summary>
public class XamlUICommand : ICommand
{
    private readonly List<KeyGesture> _keyboardAccelerators = new();

    public string? Label { get; set; }

    public string? Description { get; set; }

    public IconSource? IconSource { get; set; }

    public IList<KeyGesture> KeyboardAccelerators => _keyboardAccelerators;

    public event EventHandler<ExecuteRequestedEventArgs>? ExecuteRequested;
    public event EventHandler<CanExecuteRequestedEventArgs>? CanExecuteRequested;

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter)
    {
        var args = new CanExecuteRequestedEventArgs(parameter);
        CanExecuteRequested?.Invoke(this, args);
        return args.CanExecute;
    }

    public void Execute(object? parameter)
    {
        ExecuteRequested?.Invoke(this, new ExecuteRequestedEventArgs(parameter));
    }

    public void NotifyCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

public enum StandardUICommandKind
{
    None,
    Cut,
    Copy,
    Paste,
    SelectAll,
    Delete,
    Share,
    Save,
    Open,
    Close,
    Undo,
    Redo,
    Play,
    Pause,
    Stop,
    Forward,
    Backward
}

/// <summary>
/// Provides the standard label, icon and shortcut metadata for common commands.
/// </summary>
public class StandardUICommand : XamlUICommand
{
    public StandardUICommand()
    {
    }

    public StandardUICommand(StandardUICommandKind kind)
    {
        Kind = kind;
        Label = kind.ToString();
        Description = kind.ToString();
        IconSource = kind switch
        {
            StandardUICommandKind.Cut => new SymbolIconSource { Symbol = Symbol.Cut },
            StandardUICommandKind.Copy => new SymbolIconSource { Symbol = Symbol.Copy },
            StandardUICommandKind.Paste => new SymbolIconSource { Symbol = Symbol.Paste },
            StandardUICommandKind.SelectAll => null,
            StandardUICommandKind.Delete => new SymbolIconSource { Symbol = Symbol.Delete },
            StandardUICommandKind.Share => new SymbolIconSource { Symbol = Symbol.Share },
            StandardUICommandKind.Save => new SymbolIconSource { Symbol = Symbol.Save },
            StandardUICommandKind.Open => new SymbolIconSource { Symbol = Symbol.OpenFile },
            StandardUICommandKind.Close => new SymbolIconSource { Symbol = Symbol.Cancel },
            StandardUICommandKind.Undo => new SymbolIconSource { Symbol = Symbol.Undo },
            StandardUICommandKind.Redo => new SymbolIconSource { Symbol = Symbol.Redo },
            StandardUICommandKind.Play => new SymbolIconSource { Symbol = Symbol.Play },
            StandardUICommandKind.Pause => new SymbolIconSource { Symbol = Symbol.Pause },
            StandardUICommandKind.Stop => new SymbolIconSource { Symbol = Symbol.Stop },
            StandardUICommandKind.Forward => new SymbolIconSource { Symbol = Symbol.Forward },
            StandardUICommandKind.Backward => new SymbolIconSource { Symbol = Symbol.Back },
            _ => null
        };
    }

    public StandardUICommandKind Kind { get; }
}

/// <summary>
/// Applies a Fluent elevation shadow to a Border. Receivers are accepted for
/// source compatibility with the WinUI ThemeShadow API.
/// </summary>
public class ThemeShadow : AvaloniaObject
{
    public static readonly AttachedProperty<ThemeShadow?> ShadowProperty =
        AvaloniaProperty.RegisterAttached<ThemeShadow, Border, ThemeShadow?>("Shadow");

    private Border? _target;

    public IList<Visual> Receivers { get; } = new List<Visual>();

    public double Depth { get; set; } = 32;

    public Color Color { get; set; } = Color.FromArgb(0x40, 0, 0, 0);

    static ThemeShadow()
    {
        ShadowProperty.Changed.AddClassHandler<Border>((border, args) =>
        {
            if (args.NewValue is ThemeShadow shadow)
            {
                shadow._target = border;
                shadow.Apply();
            }
            else
            {
                border.BoxShadow = default;
            }
        });
    }

    public static ThemeShadow? GetShadow(Border border) => border.GetValue(ShadowProperty);

    public static void SetShadow(Border border, ThemeShadow? shadow) => border.SetValue(ShadowProperty, shadow);

    public void Apply()
    {
        if (_target is null)
            return;

        var color = $"#{Color.A:X2}{Color.R:X2}{Color.G:X2}{Color.B:X2}";
        _target.BoxShadow = BoxShadows.Parse($"0 {Depth:0} {Depth * 2:0} 0 {color}");
    }
}
