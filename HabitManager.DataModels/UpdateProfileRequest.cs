using System.ComponentModel.DataAnnotations;

namespace HabitManager.DataModels;

public sealed class UpdateProfileRequest
{
    [Required(ErrorMessage = "Enter a nickname.")]
    [StringLength(30,
        ErrorMessage = "Nickname must be 30 characters or fewer.")]
    public string Nickname { get; set; } = string.Empty;
}