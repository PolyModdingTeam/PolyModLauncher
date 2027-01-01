using Android.Content;
using Android.Content.PM;
using PolyModLauncher.Core;
using PolyModLauncher.Installation;
using PolyModLauncher.PolyMod;
using PolyModLauncher.Updates;

namespace PolyModLauncher.Platforms;

public sealed class AndroidPlatform : IPlatform
{
    private const string ManifestPlatformKey = "android";
    private const string GooglePlayPackage = "air.com.midjiwan.polytopia";
    private const string EpicPackage = "com.midjiwan.polytopia.epic";
    private const string EngineActivity = "com.unity3d.player.UnityPlayerActivity";
    private const string EngineProcessSuffix = ":fusion";
    private const string EnginePreferences = "fusion";
    private const string TargetGameKey = "target_game";
    private const string LauncherApkName = "PolyModLauncher-android-arm64.apk";

    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(5);

    private static readonly InstalledGame[] KnownGames =
    {
        new(GooglePlayPackage, "Google Play"),
        new(EpicPackage, "Epic Games"),
    };

    private string? _pendingReleaseTag;

    public string ExecutableFilterName
    {
        get { return "Package"; }
    }

    public GameStore Store
    {
        get { return GetStore(Settings.ExecutablePath); }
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

    public IReadOnlyList<InstalledGame> FindGames()
    {
        return KnownGames.Where(game => ReadGameVersion(game.ExecutablePath) is not null).ToList();
    }

    public string? FindGame()
    {
        IReadOnlyList<InstalledGame> games = FindGames();
        if (games.Count == 0)
            return null;

        bool isSelectedInstalled = games.Any(game => game.ExecutablePath == Settings.ExecutablePath);
        return isSelectedInstalled ? Settings.ExecutablePath : games[0].ExecutablePath;
    }

    public string? GetGameFolder(string? executablePath)
    {
        string? filesFolder = LauncherContext.GetExternalFilesDir(null)?.AbsolutePath;
        if (filesFolder is null || string.IsNullOrWhiteSpace(executablePath))
            return null;

        return Path.Combine(filesFolder, executablePath);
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

    public bool IsPolyModInstalled(string? executablePath)
    {
        return PolyModPlugin.IsInstalled(GetGameFolder(executablePath));
    }

    public string? GetInstalledPolyModVersion(string? executablePath)
    {
        return PolyModPlugin.GetInstalledVersion(GetGameFolder(executablePath));
    }

    public bool IsLoaderEnabled(string? executablePath)
    {
        return IsPolyModInstalled(executablePath);
    }

    public void SetLoaderEnabled(string? executablePath, bool enabled)
    {
    }

    public async Task StartGameAsync(string executablePath)
    {
        if (Settings.IsPolyModDisabled || !IsPolyModInstalled(executablePath))
        {
            StartActivity(LauncherContext.PackageManager?.GetLaunchIntentForPackage(executablePath)
                ?? throw new InvalidOperationException("Polytopia isn't installed."));
            return;
        }

        await StopGameAsync(executablePath);
        SaveTargetGame(executablePath);

        Intent intent = new();
        intent.SetClassName(LauncherContext, EngineActivity);
        StartActivity(intent);
    }

    public async Task<IReadOnlyList<PolyModVersion>> GetCompatibleVersionsAsync(string executablePath)
    {
        string gameVersion = ReadGameVersion(executablePath)
            ?? throw new InvalidOperationException("Couldn't read the installed Polytopia version.");

        return await PolyModVersions.GetCompatibleVersionsAsync(
            gameVersion, ManifestPlatformKey, GetStore(executablePath), false);
    }

    public Task<string?> GetGameVersionAsync(string executablePath)
    {
        return Task.FromResult(ReadGameVersion(executablePath));
    }

    public async Task InstallPolyModAsync(string executablePath, IProgress<InstallProgress> progress)
    {
        string gameFolder = GetRequiredGameFolder(executablePath);

        progress.Report(new InstallProgress(Localization.Get("install.preparing"), null));
        PolyModVersion selectedVersion = PolyModVersions.SelectVersion(await GetCompatibleVersionsAsync(executablePath));

        await PolyModPlugin.InstallAsync(gameFolder, selectedVersion, progress);
        await PolyModPlugin.InstallAdditionalFilesAsync(gameFolder, selectedVersion, progress);
    }

    public async Task InstallPluginOnlyAsync(string executablePath, IProgress<InstallProgress> progress)
    {
        string gameFolder = GetRequiredGameFolder(executablePath);

        progress.Report(new InstallProgress(Localization.Get("install.preparing"), null));
        PolyModVersion selectedVersion = PolyModVersions.SelectVersion(await GetCompatibleVersionsAsync(executablePath));
        await PolyModPlugin.InstallAsync(gameFolder, selectedVersion, progress);
    }

    public async Task UninstallPolyModAsync(string executablePath)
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

    public async Task<string?> FindLauncherUpdateAsync()
    {
        string? releaseTag = await LauncherReleases.FindNewReleaseTagAsync();
        if (releaseTag is null || !await LauncherReleases.HasAssetAsync(releaseTag, LauncherApkName))
            return null;

        _pendingReleaseTag = releaseTag;
        return LauncherReleases.GetVersion(releaseTag);
    }

    public Task InstallLauncherUpdateAsync()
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

    private static GameStore GetStore(string? packageName)
    {
        return packageName == EpicPackage ? GameStore.Epic : GameStore.None;
    }

    private static void SaveTargetGame(string packageName)
    {
        LauncherContext.GetSharedPreferences(EnginePreferences, FileCreationMode.Private)?
            .Edit()?
            .PutString(TargetGameKey, packageName)?
            .Commit();
    }

    private static string? ReadGameVersion(string packageName)
    {
        try
        {
            return LauncherContext.PackageManager?.GetPackageInfo(packageName, (PackageInfoFlags)0)?.VersionName;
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
