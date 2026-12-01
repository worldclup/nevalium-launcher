using System.Net.Http.Json;
using System.Text.Json;

namespace FlockLauncher.Services;

public static class RobloxAuth
{
    static readonly HttpClient Http = new(new HttpClientHandler { UseCookies = false });

    static HttpRequestMessage Req(HttpMethod m, string url, string cookie)
    {
        var r = new HttpRequestMessage(m, url);
        r.Headers.Add("Cookie", $".ROBLOSECURITY={cookie}");
        r.Headers.Add("User-Agent", "FlockLauncher/0.1");
        return r;
    }

    public static async Task<(long id, string name)?> GetUserAsync(string cookie)
    {
        using var res = await Http.SendAsync(Req(HttpMethod.Get,
            "https://users.roblox.com/v1/users/authenticated", cookie));
        if (!res.IsSuccessStatusCode) return null;
        var j = await res.Content.ReadFromJsonAsync<JsonElement>();
        return (j.GetProperty("id").GetInt64(), j.GetProperty("name").GetString() ?? "");
    }

    /// <summary>Exchanges the session cookie for a one-time launch ticket (CSRF handshake included).</summary>
    public static async Task<string> GetTicketAsync(string cookie)
    {
        const string url = "https://auth.roblox.com/v1/authentication-ticket";

        async Task<HttpResponseMessage> Send(string? csrf)
        {
            var r = Req(HttpMethod.Post, url, cookie);
            r.Headers.Add("Referer", "https://www.roblox.com/games");
            if (csrf != null) r.Headers.Add("X-CSRF-TOKEN", csrf);
            r.Content = new StringContent("");
            return await Http.SendAsync(r);
        }

        var res = await Send(null);
        if (res.Headers.TryGetValues("x-csrf-token", out var t) && !res.IsSuccessStatusCode)
        {
            res.Dispose();
            res = await Send(t.First());
        }
        using (res)
        {
            if (res.Headers.TryGetValues("rbx-authentication-ticket", out var v))
                return v.First();
            throw new InvalidOperationException(
                $"Could not get ticket (HTTP {(int)res.StatusCode}). Cookie expired? Log in again.");
        }
    }
}
