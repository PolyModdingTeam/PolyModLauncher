using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using PolyModLauncher.Core;
using PolyModLauncher.Platforms;
using PolyModLauncher.UI;

namespace PolyModLauncher.Updates;

public sealed class LauncherUpdateWindow : Window
{
    public LauncherUpdateWindow(string newVersion)
    {
        Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://PolyModLauncher/Assets/icon.ico")));
        Title = Localization.Get("launcherUpdate.title");
        Width = 420;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = AppTheme.Base100Brush;

        TextBlock message = new()
        {
            Text = Localization.Get("launcherUpdate.message", newVersion, App.LauncherVersion),
            Foreground = AppTheme.BaseContentBrush,
            TextWrapping = TextWrapping.Wrap,
        };

        Button laterButton = UiElements.CreateButton(Localization.Get("launcherUpdate.later"), Close);
        Button updateButton = UiElements.CreateButton(Localization.Get("launcherUpdate.update"), () => { }, "primary");
        updateButton.Click += async (_, _) =>
        {
            updateButton.IsEnabled = false;
            laterButton.IsEnabled = false;
            message.Text = Localization.Get("launcherUpdate.installing", newVersion);

            try
            {
                await Platform.Current.InstallLauncherUpdateAsync();
            }
            catch (Exception exception)
            {
                Console.WriteLine($"[LauncherUpdateWindow] Launcher update failed: {exception.Message}");
                message.Text = Localization.Get("launcherUpdate.failed");
                laterButton.IsEnabled = true;
            }
        };

        StackPanel buttons = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right,
            Children = { laterButton, updateButton },
        };

        Content = new StackPanel
        {
            Margin = new Thickness(24),
            Spacing = 20,
            Children = { message, buttons },
        };
    }
}
