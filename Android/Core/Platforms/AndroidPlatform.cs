using Android.Content;
using Android.Content.PM;

namespace PolyModLauncher.Core;

public sealed class AndroidPlatform : IPlatform
{
    private const string ManifestPlatformKey = "android";
    private const string GamePackage = "air.com.midjiwan.polytopia";
    private const string EngineActivity = "com.unity3d.player.UnityPlayerActivity";
    private const string EngineProcessSuffix = ":fusion";
    private const string LauncherApkName = "PolyModLauncher-android-arm64.apk";

    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(5);

    private string? _pendingReleaseTag;

    public string ExecutableFilterName
    {
        get { return "Package"; }
    }

    public PlatformSubtype Subtype
    {
        get { return PlatformSubtype.None; }
    }

    public IReadOnlyList<string> ExecutableExtensions
    {
        get { return new[] { "apk" }; }
    }

    public bool IsMobile
    {
        get { return true; }
    }

    public bool CanPickGame
    {
        get { return false; }
    }

    public bool HasStoreLaunch
    {
        get { return false; }
    }

    public bool CanUpdateItself
    {
        get { return false; }
    }

    private static Context LauncherContext
    {
        get { return Application.Context; }
    }

    public string? FindGame()
    {
        return ReadGameVersion() is null ? null : GamePackage;
    }

    public string? GetGameFolder(string? executablePath)
    {
        string? filesFolder = LauncherContext.GetExternalFilesDir(null)?.AbsolutePath;
        return filesFolder is null ? null : Path.Combine(filesFolder, GamePackage);
    }

    public string GetUserFolder(string? executablePath)
    {
        return System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile);
    }

    public bool NeedsWindowsVersion(string? executablePath)
    {
        return false;
    }

    public Task SwitchToWindowsVersionAsync(string executablePath, IProgress<InstallProgress> progress)
    {
        return Task.CompletedTask;
    }

    public bool IsGameRunning(string? executablePath)
    {
        IList<ActivityManager.AppTask>? tasks = GetActivityManager()?.AppTasks;
        if (tasks is null)
            return false;

        return tasks.Any(task => task.TaskInfo?.TopActivity?.ClassName == EngineActivity);
    }

    public async Task StopGameAsync(string? executablePath)
    {
        int? processId = FindEngineProcessId();
        if (processId is null)
            return;

        Android.OS.Process.KillProcess(processId.Value);

        DateTime deadline = DateTime.UtcNow + StopTimeout;
        while (FindEngineProcessId() == processId && DateTime.UtcNow < deadline)
            await Task.Delay(100);
    }

    public void OpenUrl(string url)
    {
        StartActivity(new Intent(Intent.ActionView, Android.Net.Uri.Parse(url)));
    }

    public bool IsInstalled(string? executablePath)
    {
        return PolyModPlugin.IsInstalled(GetGameFolder(executablePath));
    }

    public string? GetInstalledPolyModVersion(string? executablePath)
    {
        return PolyModPlugin.GetInstalledVersion(GetGameFolder(executablePath));
    }

    public bool IsLoaderEnabled(string? executablePath)
    {
        return IsInstalled(executablePath);
    }

    public void SetLoaderEnabled(string? executablePath, bool enabled)
    {
    }

    public async Task PlayAsync(string executablePath)
    {
        if (Settings.IsPolyModDisabled || !IsInstalled(executablePath))
        {
            StartActivity(LauncherContext.PackageManager?.GetLaunchIntentForPackage(GamePackage)
                ?? throw new InvalidOperationException("Polytopia isn't installed."));
            return;
        }

        await StopGameAsync(executablePath);

        Intent intent = new();
        intent.SetClassName(LauncherContext, EngineActivity);
        StartActivity(intent);
    }

    public async Task<IReadOnlyList<PolyModVersion>> GetCompatibleVersionsAsync(string executablePath)
    {
        string gameVersion = ReadGameVersion()
            ?? throw new InvalidOperationException("Couldn't read the installed Polytopia version.");

        return await VersionManifest.GetCompatibleVersionsAsync(gameVersion, ManifestPlatformKey, Subtype, false);
    }

    public Task<string?> GetInstalledGameVersionAsync(string executablePath)
    {
        return Task.FromResult(ReadGameVersion());
    }

    public async Task InstallAsync(string executablePath, IProgress<InstallProgress> progress)
    {
        string gameFolder = GetRequiredGameFolder(executablePath);

        progress.Report(new InstallProgress(Localization.Get("install.preparing"), null));
        PolyModVersion selectedVersion = VersionManifest.SelectVersion(await GetCompatibleVersionsAsync(executablePath));

        await PolyModPlugin.InstallAsync(gameFolder, selectedVersion, progress);
        await PolyModPlugin.InstallAdditionalFilesAsync(gameFolder, selectedVersion, progress);
    }

    public async Task InstallPluginOnlyAsync(string executablePath, IProgress<InstallProgress> progress)
    {
        string gameFolder = GetRequiredGameFolder(executablePath);

        progress.Report(new InstallProgress(Localization.Get("install.preparing"), null));
        PolyModVersion selectedVersion = VersionManifest.SelectVersion(await GetCompatibleVersionsAsync(executablePath));
        await PolyModPlugin.InstallAsync(gameFolder, selectedVersion, progress);
    }

    public async Task UninstallAsync(string executablePath)
    {
        await StopGameAsync(executablePath);

        string gameFolder = GetRequiredGameFolder(executablePath);
        string[] folders = { "BepInEx", "dotnet", "Data_copy" };

        await Task.Run(() =>
        {
            foreach (string folder in folders)
            {
                string folderPath = Path.Combine(gameFolder, folder);
                if (Directory.Exists(folderPath))
                    Directory.Delete(folderPath, recursive: true);
            }
        });
    }

    public Task UninstallPluginOnlyAsync(string executablePath)
    {
        PolyModPlugin.Remove(GetRequiredGameFolder(executablePath));
        return Task.CompletedTask;
    }

    public async Task<string?> FindNewVersionAsync()
    {
        string? releaseTag = await LauncherReleases.FindNewReleaseTagAsync();
        if (releaseTag is null || !await LauncherReleases.HasAssetAsync(releaseTag, LauncherApkName))
            return null;

        _pendingReleaseTag = releaseTag;
        return LauncherReleases.GetVersion(releaseTag);
    }

    public Task ApplyUpdateAndRestartAsync()
    {
        if (_pendingReleaseTag is not null)
            OpenUrl(LauncherReleases.GetAssetUrl(_pendingReleaseTag, LauncherApkName));

        return Task.CompletedTask;
    }

    private string GetRequiredGameFolder(string executablePath)
    {
        return GetGameFolder(executablePath)
            ?? throw new InvalidOperationException("The storage of the launcher isn't available.");
    }

    private static string? ReadGameVersion()
    {
        try
        {
            return LauncherContext.PackageManager?.GetPackageInfo(GamePackage, (PackageInfoFlags)0)?.VersionName;
        }
        catch (PackageManager.NameNotFoundException)
        {
            return null;
        }
    }

    private static int? FindEngineProcessId()
    {
        string processName = LauncherContext.PackageName + EngineProcessSuffix;
        IList<ActivityManager.RunningAppProcessInfo>? processes = GetActivityManager()?.RunningAppProcesses;
        return processes?.FirstOrDefault(process => process.ProcessName == processName)?.Pid;
    }

    private static ActivityManager? GetActivityManager()
    {
        return LauncherContext.GetSystemService(Context.ActivityService) as ActivityManager;
    }

    private static void StartActivity(Intent intent)
    {
        intent.AddFlags(ActivityFlags.NewTask);
        LauncherContext.StartActivity(intent);
    }
}
