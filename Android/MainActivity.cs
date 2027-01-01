using Android.Content.PM;
using AndroidX.Core.View;
using Avalonia.Android;
using PolyModLauncher.Platforms;
using PolyModLauncher.UI;

namespace PolyModLauncher;

[Activity(
    Label = "PolyMod Launcher",
    Icon = "@drawable/icon",
    Theme = "@style/LauncherTheme",
    MainLauncher = true,
    Exported = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity<App>
{
    protected override void OnCreate(Android.OS.Bundle? savedInstanceState)
    {
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create);
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create);

        Platform.Configure(new AndroidPlatform());
        base.OnCreate(savedInstanceState);

        AppTheme.Changed += UpdateSystemBarIcons;
    }

    protected override void OnResume()
    {
        base.OnResume();
        UpdateSystemBarIcons();
    }

    protected override void OnDestroy()
    {
        AppTheme.Changed -= UpdateSystemBarIcons;
        base.OnDestroy();
    }

    private void UpdateSystemBarIcons()
    {
        if (Window is null)
            return;

        WindowInsetsControllerCompat controller = new(Window, Window.DecorView);
        controller.AppearanceLightStatusBars = !AppTheme.IsDark;
        controller.AppearanceLightNavigationBars = !AppTheme.IsDark;
    }
}
