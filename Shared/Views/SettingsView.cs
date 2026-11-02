using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Material.Icons;
using PolyModLauncher.Core;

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

    public SettingsView(Navigator navigator) : base(navigator)
    {
        _executablePathLabel.Text = DescribeExecutablePath();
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
            Margin = new Avalonia.Thickness(28, 32),
            Children =
            {
                header,
                BuildAppearanceSection(),
                BuildLauncherSection(),
                BuildAccountSection(),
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

        return CreateSection(MaterialIconKind.Rocket, Localization.Get("settings.launcher"),
            gameFolder, prerelease, storeLaunch, disablePolyMod);
    }

    private Control BuildAccountSection()
    {
        Button openAccount = ViewsHelper.CreateButton(Localization.Get("account"), () => _ = OpenAccountAsync());

        Control row = CreateRow(
            Localization.Get("settings.account"),
            Localization.Get("settings.accountDescription"),
            openAccount);

        return CreateSection(MaterialIconKind.AccountCircleOutline, Localization.Get("account"), row);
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
        identity.Children.Add(stage);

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

        return CreateSection(MaterialIconKind.InformationOutline, Localization.Get("settings.about"), identity, links);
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
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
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

    private async Task OpenAccountAsync()
    {
        await App.EnsureSessionRestoredAsync();
        Nav.NavigateTo(App.Session.IsLoggedIn
            ? new AccountView(Nav)
            : new LoginView(Nav, returnToAccount: true));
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
