using System.ComponentModel;
using System.Text.Json.Serialization;
using System.Windows.Media;

namespace FlockLauncher.Models;

public class Account : INotifyPropertyChanged
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Username { get; set; } = "";
    public long UserId { get; set; }

    /// <summary>.ROBLOSECURITY encrypted with DPAPI (current Windows user). Never stored in plain text.</summary>
    public string EncryptedCookie { get; set; } = "";

    /// <summary>Map (Place ID) assigned to this account. Null = use the map selected in the main window.</summary>
    public long? PlaceId { get; set; }

    string _mapText = "-";
    [JsonIgnore]
    public string MapText
    {
        get => _mapText;
        set { _mapText = value; Notify(nameof(MapText)); }
    }

    string _status = "Idle";
    [JsonIgnore]
    public string Status
    {
        get => _status;
        set { _status = value; Notify(nameof(Status)); Notify(nameof(IsRunning)); }
    }

    /// <summary>True while the account is queued, launching or running. Drives the Run/Stop buttons.</summary>
    [JsonIgnore]
    public bool IsRunning => _status is "Queued..." or "Waiting for resources..."
        or "Launching..." or "Starting..." or "Running" or "Launched";

    bool _isChecked;
    /// <summary>Row checkbox: used to pick accounts for assign map / delete / run / stop.</summary>
    [JsonIgnore]
    public bool IsChecked
    {
        get => _isChecked;
        set { _isChecked = value; Notify(nameof(IsChecked)); }
    }

    /// <summary>PID of the RobloxPlayerBeta process launched for this account (if any).</summary>
    [JsonIgnore]
    public int? ProcessId { get; set; }

    ImageSource? _avatar;
    [JsonIgnore]
    public ImageSource? Avatar
    {
        get => _avatar;
        set { _avatar = value; Notify(nameof(Avatar)); }
    }

    ImageSource? _mapIcon;
    [JsonIgnore]
    public ImageSource? MapIcon
    {
        get => _mapIcon;
        set { _mapIcon = value; Notify(nameof(MapIcon)); }
    }

    void Notify(string name) => PropertyChanged?.Invoke(this, new(name));
    public event PropertyChangedEventHandler? PropertyChanged;
}
