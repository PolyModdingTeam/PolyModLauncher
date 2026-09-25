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
        StackPanel page = ViewsHelper.CreatePage(Localization.Get("settings.settingsEyebrow"), Localization.Get("settings"), Localization.Get("settings.settingsSubtitle"));
        TextBlock executableLabel = new() { Text = Localization.Get("settings.gameExecutable"), FontWeight = Avalonia.Media.FontWeight.Bold };
        TextBlock executablePath = new() { Text = string.IsNullOrWhiteSpace(Settings.ExecutablePath) ? Localization.Get("settings.noExecutable") : Settings.ExecutablePath, Foreground = AppTheme.MutedBrush, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        CheckBox useStoreLaunch = new()
        {
            Content = Localization.Get("settings.useStoreLaunch"),
            IsChecked = Settings.UseStoreLaunch,
        };
        useStoreLaunch.IsCheckedChanged += (_, _) => Settings.UseStoreLaunch = useStoreLaunch.IsChecked == true;
        CheckBox disabledPolymod = new()
        {
            Content = Localization.Get("settings.disablePolyMod"),
            IsChecked = Settings.IsPolyModDisabled,
        };
        disabledPolymod.IsCheckedChanged += (_, _) => Settings.IsPolyModDisabled = disabledPolymod.IsChecked == true;
        page.Children.Add(ViewsHelper.CreateCard(new Control[] { executableLabel, executablePath, useStoreLaunch, disabledPolymod }, 560));
        return new ScrollViewer { Content = page };
    }
}
