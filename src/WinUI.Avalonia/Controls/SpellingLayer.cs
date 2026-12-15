using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

internal sealed class SpellingLayer : Control
{
    public TextPresenter? Presenter { get; set; }
    public IReadOnlyList<SpellingIssue> Issues { get; set; } = [];

    public override void Render(DrawingContext context)
    {
        if (Issues.Count == 0 || Presenter is not { } presenter ||
            presenter.TranslatePoint(default, this) is not { } offset) return;

        Draw(context, presenter.TextLayout, Issues, offset);
    }

    internal static void Draw(DrawingContext context, global::Avalonia.Media.TextFormatting.TextLayout layout,
        IReadOnlyList<SpellingIssue> issues, Point offset)
    {
        if (issues.Count == 0) return;
        var pen = new Pen(Brushes.IndianRed, 1.25);
        foreach (var issue in issues)
        {
            foreach (var rect in layout.HitTestTextRange(issue.Start, issue.Length))
            {
                var baseline = offset.Y + rect.Bottom - 1;
                var last = new Point(offset.X + rect.Left, baseline);
                for (int i = 1; i * 2 <= rect.Width; i++)
                {
                    var next = new Point(last.X + 2, baseline - (i % 2) * 1.6);
                    context.DrawLine(pen, last, next);
                    last = next;
                }
            }
        }
    }
}
