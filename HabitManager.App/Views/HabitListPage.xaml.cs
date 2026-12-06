using HabitManager.App.Services;
using HabitManager.App.ViewModels;
using Microsoft.Maui.Controls.Shapes;

namespace HabitManager.App.Views;

public partial class HabitListPage : ContentPage
{
    private bool _isLoading;
    public HabitListPage()
    {
        InitializeComponent();

        BindingContext = new HabitListViewModel(App.HabitService);

        OfflineStatusBar.Attach(this, App.HabitService, () =>
        {
            if (BindingContext is HabitListViewModel vm)
                vm.Refresh();
        });

        InitializeAccentOverlay();
    }

    private bool _isOpeningHabit;

    private async void OnHabitTapped(object? sender, TappedEventArgs e)
    {
        if (_isOpeningHabit ||
            e.Parameter is not HabitListItemViewModel item)
        {
            return;
        }

        _isOpeningHabit = true;

        try
        {
            await Navigation.PushAsync(
                new HabitDetailsPage(item.Habit));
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
            _isOpeningHabit = false;
        }
    }
    
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        
        SignOutOverlay.IsVisible = false;
        
        AccentPickerOverlay.IsVisible = false;
        UpdateAccentSelection();
        
        var nickname = App.ApiClient.CurrentNickname;

        HabitsHeading.Text = string.IsNullOrWhiteSpace(nickname)
            ? "My habits"
            : $"{nickname}'s habits";

        if (_isLoading)
        {
            return;
        }

        if (BindingContext is not HabitListViewModel viewModel)
        {
            return;
        }

        _isLoading = true;
        Content.IsEnabled = false;

        try
        {
            await viewModel.LoadAsync();
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync(
                "Unable to load the data",
                exception.Message,
                "OK");
        }
        finally
        {
            Content.IsEnabled = true;
            _isLoading = false;
        }
    }
    
    private async void OnAddHabitClicked(object? sender, EventArgs e)
    {
        if (BindingContext is HabitListViewModel viewModel)
        {
            var userId = App.ApiClient.CurrentUserId;

            if (string.IsNullOrWhiteSpace(userId))
            {
                await DisplayAlertAsync(
                    "Sign-in required",
                    "Please sign in before creating a habit.",
                    "OK");
                return;
            }

            await Navigation.PushAsync(new HabitCreatePage(viewModel, userId));
        }
    }
    
    private async void OnArchivedHabitsClicked(
        object? sender,
        EventArgs e)
    {
        await Navigation.PushAsync(new ArchivedHabitsPage());
    }
    
    private void OnPageLayoutSizeChanged(object? sender, EventArgs e)
    {
        if (HeaderGrid == null ||
            HabitsHeading == null ||
            HeaderActions == null ||
            HabitsGridLayout == null)
        {
            return;
        }

        double availableWidth =
            PageLayout.Width -
            PageLayout.Padding.Left -
            PageLayout.Padding.Right;

        if (availableWidth <= 0)
        {
            return;
        }
        
        int columns = availableWidth >= 640 ? 2 : 1;

        if (HabitsGridLayout.Span != columns)
        {
            HabitsGridLayout.Span = columns;
        }
        
        if (availableWidth < 600)
        {
            Grid.SetColumnSpan(HabitsHeading, 2);

            Grid.SetRow(HeaderActions, 1);
            Grid.SetColumn(HeaderActions, 0);
            Grid.SetColumnSpan(HeaderActions, 2);
        }
        else
        {
            Grid.SetColumnSpan(HabitsHeading, 1);

            Grid.SetRow(HeaderActions, 0);
            Grid.SetColumn(HeaderActions, 1);
            Grid.SetColumnSpan(HeaderActions, 1);
        }
    }
    
    private void OnHabitPointerEntered(
        object? sender,
        PointerEventArgs e)
    {
        if (sender is Border card)
        {
            card.SetDynamicResource(
                VisualElement.BackgroundColorProperty,
                "AppSurfaceHover");
        }
    }

    private void OnHabitPointerExited(
        object? sender,
        PointerEventArgs e)
    {
        if (sender is Border card)
        {
            card.SetDynamicResource(
                VisualElement.BackgroundColorProperty,
                "AppSurface");
        }
    }
    
    private void OnAccentPickerClicked(
        object? sender,
        TappedEventArgs e)
    {
        SignOutOverlay.IsVisible = false;
        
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

            bool isSelected = accent == currentAccent;

            button.Text = isSelected ? "✓" : "";

            SemanticProperties.SetDescription(
                button,
                isSelected
                    ? $"{accent} accent, selected"
                    : $"{accent} accent");
        }
    }
    
    private void InitializeAccentOverlay()
    {
        var existingContent = Content;

        PageLayout.Children.Remove(AccentPickerOverlay);
        PageLayout.Children.Remove(SignOutOverlay);

        Content = null;

        var rootGrid = new Grid();

        rootGrid.Children.Add(existingContent);
        rootGrid.Children.Add(AccentPickerOverlay);
        rootGrid.Children.Add(SignOutOverlay);

        Content = rootGrid;
    }
    
    private void OnAccentPickerCloseClicked(
        object? sender,
        EventArgs e)
    {
        AccentPickerOverlay.IsVisible = false;
    }
    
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
        
        SignOutOverlay.IsVisible = false;

        AppearanceSettings.ToggleTheme(application);
    }
    
    private void OnSignOutClicked(
        object? sender,
        EventArgs e)
    {
        AccentPickerOverlay.IsVisible = false;

        SignOutOverlay.IsVisible =
            !SignOutOverlay.IsVisible;
    }

    private void OnSignOutDismissed(
        object? sender,
        TappedEventArgs e)
    {
        SignOutOverlay.IsVisible = false;
    }

    private void OnSignOutCancelClicked(
        object? sender,
        EventArgs e)
    {
        SignOutOverlay.IsVisible = false;
    }

    private void OnSignOutConfirmedClicked(
        object? sender,
        EventArgs e)
    {
        if (Window is not { } window)
        {
            return;
        }

        SignOutOverlay.IsVisible = false;

        App.ApiClient.ForgetOfflineSession();

        App.HabitService.ClearSessionView();

        window.Page = App.NewSignedOutRoot();
    }
    
    private bool _isOpeningProfile;

    private async void OnProfileClicked(
        object? sender,
        EventArgs e)
    {
        if (_isOpeningProfile)
        {
            return;
        }

        _isOpeningProfile = true;

        AccentPickerOverlay.IsVisible = false;
        SignOutOverlay.IsVisible = false;

        try
        {
            await Navigation.PushAsync(new ProfilePage());
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync(
                "Unable to open profile",
                exception.Message,
                "OK");
        }
        finally
        {
            _isOpeningProfile = false;
        }
    }
}