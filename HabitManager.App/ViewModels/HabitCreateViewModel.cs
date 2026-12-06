using System.ComponentModel;
using HabitManager.Domain;

namespace HabitManager.App.ViewModels;

public class HabitCreateViewModel : INotifyPropertyChanged
{
    private readonly string _userId;

    public event PropertyChangedEventHandler? PropertyChanged;

    public HabitScheduleViewModel Schedule { get; } = new();

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string ErrorMessage { get; private set; } = string.Empty;

    public HabitCreateViewModel(string userId)
    {
        _userId = userId;
    }

    public Habit? Create()
    {
        ClearError();

        if (string.IsNullOrWhiteSpace(Name))
        {
            SetError("Habit name is required.");
            return null;
        }

        if (!Schedule.IsDaily &&
            !Schedule.Days.Any(day => day.IsSelected))
        {
            SetError("Select at least one day.");
            return null;
        }

        try
        {
            HabitSchedule schedule = Schedule.Build();

            Habit habit = new Habit(
                _userId,
                Name,
                Description);

            habit.ChangeSchedule(schedule);

            return habit;
        }
        catch (ArgumentException exception)
        {
            SetError(exception.Message);
            return null;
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