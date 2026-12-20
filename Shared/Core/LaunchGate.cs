namespace PolyModLauncher.Core;

public static class LaunchGate
{
    private static readonly TimeSpan ArmTimeout = TimeSpan.FromMinutes(3);

    private static CancellationTokenSource? _armCancellation;

    public static async Task LaunchAsync(string executablePath)
    {
        App.LaunchPipeServer.SetPayload(disabled: Settings.IsPolyModDisabled, token: App.Session.AccessToken ?? "");

        if (Settings.IsPolyModDisabled || !Platforms.Current.IsInstalled(executablePath))
            Disarm();
        else
            Arm();

        if (Settings.DeveloperMode && Platforms.Current.IsInstalled(executablePath))
            await PolyModConfig.SetDebugAsync(executablePath, true);

        await Platforms.Current.PlayAsync(executablePath);
    }

    public static void Disarm()
    {
        _armCancellation?.Cancel();
        _armCancellation = null;
        SetLoaderEnabled(false);
    }

    private static void Arm()
    {
        SetLoaderEnabled(true);

        _armCancellation?.Cancel();
        _armCancellation = new CancellationTokenSource();
        _ = DisarmAfterTimeoutAsync(_armCancellation.Token);
    }

    private static async Task DisarmAfterTimeoutAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(ArmTimeout, cancellationToken);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        SetLoaderEnabled(false);
    }

    private static void SetLoaderEnabled(bool enabled)
    {
        try
        {
            Platforms.Current.SetLoaderEnabled(Settings.ExecutablePath, enabled);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"[LaunchGate] Couldn't set the loader state: {exception.Message}");
        }
    }
}
