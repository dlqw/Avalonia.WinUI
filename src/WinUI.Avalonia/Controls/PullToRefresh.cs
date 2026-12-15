using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using System;

namespace WinUI.Avalonia.Controls;

public class RefreshStateChangedEventArgs : EventArgs
{
    public RefreshStateChangedEventArgs(RefreshVisualizerState oldState, RefreshVisualizerState newState)
    {
        OldState = oldState;
        NewState = newState;
    }

    public RefreshVisualizerState OldState { get; }

    public RefreshVisualizerState NewState { get; }
}

public class RefreshVisualizer : global::Avalonia.Controls.RefreshVisualizer
{
    public event EventHandler<RefreshStateChangedEventArgs>? RefreshStateChanged;

    public RefreshVisualizer()
    {
        PropertyChanged += (_, args) =>
        {
            if (args.Property != global::Avalonia.Controls.RefreshVisualizer.RefreshVisualizerStateProperty)
                return;
            RefreshStateChanged?.Invoke(this, new RefreshStateChangedEventArgs(
                args.GetOldValue<RefreshVisualizerState>(),
                args.GetNewValue<RefreshVisualizerState>()));
        };
    }
}

public class PullToRefresh : RefreshContainer
{
    private global::Avalonia.Controls.RefreshVisualizer? _subscribedVisualizer;

    public RefreshVisualizerState RefreshState => Visualizer?.GetValue(RefreshVisualizer.RefreshVisualizerStateProperty) ?? RefreshVisualizerState.Idle;

    public event EventHandler<RefreshStateChangedEventArgs>? RefreshStateChanged;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        AttachVisualizer(Visualizer);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == VisualizerProperty)
            AttachVisualizer(change.GetNewValue<global::Avalonia.Controls.RefreshVisualizer?>());
    }

    private void AttachVisualizer(global::Avalonia.Controls.RefreshVisualizer? visualizer)
    {
        if (_subscribedVisualizer is not null)
            _subscribedVisualizer.PropertyChanged -= OnVisualizerPropertyChanged;
        _subscribedVisualizer = visualizer;
        if (_subscribedVisualizer is not null)
            _subscribedVisualizer.PropertyChanged += OnVisualizerPropertyChanged;
    }

    private void OnVisualizerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != RefreshVisualizer.RefreshVisualizerStateProperty)
            return;
        RefreshStateChanged?.Invoke(this, new RefreshStateChangedEventArgs(
            e.GetOldValue<RefreshVisualizerState>(),
            e.GetNewValue<RefreshVisualizerState>()));
    }
}
