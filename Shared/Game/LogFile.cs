namespace PolyModLauncher.Game;

public sealed record LogFile(string Folder, string Name, string FullPath)
{
    public override string ToString()
    {
        return $"{Folder}/{Name}";
    }
}
