namespace PolyModLauncher.Platforms;

public sealed record InstalledGame(string ExecutablePath, string Name)
{
    public override string ToString()
    {
        return Name;
    }
}
