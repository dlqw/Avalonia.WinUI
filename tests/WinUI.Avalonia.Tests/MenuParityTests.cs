using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;
using P = WinUI.Avalonia.Controls.Primitives;
using Xunit;

namespace WinUI.Avalonia.Tests;

public sealed class MenuParityTests : IDisposable
{
    private readonly Button _button = new() { Content = "Target", HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Center, Width = 144, Height = 56 };
    private readonly Window _window = new() { Width = 680, Height = 520 };
    private readonly Grid _root = new();

    public MenuParityTests()
    {
        _root.Children.Add(_button);
        _window.Content = _root;
        _window.Show();
        Pump();
    }

    public void Dispose() => _window.Close();

    private void Pump()
    {
        for (int i = 0; i < 5; i++)
        {
            _window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }

    private static T Part<T>(Control c, string name) where T : Control =>
        c.GetVisualDescendants().OfType<T>().Single(x => x.Name == "PART_" + name);

    private void Click(Control control)
    {
        var point = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), _window)!.Value;
        Assert.True(control.IsEffectivelyVisible && control.IsEffectivelyEnabled && control.IsHitTestVisible && control.Bounds.Width > 0, $"{control.Bounds} {control.IsEffectivelyVisible} {control.IsEffectivelyEnabled}");
        _window.MouseMove(point);
        Assert.True(control.IsPointerOver, $"hit {_window.InputHitTest(point)} at {point} over {control.Name}");
        _window.MouseDown(point, MouseButton.Left);
        _window.MouseUp(point, MouseButton.Left);
        Pump();
    }

    [AvaloniaFact]
    public void MixedRowsReserveIconCheckAndAcceleratorColumnsAndReflowOnRemoval()
    {
        var save = new W.MenuFlyoutItem { Text = "Save", Icon = new W.SymbolIcon { Symbol = W.Symbol.Save },
            KeyboardAccelerators = { new() { Key = Key.S, Modifiers = KeyModifiers.Control } } };
        var copy = new W.MenuFlyoutItem { Text = "Save as", KeyboardAcceleratorTextOverride = "Ctrl+Shift+S" };
        var toggle = new W.ToggleMenuFlyoutItem { Text = "Keep open", IsChecked = true };
        var menu = new W.MenuFlyout { ShouldConstrainToRootBounds = true,
            Items = { save, copy, new W.MenuFlyoutSeparator(), toggle } };
        menu.ShowAt(_button);
        Pump();
        var presenter = Assert.IsType<W.MenuFlyoutPresenter>(menu.PopupHost.Child);
        Assert.Equal(96, presenter.TemplateSettings.FlyoutContentMinWidth);
        double Left(Control c) => Part<ContentPresenter>(c, "Header").TranslatePoint(default, presenter)!.Value.X;
        foreach (var item in new W.MenuFlyoutItem[] { save, copy, toggle })
        {
            Assert.InRange(item.Bounds.Height, 31, 33);
            Assert.InRange(Left(item), 71, 73);
        }
        Assert.True(Part<TextBlock>(toggle, "Check").IsVisible);
        Assert.True(copy.TemplateSettings.KeyboardAcceleratorTextMinWidth > 0);
        Assert.Equal(copy.TemplateSettings.KeyboardAcceleratorTextMinWidth, save.TemplateSettings.KeyboardAcceleratorTextMinWidth);
        menu.Items.Remove(toggle);
        save.Icon = null;
        Pump();
        Assert.InRange(Left(save), 15, 17);
        menu.Hide();
    }

    [AvaloniaFact]
    public void AcceleratorUpdatesOnMutationDisableRemovalAndRespectsOverride()
    {
        var key = new W.KeyboardAccelerator { Key = Key.N, Modifiers = KeyModifiers.Control };
        var item = new W.MenuFlyoutItem { Text = "New", KeyboardAccelerators = { key } };
        Assert.Equal("Ctrl+N", item.AcceleratorText);
        item.KeyboardAcceleratorTextOverride = "Create";
        key.Key = Key.F2;
        key.Modifiers = KeyModifiers.None;
        Assert.Equal("Create", item.AcceleratorText);
        item.KeyboardAcceleratorTextOverride = null;
        Assert.Equal("F2", item.AcceleratorText);
        key.IsEnabled = false;
        Assert.Null(item.InputGesture);
        key.IsEnabled = true;
        item.KeyboardAccelerators.Clear();
        key.Key = Key.F5;
        Assert.Null(item.AcceleratorText);
        Assert.Null(item.InputGesture);
    }

    private sealed class CountingCommand : System.Windows.Input.ICommand
    {
        public int Calls;
        public bool Enabled;
        public bool CanExecute(object? parameter) => Enabled;
        public void Execute(object? parameter) => Calls++;
        public event EventHandler? CanExecuteChanged { add { } remove { } }
    }

    [AvaloniaFact]
    public void ParentCommandAndHandledEventGuardNestedAccelerator()
    {
        var command = new CountingCommand();
        var key = new W.KeyboardAccelerator { Key = Key.F4 };
        var item = new W.ToggleMenuFlyoutItem { Command = command, KeyboardAccelerators = { key } };
        var sub = new W.MenuFlyoutSubItem { Items = { item } };
        var f = new W.MenuFlyout { Items = { sub } };
        bool Invoke() => f.TryInvokeKeyboardAccelerator(new KeyEventArgs { Key = Key.F4 });
        Assert.False(Invoke());
        command.Enabled = true;
        sub.IsEnabled = false;
        Assert.False(Invoke());
        sub.IsEnabled = true;
        Assert.True(Invoke());
        Assert.True(item.IsChecked);
        key.Invoked += (_, e) => e.Handled = true;
        Assert.True(Invoke());
        Assert.True(item.IsChecked);
        Assert.Equal(1, command.Calls);
    }

    [AvaloniaFact]
    public void SplitPrimaryAndSecondaryAreIndependentAndReopen()
    {
        int calls = 0;
        var sub = new W.MenuFlyoutItem { Text = "Plain text" };
        var item = new W.SplitMenuFlyoutItem { Text = "Paste", Items = { sub } };
        item.Click += (_, e) => { if (e.Source == item) calls++; };
        var menu = new W.MenuFlyout { ShouldConstrainToRootBounds = true, Items = { item } };
        menu.ShowAt(_button);
        Pump();
        Click(Part<Button>(item, "PrimaryButton"));
        Assert.Equal(1, calls);
        Assert.False(menu.IsOpen);
        menu.ShowAt(_button);
        Pump();
        Click(Part<Button>(item, "SecondaryButton"));
        Assert.True(menu.IsOpen);
        Assert.True(item.IsSubMenuOpen);
        Assert.Equal(1, calls);
        Assert.Same(_window, TopLevel.GetTopLevel(sub));
        var subCalls = 0;
        sub.Click += (_, _) => subCalls++;
        Click(sub);
        Assert.Equal(1, subCalls);
        Assert.Equal(1, calls);
        Assert.False(menu.IsOpen);
        menu.Hide();
        Pump();
        Assert.False(item.IsSubMenuOpen);
    }

    [AvaloniaFact]
    public void MenuBarShortcutWorksWhenClosedAndDetachesWithBar()
    {
        var item = new W.MenuFlyoutItem { Text = "New", KeyboardAccelerators = { new() { Key = Key.N, Modifiers = KeyModifiers.Control } } };
        var bar = new W.MenuBar { Items = { new W.MenuBarItem { Title = "File", Items = { item } } } };
        int calls = 0;
        item.Click += (_, _) => calls++;
        _root.Children.Add(bar);
        Pump();
        _button.Focus();
        _window.KeyPressQwerty(PhysicalKey.N, RawInputModifiers.Control);
        Assert.Equal(1, calls);
        _root.Children.Remove(bar);
        _window.KeyPressQwerty(PhysicalKey.N, RawInputModifiers.Control);
        Assert.Equal(1, calls);
    }

    [AvaloniaFact]
    public void RadioSubmenuReflectsOnlyCurrentChildren()
    {
        var radio = new W.RadioMenuFlyoutItem { Text = "Large", IsChecked = true };
        var parent = new W.MenuFlyoutSubItem { Items = { radio } };
        Assert.False(W.RadioMenuFlyoutItem.GetAreCheckStatesEnabled(parent));
        W.RadioMenuFlyoutItem.SetAreCheckStatesEnabled(parent, true);
        Assert.Contains(":checked-submenu", parent.Classes);
        radio.IsChecked = false;
        Assert.DoesNotContain(":checked-submenu", parent.Classes);
        parent.Items.Remove(radio);
        radio.IsChecked = true;
        Assert.DoesNotContain(":checked-submenu", parent.Classes);
    }

    [AvaloniaFact]
    public void MenuBarOpensClosesAndReopensWithTheSamePointer()
    {
        var save = new W.MenuFlyoutItem { Text = "Save" };
        var file = new W.MenuBarItem { Title = "File", Items = { save } };
        var bar = new W.MenuBar { Items = { file } };
        _root.Children.Add(bar);
        Pump();
        Click(file);
        Assert.True(file.IsSubMenuOpen);
        Assert.True(save.IsAttachedToVisualTree());
        Click(file);
        Assert.False(file.IsSubMenuOpen);
        Click(file);
        Assert.True(file.IsSubMenuOpen);
        bar.Close();
    }

    [AvaloniaFact]
    public void RoutedShortcutClosesOnceAndStopsAfterDismissal()
    {
        var action = new W.MenuFlyoutItem { Text = "Send", KeyboardAccelerators = { new() { Key = Key.F6 } } };
        var f = new W.MenuFlyout { ShouldConstrainToRootBounds = true, Items = { action } };
        var calls = 0;
        action.Click += (_, _) => calls++;
        for (int i = 1; i <= 3; ++i)
        {
            f.ShowAt(_button);
            Pump();
            action.Focus();
            _window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.None);
            Pump();
            Assert.False(f.IsOpen);
            _button.Focus();
            _window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.None);
            Assert.Equal(i, calls);
        }
    }
}
