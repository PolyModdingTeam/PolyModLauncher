using System;
using System.IO;

namespace PolyModLauncher.Services;

/// <summary>Tiny persisted launcher settings (no config framework needed for one flag).</summary>
public static class LauncherSettings
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PolyModLauncher.settings");

    /// <summary>Show the floating log overlay over the game (requests overlay permission).</summary>
    public static bool DebugOverlay { get; set; }

    static LauncherSettings()
    {
        try
        {
            DebugOverlay = File.Exists(FilePath) && File.ReadAllText(FilePath).Contains("debugOverlay=1");
        }
        catch
        {
            // defaults stay off
        }
    }

    public static void Save()
    {
        try
        {
            File.WriteAllText(FilePath, "debugOverlay=" + (DebugOverlay ? "1" : "0"));
        }
        catch
        {
            // best effort; the toggle still works for this session
        }
    }
}
