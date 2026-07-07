using Avalonia.Media;

namespace PolyModLauncher.Models;

public class Category
{
    public string Name { get; set; }
    public string DisplayName { get; set; }
    public Color BackgroundColor { get; set; }
    public bool FetchFromBackend { get; set; }
    public string? ApiEndpoint { get; set; }

    public Category(string name, string displayName, string backgroundColor, bool fetchFromBackend = false, string? apiEndpoint = null)
    {
        Name = name;
        DisplayName = displayName;
        BackgroundColor = Color.Parse(backgroundColor);
        FetchFromBackend = fetchFromBackend;
        ApiEndpoint = apiEndpoint;
    }
}