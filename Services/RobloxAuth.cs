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

    /// <summary>
    /// Logs in with username+password and returns the .ROBLOSECURITY cookie value.
    /// Returns null on bad credentials; throws on network/CSRF failure.
    /// </summary>
    public static async Task<string?> LoginAsync(string username, string password)
    {
        const string url = "https://auth.roblox.com/v2/login";

        // First attempt gets us the CSRF token (always 403 on first try).
        async Task<HttpResponseMessage> Send(string? csrf)
        {
            var r = new HttpRequestMessage(HttpMethod.Post, url);
            r.Headers.Add("User-Agent", "FlockLauncher/0.1");
            if (csrf != null) r.Headers.Add("X-CSRF-TOKEN", csrf);
            r.Content = JsonContent.Create(new { ctype = "Username", cvalue = username, password });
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
            if (!res.IsSuccessStatusCode) return null;   // wrong credentials

            // Extract .ROBLOSECURITY from Set-Cookie
            if (res.Headers.TryGetValues("Set-Cookie", out var cookies))
            {
                foreach (var c in cookies)
                {
                    // Format: .ROBLOSECURITY=<value>; ...
                    var idx = c.IndexOf(".ROBLOSECURITY=", StringComparison.Ordinal);
                    if (idx < 0) continue;
                    var val = c[(idx + 15)..];
                    var end = val.IndexOf(';');
                    return end >= 0 ? val[..end] : val;
                }
            }
            return null;
        }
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
