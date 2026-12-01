using System.Windows;
using FlockLauncher.Services;
using FlockLauncher.Views;

namespace FlockLauncher;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        MutexHolder.Acquire();   // must happen before any Roblox instance starts

        // Build AND render the main window off-screen first, so all of its loading cost
        // happens up front. The splash then plays smoothly and the hand-off is instant.
        var main = new Views.MainWindow
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -32000,
            Top = -32000
        };
        MainWindow = main;
        main.Show();   // fully renders off-screen (not visible)

        var splash = new LogoSplashWindow();
        splash.Completed += () =>
        {
            var area = SystemParameters.WorkArea;
            main.Left = area.Left + (area.Width - main.ActualWidth) / 2;
            main.Top = area.Top + (area.Height - main.ActualHeight) / 2;
            main.Activate();
            splash.Close();
        };
        splash.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        MutexHolder.Release();
        base.OnExit(e);
    }
}
