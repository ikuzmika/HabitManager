using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace HabitManager.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    [MaxLength(30)]
    public string? Nickname { get; set; }
}