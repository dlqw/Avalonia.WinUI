using System.Globalization;
using System.Text;

namespace WinUI.Avalonia.Controls;

public partial class Frame
{
    public string GetNavigationState()
    {
        if (_navigating) throw new InvalidOperationException("Navigation is in progress.");
        _navigating = true;
        try
        {
            if (Content is Page page && _currentEntry != null)
                page.RaiseNavigatedFrom(EventFor(_currentEntry, NavigationMode.Forward, null, page));

            var active = _currentEntry == null ? _backStack.Count - 1 : _backStack.Count;
            var entries = _backStack.ToList();
            if (_currentEntry != null) entries.Add(_currentEntry);
            entries.AddRange(_forwardStack);
            return NavigationState.Encode(entries, active);
        }
        finally
        {
            _navigating = false;
        }
    }

    /// <summary>Restores a trusted application snapshot. Only already loaded Page types can be activated.</summary>
    public void SetNavigationState(string navigationState, bool suppressNavigate = false)
    {
        ArgumentNullException.ThrowIfNull(navigationState);
        if (_navigating) throw new InvalidOperationException("Navigation is in progress.");
        var (entries, index) = NavigationState.Decode(navigationState);
        var snapshot = Capture();
        _navigating = true;
        try
        {
            var active = index < 0 || suppressNavigate ? null : entries[index];
            var page = active == null ? null : (Page)ResolvePage(active.SourcePageType);
            ReplaceHistory(_backStack, entries.Take(index + (suppressNavigate ? 1 : 0)));
            ReplaceHistory(_forwardStack, entries.Skip(index + 1));
            PageTransition = null;
            SetCurrentValue(ContentProperty, page);
            if (suppressNavigate) _currentEntry = null;
            else SetCurrentEntry(active);
            if (page != null && active != null)
            {
                page.Frame = this;
                page.RaiseNavigatedTo(EventFor(active, NavigationMode.Back, null, page));
                UpdateCacheMode(page);
            }
        }
        catch
        {
            Restore(snapshot);
            throw;
        }
        finally
        {
            _navigating = false;
        }
    }
}

// WinUI version 1 counts UTF-16 code units. Field text may contain commas and line breaks.
internal static class NavigationState
{
    private const string NativePage = "Microsoft.UI.Xaml.Controls.Page";
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    public static string Encode(IReadOnlyList<PageStackEntry> entries, int index)
    {
        if (entries.Count == 0) return "1,0";
        if (index < 0) throw new InvalidOperationException("There is no current page to save.");
        var result = new StringBuilder();
        result.Append(Culture, $"1,{entries.Count},{index}");
        foreach (var entry in entries)
        {
            var type = entry.SourcePageType;
            if (!IsRestorable(type))
                throw new InvalidOperationException($"Cannot restore page type {type}.");
            AppendField(result, type == typeof(Page) ? NativePage : type.FullName!);
            var (tag, text) = EncodeValue(entry.Parameter);
            result.Append(Culture, $",{tag}");
            if (text != null) AppendField(result, text);
            result.Append(",0"); // No serialized transition.
        }

        return result.ToString();
    }

    private static void AppendField(StringBuilder result, string value)
    {
        result.Append(Culture, $",{value.Length}");
        if (value.Length > 0) result.Append(',').Append(value);
    }

    private static (int, string?) EncodeValue(object? value) => value switch
    {
        null => (0, null),
        byte number => (1, number.ToString(Culture)),
        short number => (2, number.ToString(Culture)),
        ushort number => (3, number.ToString(Culture)),
        int number => (4, number.ToString(Culture)),
        uint number => (5, number.ToString(Culture)),
        long number => (6, number.ToString(Culture)),
        ulong number => (7, number.ToString(Culture)),
        float number => (8, number.ToString("g6", Culture)),
        double number => (9, number.ToString("g6", Culture)),
        char ch => (10, ch.ToString()),
        bool flag => (11, flag ? "1" : "0"),
        string text => (12, text),
        Guid id => (16, id.ToString("B")),
        _ => throw new InvalidOperationException($"Unsupported navigation parameter type {value.GetType()}.")
    };

    private static object DecodeValue(int tag, string text) => tag switch
    {
        1 => byte.Parse(text, Culture),
        2 => short.Parse(text, Culture),
        3 => ushort.Parse(text, Culture),
        4 => int.Parse(text, Culture),
        5 => uint.Parse(text, Culture),
        6 => long.Parse(text, Culture),
        7 => ulong.Parse(text, Culture),
        8 => float.Parse(text, NumberStyles.Float, Culture),
        9 => double.Parse(text, NumberStyles.Float, Culture),
        10 when text.Length == 1 => text[0],
        11 when text is "0" or "1" => text == "1",
        12 => text,
        16 => Guid.ParseExact(text, "B"),
        _ => throw new FormatException("Invalid navigation parameter.")
    };

    private static bool IsRestorable(Type type) => typeof(Page).IsAssignableFrom(type) &&
        !type.IsAbstract && !type.IsGenericType && type.GetConstructor(Type.EmptyTypes) != null;

    private static Type ResolveType(string name)
    {
        if (name == NativePage) return typeof(Page);
        if (name.Length > 0 && name.All(ch => char.IsLetterOrDigit(ch) || ch is '.' or '_' or '+'))
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                if (assembly.GetType(name, throwOnError: false) is { } type && IsRestorable(type))
                    return type;
        }

        throw new FormatException("Unknown or invalid navigation page type.");
    }

    public static (List<PageStackEntry> Entries, int Active) Decode(string state)
    {
        var reader = new Reader(state);
        if (reader.Number() != 1) throw new FormatException("Unknown navigation state version.");
        var count = reader.Number();
        var index = count == 0 ? -1 : reader.Number();
        if (count > state.Length / 6 || index >= count) throw new FormatException("Invalid navigation history.");
        var entries = new List<PageStackEntry>();
        for (var i = 0; i < count; i++)
        {
            var type = ResolveType(reader.Field());
            var tag = reader.Number();
            var parameter = tag == 0 ? null : DecodeValue(tag, reader.Field());
            if (reader.Number() != 0) throw new FormatException("Unsupported navigation transition data.");
            entries.Add(new PageStackEntry(type, parameter, null));
        }

        if (!reader.AtEnd) throw new FormatException("Unexpected data after navigation state.");
        return (entries, index);
    }

    private sealed class Reader(string text)
    {
        private int _position;
        public bool AtEnd => _position == text.Length;

        private void Separator()
        {
            if (AtEnd || text[_position++] != ',') throw new FormatException("Missing field separator.");
        }

        public int Number()
        {
            if (_position > 0) Separator();
            var start = _position;
            while (!AtEnd && char.IsAsciiDigit(text[_position])) _position++;
            if (!int.TryParse(text.AsSpan(start, _position - start), NumberStyles.None, Culture, out var number))
                throw new FormatException("Invalid navigation field.");
            return number;
        }

        public string Field()
        {
            var length = Number();
            if (length == 0) return string.Empty;
            Separator();
            if (length > text.Length - _position) throw new FormatException("Truncated navigation field.");
            var field = text.Substring(_position, length);
            _position += length;
            return field;
        }
    }
}
