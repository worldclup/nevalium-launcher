using System.Diagnostics;
using System.Runtime.InteropServices;

namespace FlockLauncher.Services;

public static class ProcessTuner
{
    [DllImport("psapi.dll")] static extern bool EmptyWorkingSet(IntPtr h);

    public static void ApplyAll(bool trimMemory)
    {
        foreach (var p in Process.GetProcessesByName("RobloxPlayerBeta"))
        {
            try
            {
                p.PriorityClass = ProcessPriorityClass.BelowNormal;
                if (trimMemory) EmptyWorkingSet(p.Handle);
            }
            catch { /* process exited or access denied */ }
            finally { p.Dispose(); }
        }
    }
}
