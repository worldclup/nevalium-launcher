using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using FlockLauncher.Models;
using FlockLauncher.Services;
using static FlockLauncher.Services.SettingsStore;

namespace FlockLauncher.Views;

public partial class MainWindow : Window
{
    readonly AccountStore _store = new();
    readonly PlaceStore _placeStore = new();
    readonly ObservableCollection<Account> _accounts;
    readonly ObservableCollection<Place> _places;
    readonly LaunchQueue _queue = new();
    readonly Dictionary<Guid, CancellationTokenSource> _runs = new();

    System.Windows.Forms.NotifyIcon? _tray;
    bool _reallyExit;

    public MainWindow()
    {
        InitializeComponent();
        TitleBarTheme.Apply(this);
        SetupTrayIcon();
        _accounts = new ObservableCollection<Account>(_store.Load());
        _places = new ObservableCollection<Place>(_placeStore.Load());
        Grid.ItemsSource = _accounts;
        PlaceCombo.ItemsSource = _places;
        if (_places.Count > 0) PlaceCombo.SelectedIndex = 0;
        RefreshMapNames();
        _ = LoadAvatarsAsync();
        _ = LoadPlaceIconsAsync();
        LoadSettings();

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        timer.Tick += async (_, _) =>
        {
            // Sample resources off the UI thread: the CPU perf-counter can block on first reads.
            StatsText.Text = await Task.Run(() =>
                $"RAM {ResourceMonitor.RamPercent()}%   CPU {ResourceMonitor.CpuPercent()}%   " +
                $"Roblox instances: {ResourceMonitor.RobloxCount()}   " +
                $"Multi-instance mutex: {(MutexHolder.Held ? "OK" : "NOT held (Roblox already open?)")}");

            // Notice clients that were closed outside the launcher.
            foreach (var a in _accounts)
            {
                if (a.ProcessId is int pid && !RobloxProcesses.IsAlive(pid))
                {
                    a.ProcessId = null;
                    if (a.Status == "Running") a.Status = "Closed";
                }
            }
        };
        timer.Start();
        _ = Task.Run(() => { try { ResourceMonitor.CpuPercent(); } catch { } });   // warm up the CPU counter
    }

    // ---------- system tray (minimize to tray on close) ----------

    void SetupTrayIcon()
    {
        _tray = new System.Windows.Forms.NotifyIcon { Text = "Nevalium Launcher" };
        _tray.Icon = LoadTrayIcon();   // must be set, or the tray shows nothing

        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add("Open Nevalium Launcher", null, (_, _) => ShowFromTray());
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitApp());
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => ShowFromTray();

        _tray.Visible = true;          // show only after Icon is assigned
        Closing += MainWindow_Closing;
    }

    static System.Drawing.Icon LoadTrayIcon()
    {
        // 1) embedded app.ico resource
        try
        {
            var res = System.Windows.Application.GetResourceStream(new Uri("Assets/app.ico", UriKind.Relative));
            if (res != null) return new System.Drawing.Icon(res.Stream);
        }
        catch { }

        // 2) the icon baked into the running exe
        try
        {
            var exe = Environment.ProcessPath;
            if (exe != null)
            {
                var ico = System.Drawing.Icon.ExtractAssociatedIcon(exe);
                if (ico != null) return ico;
            }
        }
        catch { }

        // 3) never null -> the tray icon always appears
        return System.Drawing.SystemIcons.Application;
    }

    void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (_reallyExit)
        {
            _tray?.Dispose();
            _tray = null;
            return;
        }

        // Closing (X) hides to the tray instead of quitting, so running instances keep being tracked.
        e.Cancel = true;
        Hide();
        _tray?.ShowBalloonTip(1500, "Nevalium Launcher",
            "Still running in the tray. Right-click the icon -> Exit to quit.",
            System.Windows.Forms.ToolTipIcon.Info);
    }

    void ShowFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    void ExitApp()
    {
        _reallyExit = true;
        _tray?.Dispose();
        _tray = null;
        System.Windows.Application.Current.Shutdown();
    }

    // ---------- helpers ----------

    /// <summary>Checked accounts; if none are checked, falls back to the highlighted rows.</summary>
    List<Account> Targets()
    {
        var checkedOnes = _accounts.Where(a => a.IsChecked).ToList();
        return checkedOnes.Count > 0 ? checkedOnes : Grid.SelectedItems.Cast<Account>().ToList();
    }

    static Account? RowAccount(object sender) => (sender as FrameworkElement)?.DataContext as Account;

    // ---------- images ----------

    async Task LoadAvatarsAsync()
    {
        await Task.WhenAll(_accounts.ToList().Select(async a =>
        {
            if (a.Avatar == null) a.Avatar = await ThumbnailService.GetAvatarAsync(a.UserId);
        }));
    }

    async Task LoadPlaceIconsAsync()
    {
        await Task.WhenAll(_places.ToList().Select(async p =>
        {
            if (p.Icon == null) p.Icon = await ThumbnailService.GetPlaceIconAsync(p.PlaceId);
        }));
    }

    async Task LoadAccountMapIconsAsync()
    {
        await Task.WhenAll(_accounts.ToList().Select(async a =>
        {
            a.MapIcon = a.PlaceId == null ? null : await ThumbnailService.GetPlaceIconAsync(a.PlaceId.Value);
        }));
    }

    void RefreshMapNames()
    {
        foreach (var a in _accounts)
        {
            if (a.PlaceId == null) { a.MapText = "-"; continue; }
            var p = _places.FirstOrDefault(x => x.PlaceId == a.PlaceId);
            a.MapText = p != null ? p.Display : a.PlaceId.Value.ToString();
        }
        _ = LoadAccountMapIconsAsync();
    }

    // ---------- accounts ----------

    async void BulkLogin_Click(object sender, RoutedEventArgs e)
    {
        var win = new BulkLoginWindow { Owner = this };
        if (win.ShowDialog() != true || win.Added.Count == 0) return;

        foreach (var incoming in win.Added)
        {
            var existing = _accounts.FirstOrDefault(a => a.UserId == incoming.UserId);
            if (existing != null) _accounts.Remove(existing);
            _accounts.Add(incoming);
        }
        _store.Save(_accounts);
        RefreshMapNames();
        _ = LoadAvatarsAsync();
    }

    async void AddAccount_Click(object sender, RoutedEventArgs e)
    {
        var login = new LoginWindow { Owner = this };
        if (login.ShowDialog() != true || login.Cookie == null) return;

        var user = await RobloxAuth.GetUserAsync(login.Cookie);
        if (user == null) { MessageBox.Show("Login failed."); return; }

        var existing = _accounts.FirstOrDefault(a => a.UserId == user.Value.id);
        long? keepPlace = existing?.PlaceId;
        if (existing != null) _accounts.Remove(existing);

        _accounts.Add(new Account
        {
            UserId = user.Value.id,
            Username = user.Value.name,
            EncryptedCookie = AccountStore.Encrypt(login.Cookie),
            PlaceId = keepPlace
        });
        _store.Save(_accounts);
        RefreshMapNames();
        _ = LoadAvatarsAsync();
    }

    void Remove_Click(object sender, RoutedEventArgs e)
    {
        var targets = Targets();
        if (targets.Count == 0) { MessageBox.Show("Check at least one account first."); return; }

        var names = string.Join(", ", targets.Take(5).Select(a => a.Username)) + (targets.Count > 5 ? ", ..." : "");
        if (MessageBox.Show($"Delete {targets.Count} account(s)?\n{names}", "Delete accounts",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

        foreach (var a in targets) _accounts.Remove(a);
        _store.Save(_accounts);
    }

    void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        bool on = (sender as CheckBox)?.IsChecked == true;
        foreach (var a in _accounts) a.IsChecked = on;
    }

    // ---------- maps ----------

    // ---------- settings ----------

    void LoadSettings()
    {
        var s = SettingsStore.Load();
        DelayBox.Text = s.Delay.ToString();
        RamBox.Text = s.MaxRam.ToString();
        CpuBox.Text = s.MaxCpu.ToString();
    }

    void SaveSettings()
    {
        if (!int.TryParse(DelayBox.Text, out var d)) d = 25;
        if (!int.TryParse(RamBox.Text, out var r)) r = 80;
        if (!int.TryParse(CpuBox.Text, out var c)) c = 85;
        SettingsStore.Save(new LauncherSettings { Delay = d, MaxRam = r, MaxCpu = c });
    }

    protected override void OnClosed(EventArgs e)
    {
        SaveSettings();
        base.OnClosed(e);
    }

    void ArrangeWindows_Click(object sender, RoutedEventArgs e)
    {
        new WindowArrangerWindow { Owner = this }.ShowDialog();
    }

    // ---------- maps ----------

    void ManageMaps_Click(object sender, RoutedEventArgs e)
    {
        var selectedId = (PlaceCombo.SelectedItem as Place)?.PlaceId;

        var win = new MapManagerWindow(_places, _placeStore) { Owner = this };
        win.ShowDialog();
        if (!win.Changed) return;

        // Keep the combo on the same map if it still exists, otherwise fall back to the first.
        var keep = selectedId != null ? _places.FirstOrDefault(p => p.PlaceId == selectedId) : null;
        PlaceCombo.SelectedItem = keep ?? _places.FirstOrDefault();

        RefreshMapNames();   // accounts whose map was deleted keep the raw ID, shown as a number
    }

    void Assign_Click(object sender, RoutedEventArgs e)
    {
        if (PlaceCombo.SelectedItem is not Place p) { MessageBox.Show("Select a map first."); return; }
        var targets = Targets();
        if (targets.Count == 0) { MessageBox.Show("Check at least one account."); return; }

        foreach (var a in targets) a.PlaceId = p.PlaceId;
        _store.Save(_accounts);
        RefreshMapNames();
    }

    void ClearMap_Click(object sender, RoutedEventArgs e)
    {
        foreach (var a in Targets()) a.PlaceId = null;
        _store.Save(_accounts);
        RefreshMapNames();
    }

    // ---------- run / stop ----------

    void StartRun(Account a)
    {
        long? place = a.PlaceId ?? (PlaceCombo.SelectedItem as Place)?.PlaceId;
        if (place == null) { a.Status = "No map assigned"; return; }

        // Already running? leave it alone.
        if (a.ProcessId is int pid && RobloxProcesses.IsAlive(pid)) return;

        if (!int.TryParse(DelayBox.Text, out var delay)) delay = 25;
        if (!int.TryParse(RamBox.Text, out var ram)) ram = 80;
        if (!int.TryParse(CpuBox.Text, out var cpu)) cpu = 85;
        string? job = a.PlaceId == null ? JobBox.Text : null;   // Server ID only for the default map

        if (_runs.TryGetValue(a.Id, out var old)) old.Cancel();
        var cts = new CancellationTokenSource();
        _runs[a.Id] = cts;
        _ = RunAsync(a, place.Value, job, delay, ram, cpu, cts);
    }

    async Task RunAsync(Account a, long placeId, string? job, int delay, int ram, int cpu, CancellationTokenSource cts)
    {
        try { await _queue.LaunchOneAsync(a, placeId, job, delay, ram, cpu, cts.Token); }
        catch (OperationCanceledException) { a.Status = "Stopped"; }
        finally
        {
            if (_runs.TryGetValue(a.Id, out var cur) && cur == cts) _runs.Remove(a.Id);
            cts.Dispose();
        }
    }

    void StopAccount(Account a)
    {
        if (_runs.TryGetValue(a.Id, out var cts)) { try { cts.Cancel(); } catch (ObjectDisposedException) { } }
        if (a.ProcessId is int pid) { RobloxProcesses.Kill(pid); a.ProcessId = null; }
        a.Status = "Stopped";
    }

    // ---------- drag-to-reorder ----------

    Point _dragStart;
    Account? _dragAccount;

    void DragHandle_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(null);
        _dragAccount = (sender as FrameworkElement)?.DataContext as Account;
    }

    void DragHandle_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (e.LeftButton != System.Windows.Input.MouseButtonState.Pressed || _dragAccount == null) return;
        var pos = e.GetPosition(null);
        var diff = _dragStart - pos;
        if (Math.Abs(diff.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(diff.Y) < SystemParameters.MinimumVerticalDragDistance) return;

        DragDrop.DoDragDrop((DependencyObject)sender, _dragAccount, DragDropEffects.Move);
        _dragAccount = null;
    }

    void Grid_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(typeof(Account)) ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    void Grid_Drop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(typeof(Account))) return;
        var dragged = (Account)e.Data.GetData(typeof(Account));

        // find the row under the cursor
        var hit = Grid.InputHitTest(e.GetPosition(Grid)) as DependencyObject;
        while (hit != null && hit is not DataGridRow) hit = System.Windows.Media.VisualTreeHelper.GetParent(hit);
        var target = (hit as DataGridRow)?.DataContext as Account;

        if (target == null || target == dragged) return;

        int from = _accounts.IndexOf(dragged);
        int to   = _accounts.IndexOf(target);
        if (from < 0 || to < 0) return;

        _accounts.Move(from, to);
        _store.Save(_accounts);
        e.Handled = true;
    }

    void RowRun_Click(object sender, RoutedEventArgs e)
    {
        if (RowAccount(sender) is Account a) StartRun(a);
    }

    void RowStop_Click(object sender, RoutedEventArgs e)
    {
        if (RowAccount(sender) is Account a) StopAccount(a);
    }

    void RunChecked_Click(object sender, RoutedEventArgs e)
    {
        var targets = Targets();
        if (targets.Count == 0) { MessageBox.Show("Check at least one account."); return; }
        foreach (var a in targets) StartRun(a);   // queued in this order
    }

    void StopChecked_Click(object sender, RoutedEventArgs e)
    {
        foreach (var a in Targets()) StopAccount(a);
    }
}
