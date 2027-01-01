using Avalonia.Controls;
using Avalonia.Platform;

namespace PolyModLauncher.Core;

public sealed class ShellWindow : Window
{
    public ShellWindow(ShellView shell)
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
