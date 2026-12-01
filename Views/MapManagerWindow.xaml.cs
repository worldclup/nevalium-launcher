using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using FlockLauncher.Models;
using FlockLauncher.Services;

namespace FlockLauncher.Views;

/// <summary>Add or remove saved maps. Works directly on the shared collection, so the main window stays in sync.</summary>
public partial class MapManagerWindow : Window
{
    readonly ObservableCollection<Place> _places;
    readonly PlaceStore _store;

    /// <summary>True if any map was added or removed, so the caller can refresh its views.</summary>
    public bool Changed { get; private set; }

    public MapManagerWindow(ObservableCollection<Place> places, PlaceStore store)
    {
        InitializeComponent();
        TitleBarTheme.Apply(this);
        _places = places;
        _store = store;
        MapList.ItemsSource = _places;
        _places.CollectionChanged += (_, _) => UpdateEmptyHint();
        UpdateEmptyHint();
    }

    void UpdateEmptyHint()
    {
        EmptyHint.Visibility = _places.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        MapList.Visibility = _places.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    async void Add_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new PlaceDialog { Owner = this };
        if (dlg.ShowDialog() != true) return;

        var existing = _places.FirstOrDefault(p => p.PlaceId == dlg.PlaceId);
        if (existing != null) _places.Remove(existing);   // same ID -> replace name

        var place = new Place { Name = dlg.PlaceName, PlaceId = dlg.PlaceId };
        _places.Add(place);
        _store.Save(_places);
        Changed = true;

        place.Icon = await ThumbnailService.GetPlaceIconAsync(place.PlaceId);
    }

    void DeleteOne_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not Place p) return;
        if (MessageBox.Show($"Delete map \"{p.Display}\"?", "Delete map",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

        _places.Remove(p);
        _store.Save(_places);
        Changed = true;
    }
}
