using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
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
            Content = "Back",
            Margin = new Avalonia.Thickness(4),
        };
        backButton.Click += (_, _) =>
        {
            if (navigator.CanGoBack)
                navigator.GoBack();
        };

        Button homeButton = new Button
        {
            Content = "Home",
            Margin = new Avalonia.Thickness(4),
        };
        homeButton.Click += (_, _) => navigator.NavigateTo(new HomeView(navigator));
        Button modsButton = new Button
        {
            Content = "Mods",
            Margin = new Avalonia.Thickness(4),
        };
        modsButton.Click += (_, _) => navigator.NavigateTo(new ModListView(navigator));
        Button accountButton = new Button
        {
            Content = "Account",
            Margin = new Avalonia.Thickness(4),
        };
        accountButton.Click += (_, _) => navigator.NavigateTo(new AccountView(navigator));
        Button settingsButton = new Button
        {
            Content = "Settings",
            Margin = new Avalonia.Thickness(4),
        };
        settingsButton.Click += (_, _) => navigator.NavigateTo(new SettingsView(navigator));

        var topNavBar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Left,
            Spacing = 4,
            Margin = new Avalonia.Thickness(4),
        };
        topNavBar.Children.Add(homeButton);
        topNavBar.Children.Add(modsButton);
        topNavBar.Children.Add(accountButton);
        topNavBar.Children.Add(settingsButton);

        var topNavBarHost = new Border
        {
            BorderBrush = Brushes.Gray,
            BorderThickness = new Avalonia.Thickness(0, 0, 0, 1),
            Child = topNavBar,
        };

        var bottomNavBar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Left,
            Spacing = 4,
            Margin = new Avalonia.Thickness(4),
        };

        var bottomNavBarHost = new Border
        {
            BorderBrush = Brushes.Gray,
            BorderThickness = new Avalonia.Thickness(0, 0, 0, 1),
            Child = bottomNavBar,
        };


        var chooseButton = new Button { Content = "Choose...", Margin = new Avalonia.Thickness(4) };
        var playButton = new Button { Content = "Play", Margin = new Avalonia.Thickness(4) };

        void RefreshPlayButton()
        {
            var installed = Platforms.Current.IsInstalled(Settings.ExecutablePath);
            playButton.Content = installed ? "Play" : "Install";
            playButton.IsEnabled = !string.IsNullOrWhiteSpace(Settings.ExecutablePath);
        }

        chooseButton.Click += async (_, _) =>
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel is null) return;

            var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Choose game executable",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType(Platforms.Current.ExecutableFilterName)
                    {
                        Patterns = Platforms.Current.ExecutableExtensions
                            .Select(ext => string.IsNullOrEmpty(ext) ? "*" : $"*.{ext}")
                            .ToArray(),
                    }
                }
            });

            var file = files.FirstOrDefault();
            if (file is null) return;

            Settings.ExecutablePath = file.TryGetLocalPath();
            RefreshPlayButton();
        };

        playButton.Click += async (_, _) =>
        {
            try
            {
                var path = Settings.ExecutablePath;
                if (string.IsNullOrWhiteSpace(path)) return;

                if (Platforms.Current.IsInstalled(path))
                    await Platforms.Current.PlayAsync(path);
                else
                    await Platforms.Current.InstallAsync(path);
            }
            catch (System.Exception ex)
            {
                Console.WriteLine($"[Installing] Couldnt install or play {ex.Message}");
            }
        };

        RefreshPlayButton();

        bottomNavBar.Children.Add(chooseButton);
        bottomNavBar.Children.Add(playButton);


        var contentHost = new ContentControl
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
        };

        navigator.AttachHost(contentHost);
        navigator.Navigated += view => {
            topNavBarHost.IsVisible = view is not IChromeless;
            bottomNavBarHost.IsVisible = view is not IChromeless;
        };

        var root = new DockPanel();
        DockPanel.SetDock(topNavBarHost, Dock.Top);
        DockPanel.SetDock(bottomNavBarHost, Dock.Bottom);
        root.Children.Add(topNavBarHost);
        root.Children.Add(bottomNavBarHost);
        root.Children.Add(contentHost);
        // Background = new ImageBrush(Assets.LoadBitmap("background.jpg"))
        // {
        //     Stretch = Stretch.UniformToFill,
        // };
        Content = root;
    }
}