using System.Collections.ObjectModel;
using HabitManager.App.Services;
using HabitManager.Domain;

namespace HabitManager.App.ViewModels;

public class ArchivedHabitsViewModel
{
    private readonly HabitService _habitService;

    public ObservableCollection<HabitListItemViewModel> Habits
    {
        get;
    } = [];

    public ArchivedHabitsViewModel(HabitService habitService)
    {
        _habitService = habitService;
    }

    public void Refresh()
    {
        Habits.Clear();

        foreach (var habit in _habitService.Habits)
        {
            if (habit.Status == HabitStatus.Archived)
            {
                Habits.Add(new HabitListItemViewModel(habit));
            }
        }
    }

    public async Task UnarchiveAsync(Habit habit)
    {
        await _habitService.SetArchivedAsync(habit.Id, false);
        Refresh();
    }

    public async Task LoadAsync()
    {
        await _habitService.InitializeAsync();
        Refresh();
    }
}