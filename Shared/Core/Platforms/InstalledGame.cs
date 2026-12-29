namespace PolyModLauncher.Core;

public sealed record InstalledGame(string ExecutablePath, string Name)
{
    public override string ToString()
    {
        return Name;
    }
}
