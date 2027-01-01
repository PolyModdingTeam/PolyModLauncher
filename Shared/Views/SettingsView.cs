using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Material.Icons;
using PolyModLauncher.Core;
using PolyModLauncher.Game;
using PolyModLauncher.Platforms;
using PolyModLauncher.PolyMod;
using PolyModLauncher.UI;
using PolyModLauncher.Views.Components;

namespace PolyModLauncher.Views;

public sealed class SettingsView : ViewBase
{
    private const string WebsiteUrl = "https://polymod.dev";
    private const string SourceUrl = "";
    private const string DiscordUrl = "";
    private const string DonateUrl = "";

    private readonly TextBlock _executablePathLabel = new()
    {
        Foreground = AppTheme.MutedBrush,
        FontSize = 13,
        TextWrapping = TextWrapping.Wrap,
    };
    private readonly Control _logsSection;

    public SettingsView(Navigator navigator) : base(navigator)
    {
        _executablePathLabel.Text = DescribeExecutablePath();
        _logsSection = BuildLogsSection();
    }

    private static string DescribeExecutablePath()
    {
        return string.IsNullOrWhiteSpace(Settings.ExecutablePath)
            ? Localization.Get("settings.noExecutable")
            : Settings.ExecutablePath;
    }

    public override Control Build()
    {
        StackPanel header = new()
        {
            Spacing = 4,
            Children =
            {
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 10,
                    Children =
                    {
                        UiElements.CreateIcon(MaterialIconKind.Cog, 28, AppTheme.PrimaryBrush),
                        new TextBlock { Text = Localization.Get("settings"), Classes = { "page-title" } },
                    },
                },
                new TextBlock { Text = Localization.Get("settings.settingsSubtitle"), Classes = { "page-subtitle" } },
            },
        };

        StackPanel page = new()
        {
            Spacing = 14,
            MaxWidth = 900,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = UiElements.PageMargin,
            Children =
            {
                header,
                BuildAppearanceSection(),
                BuildLauncherSection(),
                _logsSection,
                BuildAboutSection(),
            },
        };

        return new ScrollViewer { Content = page };
    }

    private static Control BuildAppearanceSection()
    {
        Control darkTheme = CreateRow(
            Localization.Get("settings.darkTheme"),
            Localization.Get("settings.darkThemeDescription"),
            UiElements.CreateToggle(AppTheme.IsDark, value =>
            {
                Settings.UseDarkTheme = value;
                AppTheme.SetDark(value);
            }));

        return CreateSection(MaterialIconKind.Palette, Localization.Get("settings.appearance"), darkTheme);
    }

    private Control BuildLauncherSection()
    {
        Control gameFolder = CreateRow(
            Localization.Get("settings.gameExecutable"),
            _executablePathLabel,
            UiElements.CreateButton(Localization.Get("settings.change"), () => _ = PickGameAsync()));

        Control prerelease = CreateRow(
            Localization.Get("settings.showPrerelease"),
            Localization.Get("settings.showPrereleaseDescription"),
            UiElements.CreateToggle(Settings.ShowPrereleaseVersions, value => Settings.ShowPrereleaseVersions = value));

        Control storeLaunch = CreateRow(
            Localization.Get("settings.useStoreLaunch"),
            Localization.Get("settings.useStoreLaunchDescription"),
            UiElements.CreateToggle(Settings.UseStoreLaunch, value => Settings.UseStoreLaunch = value));

        Control disablePolyMod = CreateRow(
            Localization.Get("settings.disablePolyMod"),
            Localization.Get("settings.disablePolyModDescription"),
            UiElements.CreateToggle(Settings.IsPolyModDisabled, value =>
            {
                Settings.IsPolyModDisabled = value;
                GameLauncher.DisableLoader();
            }));

        Control developerMode = CreateRow(
            Localization.Get("settings.developerMode"),
            Localization.Get("settings.developerModeDescription"),
            UiElements.CreateToggle(Settings.DeveloperMode, value =>
            {
                Settings.DeveloperMode = value;
                _logsSection.IsVisible = value;
                if (Platform.Current.IsPolyModInstalled(Settings.ExecutablePath))
                    _ = PolyModConfig.SetDebugAsync(Settings.ExecutablePath, value);
            }));

        List<Control> rows = new();
        if (Platform.Current.CanPickGame)
            rows.Add(gameFolder);

        IReadOnlyList<InstalledGame> games = Platform.Current.FindGames();
        if (games.Count > 1)
            rows.Add(CreateRow(Localization.Get("settings.game"), Localization.Get("settings.gameDescription"), CreateGamePicker(games)));

        rows.Add(prerelease);
        if (Platform.Current.HasStoreLaunch)
            rows.Add(storeLaunch);
        rows.Add(disablePolyMod);
        rows.Add(developerMode);

        return CreateSection(MaterialIconKind.Rocket, Localization.Get("settings.launcher"), rows.ToArray());
    }

    private static ComboBox CreateGamePicker(IReadOnlyList<InstalledGame> games)
    {
        ComboBox picker = new()
        {
            ItemsSource = games,
            SelectedItem = games.FirstOrDefault(game => game.ExecutablePath == Settings.ExecutablePath),
        };
        picker.SelectionChanged += (_, _) =>
        {
            if (picker.SelectedItem is InstalledGame game)
                Settings.ExecutablePath = game.ExecutablePath;
        };
        return picker;
    }

    private Control BuildLogsSection()
    {
        Control openLogs = CreateRow(
            Localization.Get("settings.gameLogs"),
            Localization.Get("settings.gameLogsDescription"),
            UiElements.CreateButton(Localization.Get("settings.openLogs"), () => Nav.NavigateTo(new LogsView(Nav))));

        Border section = CreateSection(MaterialIconKind.TextBoxOutline, Localization.Get("logs.title"), openLogs);
        section.IsVisible = Settings.DeveloperMode;
        return section;
    }

    private static Control BuildAboutSection()
    {
        TextBlock name = new() { Text = Localization.Get("settings.launcherName"), FontWeight = FontWeight.SemiBold };
        TextBlock version = new()
        {
            Text = Localization.Get("settings.version", App.LauncherVersion),
            Foreground = AppTheme.MutedBrush,
            FontSize = 13,
        };
        TextBlock stage = new()
        {
            Text = Localization.Get("settings.beta"),
            Foreground = AppTheme.MutedBrush,
            VerticalAlignment = VerticalAlignment.Center,
        };

        Grid identity = new() { ColumnDefinitions = new ColumnDefinitions("*, Auto") };
        StackPanel identityText = new() { Children = { name, version } };
        Grid.SetColumn(identityText, 0);
        Grid.SetColumn(stage, 1);
        identity.Children.Add(identityText);
        // identity.Children.Add(stage);

        StackPanel links = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Margin = new Avalonia.Thickness(0, 6, 0, 0),
        };
        AddLink(links, Localization.Get("settings.website"), MaterialIconKind.Web, WebsiteUrl);
        AddLink(links, Localization.Get("settings.source"), MaterialIconKind.CodeTags, SourceUrl);
        AddLink(links, Localization.Get("settings.discord"), MaterialIconKind.Forum, DiscordUrl);
        AddLink(links, Localization.Get("settings.donate"), MaterialIconKind.HandCoin, DonateUrl);

        Control team = TeamSection.Create();

        TextBlock updateStatus = new()
        {
            Text = Localization.Get("settings.updateIdle"),
            Foreground = AppTheme.MutedBrush,
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
        };
        Button updateButton = UiElements.CreateButton(Localization.Get("settings.checkUpdates"), () => { });
        updateButton.Click += async (_, _) =>
        {
            updateButton.IsEnabled = false;
            updateStatus.Text = Localization.Get("settings.updateChecking");

            try
            {
                string? newVersion = await Platform.Current.FindLauncherUpdateAsync();
                if (newVersion is null)
                {
                    updateStatus.Text = Localization.Get("settings.updateNone");
                    return;
                }

                updateStatus.Text = Localization.Get(
                    Platform.Current.CanUpdateItself ? "settings.updateInstalling" : "settings.updateDownloading", newVersion);
                await Platform.Current.InstallLauncherUpdateAsync();
            }
            catch (Exception exception)
            {
                Console.WriteLine($"[SettingsView] Launcher update failed: {exception.Message}");
                updateStatus.Text = Localization.Get("settings.updateFailed");
            }
            finally
            {
                updateButton.IsEnabled = true;
            }
        };

        Control updateRow = CreateRow(Localization.Get("settings.updates"), updateStatus, updateButton);

        return CreateSection(MaterialIconKind.InformationOutline, Localization.Get("settings.about"), identity, updateRow, links, team);
    }

    private static void AddLink(StackPanel panel, string text, MaterialIconKind icon, string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return;

        Button button = new()
        {
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Children =
                {
                    UiElements.CreateIcon(icon, 15, AppTheme.BaseContentBrush),
                    new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center, Foreground = AppTheme.BaseContentBrush },
                },
            },
            Classes = { "outline" },
        };
        button.Click += (_, _) => WebLinks.Open(url);
        panel.Children.Add(button);
    }

    private static Border CreateSection(MaterialIconKind icon, string title, params Control[] rows)
    {
        StackPanel heading = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Margin = new Avalonia.Thickness(0, 0, 0, 6),
            Children =
            {
                UiElements.CreateIcon(icon, 20, AppTheme.PrimaryBrush),
                new TextBlock { Text = title, FontSize = 17, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center },
            },
        };

        List<Control> children = new() { heading };
        children.AddRange(rows);

        Border card = UiElements.CreateCard(children);
        card.Padding = new Avalonia.Thickness(22);
        return card;
    }

    private static Control CreateRow(string title, string description, Control control)
    {
        TextBlock descriptionLabel = new()
        {
            Text = description,
            Foreground = AppTheme.MutedBrush,
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
        };

        return CreateRow(title, descriptionLabel, control);
    }

    private static Control CreateRow(string title, TextBlock description, Control control)
    {
        StackPanel text = new()
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new TextBlock { Text = title, FontSize = 15 },
                description,
            },
        };

        control.VerticalAlignment = VerticalAlignment.Center;
        control.HorizontalAlignment = HorizontalAlignment.Right;

        Grid row = new()
        {
            ColumnDefinitions = new ColumnDefinitions("*, Auto"),
            Margin = new Avalonia.Thickness(0, 8),
        };
        Grid.SetColumn(text, 0);
        Grid.SetColumn(control, 1);
        row.Children.Add(text);
        row.Children.Add(control);

        return row;
    }

    private async Task PickGameAsync()
    {
        if (await GameFilePicker.PickAsync(Localization.Get("chooseExecutable")))
            _executablePathLabel.Text = DescribeExecutablePath();
    }
}
