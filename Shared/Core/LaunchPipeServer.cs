using System.IO.Pipes;
using System.Text.Json;

namespace PolyModLauncher.Core;

public sealed class LaunchPipeServer : IDisposable
{
    public const string PipeName = "PolyMod.Launcher";

    public event Action? PayloadDelivered;

    private readonly CancellationTokenSource _cts = new();
    private string? _payload;

    public void SetPayload(bool disabled, string token)
    {
        _payload = JsonSerializer.Serialize(new { validLaunch = true, disabled, token });
    }

    public void Start()
    {
        _ = Task.Run(Loop);
    }

    private async Task Loop()
    {
        while (!_cts.IsCancellationRequested)
        {
            try
            {
                using var server = new NamedPipeServerStream(
                    PipeName, PipeDirection.Out, 1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

                await server.WaitForConnectionAsync(_cts.Token);

                string? payload = Interlocked.Exchange(ref _payload, null);
                if (payload is not null)
                {
                    using (StreamWriter writer = new(server) { AutoFlush = true })
                        await writer.WriteLineAsync(payload);

                    PayloadDelivered?.Invoke();
                }
            }
            catch (OperationCanceledException) { break; }
            catch { }
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
    }
}
