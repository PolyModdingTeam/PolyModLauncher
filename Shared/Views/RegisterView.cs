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
    private readonly TextBox _username = new() { Watermark = Localization.Get("navigation.auth.username"), Width = 280 };
    private readonly TextBox _password = new() { Watermark = Localization.Get("navigation.auth.password"), PasswordChar = '*', Width = 280 };
    private readonly TextBox _confirmPassword = new() { Watermark = Localization.Get("navigation.auth.confirmPassword"), PasswordChar = '*', Width = 280 };
    private readonly TextBox _hcaptchaToken = new() { Watermark = Localization.Get("navigation.auth.hcaptchaToken"), Width = 280 };

    private readonly TextBlock _error = new() { Foreground = Brushes.OrangeRed, IsVisible = false, TextWrapping = TextWrapping.Wrap, MaxWidth = 280 };
    private readonly Button _registerButton = new() { Content = Localization.Get("navigation.auth.createAccount"), HorizontalAlignment = HorizontalAlignment.Stretch };

    public RegisterView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        _registerButton.Click += async (_, _) => await SubmitAsync();

        Button backToLogin = new()
        {
            Content = Localization.Get("navigation.auth.logInPrompt"),
            Background = AppTheme.SurfaceBrush,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        backToLogin.Click += (_, _) => Nav.NavigateTo(new LoginView(Nav));

        TextBlock captchaBlock = new()
        {
            Text = Localization.Get("navigation.auth.hcaptchaInstructions"),
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 280,
            FontSize = 11,
            Foreground = Brushes.Gray,
        };

        StackPanel panel = new()
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = Localization.Get("navigation.auth.createAccount"), Classes = { "page-title" }, HorizontalAlignment = HorizontalAlignment.Center },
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

        return ViewsHelper.CreateCard(new Control[] { panel }, 380);
    }

    private async Task SubmitAsync()
    {
        _error.IsVisible = false;

        if (_password.Text != _confirmPassword.Text)
        {
            ShowError(Localization.Get("navigation.auth.passwordsMismatch"));
            return;
        }

        if (string.IsNullOrWhiteSpace(_hcaptchaToken.Text))
        {
            ShowError(Localization.Get("navigation.auth.hcaptchaRequired"));
            return;
        }

        _registerButton.IsEnabled = false;

        try
        {
            RegisterRequest request = new()
            {
                Username = _username.Text?.Trim() ?? "",
                Password = _password.Text ?? "",
                HCaptchaResponse = _hcaptchaToken.Text ?? "",
            };

            TokenResponse? token = await App.Backend.PostAsync<RegisterRequest, TokenResponse>("register", request);
            if (token is null)
            {
                ShowError(Localization.Get("navigation.auth.registrationFailedEmpty"));
                return;
            }

            await App.Session.SetSessionAsync(App.Backend, token, true);
            Nav.Reset(new HomeView(Nav));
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
            _registerButton.IsEnabled = true;
        }
    }

    private void ShowError(string message)
    {
        _error.Text = message;
        _error.IsVisible = true;
    }
}
