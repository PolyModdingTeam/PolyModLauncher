using System.Text.Json;

namespace PolyModLauncher.Core;

public static class Settings
{
    private static readonly string StorePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "PolyModLauncher", "settings.json");

    private static readonly SavedSettings InitialSettings = Load();
    private static string? _executablePath = InitialSettings.ExecutablePath;
    private static bool _bypassStoreLaunch = InitialSettings.BypassStoreLaunch;
    private static string? _selectedPolyModVersion = InitialSettings.SelectedPolyModVersion;

    public static string? ExecutablePath
    {
        get => _executablePath;
        set
        {
            if (_executablePath == value)
                return;

            _executablePath = value;
            Save();
        }
    }

    public static bool BypassStoreLaunch
    {
        get => _bypassStoreLaunch;
        set
        {
            if (_bypassStoreLaunch == value)
                return;

            _bypassStoreLaunch = value;
            Save();
        }
    }

    public static string? SelectedPolyModVersion
    {
        get => _selectedPolyModVersion;
        set
        {
            if (_selectedPolyModVersion == value)
                return;

            _selectedPolyModVersion = value;
            Save();
        }
    }

    private static SavedSettings Load()
    {
        try
        {
            if (!File.Exists(StorePath))
                return new SavedSettings(null, false, null);

            return JsonSerializer.Deserialize<SavedSettings>(File.ReadAllText(StorePath))
                ?? new SavedSettings(null, false, null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return new SavedSettings(null, false, null);
        }
    }

    private static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StorePath)!);
            var json = JsonSerializer.Serialize(new SavedSettings(_executablePath, _bypassStoreLaunch, _selectedPolyModVersion));
            File.WriteAllText(StorePath, json);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private sealed record SavedSettings(string? ExecutablePath, bool BypassStoreLaunch, string? SelectedPolyModVersion);
}