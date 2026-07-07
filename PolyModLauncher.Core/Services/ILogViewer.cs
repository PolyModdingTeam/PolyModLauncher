using System.Collections.Generic;

namespace PolyModLauncher.Services;

public record LogSource(string Id, string DisplayName);

public interface ILogViewer
{
    bool IsSupported { get; }

    IReadOnlyList<LogSource> Sources { get; }

    /// <summary>Returns the tail of the given log, or a human-readable message when unavailable.</summary>
    string ReadLog(string id);
}

public static class LogViewer
{
    public static ILogViewer? Current { get; set; }
}
