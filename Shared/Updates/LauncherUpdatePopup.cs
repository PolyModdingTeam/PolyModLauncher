using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using PolyModLauncher.Core;
using PolyModLauncher.Platforms;
using PolyModLauncher.UI;

namespace PolyModLauncher.Updates;

public sealed class LauncherUpdatePopup : UserControl
{
    public event Action? Closed;

    public LauncherUpdatePopup(string newVersion)
    {
        Background = new SolidColorBrush(Colors.Black, 0.6);

        TextBlock title = new()
        {
            Text = Localization.Get("launcherUpdate.title"),
            FontSize = 18,
            FontWeight = FontWeight.SemiBold,
        };
        TextBlock message = new()
        {
            Text = Localization.Get("launcherUpdate.message", newVersion, App.LauncherVersion),
            TextWrapping = TextWrapping.Wrap,
        };

        Button laterButton = UiElements.CreateButton(Localization.Get("launcherUpdate.later"), () => Closed?.Invoke());
        Button updateButton = UiElements.CreateButton(Localization.Get("launcherUpdate.update"), () => { }, "primary");
        updateButton.Click += async (_, _) =>
        {
            try
            {
                await Platform.Current.InstallLauncherUpdateAsync();
                Closed?.Invoke();
            }
            catch (Exception exception)
            {
                Console.WriteLine($"[LauncherUpdatePopup] Launcher update failed: {exception.Message}");
                message.Text = Localization.Get("launcherUpdate.failed");
            }
        };

        StackPanel buttons = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 10, 0, 0),
            Children = { laterButton, updateButton },
        };

        Border card = UiElements.CreateCard(title, message, buttons);
        card.MaxWidth = 420;
        card.Margin = new Thickness(24);
        card.VerticalAlignment = VerticalAlignment.Center;
        Content = card;
    }
}
