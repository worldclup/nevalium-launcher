using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FlockLauncher.Models;

namespace FlockLauncher.Services;

public class AccountStore
{
    static readonly byte[] Entropy = Encoding.UTF8.GetBytes("FlockLauncher.v1");
    readonly string _path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "FlockLauncher", "accounts.json");

    public List<Account> Load()
    {
        try
        {
            if (!File.Exists(_path)) return new();
            return JsonSerializer.Deserialize<List<Account>>(File.ReadAllText(_path)) ?? new();
        }
        catch { return new(); }
    }

    public void Save(IEnumerable<Account> accounts)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(accounts,
            new JsonSerializerOptions { WriteIndented = true }));
    }

    public static string Encrypt(string cookie) =>
        Convert.ToBase64String(ProtectedData.Protect(
            Encoding.UTF8.GetBytes(cookie), Entropy, DataProtectionScope.CurrentUser));

    public static string Decrypt(Account a) =>
        Encoding.UTF8.GetString(ProtectedData.Unprotect(
            Convert.FromBase64String(a.EncryptedCookie), Entropy, DataProtectionScope.CurrentUser));
}
