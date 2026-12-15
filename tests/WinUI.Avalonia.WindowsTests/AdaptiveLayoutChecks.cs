using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.VisualTree;
using W = WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.WindowsTests;

internal static class AdaptiveLayoutChecks
{
    // Windows App SDK 2.7.2 at 125%. Compare the actual presenter positions, including indentation.
    public static async Task RunAsync()
    {
        var action = new Button { Content = "Install" };
        var bar = new W.InfoBar { IsOpen = true, Width = 660, Title = "Update",
            Message = "A new version is available.", ActionButton = action, HorizontalAlignment = HorizontalAlignment.Left };
        var tree = new W.TreeView { Width = 350, Height = 300, HorizontalAlignment = HorizontalAlignment.Left };
        var work = new W.TreeViewNode { Content = "Work Documents", IsExpanded = true };
        var report = new W.TreeViewNode { Content = "Report.docx" };
        work.Children.Add(report);
        tree.RootNodes.Add(work);
        tree.RootNodes.Add(new W.TreeViewNode { Content = "Personal Documents" });
        var picker = new W.ColorPicker { VerticalAlignment = VerticalAlignment.Top, IsAlphaEnabled = true };
        var window = new Window
        {
            Width = 720, Height = 600, ShowActivated = false, ShowInTaskbar = false, Opacity = 0,
            Content = new Grid { Children = { new StackPanel { Spacing = 8, Children = { bar, tree } }, picker } }
        };
        window.Show();
        Program.ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                foreach (var wide in new[] { true, false })
                {
                    picker.Orientation = wide ? Orientation.Horizontal : Orientation.Vertical;
                    bar.Width = wide ? 660 : 320;
                    tree.SelectionMode = wide ? W.TreeViewSelectionMode.Single : W.TreeViewSelectionMode.Multiple;
                    await Task.Delay(65);
                    window.UpdateLayout();
                    var nativeScale = Math.Abs(window.RenderScaling - 1.25) < .01;
                    bool Near(double v, double expected) => Math.Abs(v - expected) <= 1 / window.RenderScaling + .001;
                    var hex = picker.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "PART_HexInput");
                    var slider = picker.GetVisualDescendants().OfType<W.ColorSlider>().Single(t => t.Name == "PART_ValueSlider");
                    var hexPoint = hex.TranslatePoint(default, picker)!.Value;
                    var sliderPoint = slider.TranslatePoint(default, picker)!.Value;
                    Program.Check(hex.Text == "#FFFFFFFF" && (!nativeScale ||
                        Near(hexPoint.X, wide ? 416 : 180) && Near(hexPoint.Y, wide ? 4 : 364) &&
                        Near(sliderPoint.X, wide ? 328 : 0) && Near(sliderPoint.Y, wide ? 4 : 276) &&
                        Near(picker.Bounds.Width, wide ? 666.4 : 312) && Near(picker.Bounds.Height, wide ? 312 : 592)),
                        $"{theme} ColorPicker {picker.Orientation} size={picker.Bounds.Size} hex={hexPoint} slider={sliderPoint}");
                    var message = bar.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PART_Message");
                    var mp = message.TranslatePoint(default, bar)!.Value;
                    var ap = action.TranslatePoint(default, bar)!.Value;
                    var vertical = ap.Y > mp.Y + message.Bounds.Height;
                    Program.Check(vertical != wide && (!nativeScale ||
                        Near(mp.X, wide ? 106.4 : 47.2) && Near(mp.Y, wide ? 15.2 : 38.4) &&
                        Near(ap.X, wide ? 283.2 : 47.2) && Near(ap.Y, wide ? 8.8 : 69.6) &&
                        Near(bar.Bounds.Height, wide ? 50.4 : 120)),
                        $"{theme} InfoBar width={bar.Width} height={bar.Bounds.Height} message={mp} action={ap}");
                    var row = tree.ContainerFromNode(report)!;
                    var header = row.GetVisualDescendants().OfType<ContentPresenter>().Single(p => p.Name == "PART_HeaderPresenter");
                    var pos = header.TranslatePoint(default, tree)!.Value;
                    Program.Check(row.Bounds.Height > 0 && (!nativeScale ||
                        Near(row.Bounds.Height, 32) && Near(pos.X, wide ? 60 : 88.8) && Near(pos.Y, wide ? 37.6 : 38.4)),
                        $"{theme} TreeView {tree.SelectionMode} child at {pos} rowHeight={row.Bounds.Height}");
                }
            }

            var editors = new Control[]
            {
                new W.TextBox { Header = "Title", Description = "Help" },
                new W.TextBox { Description = "Description only" },
                new W.PasswordBox { Header = "Title", Description = "Help" },
                new W.ComboBox { Header = "Title", Description = "Help" },
                new W.NumberBox { Header = "Title", Description = "Help" },
                new W.RichEditBox { Header = "Title", Description = "Help" }
            };
            var form = new StackPanel { Spacing = 8, Width = 312 };
            foreach (var editor in editors)
            {
                editor.Width = form.Width;
                form.Children.Add(editor);
            }
            window.Content = form;
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                await Task.Delay(100);
                window.UpdateLayout();
                var nativeScale = Math.Abs(window.RenderScaling - 1.25) < .01;
                for (var i = 0; i < editors.Length; i++)
                {
                    var editor = editors[i];
                    var help = editor.GetVisualDescendants().OfType<TextBlock>()
                        .Single(t => t.Name == "PART_DescriptionPresenter" && t.IsEffectivelyVisible);
                    var y = help.TranslatePoint(default, editor)!.Value.Y;
                    var expected = i == 1 ? 32.8 : 60;
                    var tolerance = 1 / window.RenderScaling + .001;
                    Program.Check(y >= 31 && (!nativeScale || Math.Abs(y - expected) <= tolerance &&
                        Math.Abs(editor.Bounds.Height - expected - 19.2) <= tolerance),
                        $"{theme} {editor.GetType().Name} description y={y} height={editor.Bounds.Height}");
                }
            }

            var next = new W.RichTextBlockOverflow { Width = 275 };
            var article = new W.RichTextBlock
            {
                Text = "One document can cross multiple columns without losing its original text or selection.",
                MaxLines = 2, OverflowContentTarget = next, TextIndent = 12
            };
            var preview = new W.TextBlock
            {
                Text = article.Text, MaxLines = 1, TextWrapping = global::Avalonia.Media.TextWrapping.Wrap,
                TextTrimming = global::Avalonia.Media.TextTrimming.WordEllipsis
            };
            var rowPanel = new StackPanel { Orientation = Orientation.Horizontal, Children = { article, next } };
            window.Content = new StackPanel { Children = { rowPanel, preview } };
            article.SelectAll();
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                window.RequestedThemeVariant = theme;
                foreach (int width in new[] { 132, 385, 150 })
                {
                    preview.Width = article.Width = width;
                    await Task.Delay(65);
                    window.UpdateLayout();
                    Program.Check(article.VisibleText + next.VisibleText == article.Text &&
                        article.ContentEnd.Offset == next.ContentStart.Offset && article.SelectedText == article.Text &&
                        next.ContentSource == article && (width == 385 || article.HasOverflowContent),
                        $"{theme} RichTextBlock width={width} split={article.ContentEnd.Offset} continuation={next.VisibleText.Length}");
                    Program.Check(preview.IsTextTrimmed && preview.TextLayout.TextLines.Count == 1,
                        $"{theme} TextBlock width={width} trimmed={preview.IsTextTrimmed}");
                }
            }
        }
        finally { window.Close(); }
    }
}
