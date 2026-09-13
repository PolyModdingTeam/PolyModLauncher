using Avalonia.Controls;
using Avalonia.Layout;
using PolyModLauncher.Core;

namespace PolyModLauncher.Views;

public sealed class HomeView : ViewBase
{
    public HomeView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        var title = new TextBlock
        {
            Text = "PolyModLauncher",
            FontSize = 28,
            FontWeight = Avalonia.Media.FontWeight.Bold,
        };

        var subtitle = new TextBlock
        {
            Text = "Code-first Avalonia, no MVVM, no XAML.",
            Margin = new Avalonia.Thickness(0, 4, 0, 24),
            Foreground = Avalonia.Media.Brushes.Gray,
        };

        var openModsButton = new Button
        {
            Content = "Browse mods",
            Padding = new Avalonia.Thickness(16, 8),
        };
        openModsButton.Click += (_, _) => Nav.NavigateTo(new ModListView(Nav));

        var logoutButton = new Button
        {
            Content = $"Log out ({App.Session.Username})",
            Padding = new Avalonia.Thickness(16, 8),
        };
        logoutButton.Click += (_, _) =>
        {
            App.Session.Clear(App.Backend);
            Nav.Reset(new LoginView(Nav));
        };

        var panel = new StackPanel
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 4,
        };
        panel.Children.Add(title);
        panel.Children.Add(subtitle);
        panel.Children.Add(openModsButton);
        panel.Children.Add(logoutButton);

        return new Panel { Children = { panel } };
    }
}
