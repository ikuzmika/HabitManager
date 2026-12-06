using System.Net.Http;
using System.Text.RegularExpressions;
using HabitManager.App.Services;

namespace HabitManager.App;

public sealed partial class LoginPage : ContentPage
{
    private bool _resumeChecked;
    private bool _isBusy;

    public LoginPage()
    {
        InitializeComponent();

        UpdateAccentSelection();
    }
    
    public LoginPage(string? email) : this()
    {
        EmailEntry.Text = email;
    }

    // Responsive layout

    private void OnLoginSizeChanged(
        object? sender,
        EventArgs e)
    {
        if (LoginContent is null ||
            LoginViewport is null ||
            sender is not ScrollView scrollView)
        {
            return;
        }

        double availableWidth = scrollView.Width - 40;

        if (availableWidth > 0)
        {
            LoginContent.WidthRequest =
                Math.Min(420, availableWidth);
        }

        if (scrollView.Height > 0)
        {
            LoginViewport.MinimumHeightRequest =
                scrollView.Height;
        }
    }

    // Session restoration

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        AccentPickerOverlay.IsVisible = false;

        UpdateAccentSelection();

        if (_resumeChecked)
        {
            return;
        }

        _resumeChecked = true;

        SetBusy(true, "Restoring session…");

        try
        {
            var nickname =
                await App.ApiClient.ResumeOfflineSessionAsync();

            if (nickname is null)
            {
                return;
            }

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
        finally
        {
            SetBusy(false);
        }
    }

    // Input validation

    private void OnFormTextChanged(
        object? sender,
        TextChangedEventArgs e)
    {
        ClearError();
    }

    private void OnEmailCompleted(
        object? sender,
        EventArgs e)
    {
        if (!_isBusy)
        {
            PasswordEntry.Focus();
        }
    }

    private void ClearError()
    {
        if (ErrorLabel is null)
        {
            return;
        }

        ErrorLabel.Text = string.Empty;
        ErrorLabel.IsVisible = false;
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }

    // Password visibility

    private void OnPasswordVisibilityClicked(
        object? sender,
        EventArgs e)
    {
        if (_isBusy)
        {
            return;
        }

        PasswordEntry.IsPassword =
            !PasswordEntry.IsPassword;

        UpdatePasswordVisibility();
    }

    private void UpdatePasswordVisibility()
    {
        bool isHidden = PasswordEntry.IsPassword;

        ShowPasswordIcon.IsVisible = isHidden;

        HidePasswordIcon.IsVisible = !isHidden;

        SemanticProperties.SetDescription(
            PasswordVisibilityButton,
            isHidden
                ? "Show password"
                : "Hide password");
    }

    // Sign in

    private async void OnSignInClicked(
        object? sender,
        EventArgs e)
    {
        if (_isBusy)
        {
            return;
        }

        string? email = EmailEntry.Text?.Trim();

        string? password = PasswordEntry.Text;

        ClearError();

        if (string.IsNullOrWhiteSpace(email))
        {
            ShowError("Email is required.");

            EmailEntry.Focus();

            return;
        }

        if (!Regex.IsMatch(
                email,
                @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
        {
            ShowError("Enter a valid email address.");

            EmailEntry.Focus();

            return;
        }

        if (string.IsNullOrEmpty(password))
        {
            ShowError("Password is required.");

            PasswordEntry.Focus();

            return;
        }

        EmailEntry.Unfocus();

        PasswordEntry.Unfocus();

        AccentPickerOverlay.IsVisible = false;

        ConnectionStatus.IsVisible = false;

        SetBusy(true, "Signing in…");

        try
        {
            await App.ApiClient.LoginAsync(
                email,
                password);

            PasswordEntry.Text = string.Empty;

            PasswordEntry.IsPassword = true;

            UpdatePasswordVisibility();

            await OpenHabitsAsync();
        }
        catch (HttpRequestException)
        {
            ShowConnectionError();
        }
        catch (OperationCanceledException)
        {
            ShowConnectionError();
        }
        catch (InvalidOperationException ex)
        {
            if (IsConnectionError(ex))
            {
                ShowConnectionError();
            }
            else
            {
                ShowError(ex.Message);
            }
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
        finally
        {
            SetBusy(false);
        }
    }

    // Connection errors

    private void ShowConnectionError()
    {
        ConnectionStatus.IsVisible = true;

        ShowError(
            "Server unavailable. " +
            "Connect to the server to sign in.");
    }

    private static bool IsConnectionError(
        Exception exception)
    {
        Exception? current = exception;

        while (current is not null)
        {
            if (current is HttpRequestException
                {
                    StatusCode: null
                } ||
                current is OperationCanceledException)
            {
                return true;
            }

            string message = current.Message;

            if (message.Contains(
                    "server unavailable",
                    StringComparison.OrdinalIgnoreCase) ||
                message.Contains(
                    "server is unavailable",
                    StringComparison.OrdinalIgnoreCase) ||
                message.Contains(
                    "unable to connect",
                    StringComparison.OrdinalIgnoreCase) ||
                message.Contains(
                    "connection refused",
                    StringComparison.OrdinalIgnoreCase) ||
                message.Contains(
                    "timed out",
                    StringComparison.OrdinalIgnoreCase) ||
                message.Contains(
                    "timeout",
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            current = current.InnerException;
        }

        return false;
    }

    // Loading state

    private void SetBusy(
        bool isBusy,
        string buttonText = "Sign in")
    {
        _isBusy = isBusy;

        LoginCard.IsEnabled = !isBusy;

        SignInButton.Text = buttonText;
    }

    // Navigation

    private Task OpenHabitsAsync()
    {
        if (Window is { } window)
        {
            window.Page = new AppShell();
        }

        return Task.CompletedTask;
    }

    private void OnRegisterClicked(
        object? sender,
        EventArgs e)
    {
        if (_isBusy)
        {
            return;
        }

        if (Window is not { } window)
        {
            return;
        }

        AccentPickerOverlay.IsVisible = false;

        string? email = EmailEntry.Text?.Trim();

        PasswordEntry.Text = string.Empty;

        window.Page = new RegisterPage(email);
    }

    protected override bool OnBackButtonPressed()
    {
        if (_isBusy)
        {
            return true;
        }

        if (AccentPickerOverlay.IsVisible)
        {
            AccentPickerOverlay.IsVisible = false;

            return true;
        }

        return base.OnBackButtonPressed();
    }

    // Theme

    private void OnThemeClicked(
        object? sender,
        EventArgs e)
    {
        var application =
            Microsoft.Maui.Controls.Application.Current;

        if (application is null)
        {
            return;
        }

        AccentPickerOverlay.IsVisible = false;

        AppearanceSettings.ToggleTheme(application);
    }

    // Accent picker

    private void OnAccentPickerClicked(
        object? sender,
        TappedEventArgs e)
    {
        UpdateAccentSelection();

        AccentPickerOverlay.IsVisible =
            !AccentPickerOverlay.IsVisible;
    }

    private void OnAccentPickerDismissed(
        object? sender,
        TappedEventArgs e)
    {
        AccentPickerOverlay.IsVisible = false;
    }

    private void OnAccentPickerCloseClicked(
        object? sender,
        EventArgs e)
    {
        AccentPickerOverlay.IsVisible = false;
    }

    private void OnAccentSelected(
        object? sender,
        EventArgs e)
    {
        if (sender is not Button button ||
            button.CommandParameter is not string accent)
        {
            return;
        }

        var application =
            Microsoft.Maui.Controls.Application.Current;

        if (application is null)
        {
            return;
        }

        AppearanceSettings.SetAccent(
            application,
            accent);

        UpdateAccentSelection();

        AccentPickerOverlay.IsVisible = false;
    }

    private void UpdateAccentSelection()
    {
        string currentAccent =
            AppearanceSettings.CurrentAccent;

        Button[] buttons =
        [
            WhiteAccentButton,
            BlackAccentButton,
            PurpleAccentButton,
            EmeraldAccentButton,
            AmberAccentButton
        ];

        foreach (Button button in buttons)
        {
            string? accent =
                button.CommandParameter as string;

            bool isSelected =
                accent == currentAccent;

            button.Text = isSelected ? "✓" : "";

            SemanticProperties.SetDescription(
                button,
                isSelected
                    ? $"{accent} accent, selected"
                    : $"{accent} accent");
        }
    }
}