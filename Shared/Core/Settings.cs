using System.Text.Json;

namespace PolyModLauncher.Core;

public static class Settings
{
    private static readonly string StorePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "PolyModLauncher", "settings.json");

    private static readonly SavedSettings InitialSettings = Load();
    private static string? _executablePath = InitialSettings.ExecutablePath;
    private static bool _usesStoreLaunch = InitialSettings.UseStoreLaunch;
    private static bool _isPolyModDisabled = InitialSettings.IsPolyModDisabled;
    private static string? _selectedPolyModVersion = InitialSettings.SelectedPolyModVersion;

    public static string? ExecutablePath
    {
        get
        {
            return _executablePath;
        }
        set
        {
            if (_executablePath == value)
                return;

            _executablePath = value;
            Save();
        }
    }

    public static bool UseStoreLaunch
    {
        get
        {
            return _usesStoreLaunch;
        }
        set
        {
            if (_usesStoreLaunch == value)
                return;

            _usesStoreLaunch = value;
            Save();
        }
    }

    public static bool IsPolyModDisabled
    {
        get
        {
            return _isPolyModDisabled;
        }
        set
        {
            if (_isPolyModDisabled == value)
                return;

            _isPolyModDisabled = value;
            Save();
        }
    }

    public static string? SelectedPolyModVersion
    {
        get
        {
            return _selectedPolyModVersion;
        }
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
                return new SavedSettings(null, false, false, null);

            return JsonSerializer.Deserialize<SavedSettings>(File.ReadAllText(StorePath))
                ?? new SavedSettings(null, false, false, null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return new SavedSettings(null, false, false, null);
        }
    }

    private static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StorePath)!);
            string json = JsonSerializer.Serialize(new SavedSettings(_executablePath, _usesStoreLaunch, _isPolyModDisabled, _selectedPolyModVersion));
            File.WriteAllText(StorePath, json);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private sealed record SavedSettings(string? ExecutablePath, bool UseStoreLaunch, bool IsPolyModDisabled, string? SelectedPolyModVersion);
}