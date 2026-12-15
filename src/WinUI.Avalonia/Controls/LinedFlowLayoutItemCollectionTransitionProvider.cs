using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Operation = WinUI.Avalonia.Controls.ItemCollectionTransitionOperation;
using Trigger = WinUI.Avalonia.Controls.ItemCollectionTransitionTriggers;

namespace WinUI.Avalonia.Controls;

public class LinedFlowLayoutItemCollectionTransitionProvider : ItemCollectionTransitionProvider
{
    private readonly Dictionary<Control, Motion> _running = [];
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Render)
    {
        Interval = TimeSpan.FromMilliseconds(16)
    };

    public LinedFlowLayoutItemCollectionTransitionProvider() => _timer.Tick += Tick;

    protected override bool ShouldAnimateCore(ItemCollectionTransition transition) => true;

    protected override void StartTransitions(IList<ItemCollectionTransition> transitions)
    {
        bool replacing = transitions.Any(t => t.Operation == Operation.Add);
        foreach (var transition in transitions)
        {
            bool removing = transition.Operation == Operation.Remove;
            if (removing && replacing && transition.Triggers.HasFlag(Trigger.CollectionChangeReset)) continue;
            var target = removing ? transition.Removal?.Image : transition.Element;
            if (target == null || !target.IsAttachedToVisualTree()) continue;
            if (_running.Remove(target, out var previous)) previous.Finish();
            _running[target] = new Motion(target, transition.Start());
        }
        if (_running.Count > 0) _timer.Start();
    }

    private void Tick(object? sender, EventArgs e)
    {
        foreach (var (element, motion) in _running.ToArray())
        {
            if (motion.Advance()) continue;
            if (_running.Remove(element)) motion.Finish();
        }
        if (_running.Count == 0) _timer.Stop();
    }

    private sealed class Motion
    {
        private readonly Control _target;
        private readonly object? _data;
        private readonly ItemCollectionTransitionProgress _progress;
        private readonly Operation _operation;
        private readonly long _start = Stopwatch.GetTimestamp();
        private readonly double _opacity;
        private readonly Vector _delta;
        private readonly TranslateTransform _translation = new();
        private readonly bool _reveal;
        private readonly IDisposable? _transform;
        private IDisposable? _clip;
        private IDisposable? _fade;

        public Motion(Control target, ItemCollectionTransitionProgress progress)
        {
            _target = target;
            _data = target.DataContext;
            _opacity = target.Opacity;
            _progress = progress;
            var transition = progress.Transition;
            _operation = transition.Operation;
            _delta = _operation switch
            {
                Operation.Add => new Vector(0, 12),
                Operation.Remove => new Vector(0, -8),
                _ => transition.OldBounds.Position - transition.NewBounds.Position
            };
            ITransform transform = _translation;
            if (target.RenderTransform is { } original)
                transform = new TransformGroup { Children = { new MatrixTransform(original.Value), _translation } };
            _transform = target.SetValue(Visual.RenderTransformProperty, transform, BindingPriority.Animation);
            if (_operation == Operation.Move && target.Clip == null &&
                transition.NewBounds.Width > transition.OldBounds.Width && transition.OldBounds.Width > 0)
            {
                _reveal = true;
            }
            Apply(0);
        }

        public bool Advance()
        {
            if (!_target.IsAttachedToVisualTree() || !ReferenceEquals(_data, _target.DataContext)) return false;
            double duration = _operation == Operation.Remove ? 130 : 230;
            double t = Stopwatch.GetElapsedTime(_start).TotalMilliseconds / duration;
            if (t >= 1) return false;
            Apply(1 - Math.Pow(1 - t, 3));
            return true;
        }

        private void Apply(double t)
        {
            bool removing = _operation == Operation.Remove;
            double fraction = removing ? t : 1 - t;
            _translation.X = _delta.X * fraction;
            _translation.Y = _delta.Y * fraction;
            if (_reveal)
            {
                var transition = _progress.Transition;
                double growth = transition.NewBounds.Width - transition.OldBounds.Width;
                var rect = new Rect(0, 0, Math.Max(0, _target.Bounds.Width - growth * fraction),
                    _target.Bounds.Height);
                // Hit testing must see the expanded geometry as well as the rendered frame.
                var lastClip = _clip;
                _clip = _target.SetValue(Visual.ClipProperty, new RectangleGeometry(rect), BindingPriority.Animation);
                lastClip?.Dispose();
            }
            if (_operation == Operation.Move) return;
            var previous = _fade;
            _fade = _target.SetValue(Visual.OpacityProperty, _opacity * (1 - fraction), BindingPriority.Animation);
            previous?.Dispose();
        }

        public void Finish()
        {
            _fade?.Dispose();
            _clip?.Dispose();
            _transform?.Dispose();
            _progress.Complete();
        }
    }
}
