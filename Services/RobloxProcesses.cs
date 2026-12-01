using System.Diagnostics;

namespace FlockLauncher.Services;

public static class RobloxProcesses
{
    const string Name = "RobloxPlayerBeta";

    public static HashSet<int> Snapshot()
    {
        var set = new HashSet<int>();
        foreach (var p in Process.GetProcessesByName(Name)) { set.Add(p.Id); p.Dispose(); }
        return set;
    }

    /// <summary>Waits for a Roblox process that was not in the snapshot (= the one we just launched).</summary>
    public static async Task<int?> WaitForNewAsync(HashSet<int> before, TimeSpan timeout, CancellationToken ct)
    {
        var end = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < end)
        {
            foreach (var p in Process.GetProcessesByName(Name))
            {
                int id = p.Id;
                p.Dispose();
                if (!before.Contains(id)) return id;
            }
            await Task.Delay(500, ct);
        }
        return null;
    }

    public static bool IsAlive(int pid)
    {
        try
        {
            using var p = Process.GetProcessById(pid);
            return p.ProcessName == Name && !p.HasExited;
        }
        catch { return false; }
    }

    public static void Kill(int pid)
    {
        try { using var p = Process.GetProcessById(pid); p.Kill(); }
        catch { /* already gone */ }
    }
}
