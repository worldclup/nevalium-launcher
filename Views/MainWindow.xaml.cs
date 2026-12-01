using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using FlockLauncher.Models;
using FlockLauncher.Services;

namespace FlockLauncher.Views;

public partial class MainWindow : Window
{
    readonly AccountStore _store = new();
    readonly PlaceStore _placeStore = new();
    readonly ObservableCollection<Account> _accounts;
    readonly ObservableCollection<Place> _places;
    readonly LaunchQueue _queue = new();
    readonly Dictionary<Guid, CancellationTokenSource> _runs = new();

    public MainWindow()
    {
        InitializeComponent();
        TitleBarTheme.Apply(this);
        _accounts = new ObservableCollection<Account>(_store.Load());
        _places = new ObservableCollection<Place>(_placeStore.Load());
        Grid.ItemsSource = _accounts;
        PlaceCombo.ItemsSource = _places;
        if (_places.Count > 0) PlaceCombo.SelectedIndex = 0;
        RefreshMapNames();
        _ = LoadAvatarsAsync();
        _ = LoadPlaceIconsAsync();

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        timer.Tick += (_, _) =>
        {
            StatsText.Text =
                $"RAM {ResourceMonitor.RamPercent()}%   CPU {ResourceMonitor.CpuPercent()}%   " +
                $"Roblox instances: {ResourceMonitor.RobloxCount()}   " +
                $"Multi-instance mutex: {(MutexHolder.Held ? "OK" : "NOT held (Roblox already open?)")}";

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
