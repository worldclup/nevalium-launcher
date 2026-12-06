// C# · .NET 8 · Windows — enumerates Roblox HWNDs and tiles them across monitors
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace FlockLauncher.Services;

public record RobloxWindow(IntPtr Hwnd, int Pid, string Title);

public static class WindowArranger
{
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc lp, IntPtr lParam);
    [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr hwnd, out int pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr hwnd);
    [DllImport("user32.dll")] static extern int GetWindowText(IntPtr hwnd, System.Text.StringBuilder sb, int max);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int cmd);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);

    delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

    const uint SWP_NOZORDER = 0x0004;
    const uint SWP_SHOWWINDOW = 0x0040;
    const int SW_RESTORE = 9;

    static readonly HashSet<int> RobloxPids = new();

    public static List<RobloxWindow> GetWindows()
    {
        // refresh pid list
        RobloxPids.Clear();
        foreach (var p in Process.GetProcessesByName("RobloxPlayerBeta"))
        { RobloxPids.Add(p.Id); p.Dispose(); }

        var list = new List<RobloxWindow>();
        EnumWindows((hwnd, _) =>
        {
            if (!IsWindowVisible(hwnd)) return true;
            GetWindowThreadProcessId(hwnd, out int pid);
            if (!RobloxPids.Contains(pid)) return true;
            if (GetWindowTextLength(hwnd) == 0) return true;
            var sb = new System.Text.StringBuilder(256);
            GetWindowText(hwnd, sb, sb.Capacity);
            list.Add(new RobloxWindow(hwnd, pid, sb.ToString()));
            return true;
        }, IntPtr.Zero);

        return list;
    }

    /// <summary>Tiles windows in a grid within the given screen rect.</summary>
    public static void Arrange(IList<RobloxWindow> windows, System.Drawing.Rectangle area, int cols)
    {
        if (windows.Count == 0) return;
        int rows = (int)Math.Ceiling(windows.Count / (double)cols);
        int w = area.Width / cols;
        int h = area.Height / rows;

        for (int i = 0; i < windows.Count; i++)
        {
            int col = i % cols;
            int row = i / cols;
            int x = area.X + col * w;
            int y = area.Y + row * h;

            var hwnd = windows[i].Hwnd;
            if (IsIconic(hwnd)) ShowWindow(hwnd, SW_RESTORE);
            SetWindowPos(hwnd, IntPtr.Zero, x, y, w, h, SWP_NOZORDER | SWP_SHOWWINDOW);
        }
    }
}
