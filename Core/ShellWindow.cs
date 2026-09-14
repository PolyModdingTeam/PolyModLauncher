using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using PolyModLauncher.Views;

namespace PolyModLauncher.Core;

public sealed class ShellWindow : Window
{
    public ShellWindow(Navigator navigator)
    {
        Title = "PolyModLauncher";
        Width = 960;
        Height = 640;
        MinWidth = 640;
        MinHeight = 400;

        var backButton = new Button
        {
            Content = "\u2190 Back",
            Margin = new Avalonia.Thickness(4),
        };
        backButton.Click += (_, _) =>
        {
            if (navigator.CanGoBack)
                navigator.GoBack();
        };

        var homeButton = new Button
        {
            Content = "Home",
            Margin = new Avalonia.Thickness(4),
        };
        homeButton.Click += (_, _) => navigator.NavigateTo(new HomeView(navigator));
        var modsButton = new Button
        {
            Content = "Mods",
            Margin = new Avalonia.Thickness(4),
        };
        modsButton.Click += (_, _) => navigator.NavigateTo(new ModListView(navigator));
        var accountButton = new Button
        {
            Content = "Account",
            Margin = new Avalonia.Thickness(4),
        };
        accountButton.Click += (_, _) => navigator.NavigateTo(new AccountView(navigator));

        var navBar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Left,
            Spacing = 4,
            Margin = new Avalonia.Thickness(4),
        };
        // navBar.Children.Add(backButton);
        navBar.Children.Add(homeButton);
        navBar.Children.Add(modsButton);
        navBar.Children.Add(accountButton);

        var navBarHost = new Border
        {
            BorderBrush = Brushes.Gray,
            BorderThickness = new Avalonia.Thickness(0, 0, 0, 1),
            Child = navBar,
        };

        var contentHost = new ContentControl
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
        };

        navigator.AttachHost(contentHost);
        navigator.Navigated += view => navBarHost.IsVisible = view is not IChromeless;

        var root = new DockPanel();
        DockPanel.SetDock(navBarHost, Dock.Top);
        root.Children.Add(navBarHost);
        root.Children.Add(contentHost);

        Content = root;
    }
}