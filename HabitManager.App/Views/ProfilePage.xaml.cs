using HabitManager.App.Services;
using Microsoft.Maui.ApplicationModel;

namespace HabitManager.App.Views;

public partial class ProfilePage : ContentPage
{
    private bool _isBusy;
    private bool _isVisible;
    private bool _profileLoaded;
    private bool _wasUnavailable;

    public ProfilePage()
    {
        InitializeComponent();

        UpdateProfileAccent();

        var profileLayout = (Grid)Content!;

        profileLayout.Children.Remove(AccentPickerOverlay);

        OfflineStatusBar.Attach(this, App.HabitService);

        var root = (Grid)Content!;

        root.Add(AccentPickerOverlay, 0, 0);

        Grid.SetRowSpan(AccentPickerOverlay, 2);
    }

    // Page lifecycle

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        _isVisible = true;

        AccentPickerOverlay.IsVisible = false;

        UpdateAccentSelection();
        UpdateProfileAccent();
        UpdateProfileDisplay();

        App.HabitService.Changed -= OnServiceChanged;
        App.HabitService.Changed += OnServiceChanged;

        _wasUnavailable = IsServiceUnavailable();

        await RefreshProfileAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _isVisible = false;

        App.HabitService.Changed -= OnServiceChanged;

        ClosePasswordPanel();
    }

    // Profile loading

    private async Task RefreshProfileAsync()
    {
        if (_isBusy)
        {
            return;
        }

        _profileLoaded = false;

        SetBusy(true);
        ClearMessage();

        try
        {
            await App.ApiClient.GetProfileAsync();

            _profileLoaded = true;

            UpdateProfileDisplay();
        }
        catch (Exception exception)
        {
            ShowMessage(GetErrorMessage(exception), false);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void UpdateProfileDisplay()
    {
        string nickname =
            string.IsNullOrWhiteSpace(App.ApiClient.CurrentNickname)
                ? "Profile"
                : App.ApiClient.CurrentNickname;

        string email =
            string.IsNullOrWhiteSpace(App.ApiClient.CurrentEmail)
                ? "Not available"
                : App.ApiClient.CurrentEmail;

        ProfileNickname.Text = nickname;
        ProfileEmail.Text = email;

        NicknameValue.Text = nickname;
        EmailValue.Text = email;
    }

    // Nickname editing

    private void OnEditNicknameClicked(
        object? sender,
        EventArgs e)
    {
        if (!CanEditProfile())
        {
            return;
        }

        ClearMessage();

        NicknameEntry.Text =
            App.ApiClient.CurrentNickname ?? string.Empty;

        NicknameDisplay.IsVisible = false;
        NicknameEditPanel.IsVisible = true;

        NicknameEntry.Focus();
    }

    private void OnCancelNicknameClicked(
        object? sender,
        EventArgs e)
    {
        if (_isBusy)
        {
            return;
        }

        CloseNicknameEditor();
        ClearMessage();
    }

    private async void OnSaveNicknameClicked(
        object? sender,
        EventArgs e)
    {
        if (!CanEditProfile())
        {
            return;
        }

        string nickname =
            NicknameEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(nickname))
        {
            ShowMessage("Enter a nickname.", false);
            return;
        }

        SetBusy(true);
        ClearMessage();

        try
        {
            await App.ApiClient.UpdateNicknameAsync(nickname);

            UpdateProfileDisplay();
            CloseNicknameEditor();

            ShowMessage("Nickname updated.", true);
        }
        catch (Exception exception)
        {
            ShowMessage(GetErrorMessage(exception), false);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void CloseNicknameEditor()
    {
        NicknameEntry.Unfocus();

        NicknameEditPanel.IsVisible = false;
        NicknameDisplay.IsVisible = true;
    }

    // Password editing

    private void OnPasswordToggleTapped(
        object? sender,
        TappedEventArgs e)
    {
        if (!CanEditProfile())
        {
            return;
        }

        ClearMessage();

        if (PasswordPanel.IsVisible)
        {
            ClosePasswordPanel();
        }
        else
        {
            PasswordPanel.IsVisible = true;
            PasswordChevron.Text = "⌃";
        }
    }

    private void OnPasswordTextChanged(
        object? sender,
        TextChangedEventArgs e)
    {
        if (PasswordValidation is null ||
            NewPasswordEntry is null ||
            ConfirmPasswordEntry is null)
        {
            return;
        }

        PasswordValidation.IsVisible =
            !string.IsNullOrEmpty(ConfirmPasswordEntry.Text) &&
            NewPasswordEntry.Text != ConfirmPasswordEntry.Text;
    }

    private void OnCancelPasswordClicked(
        object? sender,
        EventArgs e)
    {
        if (_isBusy)
        {
            return;
        }

        ClosePasswordPanel();
        ClearMessage();
    }

    private async void OnSavePasswordClicked(
        object? sender,
        EventArgs e)
    {
        if (!CanEditProfile())
        {
            return;
        }

        string currentPassword =
            CurrentPasswordEntry.Text ?? string.Empty;

        string newPassword =
            NewPasswordEntry.Text ?? string.Empty;

        string confirmPassword =
            ConfirmPasswordEntry.Text ?? string.Empty;

        if (string.IsNullOrEmpty(currentPassword) ||
            string.IsNullOrEmpty(newPassword) ||
            string.IsNullOrEmpty(confirmPassword))
        {
            ShowMessage(
                "Complete all password fields.",
                false);

            return;
        }

        if (newPassword != confirmPassword)
        {
            PasswordValidation.IsVisible = true;

            return;
        }

        SetBusy(true);
        ClearMessage();

        try
        {
            await App.ApiClient.ChangePasswordAsync(
                currentPassword,
                newPassword);

            ClosePasswordPanel();

            ShowMessage("Password updated.", true);
        }
        catch (Exception exception)
        {
            ShowMessage(GetErrorMessage(exception), false);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void ClosePasswordPanel()
    {
        CurrentPasswordEntry.Text = string.Empty;
        NewPasswordEntry.Text = string.Empty;
        ConfirmPasswordEntry.Text = string.Empty;

        PasswordValidation.IsVisible = false;
        PasswordPanel.IsVisible = false;

        PasswordChevron.Text = "›";
    }

    // Online / offline state

    private bool IsServiceUnavailable()
    {
        string status = App.HabitService.StatusText;

        return App.HabitService.RequiresSignIn ||
               status.Contains(
                   "Server unavailable",
                   StringComparison.OrdinalIgnoreCase);
    }

    private bool CanEditProfile()
    {
        return !_isBusy &&
               _profileLoaded &&
               !IsServiceUnavailable();
    }

    private void SetBusy(bool busy)
    {
        _isBusy = busy;

        ProfileLoading.IsVisible = busy;
        ProfileLoading.IsRunning = busy;

        UpdateControls();
    }

    private void UpdateControls()
    {
        bool canEdit = CanEditProfile();

        EditNicknameButton.IsEnabled = canEdit;
        NicknameEntry.IsEnabled = canEdit;
        SaveNicknameButton.IsEnabled = canEdit;

        PasswordToggle.IsEnabled = canEdit;
        PasswordToggle.Opacity = canEdit ? 1 : 0.5;

        CurrentPasswordEntry.IsEnabled = canEdit;
        NewPasswordEntry.IsEnabled = canEdit;
        ConfirmPasswordEntry.IsEnabled = canEdit;
        SavePasswordButton.IsEnabled = canEdit;
    }

    private void OnServiceChanged()
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            if (!_isVisible)
            {
                return;
            }

            bool unavailable = IsServiceUnavailable();

            bool connectionRestored =
                _wasUnavailable && !unavailable;

            _wasUnavailable = unavailable;
            
            UpdateControls();

            if (connectionRestored && !_isBusy)
            {
                await RefreshProfileAsync();
            }
        });
    }

    // Messages

    private void ShowMessage(string message, bool success)
    {
        ProfileMessage.Text = message;
        ProfileMessage.IsVisible = true;

        ProfileMessage.SetDynamicResource(
            Label.TextColorProperty,
            success ? "AppSuccess" : "AppDanger");
    }

    private void ClearMessage()
    {
        ProfileMessage.Text = string.Empty;
        ProfileMessage.IsVisible = false;
    }

    private static string GetErrorMessage(Exception exception)
    {
        return exception switch
        {
            HttpRequestException =>
                "Server unavailable. Profile changes require a connection.",

            TaskCanceledException =>
                "The server did not respond. Please try again.",

            _ => exception.Message
        };
    }

    // Theme

    private void OnThemeClicked(
        object? sender,
        EventArgs e)
    {
        var application = Application.Current;

        if (application is null)
        {
            return;
        }

        AccentPickerOverlay.IsVisible = false;

        AppearanceSettings.ToggleTheme(application);

        UpdateProfileAccent();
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

        var application = Application.Current;

        if (application is null)
        {
            return;
        }

        AppearanceSettings.SetAccent(application, accent);

        UpdateAccentSelection();
        UpdateProfileAccent();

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

        foreach (var button in buttons)
        {
            string? accent =
                button.CommandParameter as string;

            bool selected = accent == currentAccent;

            button.Text = selected ? "✓" : "";

            SemanticProperties.SetDescription(
                button,
                selected
                    ? $"{accent} accent, selected"
                    : $"{accent} accent");
        }
    }
    
    private void UpdateProfileAccent()
    {
        var application = Application.Current;

        if (application is null)
        {
            return;
        }

        if (!application.Resources.TryGetValue(
                "AppAccentForeground", out var resource) ||
            resource is not Color color)
        {
            return;
        }

        ProfileAvatarBorder.Stroke =
            new SolidColorBrush(color);

        ProfileAvatarIcon.Stroke =
            new SolidColorBrush(color);

        EditNicknameIcon.Stroke =
            new SolidColorBrush(color);

        PasswordLockIcon.Stroke =
            new SolidColorBrush(color);
    }
}