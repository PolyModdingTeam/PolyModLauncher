using System.IO.Pipes;
using System.Text.Json;

public sealed class LaunchPipeServer : IDisposable
{
    public const string PipeName = "PolyMod.Launcher";

    private readonly CancellationTokenSource _cts = new();
    private string? _payload;

    public void SetPayload(bool disabled, string token)
    {
        _payload = JsonSerializer.Serialize(new { validLaunch = true, disabled, token });
    }

    public void Start() => Task.Run(Loop);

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

                var payload = Interlocked.Exchange(ref _payload, null); // one-shot
                if (payload != null)
                {
                    using var writer = new StreamWriter(server) { AutoFlush = true };
                    await writer.WriteLineAsync(payload);
                }
            }
            catch (OperationCanceledException) { break; }
            catch { /* client dropped, keep listening */ }
        }
    }

    public void Dispose() => _cts.Cancel();
}