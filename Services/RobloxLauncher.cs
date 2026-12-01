using System.Diagnostics;
using FlockLauncher.Models;

namespace FlockLauncher.Services;

public static class RobloxLauncher
{
    public static async Task LaunchAsync(Account acc, long placeId, string? jobId)
    {
        var cookie = AccountStore.Decrypt(acc);
        var ticket = await RobloxAuth.GetTicketAsync(cookie);

        var tracker = Random.Shared.NextInt64(100_000_000_000, 999_999_999_999);
        var launchTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        var request = string.IsNullOrWhiteSpace(jobId)
            ? $"request=RequestGame&browserTrackerId={tracker}&placeId={placeId}&isPlayTogetherGame=false"
            : $"request=RequestGameJob&browserTrackerId={tracker}&placeId={placeId}&gameId={jobId.Trim()}&isPlayTogetherGame=false";

        var placeLauncher = Uri.EscapeDataString("https://assets.roblox.com/game/PlaceLauncher.ashx?" + request);

        var uri = $"roblox-player:1+launchmode:play+gameinfo:{ticket}+launchtime:{launchTime}" +
                  $"+placelauncherurl:{placeLauncher}+browsertrackerid:{tracker}" +
                  "+robloxLocale:en_us+gameLocale:en_us+channel:+LaunchExp:InApp";

        Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
    }
}
