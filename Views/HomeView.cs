using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using PolyModLauncher.Core;

namespace PolyModLauncher.Views;

public sealed class HomeView : ViewBase
{
    public HomeView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        TextBlock title = new()
        {
            Text = Localization.Get("app.title"),
            Foreground = AppTheme.BaseContentBrush,
            FontSize = 44,
            FontWeight = FontWeight.Bold,
        };

        TextBlock accentTitle = new()
        {
            Text = Localization.Get("app.version", App.Version),
            Foreground = AppTheme.PrimaryBrush,
            FontSize = 44,
            FontWeight = FontWeight.Bold,
        };

        Button browseButton = ViewsHelper.CreateButton(Localization.Get("launcher.browseCatalogue"), () => Nav.NavigateTo(new ModListView(Nav)), "primary");
        Button settingsButton = ViewsHelper.CreateButton(Localization.Get("launcher.configure"), () => Nav.NavigateTo(new SettingsView(Nav)));

        StackPanel actions = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Children = { browseButton, settingsButton },
        };

        StackPanel copy = new()
        {
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 0,
            Children = { title, accentTitle, actions },
        };

        Grid hero = new()
        {
            ColumnDefinitions = new ColumnDefinitions("*, 48, 280"),
            VerticalAlignment = VerticalAlignment.Center,
            MaxWidth = 980,
            Margin = new Avalonia.Thickness(28),
        };
        Grid.SetColumn(copy, 0);
        hero.Children.Add(copy);

        return new Border { Child = hero };
    }
}
