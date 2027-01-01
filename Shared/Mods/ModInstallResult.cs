namespace PolyModLauncher.Mods;

public sealed record ModInstallResult(List<string> Installed, List<string> Missing);
