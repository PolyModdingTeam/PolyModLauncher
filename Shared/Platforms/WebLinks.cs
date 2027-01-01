namespace PolyModLauncher.Platforms;

public static class WebLinks
{
    public static void Open(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return;

        try
        {
            Platform.Current.OpenUrl(url);
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[WebLinks] Couldn't open '{url}': {exception.Message}");
        }
    }
}
