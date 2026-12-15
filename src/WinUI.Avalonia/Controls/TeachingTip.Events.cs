using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace WinUI.Avalonia.Controls;

public enum TeachingTipCloseReason
{
    CloseButton,
    LightDismiss,
    Programmatic
}

public sealed class TeachingTipOpenedEventArgs : EventArgs
{
    internal TeachingTipOpenedEventArgs() { }
}

public sealed class TeachingTipClosedEventArgs : EventArgs
{
    internal TeachingTipClosedEventArgs(TeachingTipCloseReason reason) => Reason = reason;
    public TeachingTipCloseReason Reason { get; }
}

public sealed class TeachingTipDeferral : IDisposable
{
    private Action? _complete;
    internal TeachingTipDeferral(Action complete) => _complete = complete;
    public void Complete() => Interlocked.Exchange(ref _complete, null)?.Invoke();
    public void Dispose() => Complete();
}

public sealed class TeachingTipClosingEventArgs : EventArgs
{
    private readonly WeakReference<TeachingTip> _owner;
    private int _remaining = 1;
    private bool _sealed;

    internal TeachingTipClosingEventArgs(TeachingTip owner, TeachingTipCloseReason reason)
    {
        _owner = new(owner);
        Reason = reason;
    }

    public TeachingTipCloseReason Reason { get; }
    public bool Cancel { get; set; }

    public TeachingTipDeferral GetDeferral()
    {
        if (_sealed) throw new InvalidOperationException("Request deferrals inside the Closing handler.");
        Interlocked.Increment(ref _remaining);
        return new TeachingTipDeferral(Release);
    }

    internal void Seal()
    {
        _sealed = true;
        Release();
    }

    private void Release()
    {
        if (Interlocked.Decrement(ref _remaining) != 0) return;
        if (Dispatcher.UIThread.CheckAccess()) Complete();
        else Dispatcher.UIThread.Post(Complete);
    }

    private void Complete()
    {
        if (_owner.TryGetTarget(out var tip)) tip.CompleteClose(this);
    }
}

public sealed class TeachingTipTemplateSettings : AvaloniaObject
{
    public static readonly DirectProperty<TeachingTipTemplateSettings, Thickness> TopLeftHighlightMarginProperty =
        AvaloniaProperty.RegisterDirect<TeachingTipTemplateSettings, Thickness>(nameof(TopLeftHighlightMargin), s => s.TopLeftHighlightMargin);

    public static readonly DirectProperty<TeachingTipTemplateSettings, Thickness> TopRightHighlightMarginProperty =
        AvaloniaProperty.RegisterDirect<TeachingTipTemplateSettings, Thickness>(nameof(TopRightHighlightMargin), s => s.TopRightHighlightMargin);

    public static readonly DirectProperty<TeachingTipTemplateSettings, IconElement?> IconElementProperty =
        AvaloniaProperty.RegisterDirect<TeachingTipTemplateSettings, IconElement?>(nameof(IconElement), s => s.IconElement);

    private Thickness _left;
    private Thickness _right;
    private IconElement? _icon;

    public Thickness TopLeftHighlightMargin
    {
        get => _left;
        internal set => SetAndRaise(TopLeftHighlightMarginProperty, ref _left, value);
    }

    public Thickness TopRightHighlightMargin
    {
        get => _right;
        internal set => SetAndRaise(TopRightHighlightMarginProperty, ref _right, value);
    }

    public IconElement? IconElement
    {
        get => _icon;
        internal set => SetAndRaise(IconElementProperty, ref _icon, value);
    }
}
