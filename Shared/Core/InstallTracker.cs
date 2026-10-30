using Avalonia.Threading;

namespace PolyModLauncher.Core;

public static class InstallTracker
{
    public const string LoaderId = "polymod-loader";

    private static readonly HashSet<string> Running = new(StringComparer.OrdinalIgnoreCase);

    public static event Action? Changed;

    public static bool IsRunning(string id)
    {
        lock (Running)
            return Running.Contains(id);
    }

    public static async Task RunAsync(string id, Func<Task> work)
    {
        lock (Running)
        {
            if (!Running.Add(id))
                return;
        }

        Notify();
        try
        {
            await work();
        }
        finally
        {
            lock (Running)
                Running.Remove(id);

            Notify();
        }
    }

    private static void Notify()
    {
        Dispatcher.UIThread.Post(() => Changed?.Invoke());
    }
}
