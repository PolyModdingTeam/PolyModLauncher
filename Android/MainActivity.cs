using Android.App;
using Android.Content.PM;
using Avalonia.Android;

namespace PolyModLauncher;

[Activity(
    Label = "PolyModLauncher",
    MainLauncher = true,
    Exported = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity<App>
{
    protected override void OnCreate(Android.OS.Bundle? savedInstanceState)
    {
        AndroidPlatformConfiguration.Configure();
        base.OnCreate(savedInstanceState);
    }
}