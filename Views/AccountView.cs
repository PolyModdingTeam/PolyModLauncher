using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public sealed class AccountView : ViewBase
{
    public AccountView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {

        Grid content = new()
        {
            ColumnDefinitions = new ColumnDefinitions("280, 24, *"),
            Margin = new Thickness(28),
        };
        Control sidebar = BuildSidebar();
        content.Children.Add(sidebar);

        StackPanel main = new()
        {
            Spacing = 18,
            MaxWidth = 1040,
            HorizontalAlignment = HorizontalAlignment.Center,
            Children =
            {
                new TextBlock { Text = "Account Dashboard", Classes = { "page-title" } },
                new TextBlock { Text = $"Launcher {App.Version}", Foreground = AppTheme.MutedBrush },
                new Border { Child = content },
            },
        };
        return new ScrollViewer { Content = main };
    }

    public override async void OnShown()
    {
    }

    private Control BuildSidebar()
    {
        AuthSession.MeResponse? account = App.Session.Me;
        string username = account?.Username ?? "Account";
        string plan = account?.Plan ?? "Free";

        Image avatar = new()
        {
            Width = 54,
            Height = 54,
            Stretch = Stretch.UniformToFill,
        };
        ViewsHelper.FetchImage(avatar, account?.IconUrl);

        StackPanel profile = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            Children =
            {
                avatar,
                new StackPanel { Spacing = 2, Children = { new TextBlock { Text = username, FontWeight = FontWeight.Bold }, new TextBlock { Text = account?.Role ?? "Member", Foreground = AppTheme.MutedBrush } } },
            },
        };

        Button logoutButton = ViewsHelper.CreateButton("Sign out", async () => await LogoutAsync());
        logoutButton.Classes.Add("danger");

        StackPanel stackPanel = new()
        {
            Spacing = 12,
            Children =
            {
                ViewsHelper.CreateCard(new Control[] { new TextBlock { Text = "Profile", Classes = { "eyebrow" } }, profile }),
                ViewsHelper.CreateCard(new Control[] { new TextBlock { Text = "Plan & Billing", Classes = { "eyebrow" } }, new TextBlock { Text = plan, FontSize = 20, FontWeight = FontWeight.Bold }, new TextBlock { Text = "Your current subscription plan.", Foreground = AppTheme.MutedBrush, TextWrapping = TextWrapping.Wrap } }),
                ViewsHelper.CreateCard(new Control[] { new TextBlock { Text = "Security", Classes = { "eyebrow" } }, logoutButton }),
            },
        };

        // Button adminButton = ViewsHelper.CreateButton("Admin panel", () => { });
        // Border adminCardBorder = ViewsHelper.CreateCard(new Control[] { new TextBlock { Text = "Administration", Classes = { "eyebrow" } }, adminButton });
        // stackPanel.Children.Add(adminCardBorder);
        // Button uploadButton = ViewsHelper.CreateButton("+ Upload New Mod", () => Nav.NavigateTo(new UploadModView(Nav)), "primary");
        // stackPanel.Children.Add(uploadButton);
        return stackPanel;
    }

    private async Task LogoutAsync()
    {
        MessageResponse? response = await BackendApi.LogoutAsync(App.Backend);
        if (response is null) return;
        App.Session.Clear(App.Backend);
        Nav.Reset(new LoginView(Nav));
    }
}
