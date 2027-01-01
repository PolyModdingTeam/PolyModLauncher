namespace PolyModLauncher.PolyMod;

public sealed record PolyModVersion(
    string Version,
    string PolytopiaVersion,
    string BepinexZip,
    string PolymodDll,
    string AdditionalZip)
{
    public override string ToString()
    {
        return Version;
    }
}
