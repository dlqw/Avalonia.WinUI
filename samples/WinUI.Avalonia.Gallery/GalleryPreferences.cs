using System.Text.Json;
using Avalonia.Styling;

namespace WinUI.Avalonia.Gallery;

public sealed class GalleryPreferences
{
    private string? _file;
    public List<string> Recent { get; set; } = [];
    public HashSet<string> Favorites { get; set; } = [];
    public bool Compact { get; set; }
    public bool RememberVisits { get; set; } = true;
    public string Theme { get; set; } = "System";

    public static GalleryPreferences Load(string file)
    {
        GalleryPreferences? state = null;
        try
        {
            if (File.Exists(file))
                state = JsonSerializer.Deserialize<GalleryPreferences>(File.ReadAllText(file));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            System.Diagnostics.Trace.TraceWarning(ex.Message);
        }

        state ??= new();
        state._file = file;
        state.Recent = (state.Recent ?? []).Where(IsSample).Distinct().Take(8).ToList();
        state.Favorites = (state.Favorites ?? []).Where(IsSample).ToHashSet();
        if (state.Theme is not ("Dark" or "Light" or "High contrast"))
            state.Theme = "System";
        return state;
    }

    private static bool IsSample(string id) => GalleryCatalog.Find(id) != null || GallerySupplementalCatalog.Find(id) != null;

    public void Visit(string id)
    {
        if (!RememberVisits || !IsSample(id) || Recent.FirstOrDefault() == id)
            return;
        Recent.Remove(id);
        Recent.Insert(0, id);
        if (Recent.Count > 8)
            Recent.RemoveRange(8, Recent.Count - 8);
        Save();
    }

    public void Save()
    {
        if (_file is null)
            return;
        var temp = _file + "." + Environment.ProcessId + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_file))!);
            File.WriteAllText(temp, JsonSerializer.Serialize(this));
            File.Move(temp, _file, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.TraceWarning(ex.Message);
        }
    }

    public ThemeVariant GetTheme() => Theme switch
    {
        "Light" => ThemeVariant.Light,
        "Dark" => ThemeVariant.Dark,
        "High contrast" => WinUIThemeVariants.HighContrast,
        _ => ThemeVariant.Default
    };
}
