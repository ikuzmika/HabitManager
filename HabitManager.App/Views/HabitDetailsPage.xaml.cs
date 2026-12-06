using HabitManager.App.Services;
using HabitManager.App.ViewModels;
using HabitManager.Domain;
using Microsoft.Maui.Controls.Shapes;

namespace HabitManager.App.Views;

public partial class HabitDetailsPage : ContentPage
{
    private readonly HabitDetailsViewModel _viewModel;

    private bool _isOpeningEdit;
    private bool _isArchiving;

    private int _scheduleMask = -1;

    public HabitDetailsPage(Habit habit)
    {
        InitializeComponent();

        _viewModel = new HabitDetailsViewModel(
            habit,
            App.HabitService);

        BindingContext = _viewModel;

        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName ==
                nameof(HabitDetailsViewModel.SelectedHabit))
            {
                RenderSchedule();
            }
        };

        InitializeOverlays();

        RenderSchedule();

        UpdateAccentSelection();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        AccentPickerOverlay.IsVisible = false;
        ArchiveOverlay.IsVisible = false;

        UpdateAccentSelection();

        _viewModel.Refresh();
    }

    // Responsive layout

    private void OnDetailsSizeChanged(
        object? sender,
        EventArgs e)
    {
        if (DetailsContent is null ||
            sender is not ScrollView scrollView)
        {
            return;
        }

        double availableWidth = scrollView.Width - 40;

        if (availableWidth <= 0)
        {
            return;
        }

        DetailsContent.WidthRequest =
            Math.Min(860, availableWidth);
    }

    // Weekly schedule

    private void RenderSchedule()
    {
        string[] dayNames =
        [
            "Mon", "Tue", "Wed", "Thu",
            "Fri", "Sat", "Sun"
        ];

        var today = DateOnly.FromDateTime(DateTime.Today);

        int offset = ((int)today.DayOfWeek + 6) % 7;

        var monday = today.AddDays(-offset);

        bool[] scheduledDays = Enumerable.Range(0, 7)
            .Select(index =>
                _viewModel.SelectedHabit.Schedule
                    .IsScheduledOn(monday.AddDays(index)))
            .ToArray();

        int mask = 0;

        for (int i = 0; i < 7; i++)
        {
            if (scheduledDays[i])
            {
                mask |= 1 << i;
            }
        }

        if (_scheduleMask == mask)
        {
            return;
        }

        _scheduleMask = mask;

        ScheduleGrid.Children.Clear();

        for (int i = 0; i < dayNames.Length; i++)
        {
            bool isScheduled = scheduledDays[i];

            var label = new Label
            {
                Text = dayNames[i],
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            };

            label.SetDynamicResource(
                Label.TextColorProperty,
                isScheduled
                    ? "AppAccentText"
                    : "AppMuted");

            var dayBorder = new Border
            {
                HeightRequest = 34,
                StrokeThickness = 1,
                Padding = 0,

                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(8)
                },

                Content = label
            };

            dayBorder.SetDynamicResource(
                VisualElement.BackgroundColorProperty,
                isScheduled
                    ? "AppAccent"
                    : "AppBackground");

            dayBorder.SetDynamicResource(
                Border.StrokeProperty,
                isScheduled
                    ? "AppAccentBorderBrush"
                    : "AppBorderBrush");

            SemanticProperties.SetDescription(
                dayBorder,
                isScheduled
                    ? $"{dayNames[i]}, scheduled"
                    : $"{dayNames[i]}, not scheduled");

            ScheduleGrid.Add(dayBorder, i, 0);
        }
    }

    // Edit habit

    private async void OnEditClicked(
        object? sender,
        EventArgs e)
    {
        if (!_viewModel.CanEdit ||
            _isOpeningEdit ||
            _isArchiving)
        {
            return;
        }

        AccentPickerOverlay.IsVisible = false;
        ArchiveOverlay.IsVisible = false;

        _isOpeningEdit = true;

        try
        {
            await Navigation.PushAsync(
                new HabitEditPage(
                    _viewModel.SelectedHabit));
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync(
                "Unable to edit habit",
                exception.Message,
                "OK");
        }
        finally
        {
            _isOpeningEdit = false;
        }
    }

    // Archive confirmation

    private void OnArchiveClicked(
        object? sender,
        EventArgs e)
    {
        if (!_viewModel.CanEdit || _isArchiving)
        {
            return;
        }

        AccentPickerOverlay.IsVisible = false;

        ArchiveMessage.Text =
            $"Move \"{_viewModel.SelectedHabit.Name}\" " +
            "to your archived habits?";

        ArchiveOverlay.IsVisible = true;
    }

    private void OnArchiveDismissed(
        object? sender,
        TappedEventArgs e)
    {
        ArchiveOverlay.IsVisible = false;
    }

    private void OnArchiveCancelClicked(
        object? sender,
        EventArgs e)
    {
        ArchiveOverlay.IsVisible = false;
    }

    private async void OnArchiveConfirmedClicked(
        object? sender,
        EventArgs e)
    {
        ArchiveOverlay.IsVisible = false;

        if (!_viewModel.CanEdit || _isArchiving)
        {
            return;
        }

        _isArchiving = true;

        try
        {
            await _viewModel.ArchiveHabitAsync();

            if (_viewModel.SelectedHabit.Status ==
                    HabitStatus.Archived &&
                string.IsNullOrEmpty(_viewModel.ErrorMessage) &&
                Navigation.NavigationStack.LastOrDefault() == this)
            {
                await Navigation.PopAsync();
            }
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync(
                "Unable to archive habit",
                exception.Message,
                "OK");
        }
        finally
        {
            _isArchiving = false;
        }
    }

    // Light / Dark theme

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
        ArchiveOverlay.IsVisible = false;

        AppearanceSettings.ToggleTheme(application);
    }

    // Accent picker

    private void OnAccentPickerClicked(
        object? sender,
        TappedEventArgs e)
    {
        ArchiveOverlay.IsVisible = false;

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
        PageLayout.Children.Remove(ArchiveOverlay);

        OfflineStatusBar.Attach(
            this,
            App.HabitService,
            _viewModel.Refresh);

        var root = (Grid)Content!;

        root.Add(AccentPickerOverlay, 0, 0);
        Grid.SetRowSpan(AccentPickerOverlay, 2);

        root.Add(ArchiveOverlay, 0, 0);
        Grid.SetRowSpan(ArchiveOverlay, 2);
    }
}