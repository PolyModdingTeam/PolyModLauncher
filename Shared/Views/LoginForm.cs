using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public sealed class LoginForm
{
    private const string RegisterUrl = "https://polymod.dev/register";

    private readonly Action _onSignedIn;
    private readonly TextBox _username = new() { Watermark = Localization.Get("auth.username") };
    private readonly TextBox _password = new() { Watermark = Localization.Get("auth.password"), PasswordChar = '*' };
    private readonly CheckBox _rememberMe = new() { Content = Localization.Get("auth.rememberMe"), IsChecked = true };
    private readonly TextBlock _error = new() { Foreground = AppTheme.DangerBrush, IsVisible = false, TextWrapping = TextWrapping.Wrap };
    private readonly Button _loginButton = new()
    {
        Content = Localization.Get("auth.logIn"),
        Classes = { "primary" },
        HorizontalAlignment = HorizontalAlignment.Stretch,
        HorizontalContentAlignment = HorizontalAlignment.Center,
    };

    public LoginForm(Action onSignedIn)
    {
        _onSignedIn = onSignedIn;
    }

    public Control Build()
    {
        _loginButton.Click += async (_, _) => await SubmitAsync();
        _username.KeyDown += OnKeyDown;
        _password.KeyDown += OnKeyDown;

        Button registerButton = ViewsHelper.CreateButton(Localization.Get("auth.registerPrompt"), OpenRegisterPage);
        registerButton.HorizontalAlignment = HorizontalAlignment.Center;
        registerButton.Content = new TextBlock
        {
            Text = Localization.Get("auth.registerPrompt"),
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
        };

        return new StackPanel
        {
            Spacing = 12,
            Children = { _username, _password, _rememberMe, _error, _loginButton, registerButton },
        };
    }

    private static void OpenRegisterPage()
    {
        try
        {
            Platforms.Current.OpenUrl(RegisterUrl);
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[LoginForm] Couldn't open {RegisterUrl}: {exception.Message}");
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.Key == Key.Enter && _loginButton.IsEnabled)
            _ = SubmitAsync();
    }

    private async Task SubmitAsync()
    {
        _error.IsVisible = false;

        string username = _username.Text?.Trim() ?? "";
        string password = _password.Text ?? "";
        if (username == "" || password == "")
        {
            ShowError(Localization.Get("auth.fieldsRequired"));
            return;
        }

        _loginButton.IsEnabled = false;

        try
        {
            bool rememberMe = _rememberMe.IsChecked == true;
            TokenResponse? token = await BackendApi.LoginAsync(App.Backend, username, password, rememberMe);
            if (token is null)
            {
                ShowError(Localization.Get("auth.logInFailedEmpty"));
                return;
            }

            await App.Session.SetSessionAsync(App.Backend, token, rememberMe);
            _onSignedIn();
        }
        catch (BackendException exception)
        {
            ShowError(exception.Message);
        }
        catch (Exception exception)
        {
            ShowError(Localization.Get("auth.serverUnreachable", exception.Message));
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
