using System.Windows;
using System.Windows.Threading;

namespace FlockLauncher.Views;

/// <summary>Startup splash built around the NL logo image, with an ASCII loading bar.</summary>
public partial class LogoSplashWindow : Window
{
    const int Inner = 40;   // loading-bar width (characters)

    /// <summary>Raised once the intro has finished playing.</summary>
    public event Action? Completed;

    public LogoSplashWindow()
    {
        InitializeComponent();
        UpdateBar(0);
        SizeChanged += (_, _) => CenterOnScreen();
        Loaded += (_, _) => { CenterOnScreen(); Animate(); };
    }

    void CenterOnScreen()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - ActualWidth) / 2;
        Top = area.Top + (area.Height - ActualHeight) / 2;
    }

    void UpdateBar(double p)
    {
        p = Math.Clamp(p, 0, 1);
        int filled = (int)Math.Round(Inner * p);
        Bar.Text = "[" + new string('#', filled) + new string('-', Inner - filled) + "]";
    }

    void Animate()
    {
        const int total = 62;   // ~5s at 80ms/tick
        int tick = 0;
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
        t.Tick += (_, _) =>
        {
            tick++;
            UpdateBar(tick / (double)total);
            if (tick >= total)
            {
                t.Stop();
                Completed?.Invoke();
            }
        };
        t.Start();
    }
}
