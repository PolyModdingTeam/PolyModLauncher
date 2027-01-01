using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using PolyModLauncher.Core;
using PolyModLauncher.Platforms;

namespace PolyModLauncher.Game;

public static class GameFilePicker
{
    public static async Task<bool> PickAsync(string title)
    {
        Window? window = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        if (window is null)
            return false;

        FilePickerFileType gameFiles = new(Platform.Current.ExecutableFilterName)
        {
            Patterns = Platform.Current.ExecutableExtensions.Select(extension => $"*.{extension}").ToList(),
        };
        IReadOnlyList<IStorageFile> files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter = new[] { gameFiles },
        });
        if (files.Count == 0)
            return false;

        Settings.ExecutablePath = files[0].Path.LocalPath;
        GameLauncher.DisableLoader();
        return true;
    }
}
