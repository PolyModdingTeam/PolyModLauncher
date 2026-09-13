using Avalonia.Controls;
using Avalonia.Layout;

namespace PolyModLauncher.Core;

public sealed class ShellWindow : Window
{
    public ShellWindow(Navigator navigator)
    {
        Title = "PolyModLauncher";
        Width = 960;
        Height = 640;
        MinWidth = 640;
        MinHeight = 400;

        var backButton = new Button
        {
            Content = "\u2190 Back",
            Margin = new Avalonia.Thickness(8),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        backButton.Click += (_, _) =>
        {
            if (navigator.CanGoBack)
                navigator.GoBack();
        };

        var contentHost = new ContentControl
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
        };

        navigator.AttachHost(contentHost);

        var root = new DockPanel();
        DockPanel.SetDock(backButton, Dock.Top);
        root.Children.Add(backButton);
        root.Children.Add(contentHost);

        Content = root;
    }
}
