using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using PolyModLauncher.Services;

namespace PolyModLauncher.Android;

// Reads/writes the launcher's own external files dir (no extra permission), at the paths the
// FusionCore engine + PolyMod use:
//   plugin       -> <externalFilesDir>/air.com.midjiwan.polytopia/BepInEx/plugins  (single DLL)
//   content mods -> <externalFilesDir>/air.com.midjiwan.polytopia/Mods            (many)
// global:: qualifiers avoid the enclosing PolyModLauncher.Android namespace shadowing Android.*.
public class AndroidModManager : IModManager
{
    private const string TargetGame = "air.com.midjiwan.polytopia";
    private static readonly string[] ContentModExtensions = { ".polymod", ".zip" };

    public bool IsSupported => true;

    private static string GameDir()
    {
        var external = global::Android.App.Application.Context.GetExternalFilesDir(null)?.AbsolutePath
                       ?? throw new IOException("External files directory is unavailable");
        return Path.Combine(external, TargetGame);
    }

    private static string PluginsDir()
    {
        var dir = Path.Combine(GameDir(), "BepInEx", "plugins");
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static string ModsDir()
    {
        var dir = Path.Combine(GameDir(), "Mods");
        Directory.CreateDirectory(dir);
        return dir;
    }

    public string? GetPluginName()
    {
        try
        {
            return Directory.EnumerateFiles(PluginsDir(), "*.dll")
                .Select(Path.GetFileName)
                .FirstOrDefault(n => !string.IsNullOrEmpty(n));
        }
        catch
        {
            return null;
        }
    }

    public async Task SetPluginAsync(Stream content, string fileName)
    {
        var name = Path.GetFileName(fileName);
        if (string.IsNullOrEmpty(name))
        {
            throw new ArgumentException("Invalid plugin file name", nameof(fileName));
        }
        if (!name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        {
            name += ".dll";
        }

        var plugins = PluginsDir();
        // Exactly one plugin: clear any existing DLL first.
        foreach (var existing in Directory.EnumerateFiles(plugins, "*.dll"))
        {
            File.Delete(existing);
        }

        var destination = Path.Combine(plugins, name);
        await using var output = new FileStream(destination, FileMode.Create, FileAccess.Write);
        await content.CopyToAsync(output);
    }

    public void RemovePlugin()
    {
        foreach (var dll in Directory.EnumerateFiles(PluginsDir(), "*.dll"))
        {
            File.Delete(dll);
        }
    }

    public IReadOnlyList<string> ListContentMods()
    {
        try
        {
            var mods = ModsDir();
            var files = Directory.EnumerateFiles(mods)
                .Where(f => ContentModExtensions.Any(ext => f.EndsWith(ext, StringComparison.OrdinalIgnoreCase)));
            return files.Concat(Directory.EnumerateDirectories(mods))
                .Select(Path.GetFileName)
                .Where(n => !string.IsNullOrEmpty(n))
                .Select(n => n!)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch
        {
            return new List<string>();
        }
    }

    public async Task AddContentModAsync(Stream content, string fileName)
    {
        var name = Path.GetFileName(fileName);
        if (string.IsNullOrEmpty(name))
        {
            throw new ArgumentException("Invalid mod file name", nameof(fileName));
        }

        var destination = Path.Combine(ModsDir(), name);
        await using var output = new FileStream(destination, FileMode.Create, FileAccess.Write);
        await content.CopyToAsync(output);
    }

    public void RemoveContentMod(string name)
    {
        var safe = Path.GetFileName(name);
        if (string.IsNullOrEmpty(safe))
        {
            return;
        }

        var path = Path.Combine(ModsDir(), safe);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
        else if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
