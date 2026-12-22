// C# · .NET 8 · WPF — bulk login via username::password pairs
using System.Windows;
using FlockLauncher.Models;
using FlockLauncher.Services;

namespace FlockLauncher.Views;

public partial class BulkLoginWindow : Window
{
    public List<Account> Added { get; } = new();

    CancellationTokenSource _cts = new();

    public BulkLoginWindow()
    {
        InitializeComponent();
        TitleBarTheme.Apply(this);
    }

    async void Login_Click(object sender, RoutedEventArgs e)
    {
        var lines = InputBox.Text
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(l => l.Contains("::"))
            .ToList();

        if (lines.Count == 0) { MessageBox.Show("No valid lines found.\nFormat: user::pass"); return; }

        LoginBtn.IsEnabled = false;
        ProgressText.Visibility = Visibility.Visible;
        _cts = new CancellationTokenSource();

        int ok = 0, fail = 0;

        foreach (var line in lines)
        {
            if (_cts.Token.IsCancellationRequested) break;

            var parts = line.Split("::");
            string username = parts[0].Trim();
            string password = parts.Length > 1 ? parts[1].Trim() : "";
            // optional pre-supplied cookie as 3rd field
            string? suppliedCookie = parts.Length > 2 ? parts[2].Trim() : null;

            ProgressText.Text += $"[…] {username}\n";
            ScrollProgress();

            try
            {
                string? cookie = suppliedCookie ?? await RobloxAuth.LoginAsync(username, password);
                if (cookie == null)
                {
                    ProgressText.Text += $"[✗] {username} — wrong credentials\n";
                    fail++;
                    continue;
                }

                var user = await RobloxAuth.GetUserAsync(cookie);
                if (user == null)
                {
                    ProgressText.Text += $"[✗] {username} — cookie invalid\n";
                    fail++;
                    continue;
                }

                Added.Add(new Account
                {
                    UserId = user.Value.id,
                    Username = user.Value.name,
                    EncryptedCookie = AccountStore.Encrypt(cookie)
                });

                // Update last line in-place
                ReplaceLastLine($"[✓] {user.Value.name}");
                ok++;
            }
            catch (Exception ex)
            {
                ReplaceLastLine($"[!] {username} — {ex.Message}");
                fail++;
            }

            ScrollProgress();
        }

        ProgressText.Text += $"\nDone — {ok} added, {fail} failed.\n";
        ScrollProgress();
        LoginBtn.IsEnabled = true;

        if (ok > 0) DialogResult = true;
    }

    void ReplaceLastLine(string replacement)
    {
        var text = ProgressText.Text;
        int nl = text.TrimEnd('\n').LastIndexOf('\n');
        ProgressText.Text = (nl >= 0 ? text[..(nl + 1)] : "") + replacement + "\n";
    }

    void ScrollProgress()
    {
        // Force layout so scroll sees the new height
        ProgressText.UpdateLayout();
    }

    void Cancel_Click(object sender, RoutedEventArgs e)
    {
        _cts.Cancel();
        DialogResult = false;
    }
}
