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

    const uint SWP_NOZORDER          = 0x0004;
    const uint SWP_SHOWWINDOW         = 0x0040;
    const uint SWP_NOSENDCHANGING     = 0x0400;  // bypasses WM_WINDOWPOSCHANGING → defeats Roblox min-size enforcement
    const int  SW_RESTORE             = 9;

    // Window style manipulation for borderless force-resize
    [DllImport("user32.dll")] static extern int  GetWindowLong(IntPtr hwnd, int idx);
    [DllImport("user32.dll")] static extern int  SetWindowLong(IntPtr hwnd, int idx, int val);
    const int GWL_STYLE    = -16;
    const int WS_CAPTION   = 0x00C00000;
    const int WS_THICKFRAME= 0x00040000;

    static readonly HashSet<int> RobloxPids = new();

    public static List<RobloxWindow> GetWindows()
    {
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

    /// <summary>
    /// Tiles windows in a grid within the given screen rect.
    /// forceResize=true strips caption/border and uses SWP_NOSENDCHANGING to bypass Roblox's minimum-size guard.
    /// </summary>
    public static void Arrange(IList<RobloxWindow> windows, System.Drawing.Rectangle area, int cols, bool forceResize = false)
    {
        if (windows.Count == 0) return;
        int rows = (int)Math.Ceiling(windows.Count / (double)cols);
        int w = area.Width / cols;
        int h = area.Height / rows;

        uint flags = SWP_NOZORDER | SWP_SHOWWINDOW | SWP_NOSENDCHANGING;

        for (int i = 0; i < windows.Count; i++)
        {
            int col = i % cols;
            int row = i / cols;
            int x = area.X + col * w;
            int y = area.Y + row * h;

            var hwnd = windows[i].Hwnd;
            if (IsIconic(hwnd)) ShowWindow(hwnd, SW_RESTORE);

            if (forceResize)
            {
                // Strip caption + resize border so Roblox can't snap back via WM_NCCALCSIZE
                int style = GetWindowLong(hwnd, GWL_STYLE);
                SetWindowLong(hwnd, GWL_STYLE, style & ~WS_CAPTION & ~WS_THICKFRAME);
            }

            SetWindowPos(hwnd, IntPtr.Zero, x, y, w, h, flags);
        }
    }
}
