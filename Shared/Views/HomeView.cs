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
            Text = Localization.Get("app.version", App.LauncherVersion),
            Foreground = AppTheme.PrimaryBrush,
            FontSize = 44,
            FontWeight = FontWeight.Bold,
        };

        Button browseButton = ViewsHelper.CreateButton(Localization.Get("navigation.home.browseCatalogue"), () => Nav.NavigateTo(new ModListView(Nav)), "primary");
        Button settingsButton = ViewsHelper.CreateButton(Localization.Get("navigation.home.configure"), () => Nav.NavigateTo(new SettingsView(Nav)));

        ComboBox versionChoice = new()
        {
            PlaceholderText = Localization.Get("navigation.home.versionLoading"),
            Width = 220,
            IsEnabled = false,
        };
        TextBlock versionStatus = new() { Foreground = AppTheme.MutedBrush };
        if (Platforms.Current is IVersionProvider versionProvider && !string.IsNullOrWhiteSpace(Settings.ExecutablePath))
            _ = LoadVersionsAsync(versionProvider, versionChoice, versionStatus);

        StackPanel actions = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Children = { browseButton, settingsButton, versionChoice, versionStatus },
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

    private static async Task LoadVersionsAsync(IVersionProvider platform, ComboBox versionChoice, TextBlock versionStatus)
    {
        try
        {
            IReadOnlyList<PolyModVersion> versions = await platform.GetCompatibleVersionsAsync(Settings.ExecutablePath!);
            versionChoice.ItemsSource = versions;
            PolyModVersion selectedVersion = versions.FirstOrDefault(version =>
                string.Equals(version.Version, Settings.SelectedPolyModVersion, StringComparison.OrdinalIgnoreCase))
                ?? versions.FirstOrDefault()!;
            versionChoice.SelectedItem = selectedVersion;
            if (selectedVersion is not null)
                Settings.SelectedPolyModVersion = selectedVersion.Version;
            versionChoice.IsEnabled = versions.Count > 0;
            versionChoice.SelectionChanged += (_, _) =>
            {
                if (versionChoice.SelectedItem is PolyModVersion selected)
                    Settings.SelectedPolyModVersion = selected.Version;
            };
            versionStatus.Text = versions.Count == 0
                ? Localization.Get("navigation.home.noCompatibleVersion")
                : Localization.Get("navigation.home.versionForGame", versions[0].PolytopiaVersion);
        }
        catch (Exception exception)
        {
            versionStatus.Text = Localization.Get("navigation.home.versionLoadFailed", exception.Message);
        }
    }
}
