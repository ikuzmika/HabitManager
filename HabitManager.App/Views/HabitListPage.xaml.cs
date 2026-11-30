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
            if (BindingContext is HabitListViewModel vm) vm.Refresh();
        });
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
    
    private void OnHabitPointerEntered(object? sender, PointerEventArgs e)
    {
        if (sender is Border card)
        {
            card.SetAppThemeColor(
                VisualElement.BackgroundColorProperty,
                Color.FromArgb("#FFFFFF"),
                Color.FromArgb("#35303F"));
        }
    }

    private void OnHabitPointerExited(object? sender, PointerEventArgs e)
    {
        if (sender is Border card)
        {
            card.SetAppThemeColor(
                VisualElement.BackgroundColorProperty,
                Color.FromArgb("#F8F6FC"),
                Color.FromArgb("#25222D"));
        }
    }
    
}