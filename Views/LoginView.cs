using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public sealed class LoginView : ViewBase, IChromeless
{
    private readonly TextBox _username = new() { Watermark = "Username", Width = 260 };
    private readonly TextBox _password = new() { Watermark = "Password", PasswordChar = '*', Width = 260 };
    private readonly CheckBox _rememberMe = new() { Content = "Remember me" };
    private readonly TextBlock _error = new() { Foreground = Brushes.OrangeRed, IsVisible = false, TextWrapping = Avalonia.Media.TextWrapping.Wrap, MaxWidth = 260 };
    private readonly Button _loginButton = new() { Content = "Log in", HorizontalAlignment = HorizontalAlignment.Stretch };

    public LoginView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        _loginButton.Click += async (_, _) => await SubmitAsync();

        var createAccountLink = new Button
        {
            Content = "Don't have an account? Register",
            Background = Brushes.Transparent,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        createAccountLink.Click += (_, _) => Nav.NavigateTo(new RegisterView(Nav));

        var logo = new Image
        {
            Source = Assets.LoadBitmap("logo.png"),
            Width = 256,
            Height = 256,
            Margin = new Thickness(0, 0, 0, 12),
        };

        var panel = new StackPanel
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 10,
            Children =
            {
                logo,
                new TextBlock { Text = "PolyMod Launcher", FontSize = 26, FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center },
                _username,
                _password,
                _rememberMe,
                _error,
                _loginButton,
                createAccountLink,
            },
        };

        return new Panel { Children = { panel } };
    }

    private async Task SubmitAsync()
    {
        _error.IsVisible = false;
        _loginButton.IsEnabled = false;

        try
        {
            var request = new LoginRequest
            {
                Username = _username.Text?.Trim() ?? "",
                Password = _password.Text ?? "",
                RememberMe = _rememberMe.IsChecked == true,
            };

            var token = await App.Backend.PostAsync<LoginRequest, TokenResponse>("login", request);
            if (token is null)
            {
                ShowError("Login failed: empty response from server.");
                return;
            }

            App.Session.SetSession(App.Backend, token.AccessToken, token.Username, persist: request.RememberMe);
            Nav.Reset(new HomeView(Nav));
        }
        catch (BackendException ex)
        {
            ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            ShowError($"Couldn't reach the server: {ex.Message}");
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
