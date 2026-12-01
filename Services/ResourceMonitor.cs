using System.Diagnostics;
using System.Runtime.InteropServices;

namespace FlockLauncher.Services;

public static class ResourceMonitor
{
    [StructLayout(LayoutKind.Sequential)]
    struct MEMORYSTATUSEX
    {
        public uint dwLength, dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX s);

    static readonly PerformanceCounter Cpu = new("Processor", "% Processor Time", "_Total");

    public static int RamPercent()
    {
        var s = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        GlobalMemoryStatusEx(ref s);
        return (int)s.dwMemoryLoad;
    }

    public static int CpuPercent() => (int)Cpu.NextValue();

    public static int RobloxCount() => Process.GetProcessesByName("RobloxPlayerBeta").Length;
}
