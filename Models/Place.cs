using System.ComponentModel;
using System.Text.Json.Serialization;
using System.Windows.Media;

namespace FlockLauncher.Models;

public class Place : INotifyPropertyChanged
{
    public string Name { get; set; } = "";
    public long PlaceId { get; set; }

    [JsonIgnore]
    public string Display => $"{Name} ({PlaceId})";

    ImageSource? _icon;
    [JsonIgnore]
    public ImageSource? Icon
    {
        get => _icon;
        set { _icon = value; PropertyChanged?.Invoke(this, new(nameof(Icon))); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
