using System.IO.Pipes;

namespace PolyModLauncher.Core;

public static class ModFilePipe
{
    private const string PipeName = "PolyMod.Launcher.OpenFile";

    public static bool TrySend(string path)
    {
        try
        {
            using NamedPipeClientStream client = new(".", PipeName, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            client.Connect(300);
            using StreamWriter writer = new(client);
            writer.WriteLine(Path.GetFullPath(path));
            return true;
        }
        catch (Exception exception) when (exception is TimeoutException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static bool TryListen()
    {
        try
        {
            NamedPipeServerStream server = new(
                PipeName, PipeDirection.In, 1,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

            _ = Task.Run(() => ListenAsync(server));
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static async Task ListenAsync(NamedPipeServerStream server)
    {
        while (true)
        {
            await server.WaitForConnectionAsync();

            try
            {
                using StreamReader reader = new(server, leaveOpen: true);
                string? path = await reader.ReadLineAsync();
                if (path is not null)
                    OpenedModFiles.Add(await File.ReadAllBytesAsync(path));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Console.WriteLine($"[ModFilePipe] Couldn't open the mod: {exception.Message}");
            }

            server.Disconnect();
        }
    }
}
