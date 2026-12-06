// C# · .NET 8 · WPF — Roblox window tiler
using System.Windows;
using System.Windows.Forms;
using FlockLauncher.Services;

namespace FlockLauncher.Views;

public partial class WindowArrangerWindow : Window
{
    List<RobloxWindow> _windows = new();

    public WindowArrangerWindow()
    {
        InitializeComponent();
        TitleBarTheme.Apply(this);
        LoadMonitors();
        Refresh();
    }

    void LoadMonitors()
    {
        MonitorCombo.Items.Clear();
        int i = 1;
        foreach (var s in Screen.AllScreens)
        {
            string label = $"Monitor {i++}{(s.Primary ? " (primary)" : "")} — {s.Bounds.Width}×{s.Bounds.Height}";
            MonitorCombo.Items.Add(new MonitorItem(label, s));
        }
        MonitorCombo.SelectedIndex = 0;
    }

    void Refresh()
    {
        _windows = WindowArranger.GetWindows();
        WindowList.ItemsSource = null;
        WindowList.ItemsSource = _windows;

        // Select all by default
        WindowList.SelectAll();
    }

    void Refresh_Click(object sender, RoutedEventArgs e) => Refresh();

    void Arrange_Click(object sender, RoutedEventArgs e)
    {
        var targets = WindowList.SelectedItems.Cast<RobloxWindow>().ToList();
        if (targets.Count == 0) { System.Windows.MessageBox.Show("No windows selected."); return; }

        if (!int.TryParse(ColsBox.Text, out int cols) || cols < 1) cols = 2;
        if (!int.TryParse(PadBox.Text, out int pad) || pad < 0) pad = 0;

        var screen = (MonitorCombo.SelectedItem as MonitorItem)?.Screen ?? Screen.PrimaryScreen!;
        var b = screen.WorkingArea;
        var area = new System.Drawing.Rectangle(b.X + pad, b.Y + pad, b.Width - pad * 2, b.Height - pad * 2);

        bool force = ForceResizeCheck.IsChecked == true;
        WindowArranger.Arrange(targets, area, cols, force);
    }

    record MonitorItem(string Label, Screen Screen)
    {
        public override string ToString() => Label;
    }
}
