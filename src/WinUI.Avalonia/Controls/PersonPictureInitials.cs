using System.Globalization;

namespace WinUI.Avalonia.Controls;

internal static class PersonPictureInitials
{
    public static string ForContact(PersonPictureContact? contact)
    {
        if (contact is null) return string.Empty;
        if (string.IsNullOrWhiteSpace(contact.FirstName) || string.IsNullOrWhiteSpace(contact.LastName))
            return FromName(contact.Name);
        return SupportsInitials(contact.FirstName)
            ? First(contact.FirstName) + First(contact.LastName) : string.Empty;
    }

    public static string FromName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || !SupportsInitials(name)) return string.Empty;
        name = name.Trim();
        // A trailing department or other annotation doesn't contribute a last initial.
        char opening = name[^1] switch { ')' => '(', '}' => '{', ']' => '[', _ => '\0' };
        if (opening != '\0' && name.LastIndexOf(opening) is var suffix && suffix >= 0)
            name = name[..suffix].TrimEnd();
        if (name.Length == 0) return string.Empty;
        int split = name.LastIndexOf(' ');
        return split < 0 ? First(name) : First(name[..name.IndexOf(' ')]) + First(name[(split + 1)..]);
    }

    private static string First(string value)
    {
        int start = 0;
        while (start < value.Length && value[start] is >= '!' and <= '/' or >= ':' and <= '@' or >= '{' and <= '~')
            start++;
        // Keep combining marks and surrogate pairs together when forming each monogram.
        return StringInfo.GetNextTextElement(value, start == value.Length ? 0 : start).ToUpperInvariant();
    }

    private static bool SupportsInitials(string name)
    {
        // WinUI inspects the opening three characters. Keep scripts where a first letter
        // isn't a meaningful abbreviation on the generic contact icon.
        bool recognized = false;
        foreach (var ch in name.AsSpan(0, Math.Min(3, name.Length)))
        {
            if (ch is '\0' or '\uFEFF') break;
            if (ch is >= '\u0001' and <= '\u024F' or >= '\u0300' and <= '\u036F'
                or >= '\u0400' and <= '\u052F' or >= '\u1E00' and <= '\u1EFF' or >= '\u2C60' and <= '\u2C7F'
                or >= '\uA720' and <= '\uA7Ff' or >= '\uAB30' and <= '\uAB6F')
                recognized = true;
            else if (char.IsLetter(ch) || char.IsSurrogate(ch) || ch is >= '\u3000' and <= '\u303F')
                return false;
        }
        return recognized;
    }
}
