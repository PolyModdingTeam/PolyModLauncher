using Avalonia.Controls;
using Avalonia.Layout;
using PolyModLauncher.Core;

namespace PolyModLauncher.Views;

public sealed class AccountView : ViewBase
{
    public AccountView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        var title = new TextBlock
        {
            Text = $"Logged in as ({App.Session.Username})",
            FontSize = 28,
            FontWeight = Avalonia.Media.FontWeight.Bold,
        };

        var logoutButton = new Button
        {
            Content = $"Log out",
            Padding = new Avalonia.Thickness(16, 8),
        };
        logoutButton.Click += (_, _) =>
        {
            App.Session.Clear(App.Backend);
            Nav.Reset(new LoginView(Nav));
        };

        var panel = new StackPanel
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 4,
        };
        panel.Children.Add(title);
        panel.Children.Add(logoutButton);

        return new Panel { Children = { panel } };
    }
}
