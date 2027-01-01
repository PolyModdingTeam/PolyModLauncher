using PolyModLauncher.Core;
using PolyModLauncher.Platforms;
using PolyModLauncher.PolyMod;

namespace PolyModLauncher.Game;

public static class GameLauncher
{
    private static readonly TimeSpan LoaderTimeout = TimeSpan.FromMinutes(3);
    private static readonly GameLaunchPipe Pipe = new();

    private static CancellationTokenSource? _loaderTimeout;

    public static void ListenForGame()
    {
        Pipe.PayloadDelivered += DisableLoader;
        Pipe.Start();
        DisableLoader();
    }

    public static async Task LaunchAsync(string executablePath)
    {
        Pipe.SetPayload(disabled: Settings.IsPolyModDisabled, token: App.Session.AccessToken ?? "");

        if (Settings.IsPolyModDisabled || !Platform.Current.IsPolyModInstalled(executablePath))
            DisableLoader();
        else
            EnableLoader();

        if (Settings.DeveloperMode && Platform.Current.IsPolyModInstalled(executablePath))
            await PolyModConfig.SetDebugAsync(executablePath, true);

        await Platform.Current.StartGameAsync(executablePath);
    }

    public static void DisableLoader()
    {
        _loaderTimeout?.Cancel();
        _loaderTimeout = null;
        SetLoaderEnabled(false);
    }

    private static void EnableLoader()
    {
        SetLoaderEnabled(true);

        _loaderTimeout?.Cancel();
        _loaderTimeout = new CancellationTokenSource();
        _ = DisableLoaderAfterTimeoutAsync(_loaderTimeout.Token);
    }

    private static async Task DisableLoaderAfterTimeoutAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(LoaderTimeout, cancellationToken);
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
            Platform.Current.SetLoaderEnabled(Settings.ExecutablePath, enabled);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"[GameLauncher] Couldn't set the loader state: {exception.Message}");
        }
    }
}
