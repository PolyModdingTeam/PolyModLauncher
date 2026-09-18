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
        StackPanel page = ViewsHelper.CreatePage(Localization.Get("launcher.settingsEyebrow"), Localization.Get("navigation.settings"), Localization.Get("launcher.settingsSubtitle"));
        TextBlock executableLabel = new() { Text = Localization.Get("launcher.gameExecutable"), FontWeight = Avalonia.Media.FontWeight.Bold };
        TextBlock executablePath = new() { Text = string.IsNullOrWhiteSpace(Settings.ExecutablePath) ? Localization.Get("launcher.noExecutable") : Settings.ExecutablePath, Foreground = AppTheme.MutedBrush, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        page.Children.Add(ViewsHelper.CreateCard(new Control[] { executableLabel, executablePath }, 560));
        return new ScrollViewer { Content = page };
    }
}
