using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Material.Icons;
using PolyModLauncher.Core;

namespace PolyModLauncher.Views;

public sealed class SettingsView : ViewBase
{
    private const int TeamSpriteSize = 96;
    private const int TeamMemberWidth = 180;
    private const int TeamColumns = 3;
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
                        ViewsHelper.CreateIcon(MaterialIconKind.Cog, 28, AppTheme.PrimaryBrush),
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
            Margin = ViewsHelper.PageMargin,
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
            ViewsHelper.CreateToggle(AppTheme.IsDark, value =>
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
            ViewsHelper.CreateButton(Localization.Get("settings.change"), () => _ = PickExecutableAsync()));

        Control prerelease = CreateRow(
            Localization.Get("settings.showPrerelease"),
            Localization.Get("settings.showPrereleaseDescription"),
            ViewsHelper.CreateToggle(Settings.ShowPrereleaseVersions, value => Settings.ShowPrereleaseVersions = value));

        Control storeLaunch = CreateRow(
            Localization.Get("settings.useStoreLaunch"),
            Localization.Get("settings.useStoreLaunchDescription"),
            ViewsHelper.CreateToggle(Settings.UseStoreLaunch, value => Settings.UseStoreLaunch = value));

        Control disablePolyMod = CreateRow(
            Localization.Get("settings.disablePolyMod"),
            Localization.Get("settings.disablePolyModDescription"),
            ViewsHelper.CreateToggle(Settings.IsPolyModDisabled, value =>
            {
                Settings.IsPolyModDisabled = value;
                LaunchGate.Disarm();
            }));

        Control developerMode = CreateRow(
            Localization.Get("settings.developerMode"),
            Localization.Get("settings.developerModeDescription"),
            ViewsHelper.CreateToggle(Settings.DeveloperMode, value =>
            {
                Settings.DeveloperMode = value;
                _logsSection.IsVisible = value;
                if (Platforms.Current.IsInstalled(Settings.ExecutablePath))
                    _ = PolyModConfig.SetDebugAsync(Settings.ExecutablePath, value);
            }));

        List<Control> rows = new();
        if (Platforms.Current.CanPickGame)
            rows.Add(gameFolder);

        IReadOnlyList<InstalledGame> games = Platforms.Current.FindGames();
        if (games.Count > 1)
            rows.Add(CreateRow(Localization.Get("settings.game"), Localization.Get("settings.gameDescription"), CreateGamePicker(games)));

        rows.Add(prerelease);
        if (Platforms.Current.HasStoreLaunch)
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
            ViewsHelper.CreateButton(Localization.Get("settings.openLogs"), () => Nav.NavigateTo(new LogsView(Nav))));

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

        Control team = BuildTeam();

        TextBlock updateStatus = new()
        {
            Text = Localization.Get("settings.updateIdle"),
            Foreground = AppTheme.MutedBrush,
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
        };
        Button updateButton = ViewsHelper.CreateButton(Localization.Get("settings.checkUpdates"), () => { });
        updateButton.Click += async (_, _) =>
        {
            updateButton.IsEnabled = false;
            updateStatus.Text = Localization.Get("settings.updateChecking");

            try
            {
                string? newVersion = await Platforms.Current.FindNewVersionAsync();
                if (newVersion is null)
                {
                    updateStatus.Text = Localization.Get("settings.updateNone");
                    return;
                }

                updateStatus.Text = Localization.Get(
                    Platforms.Current.CanUpdateItself ? "settings.updateInstalling" : "settings.updateDownloading", newVersion);
                await Platforms.Current.ApplyUpdateAndRestartAsync();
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

    private static Control BuildTeam()
    {
        StackPanel team = new()
        {
            Spacing = 14,
            MaxWidth = TeamMemberWidth * TeamColumns,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 14, 0, 0),
            Children =
            {
                CreateTeamHeading(Localization.Get("settings.team")),
                BuildTeamRow(
                    CreateTeamMember("head_exploit.png", "___exploit___", Localization.Get("settings.teamFounder")),
                    CreateTeamMember("head_johnklipi.png", "johnklipi", Localization.Get("settings.teamDeveloper")),
                    CreateTeamMember("head_paranoia.png", "Paranoia", Localization.Get("settings.teamMultiplayer"))),
                CreateTeamHeading(Localization.Get("settings.teamModders")),
                BuildTeamRow(
                    CreateTeamMember("head_fapingvin.png", "Fapingvin", null),
                    CreateTeamMember("head_bananique.png", "Bananique", null),
                    CreateTeamMember("head_sol.png", "Sol", null)),
                CreateTeamHeading(Localization.Get("settings.teamHelpers")),
                BuildTeamRow(
                    CreateTeamMember("head_highflyer.png", "highflyer", null),
                    CreateTeamMember("head_incompletetree.png", "incompletetree", null),
                    CreateTeamMember("head_mrb.png", "MRB", null)),
            },
        };

        return team;
    }

    private static Control CreateTeamHeading(string text)
    {
        return new TextBlock
        {
            Text = text,
            FontWeight = FontWeight.SemiBold,
            Foreground = AppTheme.BaseContentBrush,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
        };
    }

    private static Control BuildTeamRow(params Control[] members)
    {
        WrapPanel row = new()
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        foreach (Control member in members)
            row.Children.Add(member);

        return row;
    }

    private static Control CreateTeamMember(string asset, string name, string? role)
    {
        Image sprite = new()
        {
            Height = TeamSpriteSize,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        Assets.ShowBitmap(sprite, asset, TeamSpriteSize * 2);
        RenderOptions.SetBitmapInterpolationMode(sprite, BitmapInterpolationMode.HighQuality);

        StackPanel member = new()
        {
            Width = TeamMemberWidth,
            Spacing = 6,
            Margin = new Thickness(0, 0, 0, 24),
            Children =
            {
                new Border
                {
                    Height = TeamSpriteSize,
                    Child = sprite,
                },
                new TextBlock
                {
                    Text = name,
                    FontWeight = FontWeight.SemiBold,
                    FontSize = 14,
                    TextAlignment = TextAlignment.Center,
                    Foreground = AppTheme.BaseContentBrush,
                },
            },
        };

        if (!string.IsNullOrWhiteSpace(role))
            member.Children.Add(new TextBlock
            {
                Text = role,
                Foreground = AppTheme.MutedBrush,
                FontSize = 12,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
            });

        return member;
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
                    ViewsHelper.CreateIcon(icon, 15, AppTheme.BaseContentBrush),
                    new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center, Foreground = AppTheme.BaseContentBrush },
                },
            },
            Classes = { "outline" },
        };
        button.Click += (_, _) => OpenUrl(url);
        panel.Children.Add(button);
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Platforms.Current.OpenUrl(url);
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[SettingsView] Couldn't open '{url}': {exception.Message}");
        }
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
                ViewsHelper.CreateIcon(icon, 20, AppTheme.PrimaryBrush),
                new TextBlock { Text = title, FontSize = 17, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center },
            },
        };

        List<Control> children = new() { heading };
        children.AddRange(rows);

        Border card = ViewsHelper.CreateCard(children);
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

    private async Task PickExecutableAsync()
    {
        Window? window = (Avalonia.Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        if (window is null) return;

        IReadOnlyList<IStorageFile> files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Localization.Get("chooseExecutable"),
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType(Platforms.Current.ExecutableFilterName)
                {
                    Patterns = Platforms.Current.ExecutableExtensions
                        .Select(extension => string.IsNullOrEmpty(extension) ? "*" : $"*.{extension}")
                        .ToArray(),
                }
            }
        });

        IStorageFile? file = files.Count > 0 ? files[0] : null;
        if (file is null) return;

        Settings.ExecutablePath = file.Path.LocalPath;
        LaunchGate.Disarm();
        _executablePathLabel.Text = DescribeExecutablePath();
    }
}
