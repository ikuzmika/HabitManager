
namespace HabitManager.App;

public sealed class LoginPage : ContentPage
{
    private readonly Entry _email = new()
    {
        Placeholder = "Email",
        Keyboard = Keyboard.Email
    };

    private readonly Entry _password = new()
    {
        Placeholder = "Password",
        IsPassword = true
    };

    private readonly Button _signIn = new() { Text = "Sign in" };
    private readonly Label _error = new() { IsVisible = false };

    private bool _resumeChecked;

    public LoginPage()
    {
        Title = "Sign in";
        _signIn.Clicked += OnSignInClicked;

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(24, 48),
                Spacing = 12,
                Children =
                {
                    new Label { Text = "Habit Manager", FontSize = 28 },
                    _email,
                    _password,
                    _error,
                    _signIn
                }
            }
        };
    }

    private async void OnSignInClicked(object? sender, EventArgs e)
    {
        var email = _email.Text?.Trim();
        var password = _password.Text;

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrEmpty(password))
        {
            ShowError("Enter your email and password.");
            return;
        }

        _error.IsVisible = false;
        _signIn.IsEnabled = false;
        _signIn.Text = "Signing in…";

        try
        {
            await App.ApiClient.LoginAsync(email, password);
            _password.Text = string.Empty;

            await OpenHabitsAsync();
        }
        catch (InvalidOperationException ex)
        {
            ShowError(ex.Message);
        }
        finally
        {
            _signIn.Text = "Sign in";
            _signIn.IsEnabled = true;
        }
    }

    private Task OpenHabitsAsync()
    {
        if (Window is { } window)
        {
            window.Page = new AppShell();
        }

        return Task.CompletedTask;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_resumeChecked)
            return;

        _resumeChecked = true;

        try
        {
            var nickname = await App.ApiClient.ResumeOfflineSessionAsync();

            if (nickname is null)
                return;

            App.ApiClient.RestoreDisplayName(nickname);

            await OpenHabitsAsync();
        }
        catch (Exception ex)
        {
            App.ApiClient.ForgetOfflineSession();
            App.HabitService.ClearSessionView();

            await DisplayAlertAsync(
                "Unable to restore session",
                ex.Message,
                "OK");
        }
    }

    private void ShowError(string message)
    {
        _error.Text = message;
        _error.IsVisible = true;
    }
}
