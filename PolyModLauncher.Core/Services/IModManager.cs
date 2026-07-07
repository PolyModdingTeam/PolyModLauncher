using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace PolyModLauncher.Services;

public interface IModManager
{
    bool IsSupported { get; }

    // PolyMod plugin: a single BepInEx plugin DLL in BepInEx/plugins.
    string? GetPluginName();
    Task SetPluginAsync(Stream content, string fileName);
    void RemovePlugin();

    // PolyMod content mods: many (.polymod/.zip/folder) in the Mods folder.
    IReadOnlyList<string> ListContentMods();
    Task AddContentModAsync(Stream content, string fileName);
    void RemoveContentMod(string name);
}

public static class ModManager
{
    public static IModManager? Current { get; set; }
}
