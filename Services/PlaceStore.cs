using System.Text.Json;
using FlockLauncher.Models;

namespace FlockLauncher.Services;

public class PlaceStore
{
    readonly string _path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "FlockLauncher", "places.json");

    public List<Place> Load()
    {
        try
        {
            if (!File.Exists(_path)) return new();
            return JsonSerializer.Deserialize<List<Place>>(File.ReadAllText(_path)) ?? new();
        }
        catch { return new(); }
    }

    public void Save(IEnumerable<Place> places)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(places,
            new JsonSerializerOptions { WriteIndented = true }));
    }
}
