using System.Net.Http;
using System.Text.RegularExpressions;
using HabitManager.App.Services;

namespace HabitManager.App;

public sealed partial class RegisterPage : ContentPage
{
    private bool _isBusy;
    private bool _accountCreated;
    private bool _isClosing;

    public RegisterPage(string? email = null)
    {
        InitializeComponent();

        EmailEntry.Text = email;

        UpdateAccentSelection();
        UpdatePasswordRequirements();
        UpdatePasswordMatch();
    }

    // Responsive layout

    private void OnRegisterSizeChanged(
        object? sender,
        EventArgs e)
    {
        if (RegisterContent is null ||
            RegisterViewport is null ||
            sender is not ScrollView scrollView)
        {
            return;
        }

        double availableWidth = scrollView.Width - 40;

        if (availableWidth > 0)
        {
            RegisterContent.WidthRequest =
                Math.Min(420, availableWidth);
        }

        if (scrollView.Height > 0)
        {
            RegisterViewport.MinimumHeightRequest =
                scrollView.Height;
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        AccentPickerOverlay.IsVisible = false;

        UpdateAccentSelection();
    }

    // Form input

    private void OnFormTextChanged(
        object? sender,
        TextChangedEventArgs e)
    {
        ClearError();

        UpdatePasswordRequirements();

        UpdatePasswordMatch();
    }

    private void OnNicknameCompleted(
        object? sender,
        EventArgs e)
    {
        if (!_isBusy)
        {
            EmailEntry.Focus();
        }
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

    private void OnPasswordCompleted(
        object? sender,
        EventArgs e)
    {
        if (!_isBusy)
        {
            ConfirmPasswordEntry.Focus();
        }
    }

    // Password requirements

    private static bool[] GetPasswordRequirements(
        string password)
    {
        return
        [
            password.Length is >= 6 and <= 100,

            password.Any(character =>
                character is >= 'A' and <= 'Z'),

            password.Any(character =>
                character is >= 'a' and <= 'z'),

            password.Any(character =>
                character is >= '0' and <= '9'),

            password.Any(character =>
                !(character is >= 'A' and <= 'Z') &&
                !(character is >= 'a' and <= 'z') &&
                !(character is >= '0' and <= '9'))
        ];
    }

    private void UpdatePasswordRequirements()
    {
        if (PasswordEntry is null ||
            PasswordRequirementsPanel is null ||
            PasswordRequirementsLabel is null ||
            RuleLength is null ||
            RuleUppercase is null ||
            RuleLowercase is null ||
            RuleDigit is null ||
            RuleSpecial is null)
        {
            return;
        }

        string password =
            PasswordEntry.Text ?? string.Empty;

        bool[] requirements =
            GetPasswordRequirements(password);

        PasswordRequirementsPanel.IsVisible =
            password.Length > 0;

        BoxView[] indicators =
        [
            RuleLength,
            RuleUppercase,
            RuleLowercase,
            RuleDigit,
            RuleSpecial
        ];

        for (int i = 0; i < indicators.Length; i++)
        {
            string resource = requirements[i]
                ? "AppSuccess"
                : "AppBorder";

            indicators[i].SetDynamicResource(
                BoxView.ColorProperty,
                resource);

            indicators[i].SetDynamicResource(
                VisualElement.BackgroundColorProperty,
                resource);
        }

        int completed =
            requirements.Count(requirement => requirement);

        PasswordRequirementsLabel.Text =
            $"{completed}/5 password requirements met";

        PasswordRequirementsLabel.SetDynamicResource(
            Label.TextColorProperty,
            completed == 5
                ? "AppSuccess"
                : "AppMuted");
    }

    // Password confirmation

    private void UpdatePasswordMatch()
    {
        if (PasswordEntry is null ||
            ConfirmPasswordEntry is null ||
            PasswordMatchLabel is null)
        {
            return;
        }

        string password =
            PasswordEntry.Text ?? string.Empty;

        string confirmation =
            ConfirmPasswordEntry.Text ?? string.Empty;

        PasswordMatchLabel.IsVisible =
            confirmation.Length > 0;

        bool matches = password == confirmation;

        PasswordMatchLabel.Text = matches
            ? "✓ Passwords match."
            : "Passwords do not match.";

        PasswordMatchLabel.SetDynamicResource(
            Label.TextColorProperty,
            matches
                ? "AppSuccess"
                : "AppDanger");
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

        if (sender == PasswordVisibilityButton)
        {
            PasswordEntry.IsPassword =
                !PasswordEntry.IsPassword;

            bool hidden = PasswordEntry.IsPassword;

            ShowPasswordIcon.IsVisible = hidden;
            HidePasswordIcon.IsVisible = !hidden;

            SemanticProperties.SetDescription(
                PasswordVisibilityButton,
                hidden
                    ? "Show password"
                    : "Hide password");
        }
        else if (sender == ConfirmVisibilityButton)
        {
            ConfirmPasswordEntry.IsPassword =
                !ConfirmPasswordEntry.IsPassword;

            bool hidden = ConfirmPasswordEntry.IsPassword;

            ShowConfirmIcon.IsVisible = hidden;
            HideConfirmIcon.IsVisible = !hidden;

            SemanticProperties.SetDescription(
                ConfirmVisibilityButton,
                hidden
                    ? "Show confirmation password"
                    : "Hide confirmation password");
        }
    }

    // Validation errors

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

    // Registration

    private async void OnCreateAccountClicked(
        object? sender,
        EventArgs e)
    {
        if (_isBusy ||
            _accountCreated ||
            _isClosing)
        {
            return;
        }

        ClearError();

        ConnectionStatus.IsVisible = false;

        string nickname =
            NicknameEntry.Text?.Trim() ?? string.Empty;

        string email =
            EmailEntry.Text?.Trim() ?? string.Empty;

        string password =
            PasswordEntry.Text ?? string.Empty;

        string confirmation =
            ConfirmPasswordEntry.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(nickname))
        {
            ShowError("Nickname is required.");

            NicknameEntry.Focus();

            return;
        }

        if (nickname.Length > 30)
        {
            ShowError(
                "Nickname must be 30 characters or fewer.");

            NicknameEntry.Focus();

            return;
        }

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

        if (!GetPasswordRequirements(password)
                .All(requirement => requirement))
        {
            ShowError(
                "Password does not meet the requirements.");

            PasswordEntry.Focus();

            return;
        }

        if (string.IsNullOrEmpty(confirmation))
        {
            ShowError("Confirm your password.");

            ConfirmPasswordEntry.Focus();

            return;
        }

        if (password != confirmation)
        {
            ShowError("Passwords do not match.");

            ConfirmPasswordEntry.Focus();

            return;
        }

        NicknameEntry.Unfocus();
        EmailEntry.Unfocus();
        PasswordEntry.Unfocus();
        ConfirmPasswordEntry.Unfocus();

        AccentPickerOverlay.IsVisible = false;

        SetBusy(true);

        try
        {
            await App.ApiClient.RegisterAsync(
                nickname,
                email,
                password);

            _accountCreated = true;

            PasswordEntry.Text = string.Empty;
            ConfirmPasswordEntry.Text = string.Empty;

            PasswordEntry.IsPassword = true;
            ConfirmPasswordEntry.IsPassword = true;

            SuccessMessage.Text =
                $"Welcome to MyHabits, {nickname}.";

            RegisterCard.IsVisible = false;

            SuccessCard.IsVisible = true;

            ConnectionStatus.IsVisible = false;

            await RegisterScroll.ScrollToAsync(
                0,
                0,
                false);
        }
        catch (HttpRequestException)
        {
            ShowConnectionError();
        }
        catch (OperationCanceledException)
        {
            ShowConnectionError();
        }
        catch (InvalidOperationException exception)
        {
            ShowError(exception.Message);
        }
        catch (Exception exception)
        {
            ShowError(exception.Message);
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
            "Server unavailable. Connect to the server " +
            "to create an account. If registration was " +
            "already submitted, try signing in first.");
    }

    // Loading state

    private void SetBusy(bool isBusy)
    {
        _isBusy = isBusy;

        RegisterCard.IsEnabled = !isBusy;

        CreateAccountButton.Text = isBusy
            ? "Creating account…"
            : "Create account";
    }

    // Navigation

    private void OnReturnToLoginClicked(
        object? sender,
        EventArgs e)
    {
        ReturnToLogin();
    }

    private void ReturnToLogin()
    {
        if (_isBusy || _isClosing)
        {
            return;
        }

        if (Window is not { } window)
        {
            return;
        }

        _isClosing = true;

        string? email = EmailEntry.Text?.Trim();

        PasswordEntry.Text = string.Empty;
        ConfirmPasswordEntry.Text = string.Empty;

        AccentPickerOverlay.IsVisible = false;

        window.Page = new LoginPage(email);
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

        ReturnToLogin();

        return true;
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