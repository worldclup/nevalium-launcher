using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FlockLauncher.Services;

namespace FlockLauncher.Views;

/// <summary>Small code-only dialog: map name + Place ID (or a full roblox.com/games/... link).</summary>
public class PlaceDialog : Window
{
    readonly TextBox _name = new();
    readonly TextBox _id = new();

    public string PlaceName { get; private set; } = "";
    public long PlaceId { get; private set; }

    public PlaceDialog()
    {
        Title = "Save map";
        Width = 380;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (Brush)Application.Current.FindResource("BgBrush");
        Foreground = (Brush)Application.Current.FindResource("TextBrush");
        TitleBarTheme.Apply(this);

        var ok = new Button
        {
            Style = (Style)Application.Current.FindResource("PrimaryButton"),
            Content = "Save", IsDefault = true, Padding = new Thickness(16, 4, 16, 4),
            HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0)
        };
        ok.Click += (_, _) =>
        {
            var text = _id.Text.Trim();
            long id = 0;
            var m = Regex.Match(text, @"games/(\d+)");
            bool parsed = m.Success ? long.TryParse(m.Groups[1].Value, out id) : long.TryParse(text, out id);
            if (!parsed || id <= 0)
            {
                MessageBox.Show("Enter a valid Place ID or a roblox.com/games/... link.");
                return;
            }
            PlaceId = id;
            PlaceName = string.IsNullOrWhiteSpace(_name.Text) ? $"Map {id}" : _name.Text.Trim();
            DialogResult = true;
        };

        var panel = new StackPanel { Margin = new Thickness(14) };
        panel.Children.Add(new TextBlock { Text = "Map name" });
        panel.Children.Add(_name);
        panel.Children.Add(new TextBlock { Text = "Place ID or game link", Margin = new Thickness(0, 8, 0, 0) });
        panel.Children.Add(_id);
        panel.Children.Add(ok);
        Content = panel;
    }
}
