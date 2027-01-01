using System.Runtime.Versioning;
using System.Security;
using Microsoft.Win32;

namespace PolyModLauncher.Mods;

[SupportedOSPlatform("windows")]
public static class ModFileType
{
    private const string TypeName = "PolyModLauncher.polymod";
    private const string ClassesKey = @"HKEY_CURRENT_USER\Software\Classes\";

    public static void Register()
    {
        string? launcherPath = Environment.ProcessPath;
        if (launcherPath is null)
            return;

        try
        {
            Registry.SetValue(ClassesKey + ".polymod", "", TypeName);
            Registry.SetValue(ClassesKey + TypeName, "", "PolyMod mod");
            Registry.SetValue(ClassesKey + TypeName + @"\DefaultIcon", "", $"\"{launcherPath}\",0");
            Registry.SetValue(ClassesKey + TypeName + @"\shell\open\command", "", $"\"{launcherPath}\" \"%1\"");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            Console.WriteLine($"[ModFileType] Couldn't register .polymod files: {exception.Message}");
        }
    }
}
