using HabitManager.App.Services;
using HabitManager.App.ViewModels;
using HabitManager.Domain;

namespace HabitManager.App.Views;

public partial class HabitCreatePage : ContentPage
{
    private readonly HabitCreateViewModel _viewModel;
    private readonly HabitListViewModel _listViewModel;

    private bool _created;
    private bool _isSaving;
    private bool _isClosing;

    public HabitCreatePage(
        HabitListViewModel listViewModel,
        string userId)
    {
        InitializeComponent();

        _listViewModel = listViewModel;
        _viewModel = new HabitCreateViewModel(userId);

        BindingContext = _viewModel;

        InitializeOverlays();
        RenderSchedule();
        UpdateAccentSelection();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        AccentPickerOverlay.IsVisible = false;

        RenderSchedule();
        UpdateAccentSelection();
    }

    // Responsive layout

    private void OnFormSizeChanged(
        object? sender,
        EventArgs e)
    {
        if (FormContent is null ||
            sender is not ScrollView scrollView)
        {
            return;
        }

        double availableWidth = scrollView.Width - 40;

        if (availableWidth <= 0)
        {
            return;
        }

        FormContent.WidthRequest =
            Math.Min(600, availableWidth);
    }

    // Schedule

    private Button[] DayButtons =>
    [
        MondayButton,
        TuesdayButton,
        WednesdayButton,
        ThursdayButton,
        FridayButton,
        SaturdayButton,
        SundayButton
    ];

    private void OnScheduleModeClicked(
        object? sender,
        EventArgs e)
    {
        if (_isSaving || _created || _isClosing)
        {
            return;
        }

        if (sender is not Button button ||
            button.CommandParameter is not string mode)
        {
            return;
        }

        _viewModel.Schedule.IsDaily = mode == "Daily";

        _viewModel.ClearError();

        RenderSchedule();
    }

    private void OnDayClicked(
        object? sender,
        EventArgs e)
    {
        if (_isSaving ||
            _created ||
            _isClosing ||
            _viewModel.Schedule.IsDaily)
        {
            return;
        }

        if (sender is not Button button)
        {
            return;
        }

        int index = Array.IndexOf(DayButtons, button);

        if (index < 0 ||
            index >= _viewModel.Schedule.Days.Count)
        {
            return;
        }

        ScheduleDayViewModel day =
            _viewModel.Schedule.Days[index];

        day.IsSelected = !day.IsSelected;

        _viewModel.ClearError();

        RenderSchedule();
    }

    private void RenderSchedule()
    {
        bool isDaily = _viewModel.Schedule.IsDaily;

        ApplySelectionStyle(
            EveryDayButton,
            isDaily);

        ApplySelectionStyle(
            SelectedDaysButton,
            !isDaily);

        Button[] buttons = DayButtons;

        for (int i = 0; i < buttons.Length; i++)
        {
            ScheduleDayViewModel day =
                _viewModel.Schedule.Days[i];

            bool isSelected =
                isDaily || day.IsSelected;

            ApplySelectionStyle(
                buttons[i],
                isSelected);

            buttons[i].InputTransparent = isDaily;

            SemanticProperties.SetDescription(
                buttons[i],
                $"{day.Name}, " +
                (isSelected ? "selected" : "not selected"));
        }

        ScheduleHint.Text = isDaily
            ? "Your habit is scheduled for every day."
            : "Select the days you want to complete your habit.";
    }

    private static void ApplySelectionStyle(
        Button button,
        bool isSelected)
    {
        button.SetDynamicResource(
            VisualElement.BackgroundColorProperty,
            isSelected
                ? "AppAccent"
                : "AppBackground");

        button.SetDynamicResource(
            Button.TextColorProperty,
            isSelected
                ? "AppAccentText"
                : "AppMuted");

        button.SetDynamicResource(
            Button.BorderColorProperty,
            isSelected
                ? "AppAccentBorder"
                : "AppBorder");
    }

    // Validation

    private void OnFormTextChanged(
        object? sender,
        TextChangedEventArgs e)
    {
        _viewModel?.ClearError();
    }

    // Create habit

    private async void OnCreateClicked(
        object? sender,
        EventArgs e)
    {
        if (_created || _isSaving || _isClosing)
        {
            return;
        }

        Habit? habit = _viewModel.Create();

        if (habit is null)
        {
            return;
        }

        AccentPickerOverlay.IsVisible = false;

        _isSaving = true;

        Content!.IsEnabled = false;

        try
        {
            await _listViewModel.AddHabitAsync(habit);

            _created = true;
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync(
                "Unable to save the habit",
                exception.Message,
                "OK");

            return;
        }
        finally
        {
            _isSaving = false;

            Content!.IsEnabled = true;
        }

        await ReturnToListAsync();
    }

    // Cancel and navigation

    private async void OnCancelClicked(
        object? sender,
        EventArgs e)
    {
        if (_isSaving || _isClosing)
        {
            return;
        }

        AccentPickerOverlay.IsVisible = false;

        await ReturnToListAsync();
    }

    private async Task ReturnToListAsync()
    {
        if (_isClosing)
        {
            return;
        }

        _isClosing = true;

        try
        {
            if (Navigation.NavigationStack.LastOrDefault() == this)
            {
                await Navigation.PopAsync();
            }
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync(
                "Navigation",
                exception.Message,
                "OK");
        }
        finally
        {
            _isClosing = false;
        }
    }

    protected override bool OnBackButtonPressed()
    {
        if (_isSaving || _isClosing)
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
        if (_isSaving || _isClosing)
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

        AppearanceSettings.ToggleTheme(application);
    }

    // Accent picker

    private void OnAccentPickerClicked(
        object? sender,
        TappedEventArgs e)
    {
        if (_isSaving || _isClosing)
        {
            return;
        }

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
        if (_isSaving || _isClosing)
        {
            return;
        }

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

    // Shared status bar and overlay

    private void InitializeOverlays()
    {
        PageLayout.Children.Remove(
            AccentPickerOverlay);

        OfflineStatusBar.Attach(
            this,
            App.HabitService);

        var root = (Grid)Content!;

        root.Add(
            AccentPickerOverlay,
            0,
            0);

        Grid.SetRowSpan(
            AccentPickerOverlay,
            2);
    }
}