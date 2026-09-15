using System.Text.Json;

namespace PolyModLauncher.Core;

public static class Settings
{
    private static readonly string StorePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "PolyModLauncher", "settings.json");

    private static string? _executablePath = Load().ExecutablePath;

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

    private static SavedSettings Load()
    {
        try
        {
            if (!File.Exists(StorePath))
                return new SavedSettings(null);

            return JsonSerializer.Deserialize<SavedSettings>(File.ReadAllText(StorePath))
                ?? new SavedSettings(null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return new SavedSettings(null);
        }
    }

    private static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StorePath)!);
            var json = JsonSerializer.Serialize(new SavedSettings(_executablePath));
            File.WriteAllText(StorePath, json);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private sealed record SavedSettings(string? ExecutablePath);
}