using Avalonia.Controls;
using Avalonia.Platform;
using PolyModLauncher.Core;

namespace PolyModLauncher.Views;

public sealed class MainWindow : Window
{
    public MainWindow(MainView shell)
    {
        Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://PolyModLauncher/Assets/icon.ico")));
        Title = Localization.Get("app.title");
        Width = 960;
        Height = 640;
        MinWidth = 640;
        MinHeight = 400;
        Content = shell;
    }

    public void BringToFront()
    {
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;

        Topmost = true;
        Topmost = false;
        Activate();
    }
}
