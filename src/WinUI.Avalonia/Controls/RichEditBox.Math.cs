using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace WinUI.Avalonia.Controls;

public partial class RichEditBox
{
    private static readonly IReadOnlyDictionary<string, string> MathSymbols =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["alpha"] = "α", ["beta"] = "β", ["gamma"] = "γ", ["delta"] = "δ", ["epsilon"] = "ε",
            ["theta"] = "θ", ["lambda"] = "λ", ["mu"] = "μ", ["pi"] = "π", ["rho"] = "ρ",
            ["sigma"] = "σ", ["phi"] = "φ", ["omega"] = "ω", ["Delta"] = "Δ", ["Omega"] = "Ω",
            ["infty"] = "∞", ["pm"] = "±", ["times"] = "×", ["div"] = "÷", ["cdot"] = "·",
            ["sqrt"] = "√", ["sum"] = "∑", ["prod"] = "∏", ["int"] = "∫", ["partial"] = "∂",
            ["leq"] = "≤", ["geq"] = "≥", ["neq"] = "≠", ["approx"] = "≈", ["to"] = "→"
        };

    private const string Digits = "0123456789+-=()";
    private const string Superior = "⁰¹²³⁴⁵⁶⁷⁸⁹⁺⁻⁼⁽⁾";
    private const string Inferior = "₀₁₂₃₄₅₆₇₈₉₊₋₌₍₎";

    private static string Script(string text, bool upper)
    {
        if (!text.All(Digits.Contains)) return (upper ? "^" : "_") + "{" + text + "}";
        var alphabet = upper ? Superior : Inferior;
        return string.Concat(text.Select(c => alphabet[Digits.IndexOf(c)]));
    }

    private void InsertMath(string input)
    {
        var selection = Document.Selection;
        int start = selection.StartPosition;
        var text = Document.Text;
        int left = start;
        while (left > 0 && start - left < 32 && char.IsAsciiLetter(text[left - 1])) left--;
        if (left > 0 && text[left - 1] is '\\' or '^' or '_') left--;
        else left = start;
        var combined = text[left..start] + input;
        var expanded = Regex.Replace(combined, @"\\([a-zA-Z]+)|([\^_])(?:\{([0-9+\-=()]+)\}|([0-9]))",
            match => match.Groups[1].Success
                ? MathSymbols.GetValueOrDefault(match.Groups[1].Value, match.Value)
                : Script(match.Groups[3].Value + match.Groups[4].Value, match.Groups[2].Value == "^"));
        if (expanded == combined) { ReplaceSelection(input); return; }
        int end = selection.EndPosition;
        if (left != start)
        {
            selection.SetRange(left, end);
            if (selection.StartPosition != left || selection.EndPosition != end) return;
        }
        ReplaceSelection(expanded);
    }

    public void SetMathML(string value)
    {
        var source = value ?? string.Empty;
        if (source.Length == 0) { Text = ""; _mathMl = null; return; }
        var root = XElement.Parse(source);
        if (root.Name.LocalName != "math") throw new ArgumentException("A MathML math element is required.", nameof(value));
        Text = DisplayMath(root, 0);
        _mathMl = source;
    }

    private static string DisplayMath(XElement element, int depth)
    {
        if (depth > 96) throw new ArgumentException("The expression is too deeply nested.");
        var parts = element.Elements().Select(e => DisplayMath(e, depth + 1)).ToArray();
        return element.Name.LocalName switch
        {
            "msup" when parts.Length == 2 => parts[0] + Script(parts[1], true),
            "msub" when parts.Length == 2 => parts[0] + Script(parts[1], false),
            "msubsup" when parts.Length == 3 => parts[0] + Script(parts[1], false) + Script(parts[2], true),
            "mfrac" when parts.Length == 2 => $"({parts[0]})⁄({parts[1]})",
            "msqrt" => $"√({string.Concat(parts)})",
            "mroot" when parts.Length == 2 => $"{Script(parts[1], true)}√({parts[0]})",
            "mfenced" => ((string?)element.Attribute("open") ?? "(") + string.Join(",", parts) + ((string?)element.Attribute("close") ?? ")"),
            "semantics" => parts.FirstOrDefault() ?? "",
            "mo" => $" {element.Value} ",
            _ => parts.Length == 0 ? element.Value : string.Concat(parts)
        };
    }

    public string GetMathML()
    {
        if (_mathMl is not null) return _mathMl;
        if (Document.TextLength == 0) return "";
        XNamespace ns = "http://www.w3.org/1998/Math/MathML";
        var root = new XElement(ns + "math");
        var body = new XElement(ns + "mrow");
        root.Add(body);
        foreach (Match m in Regex.Matches(Document.Text, @"[⁰¹²³⁴⁵⁶⁷⁸⁹⁺⁻⁼⁽⁾]+|[₀₁₂₃₄₅₆₇₈₉₊₋₌₍₎]+|\d+(?:\.\d+)?|\p{L}|[\uD800-\uDBFF][\uDC00-\uDFFF]|\S"))
        {
            var token = m.Value;
            var alphabet = Superior.Contains(token[0]) ? Superior : Inferior.Contains(token[0]) ? Inferior : null;
            if (alphabet is not null && body.LastNode is XElement operand)
            {
                operand.Remove();
                var digits = string.Concat(token.Select(c => Digits[alphabet.IndexOf(c)]));
                body.Add(new XElement(ns + (alphabet == Superior ? "msup" : "msub"), operand,
                    new XElement(ns + "mn", digits)));
            }
            else
            {
                var type = char.IsLetter(token[0]) ? "mi" : char.IsDigit(token[0]) ? "mn" : "mo";
                body.Add(new XElement(ns + type, token));
            }
        }
        return root.ToString(SaveOptions.DisableFormatting);
    }
}
