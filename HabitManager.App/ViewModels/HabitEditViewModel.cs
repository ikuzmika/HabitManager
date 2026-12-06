using System.ComponentModel;
using HabitManager.App.Services;
using HabitManager.Domain;

namespace HabitManager.App.ViewModels;

public class HabitEditViewModel : INotifyPropertyChanged
{
    private readonly Habit _habit;
    private readonly HabitService _habitService;

    public event PropertyChangedEventHandler? PropertyChanged;

    public HabitScheduleViewModel Schedule { get; }

    public string Name { get; set; }

    public string? Description { get; set; }

    public string ErrorMessage { get; private set; } = "";

    public HabitEditViewModel(
        Habit habit,
        HabitService habitService)
    {
        _habit = habit;
        _habitService = habitService;

        Schedule = new HabitScheduleViewModel(habit.Schedule);

        Name = habit.Name;
        Description = habit.Description;
    }

    public async Task<bool> SaveAsync()
    {
        ClearError();

        Habit? currentHabit = _habitService.Habits
            .FirstOrDefault(habit => habit.Id == _habit.Id);

        if (currentHabit is null)
        {
            SetError("This habit is no longer available.");
            return false;
        }

        if (currentHabit.Status != HabitStatus.Active)
        {
            SetError("Archived habits cannot be edited.");
            return false;
        }

        if (string.IsNullOrWhiteSpace(Name))
        {
            SetError("Habit name is required.");
            return false;
        }

        if (!Schedule.IsDaily &&
            !Schedule.Days.Any(day => day.IsSelected))
        {
            SetError("Select at least one day.");
            return false;
        }

        try
        {
            HabitSchedule schedule = Schedule.Build();

            await _habitService.UpdateAsync(
                _habit.Id,
                Name,
                Description,
                schedule);

            return true;
        }
        catch (Exception exception)
        {
            SetError(exception.Message);
            return false;
        }
    }

    public void ClearError()
    {
        SetError(string.Empty);
    }

    private void SetError(string message)
    {
        if (ErrorMessage == message)
        {
            return;
        }

        ErrorMessage = message;

        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(nameof(ErrorMessage)));
    }
}