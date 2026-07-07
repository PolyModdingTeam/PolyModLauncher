using Android.App;
using Android.Content.PM;
using Android.OS;
using Avalonia.Android;
using PolyModLauncher.Services;

namespace PolyModLauncher.Android;

[Activity(
    Label = "PolyMod Launcher",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/Icon",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        // Wire the platform services so the shared UI can boot the game and manage mods.
        GameLauncher.Current = new AndroidGameLauncher(this);
        ModManager.Current = new AndroidModManager();
        LogViewer.Current = new AndroidLogViewer();
        base.OnCreate(savedInstanceState);
    }
}
