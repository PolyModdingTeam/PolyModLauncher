using System.Diagnostics;

namespace PolyModLauncher.Game;

public static class GameProcess
{
    public static bool IsRunning(string? executablePath)
    {
        string name = GetProcessName(executablePath ?? "");
        if (string.IsNullOrWhiteSpace(name))
            return false;

        try
        {
            return Process.GetProcessesByName(name).Length > 0;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[GameProcess] Couldn't check the game process: {exception.Message}");
            return false;
        }
    }

    public static void Stop(string? executablePath)
    {
        string name = GetProcessName(executablePath ?? "");
        if (string.IsNullOrWhiteSpace(name))
            return;

        try
        {
            foreach (Process process in Process.GetProcessesByName(name))
            {
                process.Kill();
                process.WaitForExit(5000);
            }
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[GameProcess] Couldn't stop the game: {exception.Message}");
        }
    }

    private static string GetProcessName(string executablePath)
    {
        return OperatingSystem.IsLinux()
            ? Path.GetFileName(executablePath)
            : Path.GetFileNameWithoutExtension(executablePath);
    }
}
