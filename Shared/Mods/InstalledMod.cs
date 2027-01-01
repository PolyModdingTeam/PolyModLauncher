namespace PolyModLauncher.Mods;

public sealed record InstalledMod(
    string Id,
    string Checksum,
    string ArchivePath,
    string? Version,
    bool Client,
    bool AddedByHand,
    IReadOnlyList<string> Dependencies);
