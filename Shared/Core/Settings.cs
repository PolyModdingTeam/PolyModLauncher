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
    private static bool _showPrereleaseVersions = InitialSettings.ShowPrereleaseVersions;
    private static bool _developerMode = InitialSettings.DeveloperMode;
    private static bool _useDarkTheme = InitialSettings.UseDarkTheme ?? true;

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

    public static bool DeveloperMode
    {
        get
        {
            return _developerMode;
        }
        set
        {
            if (_developerMode == value)
                return;

            _developerMode = value;
            Save();
        }
    }

    public static bool ShowPrereleaseVersions
    {
        get
        {
            return _showPrereleaseVersions;
        }
        set
        {
            if (_showPrereleaseVersions == value)
                return;

            _showPrereleaseVersions = value;
            Save();
        }
    }

    public static bool UseDarkTheme
    {
        get
        {
            return _useDarkTheme;
        }
        set
        {
            if (_useDarkTheme == value)
                return;

            _useDarkTheme = value;
            Save();
        }
    }

    private static SavedSettings Load()
    {
        try
        {
            if (!File.Exists(StorePath))
                return Defaults();

            SavedSettings saved = JsonSerializer.Deserialize<SavedSettings>(File.ReadAllText(StorePath)) ?? Defaults();
            return saved.IsStoreLaunchReset ? saved : saved with { UseStoreLaunch = true };
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return Defaults();
        }
    }

    private static SavedSettings Defaults()
    {
        return new SavedSettings(null, true, false, null, false, false, true, true);
    }

    private static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StorePath)!);
            SavedSettings saved = new(
                _executablePath,
                _usesStoreLaunch,
                _isPolyModDisabled,
                _selectedPolyModVersion,
                _showPrereleaseVersions,
                _developerMode,
                _useDarkTheme,
                true);
            File.WriteAllText(StorePath, JsonSerializer.Serialize(saved));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private sealed record SavedSettings(
        string? ExecutablePath,
        bool UseStoreLaunch,
        bool IsPolyModDisabled,
        string? SelectedPolyModVersion,
        bool ShowPrereleaseVersions,
        bool DeveloperMode,
        bool? UseDarkTheme,
        bool IsStoreLaunchReset);
}
