using Avalonia.Controls;
using Avalonia.Layout;
using PolyModLauncher.Core;

namespace PolyModLauncher.Views;

public sealed class SettingsView : ViewBase
{
    public SettingsView(Navigator navigator) : base(navigator)
    {
    }

    public override Control Build()
    {
        StackPanel page = ViewsHelper.CreatePage("Launcher", "Settings", "Keep your game installation and launcher preferences in one place.");
        TextBlock executableLabel = new() { Text = "Game executable", FontWeight = Avalonia.Media.FontWeight.Bold };
        TextBlock executablePath = new() { Text = string.IsNullOrWhiteSpace(Settings.ExecutablePath) ? "No executable selected" : Settings.ExecutablePath, Foreground = AppTheme.MutedBrush, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        page.Children.Add(ViewsHelper.CreateCard(new Control[] { executableLabel, executablePath }, 560));
        return new ScrollViewer { Content = page };
    }
}
