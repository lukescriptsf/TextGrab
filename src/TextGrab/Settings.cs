using System.Text.Json;
using System.Text.Json.Serialization;

namespace TextGrab;

public enum GrabAction
{
    Region,          // Bereich markieren -> Text kopieren
    RegionSingleLine,// Bereich markieren -> Text in einer Zeile kopieren
    FullScreen,      // Ganzer Bildschirm -> Text kopieren
    ActiveWindow,    // Aktives Fenster -> Text kopieren
    OpenSettings     // Einstellungen öffnen
}

public static class GrabActionInfo
{
    public static readonly Dictionary<GrabAction, string> Names = new()
    {
        [GrabAction.Region] = "Bereich markieren & Text kopieren",
        [GrabAction.RegionSingleLine] = "Bereich markieren & Text als eine Zeile kopieren",
        [GrabAction.FullScreen] = "Gesamten Bildschirm scannen & kopieren",
        [GrabAction.ActiveWindow] = "Aktives Fenster scannen & kopieren",
        [GrabAction.OpenSettings] = "Einstellungen öffnen",
    };
}

public class HotkeyBinding
{
    public string Name { get; set; } = "Neuer Shortcut";
    public GrabAction Action { get; set; } = GrabAction.Region;
    public bool Ctrl { get; set; } = true;
    public bool Alt { get; set; }
    public bool Shift { get; set; } = true;
    public Keys Key { get; set; } = Keys.None;
    public bool Enabled { get; set; } = true;

    [JsonIgnore]
    public uint Modifiers => (Alt ? 0x1u : 0) | (Ctrl ? 0x2u : 0) | (Shift ? 0x4u : 0);

    public override string ToString()
    {
        if (Key == Keys.None) return "(nicht gesetzt)";
        var parts = new List<string>();
        if (Ctrl) parts.Add("Strg");
        if (Alt) parts.Add("Alt");
        if (Shift) parts.Add("Umschalt");
        parts.Add(new KeysConverter().ConvertToString(Key) ?? Key.ToString());
        return string.Join(" + ", parts);
    }
}

public class AppSettings
{
    public List<HotkeyBinding> Hotkeys { get; set; } = new();
    /// <summary>BCP-47 Sprach-Tag (z. B. "de", "en-US"). Leer = Windows-Profilsprachen.</summary>
    public string OcrLanguage { get; set; } = "";
    public bool ShowNotification { get; set; } = true;

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Dir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TextGrab");
    private static string FilePath => Path.Combine(Dir, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), Json);
                if (s != null) return s;
            }
        }
        catch { /* defekte Datei -> Defaults */ }
        return Defaults();
    }

    public void Save()
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Json));
    }

    public static AppSettings Defaults() => new()
    {
        Hotkeys =
        {
            new() { Name = "Bereich markieren", Action = GrabAction.Region, Key = Keys.X },
            new() { Name = "Bereich (eine Zeile)", Action = GrabAction.RegionSingleLine, Key = Keys.L },
            new() { Name = "Ganzer Bildschirm", Action = GrabAction.FullScreen, Key = Keys.F },
            new() { Name = "Aktives Fenster", Action = GrabAction.ActiveWindow, Key = Keys.W },
        }
    };
}
