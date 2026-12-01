using System.Windows;
using FlockLauncher.Services;

namespace FlockLauncher.Views;

public partial class LoginWindow : Window
{
    public string? Cookie { get; private set; }

    public LoginWindow()
    {
        InitializeComponent();
        TitleBarTheme.Apply(this);
        Loaded += async (_, _) =>
        {
            // Fresh profile folder per login so accounts never share a browser session.
            var env = await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(
                userDataFolder: Path.Combine(Path.GetTempPath(), "flock-login-" + Guid.NewGuid()));
            await Web.EnsureCoreWebView2Async(env);
            Web.CoreWebView2.NavigationCompleted += async (_, _) => await CheckCookie();
            Web.Source = new Uri("https://www.roblox.com/login");
        };
    }

    async Task CheckCookie()
    {
        var cookies = await Web.CoreWebView2.CookieManager.GetCookiesAsync("https://www.roblox.com");
        var c = cookies.FirstOrDefault(x => x.Name == ".ROBLOSECURITY");
        if (c != null) { Cookie = c.Value; DialogResult = true; }
    }
}
