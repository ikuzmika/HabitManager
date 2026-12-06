using System.ComponentModel.DataAnnotations;

namespace HabitManager.DataModels;

public sealed class RegisterAccountRequest
{
    [Required(ErrorMessage = "Enter a nickname.")]
    [StringLength(
        30,
        ErrorMessage = "Nickname must be 30 characters or fewer.")]
    public string Nickname { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your email.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a password.")]
    [StringLength(
        100,
        MinimumLength = 6,
        ErrorMessage = "Password must contain between 6 and 100 characters.")]
    public string Password { get; set; } = string.Empty;
}