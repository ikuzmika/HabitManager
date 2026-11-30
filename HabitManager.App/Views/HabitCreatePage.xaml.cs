using HabitManager.App.ViewModels;
using HabitManager.Domain;

namespace HabitManager.App.Views;

public partial class HabitCreatePage : ContentPage
{
    private readonly HabitCreateViewModel _viewModel;
    private readonly HabitListViewModel _listViewModel;
    private bool _created;

    public HabitCreatePage(HabitListViewModel listViewModel, string userId)
    {
        InitializeComponent();

        _listViewModel = listViewModel;
        _viewModel = new HabitCreateViewModel(userId);

        BindingContext = _viewModel;
    }

    private async void OnCreateClicked(object? sender, EventArgs e)
    {
        if (_created)
        {
            return;
        }

        Habit? habit = _viewModel.Create();

        if (habit == null)
        {
            return;
        }

        _created = true;
        Content.IsEnabled = false;

        try
        {
            await _listViewModel.AddHabitAsync(habit);
        }
        catch (Exception exception)
        {
            _created = false;

            await DisplayAlertAsync(
                "Unable to save the habit",
                exception.Message,
                "OK");

            return;
        }
        finally
        {
            Content.IsEnabled = true;
        }

        await Navigation.PopAsync();
    }
}