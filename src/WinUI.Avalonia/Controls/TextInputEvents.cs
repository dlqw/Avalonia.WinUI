namespace WinUI.Avalonia.Controls;

public sealed class TextBoxBeforeTextChangingEventArgs(string newText) : EventArgs
{
    public string NewText { get; } = newText;
    public bool Cancel { get; set; }
}

public sealed class TextBoxSelectionChangingEventArgs(int start, int length) : EventArgs
{
    public int SelectionStart { get; } = start;
    public int SelectionLength { get; } = length;
    public bool Cancel { get; set; }
}

public abstract class TextCompositionEventArgs(int startIndex, int length) : EventArgs
{
    public int StartIndex { get; } = startIndex;
    public int Length { get; } = length;
}

public sealed class TextCompositionStartedEventArgs(int startIndex, int length) : TextCompositionEventArgs(startIndex, length);
public sealed class TextCompositionChangedEventArgs(int startIndex, int length) : TextCompositionEventArgs(startIndex, length);
public sealed class TextCompositionEndedEventArgs(int startIndex, int length) : TextCompositionEventArgs(startIndex, length);

