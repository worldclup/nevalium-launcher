using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace FlockLauncher.Services;

/// <summary>
/// Paints the native Windows title bar to match the app theme (dark caption, themed text/border).
/// Uses DWM window attributes: immersive dark mode works on Win10 1809+, the exact colors on Win11 (22000+).
/// Unsupported attributes just return an error code and are ignored.
/// </summary>
public static class TitleBarTheme
{
    const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    const int DWMWA_BORDER_COLOR = 34;
    const int DWMWA_CAPTION_COLOR = 35;
    const int DWMWA_TEXT_COLOR = 36;

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    // DWM expects a COLORREF: 0x00BBGGRR.
    static int ToColorRef(Color c) => c.R | (c.G << 8) | (c.B << 16);

    static Color Res(string key, byte r, byte g, byte b) =>
        Application.Current?.TryFindResource(key) is Color c ? c : Color.FromRgb(r, g, b);

    /// <summary>Call once per window (e.g. in its constructor). Safe before the handle exists.</summary>
    public static void Apply(Window window)
    {
        void Set()
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;

            int on = 1;
            DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref on, sizeof(int));

            int caption = ToColorRef(Res("BgColor", 0x0B, 0x0B, 0x10));
            DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref caption, sizeof(int));

            int text = ToColorRef(Res("TextColor", 0xED, 0xED, 0xF5));
            DwmSetWindowAttribute(hwnd, DWMWA_TEXT_COLOR, ref text, sizeof(int));

            int border = ToColorRef(Res("LineColor", 0x2A, 0x2A, 0x3A));
            DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref border, sizeof(int));
        }

        if (new WindowInteropHelper(window).Handle != IntPtr.Zero) Set();
        else window.SourceInitialized += (_, _) => Set();
    }
}
