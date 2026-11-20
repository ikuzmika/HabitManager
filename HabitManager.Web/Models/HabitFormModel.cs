using System.ComponentModel.DataAnnotations;

namespace HabitManager.Web.Models;

public class HabitFormModel
{
    [Required(ErrorMessage = "Enter a habit name.")]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsDaily { get; set; } = true;

    public List<DayOfWeek> Days { get; set; } = [];
}