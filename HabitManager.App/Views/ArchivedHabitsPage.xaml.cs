using HabitManager.App.Services;
using HabitManager.App.ViewModels;
using HabitManager.Domain;

namespace HabitManager.App.Views;

public partial class ArchivedHabitsPage : ContentPage
{
    private readonly ArchivedHabitsViewModel _viewModel;

    private bool _isRestoring;
    private bool _isLoading;
    private bool _isOpeningDetails;

    private Habit? _habitToRestore;

    public ArchivedHabitsPage()
    {
        InitializeComponent();

        _viewModel = new ArchivedHabitsViewModel(
            App.HabitService);

        BindingContext = _viewModel;

        InitializeOverlays();

        UpdateAccentSelection();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        AccentPickerOverlay.IsVisible = false;

        CloseRestoreOverlay();

        UpdateAccentSelection();

        if (_isLoading)
        {
            return;
        }

        _isLoading = true;
        Content.IsEnabled = false;

        try
        {
            await _viewModel.LoadAsync();
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync(
                "Unable to load archived habits",
                exception.Message,
                "OK");
        }
        finally
        {
            Content.IsEnabled = true;
            _isLoading = false;
        }
    }

    // Responsive layout

    private void OnPageLayoutSizeChanged(
        object? sender,
        EventArgs e)
    {
        if (PageLayout is null ||
            HabitsGridLayout is null)
        {
            return;
        }

        double availableWidth =
            PageLayout.Width
            - PageLayout.Padding.Left
            - PageLayout.Padding.Right;

        if (availableWidth <= 0)
        {
            return;
        }

        int columns = availableWidth >= 640 ? 2 : 1;

        if (HabitsGridLayout.Span != columns)
        {
            HabitsGridLayout.Span = columns;
        }
    }

    // Restore confirmation

    private void OnRestoreClicked(
        object? sender,
        EventArgs e)
    {
        if (_isRestoring || _isLoading)
        {
            return;
        }

        if (sender is not Button button ||
            button.CommandParameter is not Habit habit)
        {
            return;
        }

        AccentPickerOverlay.IsVisible = false;

        _habitToRestore = habit;

        RestoreMessage.Text =
            $"Restore \"{habit.Name}\" to your active habits?";

        RestoreOverlay.IsVisible = true;
    }

    private void OnRestoreDismissed(
        object? sender,
        TappedEventArgs e)
    {
        CloseRestoreOverlay();
    }

    private void OnRestoreCancelClicked(
        object? sender,
        EventArgs e)
    {
        CloseRestoreOverlay();
    }

    private void CloseRestoreOverlay()
    {
        RestoreOverlay.IsVisible = false;

        _habitToRestore = null;
    }

    private async void OnRestoreConfirmedClicked(
        object? sender,
        EventArgs e)
    {
        if (_isRestoring ||
            _isLoading ||
            _habitToRestore is not Habit habit)
        {
            return;
        }

        CloseRestoreOverlay();

        // The habit may already have been restored
        // through another device.

        if (!_viewModel.Habits.Any(
                item => item.Habit.Id == habit.Id))
        {
            return;
        }

        _isRestoring = true;
        Content.IsEnabled = false;

        try
        {
            await _viewModel.UnarchiveAsync(habit);
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync(
                "Could not restore the habit",
                exception.Message,
                "OK");
        }
        finally
        {
            _isRestoring = false;
            Content.IsEnabled = true;
        }
    }

    // Light / Dark theme

    private void OnThemeClicked(
        object? sender,
        EventArgs e)
    {
        if (_isRestoring || _isLoading)
        {
            return;
        }

        var application =
            Microsoft.Maui.Controls.Application.Current;

        if (application is null)
        {
            return;
        }

        AccentPickerOverlay.IsVisible = false;

        CloseRestoreOverlay();

        AppearanceSettings.ToggleTheme(application);
    }

    // Accent picker

    private void OnAccentPickerClicked(
        object? sender,
        TappedEventArgs e)
    {
        if (_isRestoring || _isLoading)
        {
            return;
        }

        CloseRestoreOverlay();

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

        AppearanceSettings.SetAccent(application, accent);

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

        foreach (var button in buttons)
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

    // Status bar and overlays

    private void InitializeOverlays()
    {
        PageLayout.Children.Remove(AccentPickerOverlay);
        PageLayout.Children.Remove(RestoreOverlay);

        OfflineStatusBar.Attach(
            this,
            App.HabitService,
            _viewModel.Refresh);

        var root = (Grid)Content!;

        root.Add(AccentPickerOverlay, 0, 0);
        Grid.SetRowSpan(AccentPickerOverlay, 2);

        root.Add(RestoreOverlay, 0, 0);
        Grid.SetRowSpan(RestoreOverlay, 2);
    }
    
    private async void OnHabitTapped(
        object? sender,
        TappedEventArgs e)
    {
        if (_isLoading ||
            _isRestoring ||
            _isOpeningDetails ||
            RestoreOverlay.IsVisible ||
            AccentPickerOverlay.IsVisible)
        {
            return;
        }

        if (e.Parameter is not Habit habit)
        {
            return;
        }

        _isOpeningDetails = true;

        try
        {
            await Navigation.PushAsync(
                new HabitDetailsPage(habit));
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync(
                "Unable to open habit",
                exception.Message,
                "OK");
        }
        finally
        {
            _isOpeningDetails = false;
        }
    }
}