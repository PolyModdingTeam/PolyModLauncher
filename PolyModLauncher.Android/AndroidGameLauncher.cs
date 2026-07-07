using System;
using Android.Content;
using PolyModLauncher.Services;

namespace PolyModLauncher.Android;

/// <summary>
/// Boots Polytopia + BepInEx via the embedded FusionCore engine. The engine's
/// UnityPlayerActivity runs in the ":fusion" process (see AndroidManifest) and does the
/// createPackageContext + BepInEx/dotnet/libunity extraction + hooks + Unity boot. We
/// start it by component name so no Java binding of the AAR is required.
///
/// BepInEx writes to /sdcard/FusionCore/&lt;pkg&gt;, so all-files access is required first;
/// if it is not granted we open the system settings screen and ask the user to retry.
/// (global:: qualifiers avoid the enclosing PolyModLauncher.Android namespace shadowing
/// the framework's Android.* namespaces.)
/// </summary>
public class AndroidGameLauncher : IGameLauncher
{
    private const string FusionActivity = "com.unity3d.player.UnityPlayerActivity";

    private readonly Context _context;

    public AndroidGameLauncher(Context context) => _context = context;

    public bool IsSupported => true;

    public void LaunchPolytopia()
    {
        if (!HasAllFilesAccess())
        {
            RequestAllFilesAccess();
            throw new InvalidOperationException(
                "Grant \"All files access\" to PolyMod Launcher, then tap Launch again.");
        }

        // Floating log bubble over the game (opt-in via the Debug toggle); lives in this
        // (launcher) process so it survives game crashes. Only asks for the overlay
        // permission when the toggle is on. Long-press the bubble to dismiss it.
        if (LauncherSettings.DebugOverlay && !LogOverlay.HasPermission(_context))
        {
            LogOverlay.RequestPermission(_context);
            throw new InvalidOperationException(
                "Grant \"Display over other apps\" for the floating log viewer, then tap Launch again.");
        }

        var intent = new Intent();
        intent.SetClassName(_context.PackageName!, FusionActivity);
        intent.AddFlags(ActivityFlags.NewTask);
        _context.StartActivity(intent);

        if (LauncherSettings.DebugOverlay)
        {
            LogOverlay.Show(_context);
        }
        else
        {
            LogOverlay.Hide();
        }
    }

    private static bool HasAllFilesAccess()
        => !OperatingSystem.IsAndroidVersionAtLeast(30)
           || global::Android.OS.Environment.IsExternalStorageManager;

    private void RequestAllFilesAccess()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(30))
            return;

        var intent = new Intent(
            global::Android.Provider.Settings.ActionManageAppAllFilesAccessPermission,
            global::Android.Net.Uri.Parse("package:" + _context.PackageName));
        intent.AddFlags(ActivityFlags.NewTask);
        _context.StartActivity(intent);
    }
}
