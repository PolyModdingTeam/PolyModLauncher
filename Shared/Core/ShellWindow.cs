using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using PolyModLauncher.Views;

namespace PolyModLauncher.Core;

public sealed class ShellWindow : Window
{
    public ShellWindow(Navigator navigator)
    {
        Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://PolyModLauncher/Assets/icon.ico"))); // maybe move to assets.cs
        Title = Localization.Get("app.title");
        Width = 960;
        Height = 640;
        MinWidth = 640;
        MinHeight = 400;

        Button backButton = new()
        {
            Content = Localization.Get("navigation.back"),
            Classes = { "outline" },
            Margin = new Avalonia.Thickness(4),
        };
        backButton.Click += (_, _) =>
        {
            if (navigator.CanGoBack)
                navigator.GoBack();
        };

        // top navbar buttons
        Button homeButton = new()
        {
            Content = Localization.Get("navigation.home"),
            Classes = { "outline" },
        };
        homeButton.Click += (_, _) => navigator.NavigateTo(new HomeView(navigator));
        Button modsButton = new()
        {
            Content = Localization.Get("navigation.mods"),
            Classes = { "outline" },
        };
        modsButton.Click += (_, _) => navigator.NavigateTo(new ModListView(navigator));
        Button settingsButton = new()
        {
            Content = Localization.Get("navigation.settings"),
            Classes = { "outline" },
        };
        settingsButton.Click += (_, _) => navigator.NavigateTo(new SettingsView(navigator));
        Button accountButton = new()
        {
            Content = Localization.Get("navigation.account"),
            Classes = { "outline" },
        };
        accountButton.Click += async (_, _) =>
        {
            await App.EnsureSessionRestoredAsync();
            navigator.NavigateTo(App.Session.IsLoggedIn
                ? new AccountView(navigator)
                : new LoginView(navigator, returnToAccount: true));
        };
        Button multiplayerButton = new()
        {
            Content = Localization.Get("navigation.multiplayer"),
            Classes = { "outline" },
        };
        multiplayerButton.Click += (_, _) => navigator.NavigateTo(new MultiplayerView(navigator));
        multiplayerButton.IsEnabled = false;
        // top navbar finish

        StackPanel rightNavBar = new()
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 4,
            Margin = new Avalonia.Thickness(12, 8),
        };
        rightNavBar.Children.Add(homeButton);
        rightNavBar.Children.Add(modsButton);
        rightNavBar.Children.Add(settingsButton);
        rightNavBar.Children.Add(accountButton);
        // rightNavBar.Children.Add(multiplayerButton);

        Grid topNavBar = new()
        {
            ColumnDefinitions = new ColumnDefinitions("*, *"),
        };
        Grid.SetColumn(backButton, 0);
        Grid.SetColumn(rightNavBar, 1);
        topNavBar.Children.Add(backButton);
        topNavBar.Children.Add(rightNavBar);

        Border topNavBarHost = new()
        {
            Background = AppTheme.Base200Brush,
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Avalonia.Thickness(0, 0, 0, 1),
            Child = topNavBar,
        };

        StackPanel bottomNavBar = new()
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 4,
            Margin = new Avalonia.Thickness(12, 8),
        };

        Border bottomNavBarHost = new()
        {
            Background = AppTheme.Base200Brush,
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Avalonia.Thickness(0, 1, 0, 0),
            Child = bottomNavBar,
        };


        Button chooseButton = new() { Content = Localization.Get("navigation.chooseExecutable"), Classes = { "outline" } };
        Button playButton = new() { Content = Localization.Get("navigation.play"), Classes = { "primary" } };
        Button uninstallButton = new() { Content = Localization.Get("navigation.uninstall"), Classes = { "outline" }, IsVisible = false };
        ProgressBar installProgress = new()
        {
            IsIndeterminate = true,
            IsVisible = false,
            Width = 160,
            VerticalAlignment = VerticalAlignment.Center,
        };

        void RefreshPlayButton()
        {
            bool installed = Platforms.Current.IsInstalled(Settings.ExecutablePath);
            playButton.Content = installed ? Localization.Get("navigation.play") : Localization.Get("navigation.install");
            playButton.IsEnabled = !string.IsNullOrWhiteSpace(Settings.ExecutablePath);
            uninstallButton.IsVisible = installed;
            uninstallButton.IsEnabled = installed;
            chooseButton.Content = installed ? Settings.ExecutablePath : Localization.Get("navigation.chooseExecutable");
        }

        chooseButton.Click += async (_, _) =>
        {
            TopLevel? topLevel = TopLevel.GetTopLevel(this);
            if (topLevel is null) return;

            IReadOnlyList<IStorageFile> files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = Localization.Get("navigation.chooseExecutable"),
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

            IStorageFile? file = files.FirstOrDefault();
            if (file is null) return;

            Settings.ExecutablePath = file.Path.LocalPath;
            RefreshPlayButton();
        };

        playButton.Click += async (_, _) =>
        {
            try
            {
                string? path = Settings.ExecutablePath;
                if (string.IsNullOrWhiteSpace(path)) return;

                bool installed = Platforms.Current.IsInstalled(path);
                if (installed)
                {
                    await Platforms.Current.PlayAsync(path);
                    return;
                }

                chooseButton.IsEnabled = false;
                playButton.IsEnabled = false;
                installProgress.IsVisible = true;
                try
                {
                    await Platforms.Current.InstallAsync(path);
                }
                finally
                {
                    installProgress.IsVisible = false;
                    RefreshPlayButton();
                    chooseButton.IsEnabled = true;
                }
            }
            catch (System.Exception ex)
            {
                Console.WriteLine($"[Installing] Couldnt install or play {ex.Message}");
            }
        };

        uninstallButton.Click += async (_, _) =>
        {
            try
            {
                string? path = Settings.ExecutablePath;
                if (string.IsNullOrWhiteSpace(path)) return;

                chooseButton.IsEnabled = false;
                playButton.IsEnabled = false;
                uninstallButton.IsEnabled = false;
                installProgress.IsVisible = true;
                try
                {
                    await Platforms.Current.UninstallAsync(path);
                }
                finally
                {
                    installProgress.IsVisible = false;
                    RefreshPlayButton();
                    chooseButton.IsEnabled = true;
                }
            }
            catch (System.Exception ex)
            {
                Console.WriteLine($"[Uninstalling] Couldnt uninstall {ex.Message}");
            }
        };

        RefreshPlayButton();

        bottomNavBar.Children.Add(chooseButton);
        bottomNavBar.Children.Add(installProgress);
        bottomNavBar.Children.Add(uninstallButton);
        bottomNavBar.Children.Add(playButton);


        ContentControl contentHost = new()
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
        };

        navigator.AttachHost(contentHost);
        navigator.Navigated += view => {
            backButton.IsEnabled = navigator.CanGoBack;
            topNavBarHost.IsVisible = view is not IChromeless;
            bottomNavBarHost.IsVisible = view is not IChromeless;
        };

        DockPanel root = new();
        DockPanel.SetDock(topNavBarHost, Dock.Top);
        DockPanel.SetDock(bottomNavBarHost, Dock.Bottom);
        root.Children.Add(topNavBarHost);
        root.Children.Add(bottomNavBarHost);
        root.Children.Add(contentHost);
        Content = root;
    }
}