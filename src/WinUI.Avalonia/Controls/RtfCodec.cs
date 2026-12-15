using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace WinUI.Avalonia.Controls;

/// <summary>
/// Minimal RTF 1.0 codec for RichEditDocument. It preserves plain text, bold,
/// italic, underline, font size, foreground color and background highlight and
/// ignores destinations that the RichEditBox model does not represent.
/// </summary>
internal static class RtfCodec
{
    private static readonly Regex FontTable = new(@"{\\fonttbl(?:[^{}]|{[^{}]*})*}", RegexOptions.Singleline);
    private static readonly Regex ColorTable = new(@"{\\colortbl(?:[^{}]|{[^{}]*})*}", RegexOptions.Singleline);
    private static readonly Regex ColorComponent = new(@"\\(red|green|blue)(\d+)", RegexOptions.IgnoreCase);

    public static void Write(RichEditDocument document, Stream stream)
    {
        var runs = document.Runs.ToList();
        var fonts = runs
            .Select(x => x.Format.FontFamily?.Name)
            .OfType<string>()
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (fonts.Count == 0)
            fonts.Add("Segoe UI");

        var colors = new List<Color>();
        foreach (var run in runs)
        {
            AddColor(colors, run.Format.Foreground);
            AddColor(colors, run.Format.Background);
        }

        var builder = new StringBuilder();
        builder.Append("{\\rtf1\\ansi\\deff0\n");
        builder.Append("{\\fonttbl");
        for (var i = 0; i < fonts.Count; i++)
            builder.Append("{\\f").Append(i).Append(' ').Append(EscapeFont(fonts[i])).Append(";}");
        builder.Append("}\n");
        builder.Append("{\\colortbl;");
        foreach (var color in colors)
            builder.Append("\\red").Append(color.R).Append("\\green").Append(color.G).Append("\\blue").Append(color.B).Append(';');
        builder.Append("}\n");
        builder.Append("\\pard ");

        foreach (var run in runs)
        {
            WriteRun(builder, run, fonts, colors);
        }

        builder.Append("}\n");
        using var writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, leaveOpen: true);
        writer.Write(builder);
        writer.Flush();
    }

    public static void Read(RichEditDocument document, Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 1024, leaveOpen: true);
        var rtf = reader.ReadToEnd();
        if (!rtf.TrimStart().StartsWith("{\\rtf", StringComparison.OrdinalIgnoreCase))
        {
            document.SetText(TextSetOptions.None, rtf);
            return;
        }

        var colors = ParseColors(rtf);
        var fonts = new Dictionary<int, FontFamily>();
        var table = FontTable.Match(rtf).Value;
        foreach (Match match in Regex.Matches(table, @"{\\f(\d+)(?:\\[a-z]+\d*)* ([^{};]+);}", RegexOptions.IgnoreCase))
        {
            if (!int.TryParse(match.Groups[1].Value, out var index)) continue;
            var name = Regex.Replace(match.Groups[2].Value, @"\\u(-?\d+)\?", m =>
                short.TryParse(m.Groups[1].Value, out var value) ? ((char)value).ToString() : "");
            if (!string.IsNullOrWhiteSpace(name) && name.IndexOfAny([':', '/', '\\', '#']) < 0)
                fonts[index] = new FontFamily(name.Trim());
        }
        var body = ColorTable.Replace(FontTable.Replace(rtf, string.Empty), string.Empty);
        var runs = ParseBody(body, colors, fonts);
        if (runs.Count == 0)
            runs.Add(new RichEditRun(string.Empty, new RichEditCharacterFormat()));
        document.LoadRuns(runs);
    }

    private static List<Color> ParseColors(string rtf)
    {
        var colors = new List<Color>();
        var table = ColorTable.Match(rtf);
        if (!table.Success)
            return colors;

        var entries = table.Value
            .Replace("{\\colortbl", string.Empty, StringComparison.OrdinalIgnoreCase)
            .TrimEnd('}')
            .Split(';', StringSplitOptions.RemoveEmptyEntries);
        foreach (var entry in entries)
        {
            var red = 0;
            var green = 0;
            var blue = 0;
            foreach (Match component in ColorComponent.Matches(entry))
            {
                var value = Math.Clamp(int.Parse(component.Groups[2].Value), 0, 255);
                switch (component.Groups[1].Value.ToLowerInvariant())
                {
                    case "red": red = value; break;
                    case "green": green = value; break;
                    case "blue": blue = value; break;
                }
            }
            colors.Add(Color.FromRgb((byte)red, (byte)green, (byte)blue));
        }
        return colors;
    }

    private static List<RichEditRun> ParseBody(string rtf, IReadOnlyList<Color> colors, Dictionary<int, FontFamily> fonts)
    {
        var runs = new List<RichEditRun>();
        var state = new FormatState();
        var stack = new Stack<FormatState>();
        var text = new StringBuilder();

        void Flush()
        {
            if (text.Length == 0)
                return;
            runs.Add(new RichEditRun(text.ToString(), state.ToFormat(colors)));
            text.Clear();
        }

        for (var i = 0; i < rtf.Length; i++)
        {
            var c = rtf[i];
            if (c == '{')
            {
                stack.Push(state.Clone());
                continue;
            }
            if (c == '}')
            {
                Flush();
                if (stack.Count > 0)
                    state = stack.Pop();
                continue;
            }
            if (c == '\r' || c == '\n')
                continue;
            if (c != '\\')
            {
                text.Append(c);
                continue;
            }

            if (++i >= rtf.Length)
                break;
            var next = rtf[i];
            if (next is '\\' or '{' or '}')
            {
                text.Append(next);
                continue;
            }
            if (next == '\'')
            {
                if (i + 2 < rtf.Length && byte.TryParse(rtf.AsSpan(i + 1, 2), System.Globalization.NumberStyles.HexNumber, null, out var code))
                {
                    text.Append((char)code);
                    i += 2;
                }
                continue;
            }
            if (!char.IsLetter(next))
                continue;

            var start = i;
            while (i < rtf.Length && char.IsLetter(rtf[i]))
                i++;
            var word = rtf[start..i].ToLowerInvariant();
            var sign = 1;
            var hasParameter = false;
            if (i < rtf.Length && rtf[i] == '-')
            {
                sign = -1;
                i++;
            }
            var numberStart = i;
            while (i < rtf.Length && char.IsDigit(rtf[i]))
            {
                hasParameter = true;
                i++;
            }
            var parameter = hasParameter
                ? sign * int.Parse(rtf.AsSpan(numberStart, i - numberStart))
                : 0;
            if (i < rtf.Length && rtf[i] == ' ')
            {
                // Leave the delimiter for the loop increment.
            }
            else
            {
                i--;
            }

            switch (word)
            {
                case "b":
                    Flush();
                    state.Bold = !hasParameter || parameter != 0;
                    break;
                case "i":
                    Flush();
                    state.Italic = !hasParameter || parameter != 0;
                    break;
                case "ul":
                    Flush();
                    state.Underline = !hasParameter || parameter != 0;
                    break;
                case "ulnone":
                    Flush();
                    state.Underline = false;
                    break;
                case "f":
                    Flush();
                    state.Family = fonts.GetValueOrDefault(parameter);
                    break;
                case "fs":
                    Flush();
                    state.FontSize = parameter > 0 ? parameter / 2d : null;
                    break;
                case "cf":
                    Flush();
                    state.ForegroundIndex = parameter;
                    break;
                case "highlight":
                    Flush();
                    state.BackgroundIndex = parameter;
                    break;
                case "plain":
                    Flush();
                    state = new FormatState();
                    break;
                case "par":
                case "line":
                    Flush();
                    text.Append('\n');
                    break;
                case "tab":
                    text.Append('\t');
                    break;
                case "u":
                {
                    var code = (char)(short)parameter;
                    text.Append(code);
                    if (i + 1 < rtf.Length && rtf[i + 1] == '?')
                        i++;
                    break;
                }
                case "fonttbl":
                case "colortbl":
                    SkipGroup(rtf, ref i);
                    break;
            }
        }
        Flush();
        return runs;
    }

    private static void SkipGroup(string rtf, ref int index)
    {
        if (index >= rtf.Length || rtf[index] != '{')
            return;
        var depth = 0;
        for (; index < rtf.Length; index++)
        {
            if (rtf[index] == '{')
                depth++;
            else if (rtf[index] == '}' && --depth == 0)
                return;
        }
    }

    private static int FindFontIndex(IReadOnlyList<string> fonts, string family)
    {
        for (var i = 0; i < fonts.Count; i++)
        {
            if (string.Equals(fonts[i], family, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return -1;
    }

    private static int FindColorIndex(IReadOnlyList<Color> colors, Color color)
    {
        for (var i = 0; i < colors.Count; i++)
        {
            if (colors[i] == color)
                return i;
        }
        return -1;
    }

    private static void WriteRun(StringBuilder builder, RichEditRun run, IReadOnlyList<string> fonts, IReadOnlyList<Color> colors)
    {
        var format = run.Format;
        builder.Append("\\plain ");
        builder.Append(format.FontWeight >= FontWeight.SemiBold ? "\\b " : "\\b0 ");
        builder.Append(format.FontStyle == FontStyle.Italic ? "\\i " : "\\i0 ");
        builder.Append(format.TextDecorations?.Any(x => x.Location == TextDecorationLocation.Underline) == true ? "\\ul " : "\\ulnone ");
        if (format.FontSize is { } size)
            builder.Append("\\fs").Append(Math.Max(2, (int)Math.Round(size * 2))).Append(' ');
        if (format.FontFamily?.Name is { Length: > 0 } family)
        {
            var index = FindFontIndex(fonts, family);
            if (index >= 0)
                builder.Append("\\f").Append(index).Append(' ');
        }
        AppendColor(builder, "\\cf", format.Foreground, colors);
        AppendColor(builder, "\\highlight", format.Background, colors);

        foreach (var c in run.Text)
        {
            switch (c)
            {
                case '\\':
                case '{':
                case '}':
                    builder.Append('\\').Append(c);
                    break;
                case '\n':
                    builder.Append("\\par ");
                    break;
                case '\t':
                    builder.Append("\\tab ");
                    break;
                default:
                    if (c < 128)
                        builder.Append(c);
                    else
                        builder.Append("\\u").Append((short)c).Append('?');
                    break;
            }
        }
    }

    private static void AppendColor(StringBuilder builder, string control, IBrush? brush, IReadOnlyList<Color> colors)
    {
        if (brush is not ISolidColorBrush solid)
            return;
        var index = FindColorIndex(colors, solid.Color);
        if (index >= 0)
            builder.Append(control).Append(index + 1).Append(' ');
    }

    private static void AddColor(List<Color> colors, IBrush? brush)
    {
        if (brush is ISolidColorBrush solid && !colors.Contains(solid.Color))
            colors.Add(solid.Color);
    }

    private static string EscapeFont(string name)
    {
        var builder = new StringBuilder();
        foreach (var c in name)
        {
            if (c is '\\' or '{' or '}')
                builder.Append('\\').Append(c);
            else if (c < 128)
                builder.Append(c);
            else
                builder.Append("\\u").Append((short)c).Append('?');
        }
        return builder.ToString();
    }

    private sealed class FormatState
    {
        public FontFamily? Family { get; set; }
        public bool Bold { get; set; }
        public bool Italic { get; set; }
        public bool Underline { get; set; }
        public double? FontSize { get; set; }
        public int ForegroundIndex { get; set; }
        public int BackgroundIndex { get; set; }

        public FormatState Clone() => new()
        {
            Family = Family,
            Bold = Bold,
            Italic = Italic,
            Underline = Underline,
            FontSize = FontSize,
            ForegroundIndex = ForegroundIndex,
            BackgroundIndex = BackgroundIndex,
        };

        public RichEditCharacterFormat ToFormat(IReadOnlyList<Color> colors) => new()
        {
            FontFamily = Family,
            FontWeight = Bold ? FontWeight.Bold : FontWeight.Normal,
            FontStyle = Italic ? FontStyle.Italic : FontStyle.Normal,
            FontSize = FontSize,
            Foreground = ForegroundIndex > 0 && ForegroundIndex <= colors.Count
                ? new SolidColorBrush(colors[ForegroundIndex - 1])
                : null,
            Background = BackgroundIndex > 0 && BackgroundIndex <= colors.Count
                ? new SolidColorBrush(colors[BackgroundIndex - 1])
                : null,
            TextDecorations = Underline
                ? new TextDecorationCollection { new TextDecoration { Location = TextDecorationLocation.Underline } }
                : null,
        };
    }
}
