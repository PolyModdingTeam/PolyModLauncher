using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public sealed class RegisterView : ViewBase
{
    private readonly TextBox _username = new() { Watermark = "Username", Width = 280 };
    private readonly TextBox _password = new() { Watermark = "Password", PasswordChar = '*', Width = 280 };
    private readonly TextBox _confirmPassword = new() { Watermark = "Confirm password", PasswordChar = '*', Width = 280 };
    private readonly TextBox _hcaptchaToken = new() { Watermark = "hCaptcha token", Width = 280 };

    private readonly TextBlock _error = new() { Foreground = Brushes.OrangeRed, IsVisible = false, TextWrapping = TextWrapping.Wrap, MaxWidth = 280 };
    private readonly Button _registerButton = new() { Content = "Create account", HorizontalAlignment = HorizontalAlignment.Stretch };

    public RegisterView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        _registerButton.Click += async (_, _) => await SubmitAsync();

        var backToLogin = new Button
        {
            Content = "Already have an account? Log in",
            Background = Brushes.Transparent,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        backToLogin.Click += (_, _) => Nav.NavigateTo(new LoginView(Nav));

        var captchaBlock = new TextBlock
        {
            Text = "i need to implement fucking captcha bro",
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 280,
            FontSize = 11,
            Foreground = Brushes.Gray,
        };

        var panel = new StackPanel
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = "Create account", FontSize = 26, FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center },
                _username,
                _password,
                _confirmPassword,
                _hcaptchaToken,
                captchaBlock,
                _error,
                _registerButton,
                backToLogin,
            },
        };

        return new Panel { Children = { panel } };
    }

    private async Task SubmitAsync()
    {
        _error.IsVisible = false;

        if (_password.Text != _confirmPassword.Text)
        {
            ShowError("Passwords dont match");
            return;
        }

        if (string.IsNullOrWhiteSpace(_hcaptchaToken.Text))
        {
            ShowError("hCaptcha token is required"); // TODO
            return;
        }

        _registerButton.IsEnabled = false;

        try
        {
            var request = new RegisterRequest
            {
                Username = _username.Text?.Trim() ?? "",
                Password = _password.Text ?? "",
                HCaptchaResponse = _hcaptchaToken.Text ?? "",
            };

            var token = await App.Backend.PostAsync<RegisterRequest, TokenResponse>("register", request);
            if (token is null)
            {
                ShowError("Registration failed: empty response from server.");
                return;
            }

            App.Session.SetSession(App.Backend, token.AccessToken, token.Username, persist: true);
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
            _registerButton.IsEnabled = true;
        }
    }

    private void ShowError(string message)
    {
        _error.Text = message;
        _error.IsVisible = true;
    }
}
