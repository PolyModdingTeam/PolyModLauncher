namespace PolyModLauncher.Core;

public static class LauncherFolders
{
    private const string FolderName = "PolyModLauncher";

    public static readonly string Data = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), FolderName);

    public static readonly string Cache = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), FolderName);
}
