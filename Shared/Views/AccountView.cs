using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using PolyModLauncher.Core;
using PolyModLauncher.Net;
using PolyModLauncher.UI;
using PolyModLauncher.Views.Components;

namespace PolyModLauncher.Views;

public sealed class AccountView : ViewBase
{
    private readonly ContentControl _content = new();

    public AccountView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        return new ScrollViewer { Content = _content };
    }

    public override void OnShown()
    {
        _ = ShowAsync();
    }

    private async Task ShowAsync()
    {
        _content.Content = BuildPage(
            Localization.Get("account"),
            Localization.Get("account.loading"),
            new ProgressBar { IsIndeterminate = true });

        await App.EnsureSessionRestoredAsync();
        ShowCurrentPage();
    }

    private void ShowCurrentPage()
    {
        if (App.Session.IsLoggedIn)
        {
            _content.Content = BuildAccountPage();
            return;
        }

        LoginForm loginForm = new(ShowCurrentPage);
        _content.Content = BuildPage(Localization.Get("auth.logIn"), Localization.Get("auth.logInSubtitle"), loginForm.Build());
    }

    private Control BuildAccountPage()
    {
        MeResponse? account = App.Session.Me;
        string username = account?.Username ?? Localization.Get("account.defaultName");
        string plan = string.IsNullOrWhiteSpace(account?.Plan) ? Localization.Get("account.defaultPlan") : account.Plan;
        string role = string.IsNullOrWhiteSpace(account?.Role) ? Localization.Get("account.defaultRole") : account.Role;

        Image avatar = new() { Width = 54, Height = 54, Stretch = Stretch.UniformToFill };
        RemoteImages.Show(avatar, account?.Icon);

        StackPanel profile = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            Children =
            {
                avatar,
                new StackPanel
                {
                    Spacing = 2,
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        new TextBlock { Text = username, FontWeight = FontWeight.Bold, FontSize = 16 },
                        new TextBlock { Text = role, Foreground = AppTheme.MutedBrush },
                    },
                },
            },
        };

        StackPanel planInfo = new()
        {
            Spacing = 4,
            Children =
            {
                new TextBlock { Text = Localization.Get("account.planBilling"), Classes = { "eyebrow" } },
                new TextBlock { Text = plan, FontSize = 20, FontWeight = FontWeight.Bold },
                new TextBlock { Text = Localization.Get("account.subscriptionDescription"), Foreground = AppTheme.MutedBrush, TextWrapping = TextWrapping.Wrap },
            },
        };

        Button signOutButton = UiElements.CreateButton(Localization.Get("account.signOut"), () => _ = SignOutAsync(), "danger");
        signOutButton.HorizontalAlignment = HorizontalAlignment.Stretch;
        signOutButton.HorizontalContentAlignment = HorizontalAlignment.Center;

        StackPanel body = new()
        {
            Spacing = 20,
            Children = { profile, planInfo, signOutButton },
        };

        return BuildPage(Localization.Get("account"), Localization.Get("account.signedInAs", username), body);
    }

    private async Task SignOutAsync()
    {
        try
        {
            await BackendApi.LogoutAsync(App.Backend);
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[AccountView] Logout request failed: {exception.Message}");
        }

        App.Session.Clear(App.Backend);
        ShowCurrentPage();
    }

    private static Control BuildPage(string title, string subtitle, Control body)
    {
        TextBlock titleText = new()
        {
            Text = title,
            FontSize = 32,
            FontWeight = FontWeight.Bold,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        TextBlock subtitleText = new()
        {
            Text = subtitle,
            Foreground = AppTheme.MutedBrush,
            FontSize = 14,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center,
        };

        Border card = UiElements.CreateCard(new Control[] { body });
        card.Padding = new Thickness(24);

        return new StackPanel
        {
            MaxWidth = 400,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(28, 24),
            Spacing = 20,
            Children =
            {
                new StackPanel { Spacing = 6, Children = { titleText, subtitleText } },
                card,
            },
        };
    }
}
