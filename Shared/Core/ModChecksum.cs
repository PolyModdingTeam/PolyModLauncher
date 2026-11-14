using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace PolyModLauncher.Core;

public static class ModChecksum
{
    public static string Compute(string id, string? version, ZipArchive archive)
    {
        List<string> entries = new();
        foreach (ZipArchiveEntry entry in archive.Entries)
        {
            string name = entry.FullName.Replace('\\', '/');
            if (name.EndsWith('/')) continue;
            if (name == "manifest.json") continue;

            entries.Add($"{name}:{HashBytes(ReadEntry(entry))}");
        }
        entries.Sort(StringComparer.Ordinal);

        return Hash($"{id}:{NormalizeVersion(version)}\n{string.Join("\n", entries)}");
    }

    public static string Compute(string id, string? version, string folder)
    {
        List<string> entries = new();
        foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            string name = Path.GetRelativePath(folder, file).Replace('\\', '/');
            if (name == "manifest.json") continue;

            entries.Add($"{name}:{HashBytes(File.ReadAllBytes(file))}");
        }
        entries.Sort(StringComparer.Ordinal);

        return Hash($"{id}:{NormalizeVersion(version)}\n{string.Join("\n", entries)}");
    }

    public static string ComputeGlobal(IEnumerable<InstalledArchive> mods, ISet<string> disabledMods)
    {
        List<string> signatures = new();
        foreach (InstalledArchive mod in mods)
        {
            if (mod.Client || mod.Id.Equals("polytopia", StringComparison.OrdinalIgnoreCase)) continue;
            if (disabledMods.Contains(mod.Id)) continue;

            signatures.Add($"{mod.Id}:{mod.Checksum}");
        }
        signatures.Sort(StringComparer.Ordinal);

        return Hash(string.Join("\n", signatures));
    }

    public static string Shorten(string checksum)
    {
        if (string.IsNullOrEmpty(checksum)) return "-";

        return checksum.Length <= 12 ? checksum : checksum.Substring(0, 12);
    }

    private static string NormalizeVersion(string? version)
    {
        if (Version.TryParse(version, out Version? parsed))
            return parsed.ToString();

        return version ?? "";
    }

    private static byte[] ReadEntry(ZipArchiveEntry entry)
    {
        using Stream stream = entry.Open();
        using MemoryStream memory = new();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    private static string HashBytes(byte[] data)
    {
        return Convert.ToHexString(SHA256.HashData(data));
    }

    private static string Hash(string data)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(data)));
    }
}
