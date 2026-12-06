namespace HabitManager.DataModels;

public sealed class UserProfileDto
{
    public string? Nickname { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string? Email { get; set; }
}