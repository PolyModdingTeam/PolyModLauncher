using PolyModLauncher.Core;
using PolyModLauncher.Platforms;

namespace PolyModLauncher.Game;

public static class GameVersion
{
    public static async Task<string?> ReadAsync()
    {
        if (string.IsNullOrWhiteSpace(Settings.ExecutablePath))
            return null;

        try
        {
            return await Platform.Current.GetGameVersionAsync(Settings.ExecutablePath);
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[GameVersion] Couldn't read the game version: {exception.Message}");
            return null;
        }
    }
}
