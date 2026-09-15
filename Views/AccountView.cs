using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public sealed class AccountView : ViewBase
{
    private readonly StackPanel _myModsPanel = new()
    {
        Orientation = Orientation.Vertical,
        HorizontalAlignment = HorizontalAlignment.Right,
        VerticalAlignment = VerticalAlignment.Top,
        Spacing = 6,
        Margin = new Avalonia.Thickness(12),
    };

    public AccountView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        var header = BuildHeader();
        var leftColumn = BuildLeftColumn();
        var rightColumn = BuildRightColumn();

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("360,24,*") };
        Grid.SetColumn(leftColumn, 0);
        Grid.SetColumn(rightColumn, 2);
        grid.Children.Add(leftColumn);
        grid.Children.Add(rightColumn);

        var page = new StackPanel
        {
            Spacing = 20,
            Margin = new Thickness(28),
            Children = { header, grid },
        };

        return new Border
        {
            Child = new ScrollViewer { Content = page },
        };
    }

    public override async void OnShown()
    {
        try
        {
            var mods = await BackendApi.GetMyModsAsync(App.Backend);
            PopulateMyMods(mods);
        }
        catch (Exception ex)
        {
            _myModsPanel.Children.Add(new TextBlock { Text = $"Failed to load your mods: {ex.Message}" });
        }
    }

    private Control BuildRightColumn()
    {
        _myModsPanel.Children.Add(new TextBlock { Text = "Loading your mods..." });
        return _myModsPanel;
    }

    private void PopulateMyMods(List<Mod>? mods)
    {
        _myModsPanel.Children.Clear();

        if (mods is null || mods.Count == 0)
        {
            _myModsPanel.Children.Add(new TextBlock { Text = "You haven't uploaded any mods yet" });
            return;
        }

        foreach (var mod in mods)
        {
            _myModsPanel.Children.Add(new TextBlock { Text = mod.Name });
        }
    }

    private Control BuildLeftColumn()
    {
        var planBillingBorder = new Border
        {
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
        logoutButton.Click += async (_, _) =>
        {
            var MessageResponse = await BackendApi.LogoutAsync(App.Backend);
            if (MessageResponse is null)
            {
                return;
            }

            App.Session.Clear(App.Backend);
            Nav.Reset(new LoginView(Nav));
        };

        var securityBorder = new Border
        {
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

        stackPanel.Children.Add(planBillingBorder);
        stackPanel.Children.Add(administrationBorder);
        stackPanel.Children.Add(securityBorder);
        return stackPanel;
    }

    private Control BuildHeader()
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

        LoadImage(accountIconImage, App.Session.Me.IconUrl);

        return new StackPanel
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Spacing = 12,
            Children = { dashboardTextBlock, accountCardBorder },
        };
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
