using System.Text.Json;
using Avalonia.Styling;

namespace WinUI.Avalonia.Gallery;

public sealed class GalleryPreferences
{
    private string? _file;
    private readonly object _writeLock = new();
    private string? _pendingJson;
    private Task _writer = Task.CompletedTask;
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
        // Snapshot UI-owned collections here. A single worker writes only the latest pending state.
        var json = JsonSerializer.Serialize(this);
        lock (_writeLock)
        {
            if (_pendingJson is not null)
            {
                _pendingJson = json;
                return;
            }
            _pendingJson = json;
            _writer = Task.Run(WritePending);
        }
    }

    internal void Flush() => _writer.GetAwaiter().GetResult();

    private void WritePending()
    {
        while (true)
        {
            string json;
            lock (_writeLock)
                json = _pendingJson!;
            WriteSnapshot(_file!, json);
            lock (_writeLock)
            {
                if (json != _pendingJson) continue;
                _pendingJson = null;
                return;
            }
        }
    }

    private static void WriteSnapshot(string file, string json)
    {
        var temp = file + "." + Environment.ProcessId + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);
            File.WriteAllText(temp, json);
            File.Move(temp, file, true);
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
