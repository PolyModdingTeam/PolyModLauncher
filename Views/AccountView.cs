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
    private readonly WrapPanel _modsGrid = new()
    {
        Orientation = Orientation.Horizontal,
        ItemWidth = 290,
        ItemHeight = 300,
        HorizontalAlignment = HorizontalAlignment.Left,
    };
    private TextBlock _modsStatus = new();

    public AccountView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        _modsGrid.Children.Clear();
        _modsStatus = new TextBlock { Text = "Loading your mods...", Foreground = AppTheme.MutedBrush };

        Grid content = new()
        {
            ColumnDefinitions = new ColumnDefinitions("280, 24, *"),
            Margin = new Thickness(28),
        };
        Control sidebar = BuildSidebar();
        Grid.SetColumn(sidebar, 0);
        Grid.SetColumn(_modsGrid, 2);
        content.Children.Add(sidebar);
        content.Children.Add(_modsGrid);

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
        try
        {
            List<Mod>? mods = await BackendApi.GetMyModsAsync(App.Backend);
            PopulateMods(mods);
        }
        catch (Exception exception)
        {
            _modsStatus.Text = $"Failed to load your mods: {exception.Message}";
            _modsGrid.Children.Add(_modsStatus);
        }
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

        Button uploadButton = ViewsHelper.CreateButton("+ Upload New Mod", () => Nav.NavigateTo(new UploadModView(Nav)), "primary");
        Button adminButton = ViewsHelper.CreateButton("Admin panel", () => { });
        Button logoutButton = ViewsHelper.CreateButton("Sign out", async () => await LogoutAsync());
        logoutButton.Classes.Add("danger");

        return new StackPanel
        {
            Spacing = 12,
            Children =
            {
                ViewsHelper.CreateCard(new Control[] { new TextBlock { Text = "Profile", Classes = { "eyebrow" } }, profile }),
                ViewsHelper.CreateCard(new Control[] { new TextBlock { Text = "Plan & Billing", Classes = { "eyebrow" } }, new TextBlock { Text = plan, FontSize = 20, FontWeight = FontWeight.Bold }, new TextBlock { Text = "Your current subscription plan.", Foreground = AppTheme.MutedBrush, TextWrapping = TextWrapping.Wrap } }),
                ViewsHelper.CreateCard(new Control[] { new TextBlock { Text = "Administration", Classes = { "eyebrow" } }, adminButton }),
                ViewsHelper.CreateCard(new Control[] { new TextBlock { Text = "Security", Classes = { "eyebrow" } }, logoutButton }),
                uploadButton,
            },
        };
    }

    private void PopulateMods(List<Mod>? mods)
    {
        _modsGrid.Children.Clear();
        if (mods is null || mods.Count == 0)
        {
            _modsGrid.Children.Add(new TextBlock { Text = "You haven't uploaded any mods yet", Foreground = AppTheme.MutedBrush });
            return;
        }

        foreach (Mod mod in mods)
            _modsGrid.Children.Add(CreateModCard(mod));
    }

    private Control CreateModCard(Mod mod)
    {
        Image preview = new() { Height = 150, Stretch = Stretch.UniformToFill };
        ViewsHelper.FetchImage(preview, mod.PreviewUrl);
        Button edit = ViewsHelper.CreateButton("Edit", () => Nav.NavigateTo(new ModView(Nav, mod)), "outline");
        Button update = ViewsHelper.CreateButton("Update", () => Nav.NavigateTo(new UploadModView(Nav)), "primary");
        StackPanel actions = new() { Orientation = Orientation.Horizontal, Spacing = 8, Children = { edit, update } };

        return ViewsHelper.CreateCard(new Control[]
        {
            preview,
            new TextBlock { Text = mod.Name, FontWeight = FontWeight.Bold },
            new TextBlock { Text = $"{mod.DownloadsCount} downloads", Foreground = AppTheme.MutedBrush },
            ViewsHelper.CreateTagRow(mod.Tags),
            new TextBlock { Text = mod.Description ?? "No description provided.", Foreground = AppTheme.MutedBrush, TextWrapping = TextWrapping.Wrap, MaxHeight = 42 },
            actions,
        }, 270);
    }

    private async Task LogoutAsync()
    {
        MessageResponse? response = await BackendApi.LogoutAsync(App.Backend);
        if (response is null) return;
        App.Session.Clear(App.Backend);
        Nav.Reset(new LoginView(Nav));
    }
}
