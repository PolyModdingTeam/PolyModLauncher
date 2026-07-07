using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using PolyModLauncher.Services;

namespace PolyModLauncher.Android;

// Log sources readable by the launcher without extra permissions: the game runs in this app's
// own :fusion process (same UID), so its BepInEx log file, the engine log, and logcat output
// are all accessible. (global:: qualifiers avoid the enclosing PolyModLauncher.Android
// namespace shadowing the framework's Android.* namespaces.)
public class AndroidLogViewer : ILogViewer
{
    private const string TargetGame = "air.com.midjiwan.polytopia";
    // Keep tails small: the viewer renders the whole text as one wrapped block, and much more
    // than this makes scrolling laggy.
    private const int TailBytes = 64 * 1024;

    public bool IsSupported => true;

    public IReadOnlyList<LogSource> Sources { get; } = new[]
    {
        new LogSource("bepinex", "BepInEx"),
        new LogSource("engine", "Engine"),
        new LogSource("logcat", "Logcat"),
    };

    private static string FilesDir()
    {
        return global::Android.App.Application.Context.GetExternalFilesDir(null)?.AbsolutePath
               ?? throw new IOException("External files directory is unavailable");
    }

    public string ReadLog(string id)
    {
        try
        {
            return id switch
            {
                "bepinex" => ReadTail(Path.Combine(FilesDir(), TargetGame, "BepInEx", "LogOutput.log")),
                "engine" => ReadTail(Path.Combine(FilesDir(), "Logs_past.txt")),
                "logcat" => ReadLogcat(),
                _ => $"Unknown log source: {id}",
            };
        }
        catch (Exception ex)
        {
            return "Failed to read log: " + ex.Message;
        }
    }

    private static string ReadTail(string path)
    {
        if (!File.Exists(path))
        {
            return $"(no log yet: {path})";
        }

        // FileShare.ReadWrite: the game process may still hold the file open for writing.
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var start = Math.Max(0, stream.Length - TailBytes);
        stream.Seek(start, SeekOrigin.Begin);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var text = reader.ReadToEnd();
        if (start > 0)
        {
            text = "… (truncated)\n" + text;
        }
        return string.IsNullOrWhiteSpace(text) ? "(log is empty)" : text;
    }

    private static string ReadLogcat()
    {
        // An app can read its own logs; the game's :fusion process shares our UID, so its
        // output (including AndroidRuntime crash stacks) is included. Filter to the tags that
        // matter for debugging (game/.NET console, engine, Java crash stacks, fatal native
        // aborts) — unfiltered logcat is mostly UI/input noise and lags the viewer. Merge
        // stderr into stdout (a full, unread stderr pipe deadlocks the child) and destroy the
        // process if it hangs (some ROMs block instead of denying log access).
        // No -t line cap: it counts lines BEFORE filtering, so recent UI noise would crowd out
        // the (filtered-in) game lines entirely.
        var builder = new Java.Lang.ProcessBuilder(new[]
        {
            "logcat", "-d", "-b", "main,crash", "-v", "time",
            "Fusion.NET:V", "FusionCore:V", "NativeLibraryManager:V", "ClassLoaderHooks:V",
            "AndroidRuntime:V", "libc:F", "*:S",
        });
        builder.RedirectErrorStream(true);
        var process = builder.Start()!;
        using var watchdog = new System.Threading.Timer(
            _ => { try { process.Destroy(); } catch { /* already exited */ } },
            null, dueTime: 8000, period: System.Threading.Timeout.Infinite);
        try
        {
            using var reader = new StreamReader(process.InputStream!);
            var text = reader.ReadToEnd();
            if (string.IsNullOrWhiteSpace(text))
            {
                return "(logcat is empty — this ROM may restrict app access to logs)";
            }
            text = FilterLogcat(text);
            if (text.Length > TailBytes)
            {
                text = "… (truncated)\n" + text[^TailBytes..];
            }
            return text;
        }
        finally
        {
            try { process.Destroy(); } catch { /* already exited */ }
        }
    }

    // The Fusion.NET tag carries the game's whole console (every Unity message, all at I
    // priority — the BepInEx severity is inside the text). The BepInEx tab already shows that
    // stream, so here keep only problems: warnings/errors/exceptions and their stack frames.
    // Lines from the other (low-volume) tags — engine, AndroidRuntime, libc — pass through.
    private static string FilterLogcat(string text)
    {
        var kept = new List<string>();
        foreach (var line in text.Split('\n'))
        {
            if (!line.Contains("Fusion.NET")
                || line.Contains("[Error") || line.Contains("[Warning") || line.Contains("[Fatal")
                || line.Contains("Exception") || line.Contains("   at "))
            {
                kept.Add(line);
            }
        }
        if (kept.Count > 500)
        {
            var dropped = kept.Count - 500;
            kept.RemoveRange(0, dropped);
            kept.Insert(0, $"… ({dropped} older lines truncated)");
        }
        var result = string.Join("\n", kept);
        return string.IsNullOrWhiteSpace(result)
            ? "(no warnings, errors or crashes logged)"
            : result;
    }
}
