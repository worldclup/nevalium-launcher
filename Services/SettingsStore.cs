// C# · .NET 8 · Windows — persists launcher UI settings to AppData JSON
using System.IO;
using System.Text.Json;

namespace FlockLauncher.Services;

public class LauncherSettings
{
    public int Delay { get; set; } = 25;
    public int MaxRam { get; set; } = 80;
    public int MaxCpu { get; set; } = 85;
}

public static class SettingsStore
{
    static readonly string Path = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "FlockLauncher", "settings.json");

    public static LauncherSettings Load()
    {
        try
        {
            if (File.Exists(Path))
            {
                var json = File.ReadAllText(Path);
                return JsonSerializer.Deserialize<LauncherSettings>(json) ?? new();
            }
        }
        catch { }
        return new();
    }

    public static void Save(LauncherSettings s)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            File.WriteAllText(Path, JsonSerializer.Serialize(s, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }
}
