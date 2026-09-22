using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public sealed class LoginView : ViewBase
{
    private readonly bool _returnToAccount;
    private readonly TextBox _username = new() { Watermark = Localization.Get("navigation.auth.username"), Width = 260 };
    private readonly TextBox _password = new() { Watermark = Localization.Get("navigation.auth.password"), PasswordChar = '*', Width = 260 };
    private readonly CheckBox _rememberMe = new() { Content = Localization.Get("navigation.auth.rememberMe") };
    private readonly TextBlock _error = new() { Foreground = Brushes.OrangeRed, IsVisible = false, TextWrapping = Avalonia.Media.TextWrapping.Wrap, MaxWidth = 260 };
    private readonly Button _loginButton = new() { Content = Localization.Get("navigation.auth.logIn"), HorizontalAlignment = HorizontalAlignment.Stretch };
    private bool _isBuilt;

    public LoginView(Navigator navigator, bool returnToAccount = false) : base(navigator)
    {
        _returnToAccount = returnToAccount;
    }

    public override Control Build()
    {
        if (!_isBuilt)
        {
            _loginButton.Click += async (_, _) => await SubmitAsync();
            _isBuilt = true;
        }

        Button createAccountLink = new()
        {
            Content = Localization.Get("navigation.auth.registerPrompt"),
            Background = AppTheme.SurfaceBrush,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        createAccountLink.Click += (_, _) => Nav.NavigateTo(new RegisterView(Nav));

        Image logo = new()
        {
            Source = Assets.LoadBitmap("logo.png"),
            Width = 256,
            Height = 256,
            Margin = new Thickness(0, 0, 0, 12),
        };

        StackPanel panel = new()
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 10,
            Children =
            {
                logo,
                new TextBlock { Text = Localization.Get("app.title"), Classes = { "page-title" }, HorizontalAlignment = HorizontalAlignment.Center },
                _username,
                _password,
                _rememberMe,
                _error,
                _loginButton,
                createAccountLink,
            },
        };

        return ViewsHelper.CreateCard(new Control[] { panel }, 360);
    }

    private async Task SubmitAsync()
    {
        _error.IsVisible = false;
        _loginButton.IsEnabled = false;

        try
        {
            TokenResponse? token = await BackendApi.LoginAsync(App.Backend, _username.Text?.Trim() ?? "", _password.Text ?? "", _rememberMe.IsChecked == true);
            if (token is null)
            {
                ShowError(Localization.Get("navigation.auth.logInFailedEmpty"));
                return;
            }

            await App.Session.SetSessionAsync(App.Backend, token, true);
            Nav.Reset(_returnToAccount ? new AccountView(Nav) : new HomeView(Nav));
        }
        catch (BackendException ex)
        {
            ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            ShowError(Localization.Get("navigation.auth.serverUnreachable", ex.Message));
        }
        finally
        {
            _loginButton.IsEnabled = true;
        }
    }

    private void ShowError(string message)
    {
        _error.Text = message;
        _error.IsVisible = true;
    }
}
