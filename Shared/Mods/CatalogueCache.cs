using PolyModLauncher.Net;

namespace PolyModLauncher.Mods;

public static class CatalogueCache
{
    private static readonly Dictionary<string, ModsResponse> Pages = new();

    public static ModsResponse? Get(string key)
    {
        lock (Pages)
            return Pages.TryGetValue(key, out ModsResponse? page) ? page : null;
    }

    public static void Set(string key, ModsResponse page)
    {
        lock (Pages)
            Pages[key] = page;
    }

    public static void Clear()
    {
        lock (Pages)
            Pages.Clear();
    }
}
