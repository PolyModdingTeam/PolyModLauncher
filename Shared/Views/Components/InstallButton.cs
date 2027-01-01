using Avalonia.Controls;
using Avalonia.Layout;
using PolyModLauncher.Core;
using PolyModLauncher.Installation;
using PolyModLauncher.Mods;
using PolyModLauncher.Net;
using PolyModLauncher.UI;

namespace PolyModLauncher.Views.Components;

public static class InstallButton
{
    public static Button Create(
        Mod mod, string? gameVersion, bool isInstalled, string? installedVersion, Action<ModFileVersion> install)
    {
        ModFileVersion? version = ModCompatibility.FindBestVersion(mod, gameVersion);
        bool isInstalling = InstallTracker.IsRunning(mod.Id);
        bool isUpToDate = isInstalled && (version is null || IsSameVersion(installedVersion, version));
        bool canInstall = version is not null && !isInstalling && !isUpToDate;

        string text;
        if (isInstalling)
            text = Localization.Get("mods.installingLabel");
        else if (isUpToDate)
            text = Localization.Get("mods.installedLabel");
        else if (version is null)
            text = Localization.Get("mods.notCompatible");
        else if (installedVersion is not null && VersionComparer.Compare(version.Version, installedVersion) > 0)
            text = Localization.Get("mods.updateTo", version.Version);
        else
            text = Localization.Get("mods.installVersion", version.Version);

        Button button = UiElements.CreateButton(
            text,
            () =>
            {
                if (version is not null)
                    install(version);
            },
            canInstall || isInstalling ? "primary" : "outline");
        button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.IsEnabled = canInstall;
        return button;
    }

    public static bool IsSameVersion(string? installedVersion, ModFileVersion version)
    {
        return string.Equals(installedVersion, version.Version, StringComparison.OrdinalIgnoreCase);
    }
}
