using System.Net.Http.Json;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FlockLauncher.Services;

/// <summary>Fetches public Roblox thumbnails (user headshots, game icons). No login needed. Cached in memory.</summary>
public static class ThumbnailService
{
    static readonly HttpClient Http = new();
    static readonly Dictionary<string, ImageSource> Cache = new();

    public static Task<ImageSource?> GetAvatarAsync(long userId) =>
        Fetch($"u{userId}",
            $"https://thumbnails.roblox.com/v1/users/avatar-headshot?userIds={userId}&size=150x150&format=Png&isCircular=false");

    public static Task<ImageSource?> GetPlaceIconAsync(long placeId) =>
        Fetch($"p{placeId}",
            $"https://thumbnails.roblox.com/v1/places/gameicons?placeIds={placeId}&returnPolicy=PlaceHolder&size=150x150&format=Png&isCircular=false");

    static async Task<ImageSource?> Fetch(string key, string apiUrl)
    {
        if (Cache.TryGetValue(key, out var cached)) return cached;

        try
        {
            // Thumbnails can be "Pending" for a moment, so retry a few times.
            for (int attempt = 0; attempt < 4; attempt++)
            {
                var json = await Http.GetFromJsonAsync<JsonElement>(apiUrl);
                var data = json.GetProperty("data");
                if (data.GetArrayLength() > 0)
                {
                    var url = data[0].TryGetProperty("imageUrl", out var u) ? u.GetString() : null;
                    if (!string.IsNullOrEmpty(url))
                    {
                        var bytes = await Http.GetByteArrayAsync(url);
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.StreamSource = new MemoryStream(bytes);
                        bmp.EndInit();
                        bmp.Freeze();
                        Cache[key] = bmp;
                        return bmp;
                    }
                }
                await Task.Delay(1000);
            }
        }
        catch { /* offline / rate limited: leave blank */ }
        return null;
    }
}
