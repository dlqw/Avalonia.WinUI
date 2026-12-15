using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace WinUI.Avalonia.Controls;

public partial class PagerControl
{
    private Button? _current;
    private readonly TranslateTransform _translation = new();

    // A zero stands for a separator. All other entries are one-based page numbers.
    private IEnumerable<int> GetPanelEntries()
    {
        int total = NumberOfPages;
        int selected = SelectedPageIndex;
        bool ends = ButtonPanelAlwaysShowFirstLastPageIndex;
        if (total < 0)
        {
            if (selected < 3) return Enumerable.Range(1, 5);
            int center = Math.Min(selected, int.MaxValue - 2);
            return new[] { 1, 0, center, center + 1, center + 2 };
        }
        if (total <= 7) return Enumerable.Range(1, total);
        if (selected < 4)
            return ends ? new[] { 1, 2, 3, 4, 5, 0, total } : Enumerable.Range(1, 5);
        if (selected >= total - 4)
            return ends ? new[] { 1, 0, total - 4, total - 3, total - 2, total - 1, total }
                : Enumerable.Range(total - 4, 5);
        return ends ? new[] { 1, 0, selected, selected + 1, selected + 2, 0, total }
            : Enumerable.Range(selected, 3);
    }

    private void UpdatePanel(bool visible)
    {
        var elements = TemplateSettings.Elements;
        bool restoreFocus = _panel?.IsKeyboardFocusWithin == true;
        _current = null;
        if (_panel != null) _panel.IsVisible = visible;
        int slot = 0;
        if (visible)
        {
            foreach (int page in GetPanelEntries())
            {
                // Reuse visual slots so identical layouts do not drop pointer or keyboard focus.
                var existing = slot < elements.Count ? elements[slot] : null;
                if (existing == null || (existing is Button) != (page > 0))
                {
                    if (existing is Button old) old.Click -= PageClicked;
                    Control item;
                    if (page == 0)
                    {
                        item = new SymbolIcon(Symbol.More)
                        {
                            FontSize = 16, Width = 20, VerticalAlignment = VerticalAlignment.Center,
                            IsHitTestVisible = false
                        };
                    }
                    else
                    {
                        var button = new PageButton(this);
                        button.Classes.Add("pagerIndex");
                        button.Click += PageClicked;
                        item = button;
                    }
                    if (existing == null) elements.Add(item);
                    else elements[slot] = item;
                }
                if (elements[slot] is Button target)
                {
                    if (!Equals(target.Content, page))
                    {
                        target.Content = page;
                        target.Tag = page - 1;
                        AutomationProperties.SetName(target, $"Page {page}");
                        AutomationProperties.SetPositionInSet(target, page);
                    }
                    AutomationProperties.SetSizeOfSet(target, Math.Max(0, NumberOfPages));
                    if (page - 1 == SelectedPageIndex) _current = target;
                }
                slot++;
            }
        }
        while (elements.Count > slot)
        {
            if (elements[^1] is Button old) old.Click -= PageClicked;
            elements.RemoveAt(elements.Count - 1);
        }

        if (_panel == null) return;
        var children = _panel.Children;
        while (children.Count > slot) children.RemoveAt(children.Count - 1);
        for (int index = 0; index < slot; index++)
        {
            if (index >= children.Count) children.Add(elements[index]);
            else if (children[index] != elements[index]) children[index] = elements[index];
        }
        if (_indicator != null)
        {
            _indicator.IsVisible = _current != null;
            _indicator.RenderTransform = _translation;
        }
        if (restoreFocus && _current != null) _current.Focus(NavigationMethod.Directional);
        PositionIndicator(this, EventArgs.Empty);
    }

    private void PositionIndicator(object? sender, EventArgs e)
    {
        if (_indicator == null || _current is not { IsArrangeValid: true } button) return;
        _translation.X = button.Bounds.X;
        _indicator.Width = button.Bounds.Width;
    }

    private void PageClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: int index }) Choose(index);
    }

    private sealed class PageButton(PagerControl pager) : Button
    {
        protected override Type StyleKeyOverride => typeof(Button);
        protected override AutomationPeer OnCreateAutomationPeer() => new PageButtonPeer(this, pager);
    }

    private sealed class PageButtonPeer(Button owner, PagerControl pager) : ButtonAutomationPeer(owner), ISelectionItemProvider
    {
        public bool IsSelected => Owner == pager._current;
        public ISelectionProvider SelectionContainer => (ISelectionProvider)CreatePeerForElement(pager);
        public void Select()
        {
            if (Owner.IsEffectivelyEnabled && Owner.Tag is int page) pager.Choose(page);
        }
        public void AddToSelection() => Select();
        public void RemoveFromSelection()
        {
            if (IsSelected) throw new InvalidOperationException("The pager requires one selected page.");
        }
    }

    private sealed class PagerControlAutomationPeer(PagerControl pager) : ControlAutomationPeer(pager), ISelectionProvider
    {
        public bool CanSelectMultiple => false;
        public bool IsSelectionRequired => true;
        protected override string GetClassNameCore() => nameof(PagerControl);
        protected override AutomationLandmarkType? GetLandmarkTypeCore() => AutomationLandmarkType.Navigation;
        public IReadOnlyList<AutomationPeer> GetSelection()
        {
            if (pager.NumberOfPages == 0) return Array.Empty<AutomationPeer>();
            if (pager._current is { } button) return new[] { CreatePeerForElement(button) };
            if (pager._combo is { IsVisible: true } combo && CreatePeerForElement(combo) is ISelectionProvider provider)
                return provider.GetSelection();
            return Array.Empty<AutomationPeer>();
        }
    }
}
