namespace FlockLauncher.Services;

/// <summary>
/// Same idea as MultiBloxy (MIT, by Zgoly): hold the singleton mutex Roblox checks
/// so additional clients are allowed to start. Roblox may change this at any time.
/// </summary>
public static class MutexHolder
{
    static Mutex? _mutex;
    public static bool Held { get; private set; }

    public static void Acquire()
    {
        _mutex = new Mutex(true, "ROBLOX_singletonEvent", out bool created);
        Held = created;   // false = Roblox already running; close all clients and restart this app
    }

    public static void Release()
    {
        try { _mutex?.ReleaseMutex(); } catch { }
        _mutex?.Dispose();
    }
}
