using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Metadata;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WinUI.Avalonia.Controls;

using AvaloniaScrollViewer = global::Avalonia.Controls.ScrollViewer;

public sealed class HubSectionHeaderClickEventArgs(HubSection section) : EventArgs
{
    public HubSection Section { get; } = section;
}

public sealed class SectionsInViewChangedEventArgs(IReadOnlyList<HubSection> added, IReadOnlyList<HubSection> removed) : EventArgs
{
    public IReadOnlyList<HubSection> AddedSections { get; } = added;
    public IReadOnlyList<HubSection> RemovedSections { get; } = removed;
}

public class HubSection : HeaderedContentControl
{
    public static readonly StyledProperty<bool> IsHeaderInteractiveProperty =
        AvaloniaProperty.Register<HubSection, bool>(nameof(IsHeaderInteractive));

    public bool IsHeaderInteractive
    {
        get => GetValue(IsHeaderInteractiveProperty);
        set => SetValue(IsHeaderInteractiveProperty, value);
    }

    private Button? _header;
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_header is not null) _header.Click -= OnHeaderClick;
        base.OnApplyTemplate(e);
        _header = e.NameScope.Find<Button>("PART_HeaderButton");
        if (_header is not null) _header.Click += OnHeaderClick;
    }

    private void OnHeaderClick(object? sender, RoutedEventArgs e)
    {
        if (IsHeaderInteractive) this.FindAncestorOfType<Hub>()?.InvokeHeader(this);
    }
}

public class Hub : TemplatedControl, ISemanticZoomInformation
{
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<Hub, object?>(nameof(Header));
    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<Hub, IDataTemplate?>(nameof(HeaderTemplate));
    public static readonly StyledProperty<int> DefaultSectionIndexProperty =
        AvaloniaProperty.Register<Hub, int>(nameof(DefaultSectionIndex), validate: value => value >= 0);
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<Hub, Orientation>(nameof(Orientation), Orientation.Horizontal);

    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    public IDataTemplate? HeaderTemplate { get => GetValue(HeaderTemplateProperty); set => SetValue(HeaderTemplateProperty, value); }
    public int DefaultSectionIndex { get => GetValue(DefaultSectionIndexProperty); set => SetValue(DefaultSectionIndexProperty, value); }
    public Orientation Orientation { get => GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }

    [Content] public AvaloniaList<HubSection> Sections { get; } = new();
    public AvaloniaList<object?> SectionHeaders { get; } = new();
    public IReadOnlyList<HubSection> SectionsInView { get; private set; } = Array.Empty<HubSection>();
    public event EventHandler<HubSectionHeaderClickEventArgs>? SectionHeaderClick;
    public event EventHandler<SectionsInViewChangedEventArgs>? SectionsInViewChanged;

    private AvaloniaScrollViewer? _viewer;
    private StackPanel? _panel;
    private HubSection? _destination;
    private readonly HashSet<HubSection> _observed = new();
    private bool _scheduled;
    private bool _horizontal => Orientation == Orientation.Horizontal;

    public Hub()
    {
        Focusable = true;
        Sections.CollectionChanged += (_, _) => SyncSections();
    }

    internal void InvokeHeader(HubSection section) => SectionHeaderClick?.Invoke(this, new(section));

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_viewer is not null) _viewer.ScrollChanged -= Scrolled;
        _panel?.Children.Clear();
        base.OnApplyTemplate(e);
        _viewer = e.NameScope.Find<AvaloniaScrollViewer>("PART_Viewer");
        _panel = e.NameScope.Find<StackPanel>("PART_Sections");
        if (_viewer is not null) _viewer.ScrollChanged += Scrolled;
        SyncSections();
        Configure();
    }

    private void Scrolled(object? sender, ScrollChangedEventArgs e) => ScheduleViewport();

    private void SyncSections()
    {
        foreach (var old in _observed.Except(Sections).ToArray())
        {
            old.PropertyChanged -= SectionChanged;
            _observed.Remove(old);
            _panel?.Children.Remove(old);
        }
        for (var i = 0; i < Sections.Count; i++)
        {
            var section = Sections[i];
            if (_observed.Add(section)) section.PropertyChanged += SectionChanged;
            if (_panel is null) continue;
            int old = _panel.Children.IndexOf(section);
            if (old < 0) _panel.Children.Insert(i, section);
            else if (old != i) _panel.Children.Move(old, i);
        }
        SectionHeaders.Clear();
        SectionHeaders.AddRange(Sections.Select(s => s.Header));
        if (_destination is not null && !Sections.Contains(_destination)) _destination = null;
        if (SectionsInView.Count == 0 && _destination is null)
            _destination = Sections.ElementAtOrDefault(DefaultSectionIndex);
        ScheduleViewport();
    }

    private void SectionChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (sender is not HubSection section) return;
        if (e.Property == HubSection.HeaderProperty)
        {
            var index = Sections.IndexOf(section);
            if (index >= 0) SectionHeaders[index] = section.Header;
        }
        if (e.Property == BoundsProperty || e.Property == IsVisibleProperty) ScheduleViewport();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == OrientationProperty || change.Property == DefaultSectionIndexProperty) Configure();
    }

    private void Configure()
    {
        if (_viewer is null || _panel is null) return;
        _panel.Orientation = Orientation;
        _viewer.HorizontalScrollBarVisibility = _horizontal ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        _viewer.VerticalScrollBarVisibility = _horizontal ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
        _destination = Sections.ElementAtOrDefault(DefaultSectionIndex);
        ScheduleViewport();
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        ScheduleViewport();
        return size;
    }

    public void ScrollToSection(HubSection section)
    {
        ArgumentNullException.ThrowIfNull(section);
        if (!Sections.Contains(section)) throw new ArgumentException("The section does not belong to this Hub.", nameof(section));
        _destination = section;
        ScheduleViewport();
    }

    private void ScheduleViewport()
    {
        if (_scheduled || _viewer is null) return;
        _scheduled = true;
        Dispatcher.UIThread.Post(UpdateViewport, DispatcherPriority.Loaded);
    }

    private void UpdateViewport()
    {
        _scheduled = false;
        if (_viewer is null || !_viewer.IsAttachedToVisualTree() || _viewer.Viewport.Width <= 0 || _viewer.Viewport.Height <= 0) return;
        if (_destination is { IsArrangeValid: true } section)
        {
            _destination = null;
            _viewer.Offset = _horizontal ? new Vector(section.Bounds.X, 0) : new Vector(0, section.Bounds.Y);
        }
        var view = new Rect(new Point(_viewer.Offset.X, _viewer.Offset.Y), _viewer.Viewport);
        var visible = Sections.Where(s => s.IsVisible && view.Intersects(s.Bounds)).ToArray();
        if (visible.SequenceEqual(SectionsInView)) return;
        var previous = SectionsInView;
        SectionsInView = Array.AsReadOnly(visible);
        SectionsInViewChanged?.Invoke(this, new(visible.Except(previous).ToArray(), previous.Except(visible).ToArray()));
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || Sections.Count == 0) return;
        var index = SectionsInView.Count == 0 ? 0 : Sections.IndexOf(SectionsInView[0]);
        int next = e.Key switch
        {
            Key.Home => 0,
            Key.End => Sections.Count - 1,
            Key.PageDown => index + 1,
            Key.PageUp => index - 1,
            Key.Left when _horizontal => index - 1,
            Key.Right when _horizontal => index + 1,
            Key.Up when !_horizontal => index - 1,
            Key.Down when !_horizontal => index + 1,
            _ => -1
        };
        if (next < 0 || next >= Sections.Count) return;
        ScrollToSection(Sections[next]);
        e.Handled = true;
    }

    public SemanticZoom? SemanticZoomOwner { get; set; }
    public bool IsZoomedInView { get; set; }
    public bool IsActiveView { get; set; } = true;
    public void MakeVisible(SemanticZoomLocation item)
    {
        if (item.Item is null) return;
        var match = Sections.FirstOrDefault(s => s == item.Item || Equals(s.Header, item.Item) || Equals(s.DataContext, item.Item));
        if (match is not null) ScrollToSection(match);
    }

    public void InitializeViewChange() => PseudoClasses.Set(":changingview", true);
    public void CompleteViewChange() => PseudoClasses.Set(":changingview", false);
    public void StartViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination)
    {
        if (SectionsInView.FirstOrDefault() is not { } section) return;
        source.Item ??= section.Header ?? section;
        source.Bounds = section.Bounds;
        destination.Item ??= source.Item;
    }

    public void StartViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination) => MakeVisible(destination);
    public void CompleteViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination) => IsActiveView = false;
    public void CompleteViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination)
    {
        IsActiveView = true;
        ScheduleViewport();
    }
}
