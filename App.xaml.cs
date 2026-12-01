using System.Windows;
using FlockLauncher.Services;

namespace FlockLauncher;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        MutexHolder.Acquire();   // must happen before any Roblox instance starts
    }

    protected override void OnExit(ExitEventArgs e)
    {
        MutexHolder.Release();
        base.OnExit(e);
    }
}
