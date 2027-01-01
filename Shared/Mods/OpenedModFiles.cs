using System.Collections.Concurrent;

namespace PolyModLauncher.Mods;

public static class OpenedModFiles
{
    private static readonly ConcurrentQueue<byte[]> Waiting = new();

    public static event Action? Received;

    public static bool HasWaiting
    {
        get
        {
            return !Waiting.IsEmpty;
        }
    }

    public static void Add(byte[] archiveBytes)
    {
        Waiting.Enqueue(archiveBytes);
        Received?.Invoke();
    }

    public static byte[]? TakeNext()
    {
        return Waiting.TryDequeue(out byte[]? archiveBytes) ? archiveBytes : null;
    }
}
