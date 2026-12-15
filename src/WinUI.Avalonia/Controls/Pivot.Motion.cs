using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

public partial class Pivot
{
    private DispatcherTimer? _timer;
    private readonly List<PageSlide> _slides = new();

    private void AnimatePage(Control presenter, bool forward)
    {
        if (!ItemCollectionTransitionProvider.AnimationsEnabled()) return;
        double sign = forward ? 1 : -1;
        void AddSlide(Control target, int group)
        {
            double distance = sign * (group == 0 ? 20 : 12 + 8 * group);
            _slides.Add(new PageSlide(target, distance, 0, delay: group * 28));
        }

        AddSlide(presenter, 0);
        foreach (var element in presenter.GetVisualDescendants().OfType<Control>())
        {
            var group = GetSlideInAnimationGroup(element);
            if (group != PivotSlideInAnimationGroup.Default) AddSlide(element, (int)group);
        }

        long start = Stopwatch.GetTimestamp();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += (_, _) =>
        {
            double elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            bool finished = true;
            foreach (var slide in _slides)
            {
                double remaining = Math.Clamp(1 - (elapsed - slide.Delay) / 220, 0, 1);
                slide.Move(1 - remaining * remaining * remaining);
                finished &= remaining == 0;
            }
            if (finished) CancelMotion();
        };
        _timer.Start();
    }

    private void CancelMotion()
    {
        _timer?.Stop();
        _timer = null;
        foreach (var slide in _slides) slide.Dispose();
        _slides.Clear();
    }
}
