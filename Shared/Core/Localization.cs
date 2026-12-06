using System.Globalization;
using System.Text.Json;
using Avalonia.Platform;

namespace PolyModLauncher.Core;

public static class Localization
{
    private const string DefaultLanguage = "English";
    private static readonly Dictionary<string, Dictionary<string, string>> Values = new();

    public static string CurrentLanguage { get; set; } = DefaultLanguage;

    public static void Load()
    {
        using Stream stream = AssetLoader.Open(new Uri("avares://PolyModLauncher/Assets/localization.json"));
        Dictionary<string, Dictionary<string, string>>? values = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(stream);
        Values.Clear();
        if (values is not null)
            foreach ((string key, Dictionary<string, string> translations) in values)
                Values[key] = translations;
    }

    public static string Get(string key, params object[] arguments)
    {
        if (!Values.TryGetValue(key, out Dictionary<string, string>? translations))
            return key;

        string value = translations.GetValueOrDefault(CurrentLanguage)
            ?? translations.GetValueOrDefault(DefaultLanguage)
            ?? key;
        return arguments.Length == 0 ? value : string.Format(CultureInfo.CurrentCulture, value, arguments);
    }
}
