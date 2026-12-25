using System.IO.Compression;

namespace PolyModLauncher.Core;

public sealed record LogFile(string Folder, string Name, string FullPath)
{
    public override string ToString()
    {
        return $"{Folder}/{Name}";
    }
}

public static class LogFiles
{
    private static readonly string[] NamePatterns = { "*.log*", "Logs*.txt" };

    public static Task<List<LogFile>> FindAsync(string? executablePath)
    {
        return Task.Run(() => Find(executablePath));
    }

    public static async Task<string> ReadAsync(LogFile log)
    {
        using FileStream stream = OpenForReading(log);
        using StreamReader reader = new(stream);
        return await reader.ReadToEndAsync();
    }

    public static async Task<byte[]> CreateZipAsync(IEnumerable<LogFile> logs)
    {
        using MemoryStream result = new();
        using (ZipArchive zip = new(result, ZipArchiveMode.Create))
        {
            foreach (LogFile log in logs)
            {
                using FileStream source = OpenForReading(log);
                using Stream target = zip.CreateEntry(log.ToString()).Open();
                await source.CopyToAsync(target);
            }
        }

        return result.ToArray();
    }

    private static List<LogFile> Find(string? executablePath)
    {
        List<LogFile> logs = new();

        string? gameFolder = Path.GetDirectoryName(PolyModConfig.GetConfigPath(executablePath));
        if (gameFolder is not null)
        {
            AddLogs(logs, "BepInEx", Path.Combine(gameFolder, "BepInEx"));
            AddLogs(logs, "PersistentData", Path.Combine(gameFolder, "PersistentData"));
            AddLogs(logs, "Game", gameFolder);
        }

        string userFolder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        AddLogs(logs, "LocalLow", Path.Combine(userFolder, "AppData", "LocalLow", "Midjiwan", "Polytopia"));

        return logs;
    }

    private static void AddLogs(List<LogFile> logs, string folderName, string folder)
    {
        if (!Directory.Exists(folder))
            return;

        IEnumerable<string> paths = NamePatterns
            .SelectMany(pattern => Directory.GetFiles(folder, pattern))
            .OrderByDescending(File.GetLastWriteTimeUtc);

        foreach (string path in paths)
            logs.Add(new LogFile(folderName, Path.GetFileName(path), path));
    }

    private static FileStream OpenForReading(LogFile log)
    {
        return new FileStream(log.FullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
    }
}
