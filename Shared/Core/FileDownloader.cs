using PolyModLauncher.Views;

namespace PolyModLauncher.Core;

public static class FileDownloader
{
    private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(30);

    private static readonly HttpClient Http = new()
    {
        Timeout = System.Threading.Timeout.InfiniteTimeSpan,
        DefaultRequestHeaders = { { "User-Agent", "PolyModLauncher" } },
    };

    public static async Task<byte[]> DownloadAsync(string url, string name, IProgress<InstallProgress> progress)
    {
        using MemoryStream result = new();
        await DownloadToAsync(url, name, result, progress);
        return result.ToArray();
    }

    public static async Task DownloadToAsync(string url, string name, Stream target, IProgress<InstallProgress> progress)
    {
        progress.Report(new InstallProgress(Localization.Get("install.connecting", name), null));

        using HttpResponseMessage response = await GetResponseAsync(url);
        response.EnsureSuccessStatusCode();

        long? totalBytes = response.Content.Headers.ContentLength;
        using Stream stream = await response.Content.ReadAsStreamAsync();
        byte[] buffer = new byte[81920];
        long readBytes = 0;

        while (true)
        {
            int read = await ReadChunkAsync(stream, buffer);
            if (read == 0)
                break;

            await target.WriteAsync(buffer.AsMemory(0, read));
            readBytes += read;
            progress.Report(CreateDownloadProgress(name, readBytes, totalBytes));
        }
    }

    private static InstallProgress CreateDownloadProgress(string name, long readBytes, long? totalBytes)
    {
        if (totalBytes is null || totalBytes <= 0)
            return new InstallProgress(Localization.Get("install.downloadingUnknownSize", name, ViewsHelper.FormatFileSize(readBytes)), null);

        string message = Localization.Get("install.downloading", name, ViewsHelper.FormatFileSize(readBytes), ViewsHelper.FormatFileSize(totalBytes.Value));
        return new InstallProgress(message, (double)readBytes / totalBytes.Value);
    }

    private static async Task<HttpResponseMessage> GetResponseAsync(string url)
    {
        using CancellationTokenSource timeout = new(StallTimeout);
        try
        {
            return await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        }
        catch (OperationCanceledException)
        {
            throw new TimeoutException(Localization.Get("install.stalled"));
        }
    }

    private static async Task<int> ReadChunkAsync(Stream stream, byte[] buffer)
    {
        using CancellationTokenSource timeout = new(StallTimeout);
        try
        {
            return await stream.ReadAsync(buffer, timeout.Token);
        }
        catch (OperationCanceledException)
        {
            throw new TimeoutException(Localization.Get("install.stalled"));
        }
    }
}
