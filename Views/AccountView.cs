using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using PolyModLauncher.Core;

namespace PolyModLauncher.Views;

public sealed class AccountView : ViewBase
{
    public AccountView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {

        var dashboardTextBlock = new TextBlock
        {
            Text = $"Account Dashboard",
            FontSize = 28,
            FontWeight = Avalonia.Media.FontWeight.Bold,
        };

        var accountIconImage = new Image
        {
            Height = 160,
            Width = 300,
            Stretch = Stretch.UniformToFill,
        };

        var accountCardBorder = new Border
        {
            Background = Brushes.White,
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(16),
            Width = 300,
            BoxShadow = BoxShadows.Parse("0 2 8 0 #22000000"),
            Child = new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    accountIconImage,
                    new TextBlock { Text = App.Session.Me!.Username, FontWeight = Avalonia.Media.FontWeight.SemiBold },
                }
            }
        };

        var planBillingBorder = new Border
        {
            Background = Brushes.White,
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(16),
            Width = 300,
            BoxShadow = BoxShadows.Parse("0 2 8 0 #22000000"),
            Child = new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    new TextBlock { Text = "Plan & Billing", FontSize = 20, FontWeight = Avalonia.Media.FontWeight.Bold },
                    new TextBlock { Text = App.Session.Me!.Plan, FontWeight = Avalonia.Media.FontWeight.SemiBold },
                }
            }
        };

        var adminButton = new Button
        {
            Content = "Admin Panel",
            Padding = new Avalonia.Thickness(16, 8),
        };
        adminButton.Click += (_, _) =>
        {
            // TODO
        };

        var administrationBorder = new Border
        {
            Background = Brushes.White,
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(16),
            Width = 300,
            BoxShadow = BoxShadows.Parse("0 2 8 0 #22000000"),
            Child = new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    new TextBlock { Text = "Administration", FontSize = 20, FontWeight = Avalonia.Media.FontWeight.Bold },
                    adminButton
                }
            }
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

        var securityBorder = new Border
        {
            Background = Brushes.White,
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(16),
            Width = 300,
            BoxShadow = BoxShadows.Parse("0 2 8 0 #22000000"),
            Child = new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    new TextBlock { Text = "Security", FontSize = 20, FontWeight = Avalonia.Media.FontWeight.Bold },
                    logoutButton
                }
            }
        };

        var stackPanel = new StackPanel
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Spacing = 6,
            Margin = new Avalonia.Thickness(12),
        };

        stackPanel.Children.Add(dashboardTextBlock);
        stackPanel.Children.Add(accountCardBorder);
        stackPanel.Children.Add(planBillingBorder);
        stackPanel.Children.Add(administrationBorder);
        stackPanel.Children.Add(securityBorder);
        LoadImage(accountIconImage, App.Session.Me.IconUrl);

        var root = new ScrollViewer { Content = stackPanel };
        return root;
    }


    private static async void LoadImage(Image target, string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;

        try
        {
            var bytes = await App.Backend.GetBytesAsync(url);
            using var stream = new MemoryStream(bytes);
            target.Source = new Bitmap(stream);
        }
        catch(Exception ex)
        {
            Console.WriteLine($"[Account] Failed to load '{url}': {ex}");
        }
    }
}
