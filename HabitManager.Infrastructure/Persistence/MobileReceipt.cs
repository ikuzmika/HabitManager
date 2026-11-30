using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace HabitManager.Infrastructure.Persistence;

public sealed class MobileReceipt
{
    [Key]
    public Guid OperationId { get; set; }
    [MaxLength(450)]
    public string UserId { get; set; } = "";
    public Guid ClientHabitId { get; set; }
    public Guid ServerHabitId { get; set; }
    [MaxLength(20)]
    public string Operation { get; set; } = "";
    [MaxLength(64)]
    public string PayloadHash { get; set; } = "";
}