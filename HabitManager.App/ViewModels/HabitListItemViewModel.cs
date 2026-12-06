using HabitManager.Domain;

namespace HabitManager.App.ViewModels;

public class HabitListItemViewModel
{
    public Habit Habit { get; }

    public string Name => Habit.Name;

    public string? Description => Habit.Description;
    
    public string ScheduleText =>
        HabitScheduleViewModel.Describe(Habit.Schedule);
    
    public bool IsCompletedToday =>
        Habit.IsCompletedOn(
            DateOnly.FromDateTime(DateTime.Today));

    public string CompletionText =>
        IsCompletedToday
            ? "Completed today"
            : "Not completed today";

    public HabitListItemViewModel(Habit habit)
    {
        Habit = habit;
    }
}