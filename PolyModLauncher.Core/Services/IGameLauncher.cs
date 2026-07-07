namespace PolyModLauncher.Services;

/// <summary>
/// Platform hook for launching the modded game (Polytopia + BepInEx) from the
/// launcher UI. Implemented per-platform; on Android it hands off to the embedded
/// FusionCore engine activity. On platforms without an implementation, <see
/// cref="GameLauncher.Current"/> is null and the UI reports that launching is
/// unavailable.
/// </summary>
public interface IGameLauncher
{
    /// <summary>True when launching is supported on this platform/build.</summary>
    bool IsSupported { get; }

    /// <summary>Boot Polytopia with BepInEx. Throws if the boot cannot be started.</summary>
    void LaunchPolytopia();
}

/// <summary>
/// Simple service locator wired up by each platform head at startup (no DI container).
/// The Android head sets <see cref="Current"/> in its MainActivity.
/// </summary>
public static class GameLauncher
{
    public static IGameLauncher? Current { get; set; }
}
