using PolyModLauncher.Net;

namespace PolyModLauncher.Core;

public static class CatalogueCache
{
    private static readonly Dictionary<string, ModsReponse> Pages = new();

    public static ModsReponse? Get(string key)
    {
        lock (Pages)
            return Pages.TryGetValue(key, out ModsReponse? page) ? page : null;
    }

    public static void Set(string key, ModsReponse page)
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
